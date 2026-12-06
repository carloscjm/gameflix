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
    foreach ($caso in @(@(0,65535,0), @(1,65535,16384), @(768,65535,131120), @(256,65535,32), @(512,65535,16), @(1024,65535,262144), @(2048,65535,524288), @(8192,65535,65536), @(4096,65535,0), @(2,65535,4096), @(4,65535,8192), @(8,65535,32768), @(16,65535,256), @(32,65535,512), @(0,0,1), @(0,9000,8), @(0,18000,2), @(0,27000,4))) {
        $resultado = $mapear.Invoke($null, @([uint32]$caso[0], [uint32]$caso[1], $true))
        if ($resultado -ne $caso[2]) { throw "Mapeamento PlayStation incorreto: $caso" }
    }
    $tipo = $asm.GetType('Sistema')
    $entrada = $asm.GetType('Pad+EntradaMenu')
    $leitor = [Activator]::CreateInstance($entrada,$true)
    $novos = $entrada.GetMethod('Novos',[Reflection.BindingFlags]'NonPublic, Instance')
    # HID and XInput mirror the first press. XInput then stays held while HID is released and pressed again.
    foreach ($amostra in @(@(4096,0,100,4096), @(4096,4096,132,0), @(0,4096,164,0), @(4096,4096,196,4096),
                            @(0,0,228,0), @(0,8192,260,8192), @(8192,8192,292,0), @(0,0,324,0), @(1,0,356,1))) {
        $evento = $novos.Invoke($leitor,@([int]$amostra[0],[int]$amostra[1],[long]$amostra[2]))
        if ($evento -ne $amostra[3]) { throw "Falha na recuperação do controle: $amostra" }
    }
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
        $ui.GetField('pasta', $instance).GetValue($panel).Text = '.'
        $ui.GetField('formatos', $instance).GetValue($panel).Text = 'ROM'
        ($campos.Controls | Where-Object Text -eq 'Salvar console').PerformClick()
        ($campos.Controls | Where-Object Text -eq 'Editar console').PerformClick()
        $ui.GetField('nome', $instance).GetValue($panel).Text = 'Console editado'
        ($campos.Controls | Where-Object Text -eq 'Salvar console').PerformClick()
        $lista = $ler.Invoke($null, [string[]]@($xml))
        if ($lista.Count -ne 3 -or $nome.GetValue($lista[1]) -ne 'Console editado') { throw 'Cadastro pela interface' }
        $origem = New-Item -Type Directory -Path (Join-Path $dir 'Coleção externa')
        $externa = Join-Path $origem 'Outro jogo.ROM'
        New-Item -Type File -Path $externa | Out-Null
        $vincular = $tipo.GetMethod('VincularPasta', [Reflection.BindingFlags]'NonPublic, Static')
        $vincular.Invoke($null, [string[]]@($xml, 'Console editado', $origem.FullName))
        $lista = $ler.Invoke($null, [string[]]@($xml))
        $biblioteca = $tipo.GetMethod('Jogos', $instance).Invoke($lista[1], @())
        if ($biblioteca.Count -ne 1 -or $biblioteca[0] -ne $externa) { throw 'Leitura da pasta vinculada' }
        $p = $tipo.GetMethod('Iniciar', $instance).Invoke($lista[1], [string[]]@($biblioteca[0]))
        if (!$p.WaitForExit(5000) -or (Get-Content -Encoding UTF8 (Join-Path $dir recebido.txt)) -ne $externa) { throw 'Execução pelo caminho original' }
        if (!(Test-Path $rom) -or (Test-Path (Join-Path $dir 'Outro jogo.ROM'))) { throw 'Cópia ou movimentação inesperada' }
    } finally { $form.Dispose() }
    # Drive the library through the same actions dispatched by the controller.
    $tela = $asm.GetType('Gameflix')
    $app = [Activator]::CreateInstance($tela, $true)
    try {
        $tela.GetField('arquivo', $instance).SetValue($app, [string]$xml)
        $tela.GetMethod('Recarregar', $instance).Invoke($app, @())
        $acao = $tela.GetMethod('Acao', $instance)
        $visiveis = $tela.GetField('jogos', $instance)
        $alvoBusca = Join-Path $dir 'Áventura.rom'
        New-Item -ItemType File -Path $alvoBusca | Out-Null
        foreach ($tecla in 'Enter','F3','Down','Enter','F3') {
            $acao.Invoke($app, @([Windows.Forms.Keys]$tecla))
        }
        if ($visiveis.GetValue($app).Count -ne 1 -or $visiveis.GetValue($app)[0] -ne $alvoBusca) { throw 'Busca por A no teclado virtual' }
        foreach ($tecla in 'F4','Escape','Right') { $acao.Invoke($app, @([Windows.Forms.Keys]$tecla)) }
        $gravados = $ler.Invoke($null, [string[]]@($xml))
        if ($visiveis.GetValue($app).Count -ne 1 -or !$tipo.GetField('Favoritos',$instance).GetValue($gravados[0]).Contains('Áventura.rom')) { throw 'Favorito persistido' }
        $acao.Invoke($app, @([Windows.Forms.Keys]::F4))
        if ($visiveis.GetValue($app).Count -ne 0) { throw 'Remoção de favorito' }
    } finally { $app.Dispose() }
    $amostra = $lista[1]
    $tipo.GetMethod('SalvarAparencia', $instance).Invoke($amostra, [string[]]@($xml, 'capa.png', 'fundo.jpg', '#112233', '#334455'))
    $reaberto = $ler.Invoke($null, [string[]]@($xml))[1]
    foreach ($par in @(@('Capa','capa.png'), @('Fundo','fundo.jpg'), @('CorInicio','#112233'), @('CorFim','#334455'))) {
        if ($tipo.GetField($par[0],$instance).GetValue($reaberto) -ne $par[1]) { throw 'Persistência da aparência' }
    }
    $ps3 = Join-Path $dir ps3.xml
    '<biblioteca><console nome="PS3" estrutura="ps3" emulador="teste.exe" roms="." extensoes=".self,.elf"><arg>{rom}</arg></console></biblioteca>' | Set-Content $ps3
    $boot = Join-Path $dir 'Disco A\PS3_GAME\USRDIR\EBOOT.BIN'
    New-Item -ItemType Directory -Path (Split-Path $boot) -Force | Out-Null
    New-Item -ItemType File -Path $boot | Out-Null
    $perfilPs3 = $ler.Invoke($null,[string[]]@($ps3))[0]
    $discos = $tipo.GetMethod('Jogos',$instance).Invoke($perfilPs3,@())
    if ($discos.Count -ne 1 -or $discos[0] -ne $boot) { throw 'Biblioteca PS3' }
    (Get-Content $xml -Raw -Encoding UTF8).Replace('Zeta', 'alfa') | Set-Content $xml -Encoding UTF8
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


