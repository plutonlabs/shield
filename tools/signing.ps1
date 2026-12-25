# Shared by make-installer.ps1 and sign-release.ps1 (dot-sourced). Signing uses a certificate that Windows already
# holds in "Personal" certificates, so it works with a cloud certificate (Certum SimplySign) and with a USB token.
# Keep this file ASCII: Windows PowerShell 5.1 reads a file without a BOM in the local code page.

function Find-SignTool {
    $found = Get-Command signtool.exe -ErrorAction SilentlyContinue
    if ($found) { return $found.Source }

    $packages = $env:NUGET_PACKAGES
    if (-not $packages) { $packages = Join-Path $HOME '.nuget/packages' }
    # The app's own build already downloads signtool with this NuGet package.
    $roots = @((Join-Path $packages 'microsoft.windows.sdk.buildtools'))
    if (${env:ProgramFiles(x86)}) { $roots += Join-Path ${env:ProgramFiles(x86)} 'Windows Kits/10/bin' }

    foreach ($root in $roots) {
        if (-not (Test-Path $root)) { continue }
        $tool = Get-ChildItem $root -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue |
            Where-Object { $_.Directory.Name -eq 'x64' } |
            Sort-Object FullName -Descending |
            Select-Object -First 1
        if ($tool) { return $tool.FullName }
    }

    throw 'signtool.exe was not found. Run tools/build.ps1 once, or install the Windows SDK.'
}

# A thumbprint copied from the certificate window has spaces and sometimes an invisible character in front.
function Format-Thumbprint([string] $Thumbprint) {
    $clean = ($Thumbprint -replace '[^0-9A-Fa-f]', '').ToUpper()
    if ($clean.Length -ne 40) {
        throw "'$Thumbprint' is not a certificate thumbprint (40 hex digits). List yours with: Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert"
    }
    return $clean
}

# Signs the files and checks each signature. The time stamp keeps a signature valid after the certificate expires.
function Invoke-Signing([string[]] $Files, [string] $Thumbprint, [string] $TimestampUrl) {
    $signtool = Find-SignTool
    & $signtool sign /sha1 $Thumbprint /fd sha256 /tr $TimestampUrl /td sha256 /d 'Pluton Shield' @Files
    if ($LASTEXITCODE -ne 0) { throw 'Signing failed. Is the certificate available (SimplySign signed in, or the token plugged in)?' }
    foreach ($file in $Files) {
        & $signtool verify /pa /q $file
        if ($LASTEXITCODE -ne 0) { throw "The signature of $file does not check out." }
    }
}
