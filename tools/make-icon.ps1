# Rebuilds app.ico (program icon) and docs\icon.png.
# Usage: powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$bin = Join-Path $root 'bin'
New-Item -ItemType Directory -Force $bin | Out-Null
& $csc /nologo /target:exe /optimize /main:IconGen /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$bin\IconGen.exe" `
    (Join-Path $PSScriptRoot 'IconGen.cs') (Join-Path $root 'MxAkku.cs')
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
& "$bin\IconGen.exe" (Join-Path $root 'app.ico') (Join-Path $root 'docs\icon.png')
if ($LASTEXITCODE -ne 0) { throw "Icon generation failed" }
