param([string]$PastaRmg = (Join-Path $PSScriptRoot '..\build\emuladores\n64'))

$ErrorActionPreference = 'Stop'
$pasta = (Resolve-Path -LiteralPath $PastaRmg).Path
$exe = Join-Path $pasta 'RMG.exe'
if (Get-Process RMG -ErrorAction SilentlyContinue | Where-Object Path -eq $exe) {
    throw 'Feche o RMG antes de configurar o controle.'
}
$arquivo = Join-Path $pasta 'Config\mupen64plus.cfg'
$texto = [IO.File]::ReadAllText($arquivo)
$secao = "[Rosalie's Mupen GUI - Input Plugin Profile 0]"
if ($texto -split '\r?\n' -contains $secao) {
    Write-Host 'O jogador 1 já possui um perfil. Ajuste-o nas configurações de entrada do RMG.'
    return
}
$db = Get-Content (Join-Path $pasta 'Data\InputProfileDB.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$padrao = $db | Where-Object { $_.DeviceName -contains 'fallback_profile' } | Select-Object -First 1
if (!$padrao.A_Name -or !$padrao.AnalogStickUp_Name) { throw 'Mapeamento SDL indisponível no banco de perfis do RMG.' }
$linhas = @($secao, 'PluggedIn = True', 'DeviceType = 2', 'Deadzone = 9', 'Sensitivity = 100', 'Pak = 0')
foreach ($campo in $padrao.PSObject.Properties) {
    if ($campo.Name -match '_(Name|InputType|Data|ExtraData)$') {
        $linhas += ('{0} = "{1}"' -f $campo.Name, $campo.Value)
    }
}
$temp = Join-Path (Split-Path $arquivo) ([IO.Path]::GetRandomFileName())
$backup = "$arquivo.$([guid]::NewGuid()).bak"
try {
    [IO.File]::WriteAllText($temp, $texto.TrimEnd() + "`r`n`r`n" + ($linhas -join "`r`n") + "`r`n", [Text.UTF8Encoding]::new($false))
    [IO.File]::Replace($temp, $arquivo, $backup)
    Write-Host "Jogador 1 configurado. Backup: $backup"
} finally { [IO.File]::Delete($temp) }
