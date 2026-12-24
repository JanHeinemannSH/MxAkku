# Builds MxAkku.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
# Usage: powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$out = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force $out | Out-Null
& $csc /nologo /target:winexe /optimize /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    "/win32icon:$(Join-Path $PSScriptRoot 'app.ico')" `
    "/win32manifest:$(Join-Path $PSScriptRoot 'app.manifest')" `
    "/out:$out\MxAkku.exe" (Join-Path $PSScriptRoot 'MxAkku.cs')
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
Write-Host "Built $out\MxAkku.exe"
