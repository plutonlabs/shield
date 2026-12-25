<#
.SYNOPSIS
  Signs a release that the release workflow has already published, and replaces its files with the signed ones.

.DESCRIPTION
  Downloads the zip of each architecture from the GitHub Release (so the signed program is the one CI built), signs
  Pluton Shield's own programs, packs the zip again, builds the installer from the signed files and signs it (and the
  uninstaller inside it), writes new .sha256 files and uploads everything over the old files.

  Needs: a code signing certificate Windows can use, the GitHub CLI (gh, signed in) and a checkout of the tag.

.EXAMPLE
  ./tools/sign-release.ps1 -Tag v0.8.4 -Thumbprint 0123456789ABCDEF0123456789ABCDEF01234567

.EXAMPLE
  ./tools/sign-release.ps1 -Tag v0.8.4 -NoUpload     # thumbprint from $env:PLUTONSHIELD_SIGN_THUMBPRINT; only build release\signed
#>
param(
    [Parameter(Mandatory)] [ValidatePattern('^v\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')] [string] $Tag,
    [string] $Thumbprint = $env:PLUTONSHIELD_SIGN_THUMBPRINT,
    [string] $TimestampUrl = 'http://time.certum.pl',
    [ValidateSet('x64', 'arm64')] [string[]] $Arch = @('x64', 'arm64'),
    # Build and sign, but leave the Release as it is.
    [switch] $NoUpload
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
. (Join-Path $PSScriptRoot 'signing.ps1')

if (-not $Thumbprint) { throw 'Pass -Thumbprint, or set PLUTONSHIELD_SIGN_THUMBPRINT.' }
$Thumbprint = Format-Thumbprint $Thumbprint
if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw 'The GitHub CLI (gh) is needed: https://cli.github.com' }

# The installer is built from the script and icon of this checkout, so it has to be the tagged one.
$head = git rev-parse HEAD
$tagged = git rev-list -n 1 $Tag
if ($LASTEXITCODE -ne 0 -or $head -ne $tagged) { throw "Check out the tag first: git fetch --tags; git checkout $Tag" }

$version = $Tag.Substring(1)
$work = Join-Path $root 'release/signing'
$out = Join-Path $root 'release/signed'
foreach ($folder in $work, $out) {
    if (Test-Path $folder) { Remove-Item -Recurse -Force $folder }
    New-Item -ItemType Directory -Force $folder | Out-Null
}

# Only what Pluton Shield builds itself. The other libraries stay as their authors shipped them.
$own = @('PlutonShield.exe', 'PlutonShield.dll', 'PlutonShield.Core.dll', 'plutonshield.exe', 'plutonshield.dll', 'neat_adblock.dll')

foreach ($a in $Arch) {
    $name = "PlutonShield-$Tag-win-$a"
    gh release download $Tag --pattern "$name.zip" --pattern "$name.zip.sha256" --dir $work
    if ($LASTEXITCODE -ne 0) { throw "Could not download $name.zip. Has the release workflow finished?" }

    $zip = Join-Path $work "$name.zip"
    $expected = ((Get-Content "$zip.sha256" -Raw).Trim() -split '\s+')[0]
    if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $expected) { throw "$name.zip does not match its .sha256." }

    $source = Join-Path $work $a
    Expand-Archive -Path $zip -DestinationPath $source
    [string[]] $files = Get-ChildItem $source -Recurse -File | Where-Object { $own -contains $_.Name } | ForEach-Object { $_.FullName }
    if (-not $files) { throw "No Pluton Shield programs in $name.zip." }
    Invoke-Signing $files $Thumbprint $TimestampUrl

    $signedZip = Join-Path $out "$name.zip"
    Compress-Archive -Path (Join-Path $source '*') -DestinationPath $signedZip
    $hash = (Get-FileHash $signedZip -Algorithm SHA256).Hash.ToLower()
    "$hash  $name.zip" | Set-Content "$signedZip.sha256" -Encoding ascii

    & (Join-Path $PSScriptRoot 'make-installer.ps1') -Arch $a -Version $version -SourceDir $source -OutDir 'release/signed' `
        -SignThumbprint $Thumbprint -TimestampUrl $TimestampUrl
}

Remove-Item -Recurse -Force $work

if ($NoUpload) {
    Write-Host "Signed files are in $out (not uploaded)."
    return
}

[string[]] $upload = Get-ChildItem $out -File | ForEach-Object { $_.FullName }
gh release upload $Tag @upload --clobber
if ($LASTEXITCODE -ne 0) { throw 'Uploading failed. The signed files are in release/signed; run the script again.' }
Write-Host "Release $Tag now has the signed files."
