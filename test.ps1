$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& .\build.ps1
$dir = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid()))
try {
    Copy-Item build\Gameflix.exe $dir
    $fixture = Join-Path $dir 'emulador teste.exe'
    Add-Type -TypeDefinition 'using System.IO; class Fixture { static void Main(string[] args) { File.WriteAllLines("recebido.txt", args); } }' -OutputAssembly $fixture -OutputType WindowsApplication
    @'
<biblioteca>
 <console nome="Zeta" emulador="emulador teste.exe" roms="." extensoes=".rom"><arg>--fullscreen</arg><arg>{rom}</arg></console>
 <console nome="Alfa" emulador="emulador teste.exe" roms="." extensoes=".rom"><arg>{rom}</arg></console>
</biblioteca>
'@ | Set-Content (Join-Path $dir consoles.xml)
    $rom = Join-Path $dir 'Meu jogo.ROM'
    New-Item -ItemType File -Path $rom | Out-Null
    $asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $dir Gameflix.exe)))
    $mapear = $asm.GetType('Pad').GetMethod('MapearHid', [Reflection.BindingFlags]'NonPublic, Static')
    foreach ($caso in @(@(0,65535,0), @(2,65535,4096), @(4,65535,8192), @(8,65535,32768), @(16,65535,256), @(32,65535,512), @(0,0,1), @(0,9000,8), @(0,18000,2), @(0,27000,4))) {
        $resultado = $mapear.Invoke($null, @([uint32]$caso[0], [uint32]$caso[1], $true))
        if ($resultado -ne $caso[2]) { throw "Mapeamento PlayStation incorreto: $caso" }
    }
    $tipo = $asm.GetType('Sistema')
    $ler = $tipo.GetMethod('Ler', [Reflection.BindingFlags]'NonPublic, Static')
    $xml = Join-Path $dir consoles.xml
    $sistemas = $ler.Invoke($null, [string[]]@($xml))
    $nome = $tipo.GetField('Nome', [Reflection.BindingFlags]'NonPublic, Instance')
    if ($sistemas.Count -ne 2 -or $nome.GetValue($sistemas[0]) -ne 'Alfa') { throw 'Ordenação' }
    $jogos = $tipo.GetMethod('Jogos', [Reflection.BindingFlags]'NonPublic, Instance').Invoke($sistemas[1], @())
    if ($jogos.Count -ne 1 -or $jogos[0] -ne $rom) { throw 'Filtro de ROMs' }
    $p = $tipo.GetMethod('Iniciar', [Reflection.BindingFlags]'NonPublic, Instance').Invoke($sistemas[1], [string[]]@($rom))
    if (!$p.WaitForExit(5000)) { throw 'Processo ainda ativo' }
    $argsRecebidos = Get-Content (Join-Path $dir recebido.txt)
    if ($argsRecebidos.Count -ne 2 -or $argsRecebidos[0] -ne '--fullscreen' -or $argsRecebidos[1] -ne $rom) { throw 'Argumentos' }
    # Exercise the same editor and Save button used by the settings tab.
    Add-Type -AssemblyName System.Windows.Forms
    $instance = [Reflection.BindingFlags]'NonPublic, Instance'
    $ui = $asm.GetType('Configuracoes')
    $ctor = $ui.GetConstructors($instance)[0]
    $panel = $ctor.Invoke(@([string]$xml, 'Alfa', [Action[string]]{}))
    $form = New-Object Windows.Forms.Form
    try {
        $form.Controls.Add($panel)
        $form.Show()
        $campos = $ui.GetField('campos', $instance).GetValue($panel)
        ($campos.Controls | Where-Object Text -eq 'Adicionar console').PerformClick()
        $ui.GetField('nome', $instance).GetValue($panel).Text = 'Console teste'
        $ui.GetField('exe', $instance).GetValue($panel).Text = $fixture
        $ui.GetField('pasta', $instance).GetValue($panel).Text = 'jogos'
        $ui.GetField('formatos', $instance).GetValue($panel).Text = 'ROM'
        ($campos.Controls | Where-Object Text -eq 'Salvar console').PerformClick()
        ($campos.Controls | Where-Object Text -eq 'Editar console').PerformClick()
        $ui.GetField('nome', $instance).GetValue($panel).Text = 'Console editado'
        ($campos.Controls | Where-Object Text -eq 'Salvar console').PerformClick()
        $lista = $ler.Invoke($null, [string[]]@($xml))
        if ($lista.Count -ne 3 -or $nome.GetValue($lista[1]) -ne 'Console editado') { throw 'Cadastro pela interface' }
        $importar = $tipo.GetMethod('Importar', $instance)
        if (!$importar.Invoke($lista[1], [string[]]@($rom))) { throw 'Importação' }
        if ($importar.Invoke($lista[1], [string[]]@($rom))) { throw 'ROM duplicada' }
        $biblioteca = $tipo.GetMethod('Jogos', $instance).Invoke($lista[1], @())
        if ($biblioteca.Count -ne 1 -or !(Test-Path $rom)) { throw 'Biblioteca importada' }
    } finally { $form.Dispose() }
    (Get-Content $xml -Raw).Replace('Zeta', 'alfa') | Set-Content $xml
    $duplicado = $false
    try { $ler.Invoke($null, [string[]]@($xml)) } catch { $duplicado = $_.Exception.GetBaseException().Message -like 'Console repetido*' }
    if (!$duplicado) { throw 'Console duplicado aceito' }
    Write-Host 'OK: catálogo, ordem, duplicidade, filtro, processo e argumentos.'
} finally {
    $alvo = [IO.Path]::GetFullPath($dir.FullName)
    if ([IO.Path]::GetDirectoryName($alvo).TrimEnd('\') -eq [IO.Path]::GetTempPath().TrimEnd('\') -and $dir.Name -match '^[0-9a-f-]{36}$') {
        Remove-Item -LiteralPath $alvo -Recurse -Force
    }
}


