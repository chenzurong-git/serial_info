[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $csc)) {
    throw "Cannot find the .NET Framework C# compiler at $csc"
}

$running = Get-Process -Name SerialInfo -ErrorAction SilentlyContinue
if ($running) {
    throw "SerialInfo is running. Exit it from the tray menu before rebuilding."
}

$dist = Join-Path $root "dist"
if (-not (Test-Path $dist)) {
    New-Item -ItemType Directory -Path $dist -Force | Out-Null
}

$icon = Join-Path $root "assets\SerialInfo.ico"
if (-not (Test-Path $icon)) {
    $iconScript = Join-Path $root "tools\GenerateIcon.ps1"
    & $iconScript
}

$sources = Get-ChildItem (Join-Path $root "src") -Filter "*.cs" |
    Sort-Object Name |
    ForEach-Object { $_.FullName }

$output = Join-Path $dist "SerialInfo.exe"
$manifest = Join-Path $root "src\app.manifest"
$compilerArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/optimize+",
    "/codepage:65001",
    "/win32manifest:$manifest",
    "/out:$output",
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll"
)

if (Test-Path $icon) {
    $compilerArgs += "/win32icon:$icon"
}

$compilerArgs += $sources
& $csc $compilerArgs
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$file = Get-Item $output
$productVersion = $file.VersionInfo.ProductVersion
if ([string]::IsNullOrWhiteSpace($productVersion)) {
    throw "The generated executable does not contain product version information."
}

$versionedOutput = Join-Path $dist ("SerialInfo-v{0}.exe" -f $productVersion)
Copy-Item -LiteralPath $output -Destination $versionedOutput -Force
Write-Host ("Built {0} ({1:N0} bytes)" -f $file.FullName, $file.Length)
Write-Host ("Versioned copy {0} ({1:N0} bytes)" -f $versionedOutput, (Get-Item $versionedOutput).Length)