$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force build | Out-Null
& $compiler /nologo /utf8output /codepage:65001 /optimize+ /target:winexe /out:build\Gameflix.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Xml.Linq.dll /reference:System.IO.Compression.dll src\*.cs
if ($LASTEXITCODE -ne 0) { throw 'Falha na compilação' }
New-Item -ItemType Directory -Force build\capas | Out-Null
Copy-Item capas\*.jpg build\capas
if (Test-Path Imagens) {
    New-Item -ItemType Directory -Force build\Imagens | Out-Null
    Copy-Item Imagens\* build\Imagens -Force
}
[xml]$modelos = Get-Content consoles.xml -Encoding UTF8 -Raw
foreach ($perfil in $modelos.biblioteca.console) {
    New-Item -ItemType Directory -Force (Join-Path build $perfil.roms) | Out-Null
}
$catalogo = Join-Path $PSScriptRoot 'build\consoles.xml'
if (!(Test-Path $catalogo)) { Copy-Item consoles.xml $catalogo }
else {
    $trava = [IO.FileStream]::new("$catalogo.lock", 'OpenOrCreate', 'Write', 'None', 1, 'DeleteOnClose')
    try {
        [xml]$atual = Get-Content $catalogo -Encoding UTF8 -Raw
        if (!$atual.DocumentElement.HasAttribute('versaoPerfis')) {
            foreach ($perfil in $modelos.biblioteca.console) {
                $existente = $atual.biblioteca.console | Where-Object nome -eq $perfil.nome | Select-Object -First 1
                if (!$existente) { [void]$atual.DocumentElement.AppendChild($atual.ImportNode($perfil,$true)) }
                else {
                    foreach ($campo in 'capa','corInicio','corFim') {
                        if (!$existente.HasAttribute($campo)) { $existente.SetAttribute($campo,$perfil.GetAttribute($campo)) }
                    }
                }
            }
            $atual.DocumentElement.SetAttribute('versaoPerfis','2')
            $tmp = Join-Path (Split-Path $catalogo) ([IO.Path]::GetRandomFileName())
            try { $atual.Save($tmp); [IO.File]::Replace($tmp,$catalogo,"$tmp.bak"); [IO.File]::Delete("$tmp.bak") }
            finally { [IO.File]::Delete($tmp) }
        }
    } finally { $trava.Dispose() }
}
Write-Host 'Pronto: build\Gameflix.exe'
