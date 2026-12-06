$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force build | Out-Null
& $compiler /nologo /utf8output /codepage:65001 /optimize+ /target:winexe /out:build\Gameflix.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Xml.Linq.dll src\*.cs
if ($LASTEXITCODE -ne 0) { throw 'Falha na compilação' }
if (!(Test-Path build\consoles.xml)) { Copy-Item consoles.xml build }
Write-Host 'Pronto: build\Gameflix.exe'
