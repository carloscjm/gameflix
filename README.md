# Gameflix

Central de emulação em tela cheia para Windows 10/11 x64. Na biblioteca, escolha um console, selecione um jogo e pressione A. Ao encerrar o emulador, o Gameflix volta à mesma seleção.

## Planejamento em quatro etapas

| Etapa | Entrega | Como verificar |
| --- | --- | --- |
| 1. Catálogo | Um cadastro por console, em ordem alfabética, com um executável e uma pasta de ROMs. | Cadastrar dois consoles e conferir a ordem e o filtro de arquivos de cada biblioteca. |
| 2. Interface de TV | Biblioteca em tela cheia, foco visível, navegação por controle e aba Help. | Percorrer os consoles, jogos e páginas de ajuda usando apenas o controle. |
| 3. Sessão de jogo | Iniciar o emulador com a ROM e recuperar a seleção quando o processo terminar. | Jogar, fechar pelo controle e abrir outro título. |
| 4. Steam e transmissão | Executável gráfico, instruções de Big Picture e roteiro de teste remoto. | Completar o percurso no cliente Steam Link, verificando imagem, áudio e controle durante o jogo e depois de sair. |

## Instalar e executar

No Windows x64 com .NET Framework 4.8 e Windows PowerShell 5.1, clone ou baixe o repositório. Abra o PowerShell na pasta do projeto e execute:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\build\Gameflix.exe
```

A pasta `build` é portátil. Mantenha `Gameflix.exe`, `consoles.xml` e a pasta `capas` juntos em uma pasta de sua escolha. A primeira compilação copia o exemplo para lá. Compilações seguintes preservam o seu cadastro. O catálogo inicial contém sete consoles. Ao atualizar um catálogo anterior, o build acrescenta os perfis e preserva os favoritos e os caminhos existentes.

## Galeria de consoles

Use o direcional para percorrer as capas e confirme para abrir a biblioteca. Em **Configurações → selecione o console → Aparência do console**, escolha a capa, a imagem de fundo e as duas cores do degradê. Confira a prévia e selecione **Salvar aparência**. Para exibir apenas as cores, selecione **Usar somente degradê**. As imagens personalizadas são lidas dos caminhos escolhidos.

| Console | Perfil de emulador | Exemplos de jogos aceitos |
| --- | --- | --- |
| PlayStation 1 | DuckStation | CUE, CHD, M3U, PBP |
| PlayStation 2 | PCSX2 | ISO, CSO, CHD em versões compatíveis |
| PlayStation 3 | RPCS3 | Jogos em pastas e executáveis ELF/SELF |
| Nintendo 64 | RMG | Z64, N64, V64, ZIP e 7Z |
| GameCube | Dolphin | ISO, GCM, RVZ |
| Mega Drive | BlastEm | MD, GEN, BIN, SMD, ZIP com ROM compatível |
| Super Nintendo | Snes9x | SFC, SMC |

Os caminhos do catálogo distribuído são relativos à pasta do Gameflix. Use **Editar console** para indicar os executáveis instalados no seu PC. Ajuste BIOS, firmware e controles no emulador quando necessário. No PCSX2 1.4, use `--nogui` e `--fullscreen`; o exemplo do repositório usa os argumentos do PCSX2 Qt.

Para PS3, aponte para a coleção que contém uma pasta por jogo. O Gameflix reconhece `Jogo/PS3_GAME/USRDIR/EBOOT.BIN` e `Jogo/USRDIR/EBOOT.BIN` e abre o executável correspondente. Para discos montados pelo Windows, mantenha a unidade disponível na letra cadastrada.

As sete capas em `capas/` foram geradas com ImageGen. O conjunto usa o mesmo enquadramento de estúdio em três quartos, com um console por imagem, fundo colorido e sem texto sobreposto.

## Gerenciar pela interface

Clique em **Configurações** no topo da biblioteca ou pressione **F2**, **RB** ou **R1**.

- **Adicionar console** abre o cadastro. Dê um nome, escolha o executável do emulador e a pasta dos jogos, informe os formatos aceitos e salve. O argumento padrão passa o arquivo do jogo ao emulador.
- **Editar console** abre o cadastro selecionado. Ao salvar, o Gameflix atualiza o XML ao lado do executável. Alterar a pasta aponta a biblioteca para o novo local. Os arquivos existentes continuam na pasta de origem.
- **Escolher pasta de ROMs…** vincula a pasta existente ao console selecionado. A biblioteca lê os jogos diretamente desse caminho, inclusive em outra unidade. Mantenha a unidade disponível para jogar. No Mega Drive, arquivos `.zip` também são listados; ao abrir um deles, o Gameflix extrai temporariamente a primeira ROM compatível (`.md`, `.gen`, `.bin` ou `.smd`) e mantém o ZIP original intacto.
- **Voltar à biblioteca** retorna ao console selecionado. Use mouse ou teclado nos campos e seletores do Windows. Na tela de configurações, o direcional vertical muda o foco e o horizontal escolhe o console quando a lista está em foco.

## Cadastro manual opcional

Edite o **consoles.xml ao lado do executável**. Dentro de `<biblioteca>`, adicione um bloco por console. Para trocar o emulador de um console existente, edite o próprio bloco.

```xml
<console nome="Meu console" emulador="emuladores\meu-console\player.exe"
         roms="roms\meu-console" extensoes=".rom,.bin">
  <arg>{rom}</arg>
</console>
```

- **nome** identifica o console na biblioteca. Nomes repetidos, inclusive com diferenças de maiúsculas, geram um aviso.
- **emulador** aponta para o executável que permanece ativo durante a partida. Configure vídeo, áudio, controle e saída pelo controle no próprio emulador antes do primeiro uso.
- **roms** aponta para a pasta dos jogos desse console. Os dois caminhos aceitam endereços absolutos ou relativos à pasta do XML.
- **extensoes** lista os formatos aceitos, com ponto e separados por vírgulas. Para jogos em disco, indique o arquivo de entrada usado pelo emulador, por exemplo `.cue` quando cada disco possui um par CUE/BIN.
- Cada **arg** representa um argumento na ordem esperada pelo emulador. Use `{rom}` em um argumento próprio. Caminhos com espaços dispensam aspas adicionais. Se o emulador exigir um parâmetro de tela cheia, inclua-o conforme a documentação dele. Escreva `&amp;` para representar um & no XML.

Salve e pressione **Y** na lista de consoles. A aba **Help** também contém o guia de cadastro.

## Adicionar jogos

Em Configurações, selecione a pasta que já contém seus jogos. O Gameflix lê o primeiro nível da pasta, ignora diferenças de maiúsculas na extensão e ordena os títulos pelo nome do arquivo. Para atualizar, abra o console ou pressione **Y**, **△** ou **F5** na lista de jogos. Arquivos compactados só funcionam quando o emulador aceita o formato e a extensão está cadastrada.

## Controles

O Gameflix também lê o DualSense diretamente pelo Windows via USB ou Bluetooth. O cabeçalho indica a entrada detectada. Com o perfil PlayStation, use **×** para abrir, **○** para voltar, **△** para atualizar e **L1** para o Help e **R1** para Configurações. O direcional e o analógico esquerdo movem a seleção. No menu, o Gameflix acompanha os comandos do DualSense e do XInput mesmo quando a Steam mantém um controle virtual ocioso.

| Ação | Controle XInput ou Steam Input | Teclado |
| --- | --- | --- |
| Selecionar | Direcional ou analógico esquerdo | Setas |
| Abrir console ou iniciar jogo | A | Enter |
| Voltar ou abrir confirmação de saída | B | Esc |
| Alternar Biblioteca e Help | LB | Tab |
| Mudar página do Help | Direcional | Setas |
| Abrir Configurações | RB | F2 |
| Atualizar lista atual | Y | F5 |

Durante a partida, o emulador recebe os comandos. Atribua uma combinação à ação **encerrar emulador** nele. O Gameflix aguarda o encerramento do processo para recuperar o foco.

### Busca e favoritos

Na biblioteca de um console, **Options / Menu / F3** abre o teclado virtual. Navegue com o direcional, confirme as letras com **× / A** e escolha **Buscar**. Também é possível digitar no teclado físico e pressionar Enter. A busca encontra partes do título e ignora diferenças de maiúsculas e acentos. Na lista, **○ / B / Esc** limpa o filtro.

**Create / View / F4** marca ou desmarca o jogo selecionado. Com o mouse, clique na estrela da linha. Use **← / →** ou clique nas abas **Todos** e **Favoritos** para alternar. A busca filtra a aba atual. O Gameflix guarda os favoritos no cadastro do console, pelo nome do arquivo da ROM.

### Nintendo 64 com DualSense

No RMG portátil 0.9.1, o jogador 1 precisa de um perfil de entrada ativo. Se o RMG ainda não tiver esse perfil, abra e feche o emulador uma vez e execute `powershell -NoProfile -ExecutionPolicy Bypass -File .\perfis\configurar-controle-rmg.ps1` na pasta do projeto. O script inicializa a porta 1 usando o mapeamento SDL distribuído com o RMG e preserva perfis já configurados.

O analógico esquerdo controla o movimento e o direcional corresponde ao D-pad do N64. **✕** corresponde a A, **□** a B, **Options** a Start e **L2** a Z. O analógico direito aciona os quatro botões C. Em Mario Kart 64, use **Options** na tela inicial e o analógico esquerdo para dirigir.

### Super Nintendo com DualSense

Em consoles com controle digital, associe as direções do jogador 1 ao **D-pad** no perfil de entrada do emulador. No Super Nintendo, o perfil do Gameflix já associa as quatro direções e as diagonais à cruz direcional do DualSense.

O perfil para Snes9x 1.60 no Windows abre a ROM em tela cheia sem bordas. Com o DualSense como primeiro controle, pressione **L3** para carregar o último estado. **Create + Options** (Xbox: **View + Menu**) salva automaticamente e fecha o emulador. R3 não é mais um comando de save do Gameflix.

Durante a partida, **clique no touchpad** para abrir a biblioteca. O emulador permanece aberto. O botão flutuante **Retomar** traz a partida de volta. Também é possível usar **quadrado / X** ou **F6** na biblioteca.

Ao escolher outro título ou sair do Gameflix com uma partida aberta, selecione **Salvar automaticamente e trocar/fechar** ou **Cancelar**. O Gameflix envia o comando de estado do emulador, confere a criação ou atualização do arquivo e só então fecha a partida. Se não conseguir confirmar o save, mantém o jogo aberto e mostra o erro. O próximo jogo só abre quando o processo anterior termina. Esses comandos também estão na primeira página do Help.

Para usar o perfil em outra instalação, copie [snes9x-dualsense.conf](perfis/snes9x-dualsense.conf) para a pasta do executável do Snes9x. Em **Configurações → Editar console**, inclua estas três linhas em **Argumentos do emulador** e salve:

```text
-conf
snes9x-dualsense.conf
{rom}
```

O Gameflix reconhece L3 no DualSense físico ou no controle virtual XInput para carregar. No Snes9x 1.60, envia o comando diretamente. Nos perfis padrão de RMG, PCSX2, DuckStation, Dolphin e BlastEm, usa os atalhos de carregamento de cada emulador. O RPCS3 exige iniciar a partir do estado salvo, então L3 não carrega PS3 durante a partida. Os atalhos alterados nas configurações dos emuladores precisam ser restaurados aos padrões para esse fluxo funcionar. Se o Steam Input apresentar um controle Xbox virtual, touchpad e Options podem emitir o mesmo comando. Em **Layout do controle** do atalho Gameflix, atribua **F11** ao clique do touchpad, **L3** ao clique do analógico esquerdo, **View/Back** a Create e **Menu/Start** a Options. O botão PS continua disponível para a Steam. [Documentação da Valve sobre emulação de gamepad](https://partner.steamgames.com/doc/features/steam_controller/steam_input_gamepad_emulation_bestpractices)

## Steam Big Picture e Remote Play

1. Na Steam do PC com os emuladores, use **Jogos → Adicionar um jogo não Steam à biblioteca**. Procure o `Gameflix.exe` na pasta definitiva. [Guia da Valve](https://help.steampowered.com/en/faqs/view/4B8B-9697-2338-40EC)
2. Abra o atalho pelo Big Picture. Para controles gerenciados pela Steam, use Steam Input com layout **Gamepad**. Inicie um jogo e teste o retorno antes de conectar o cliente.
3. Ative **Remote Play** nas configurações da Steam no PC. Pareie o Steam Link no dispositivo cliente, conecte-se ao PC e escolha Gameflix na biblioteca.
4. No cliente, confira o controle no menu, imagem e áudio da partida, o atalho de saída do emulador e o retorno à biblioteca. Repita com cada emulador, pois a captura depende da janela e do renderizador dele.

A Valve informa que o streaming de jogos não Steam pode funcionar e fica fora do suporte oficial. A validação de ponta a ponta depende do PC, do cliente e dos emuladores utilizados. [Documentação do Steam Remote Play](https://help.steampowered.com/en/faqs/view/0689-74B8-92AC-10F2)

## Diagnóstico

| Sintoma | O que conferir |
| --- | --- |
| Biblioteca vazia | Abra o Help, confira a pasta do XML ativo, as extensões e a localização dos arquivos. |
| Erro ao abrir jogo | Confira o executável, os argumentos e o arquivo da ROM. O aviso aparece na biblioteca. |
| Emulador abre seu menu ou outra janela | Configure a inicialização direta da ROM e tela cheia nele. Aponte para o processo do emulador em vez de um atualizador ou launcher intermediário. |
| A transmissão mostra o desktop ou perde o controle | Teste o mesmo atalho no host, mantenha Steam, Gameflix e emulador com o mesmo nível de privilégio e experimente o modo janela sem bordas do emulador. |
| O controle navega no menu mas falha no jogo | Configure a entrada no próprio emulador e verifique o layout Gamepad do atalho Steam. |

## Desenvolvimento e validação

`src/Catalog.cs` lê o XML, filtra jogos e inicia processos. `src/Gameflix.cs` implementa as telas e o ciclo da sessão. `src/Pad.cs` lê controles XInput e joysticks pela API multimídia do Windows. O build usa o compilador do .NET Framework do Windows.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\test.ps1
```

O teste cria um catálogo temporário e um executável de teste para verificar ordenação, nomes duplicados, extensões e passagem de argumentos com espaços. Para validar o uso na TV, execute também as verificações das quatro etapas com seu controle e um jogo configurado.
