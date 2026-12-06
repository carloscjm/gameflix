using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

internal sealed partial class Gameflix : Form
{
    enum Tela { Consoles, Jogos, Help, Sair }
    Tela tela;
    List<Sistema> sistemas = new List<Sistema>();
    List<string> jogos = new List<string>();
    int console, jogo, pagina;
    string aviso = "";
    Process sessao;
    Sistema ativo, proximo;
    string romAtiva, proximaRom;
    bool noMenu, confirmar, fechando, salvarDisponivel;
    int escolha;
    readonly Stopwatch espera = new Stopwatch();
    readonly Stopwatch entregaFoco = new Stopwatch();
    readonly Stopwatch focoEstavel = new Stopwatch();
    readonly Button retomar = new Button();
    Configuracoes config;
    readonly Timer timer = new Timer { Interval = 32 };
    readonly string arquivo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "consoles.xml");
    static readonly Color branco = Color.FromArgb(238, 245, 248), gelo = Color.FromArgb(163, 189, 202), verde = Color.FromArgb(108, 235, 192);
    readonly string[] titulos = { "Comandos durante a partida", "Busca e favoritos", "Adicionar um console", "Adicionar uma ROM", "Jogar pela Steam" };
    readonly string[] guias = {
        "Super Nintendo • DualSense\nR3 salva no slot 9. L3 carrega esse ponto. Clique no touchpad para abrir a biblioteca com a partida em aberto.\n\nNo Big Picture, defina o clique do touchpad como F11 no layout do atalho Gameflix. Deixe L3 e R3 como cliques dos analógicos.\n\nCreate + Options fecha a partida. Para continuar, use Retomar ou quadrado/X.",
        "Na lista de jogos, Options (Xbox: Menu) abre o teclado de busca. Use o direcional e confirme cada letra. Escolha Buscar para ver os resultados. Círculo/B limpa o filtro na lista.\n\nCreate (Xbox: View) marca ou desmarca o jogo selecionado. Use esquerda e direita para alternar entre Todos e Favoritos.",
        "Abra Configurações pelo topo da biblioteca, por R1/RB ou por F2. Escolha Adicionar console, informe o nome e selecione o executável do emulador e a pasta dos jogos. Informe os formatos aceitos e salve. Para alterar o cadastro, selecione o console e escolha Editar console.",
        "Em Configurações, selecione o console e escolha a pasta onde suas ROMs já estão. Abra o console na biblioteca para ver os arquivos compatíveis dessa pasta. Para atualizar a lista de jogos, pressione Y, triângulo ou F5.",
        "Adicione Gameflix.exe à biblioteca Steam como jogo não Steam e inicie pelo Big Picture. Use o layout Gamepad no Steam Input. Configure tela cheia e um atalho de controle para encerrar cada emulador.\n\nPara transmitir, ative Remote Play no PC e abra o Gameflix pelo Steam Link no cliente. Ao fechar o emulador, você volta à biblioteca."
    };

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new Gameflix());
    }

    Gameflix()
    {
        Text = "Gameflix";
        FormBorderStyle = FormBorderStyle.None;
        Bounds = Screen.PrimaryScreen.Bounds;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(13, 23, 35);
        DoubleBuffered = true;
        retomar.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        retomar.SetBounds(ClientSize.Width - 355, ClientSize.Height - 126, 320, 48);
        retomar.FlatStyle = FlatStyle.Flat;
        retomar.BackColor = verde;
        retomar.Font = new Font("Segoe UI", 12, FontStyle.Bold);
        retomar.AutoEllipsis = true;
        retomar.Visible = false;
        retomar.Click += delegate { Retomar(); };
        Controls.Add(retomar);
        Recarregar();
        timer.Tick += delegate { Atualizar(); };
        timer.Start();
    }

    void Recarregar()
    {
        aviso = "";
        try
        {
            if (tela == Tela.Jogos)
            {
                string manter = jogos.Count > 0 ? jogos[jogo] : null;
                biblioteca = sistemas[console].Jogos();
                Filtrar(manter);
            }
            else
            {
                LimparImagens();
                sistemas = Sistema.Ler(arquivo);
                console = Math.Min(console, Math.Max(0, sistemas.Count - 1));
            }
        }
        catch (Exception e)
        {
            if (tela == Tela.Jogos) { biblioteca.Clear(); jogos.Clear(); } else sistemas.Clear();
            aviso = e is DirectoryNotFoundException ? "Pasta de ROMs indisponível. Reconecte a unidade ou escolha a pasta em Configurações." : e.Message;
        }
        Invalidate();
    }

    void Atualizar()
    {
        string fonteAnterior = Pad.Fonte;
        int novos = Pad.Ler(sessao != null && !noMenu);
        if (Pad.Fonte != fonteAnterior) Invalidate();
        if (sessao != null && sessao.HasExited)
        {
            bool concluir = fechando;
            if (sessao.ExitCode != 0) aviso = "O emulador encerrou com código " + sessao.ExitCode + ".";
            sessao.Dispose();
            sessao = null;
            entregaFoco.Reset();
            noMenu = confirmar = fechando = retomar.Visible = false;
            if (concluir && proximo == null) { Close(); return; }
            if (config != null) config.Show();
            if (concluir) Iniciar(proximo, proximaRom);
            else Activate();
            Invalidate();
            return;
        }
        if (fechando)
        {
            if (espera.ElapsedMilliseconds < 8000) return;
            fechando = false;
            aviso = "O emulador continua aberto. Retome para conferir.";
            VoltarDaConfirmacao();
            Invalidate();
        }
        if (sessao != null && !noMenu)
        {
            if (entregaFoco.IsRunning) ConferirFoco();
            ComandoDaPartida(novos);
            return;
        }
        if (!ContainsFocus && JanelaJogo.GetForegroundWindow() != Handle) return;
        if ((novos & 16) != 0 && tela == Tela.Jogos) Acao(Keys.F3);
        else if ((novos & 32) != 0 && tela == Tela.Jogos) Acao(Keys.F4);
        else if ((novos & 16384) != 0 && noMenu) Acao(Keys.F6);
        else if ((novos & 4096) != 0) Acao(Keys.Enter);
        else if ((novos & 8192) != 0) Acao(Keys.Escape);
        else if ((novos & 32768) != 0) Acao(Keys.F5);
        else if ((novos & 512) != 0) Acao(Keys.F2);
        else if ((novos & 256) != 0) Acao(Keys.Tab);
        else if ((novos & 1) != 0) Acao(Keys.Up);
        else if ((novos & 2) != 0) Acao(Keys.Down);
        else if ((novos & 4) != 0) Acao(Keys.Left);
        else if ((novos & 8) != 0) Acao(Keys.Right);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0219) Pad.AtualizarDispositivos(); // WM_DEVICECHANGE
        base.WndProc(ref m);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Alt | Keys.F4)) { Close(); return true; }
        if (confirmar || fechando) { Acao(keyData); return true; }
        if (teclado)
        {
            switch (keyData)
            {
                case Keys.Enter: FecharBusca(true); return true;
                case Keys.Up: case Keys.Down: case Keys.Left: case Keys.Right:
                case Keys.Back: case Keys.F3: case Keys.Escape: NavegarTeclado(keyData); return true;
                default: return base.ProcessCmdKey(ref msg, keyData);
            }
        }
        if (noMenu && keyData == Keys.F6) { Acao(keyData); return true; }
        if (config != null)
        {
            if (keyData == Keys.Escape) { config.Comando(keyData); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        if (sessao == null || noMenu) Acao(keyData);
        return true;
    }

    void Iniciar(Sistema sistema, string rom)
    {
        try
        {
            aviso = "";
            sessao = sistema.Iniciar(rom);
            ativo = sistema;
            romAtiva = rom;
            retomar.Text = "▶  Retomar • " + Sistema.Titulo(rom);
            EntregarFoco();
        }
        catch (Exception e) { aviso = e.Message; }
    }

    void ComandoDaPartida(int novos)
    {
        if ((novos & Pad.Touchpad) != 0) { AbrirMenu(); return; }
        if ((novos & (Pad.Salvar | Pad.Carregar)) != 0 && JanelaJogo.SalvaSlot9(ativo))
        {
            try
            {
                JanelaJogo.EstadoSlot9(sessao, ativo, romAtiva, (novos & Pad.Salvar) != 0);
                aviso = "";
            }
            catch (Exception e) { aviso = e.Message; AbrirMenu(); }
            return;
        }
        if ((novos & Pad.EncerrarJogo) == 0) return;
        sessao.Refresh();
        if (sessao.MainWindowHandle == IntPtr.Zero || JanelaJogo.GetForegroundWindow() != sessao.MainWindowHandle) return;
        try
        {
            if (!sessao.CloseMainWindow()) throw new InvalidOperationException("O emulador não aceitou o pedido de fechar.");
        }
        catch (InvalidOperationException e)
        {
            if (!sessao.HasExited) { aviso = e.Message; AbrirMenu(); }
        }
    }

    void AbrirMenu()
    {
        sessao.Refresh();
        IntPtr janela = sessao.MainWindowHandle;
        if (janela == IntPtr.Zero || JanelaJogo.GetForegroundWindow() != janela) return;
        JanelaJogo.ShowWindowAsync(janela, 6);
        entregaFoco.Reset();
        noMenu = true;
        retomar.Visible = true;
        retomar.BringToFront();
        Activate();
        Invalidate();
    }

    void Retomar()
    {
        if (sessao == null || sessao.HasExited || confirmar || fechando) return;
        EntregarFoco();
    }

    void EntregarFoco()
    {
        noMenu = retomar.Visible = false;
        focoEstavel.Reset();
        entregaFoco.Restart();
        Invalidate();
    }

    void ConferirFoco()
    {
        if (JanelaJogo.Focar(sessao))
        {
            focoEstavel.Start();
            if (focoEstavel.ElapsedMilliseconds >= 300) entregaFoco.Reset();
            return;
        }
        focoEstavel.Reset();
        if (entregaFoco.ElapsedMilliseconds < 10000) return;
        entregaFoco.Reset();
        noMenu = retomar.Visible = true;
        retomar.BringToFront();
        aviso = "Não foi possível ativar a janela do jogo. Selecione Retomar para tentar novamente.";
        Invalidate();
    }

    void PedirTroca()
    {
        proximo = sistemas[console];
        proximaRom = jogos[jogo];
        if (string.Equals(romAtiva, proximaRom, StringComparison.OrdinalIgnoreCase) && ativo.Nome == proximo.Nome)
        { Retomar(); return; }
        ConfirmarEncerramento();
    }

    void ConfirmarEncerramento()
    {
        if (config != null) config.Hide();
        try { salvarDisponivel = JanelaJogo.SalvaSlot9(ativo); }
        catch (IOException) { salvarDisponivel = false; }
        confirmar = true;
        aviso = "";
        retomar.Visible = false;
        escolha = 0;
    }

    void VoltarDaConfirmacao()
    {
        confirmar = false;
        if (config != null)
        {
            config.Show();
            if (aviso.Length > 0) config.MostrarAviso(aviso);
        }
        retomar.Visible = true;
        retomar.BringToFront();
    }

    void Decidir(Keys tecla)
    {
        if (tecla == Keys.Up) escolha = Math.Max(0, escolha - 1);
        if (tecla == Keys.Down) escolha = Math.Min(2, escolha + 1);
        if (tecla == Keys.Escape || (tecla == Keys.Enter && escolha == 2))
        { VoltarDaConfirmacao(); }
        else if (tecla == Keys.Enter)
        {
            try
            {
                if (escolha == 0 && !salvarDisponivel)
                { VoltarDaConfirmacao(); Retomar(); return; }
                if (escolha == 0) JanelaJogo.Salvar(sessao, ativo, romAtiva);
                if (!sessao.CloseMainWindow()) throw new IOException("O emulador não aceitou o pedido de fechar.");
                confirmar = false;
                fechando = true;
                espera.Restart();
                aviso = "Fechando a partida…";
            }
            catch (Exception e) { aviso = e.Message; VoltarDaConfirmacao(); }
        }
        Invalidate();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (sessao != null && !sessao.HasExited && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            if (!fechando && !(confirmar && proximo == null))
            {
                proximo = null;
                proximaRom = null;
                if (!noMenu)
                {
                    sessao.Refresh();
                    if (sessao.MainWindowHandle != IntPtr.Zero) JanelaJogo.ShowWindowAsync(sessao.MainWindowHandle, 6);
                    noMenu = true;
                }
                if (tela == Tela.Sair) tela = Tela.Consoles;
                ConfirmarEncerramento();
                Activate();
                Invalidate();
            }
        }
        base.OnFormClosing(e);
    }

    void Acao(Keys tecla)
    {
        if (fechando) return;
        if (confirmar) { Decidir(tecla); return; }
        if (teclado) { NavegarTeclado(tecla); return; }
        if (tecla == Keys.F6 && noMenu) { Retomar(); return; }
        if (config != null) { config.Comando(tecla); return; }
        if (tela == Tela.Jogos)
        {
            switch (tecla)
            {
                case Keys.F3: AbrirBusca(); return;
                case Keys.F4: Favoritar(); return;
                case Keys.Left: AbaFavoritos(false); return;
                case Keys.Right: AbaFavoritos(true); return;
                case Keys.Escape:
                    if (consulta.Length > 0) { consulta = ""; jogo = 0; Filtrar(); return; }
                    break;
            }
        }
        if (tecla == Keys.F2 && tela != Tela.Sair)
        {
            config = new Configuracoes(arquivo, sistemas.Count > 0 ? sistemas[console].Nome : null, delegate(string selecionado) {
                var painel = config;
                config = null;
                Controls.Remove(painel);
                painel.Dispose();
                tela = Tela.Consoles;
                Recarregar();
                int indice = sistemas.FindIndex(s => s.Nome == selecionado);
                if (indice >= 0) console = indice;
                Focus();
                Invalidate();
            });
            Controls.Add(config);
            config.BringToFront();
            if (noMenu) retomar.BringToFront();
            config.SelectNextControl(null, true, true, true, true);
            return;
        }
        if (tela == Tela.Sair)
        {
            if (tecla == Keys.Enter) Close();
            if (tecla == Keys.Escape) tela = Tela.Consoles;
        }
        else if (tecla == Keys.Tab)
        {
            tela = tela == Tela.Help ? Tela.Consoles : Tela.Help;
            if (tela == Tela.Consoles) Recarregar();
        }
        else if (tecla == Keys.Escape)
        {
            if (tela == Tela.Consoles && sessao != null) Close();
            else if (tela == Tela.Consoles) tela = Tela.Sair;
            else { tela = Tela.Consoles; Recarregar(); }
        }
        else if (tela == Tela.Help)
        {
            if (tecla == Keys.Left || tecla == Keys.Up) pagina = Math.Max(0, pagina - 1);
            if (tecla == Keys.Right || tecla == Keys.Down) pagina = Math.Min(titulos.Length - 1, pagina + 1);
        }
        else if (tecla == Keys.F5) Recarregar();
        else
        {
            int passo = tecla == Keys.Up ? -1 : tecla == Keys.Down ? 1 : 0;
            if (tela == Tela.Consoles && sistemas.Count > 0)
            {
                if (tecla == Keys.Left) passo = -1;
                if (tecla == Keys.Right) passo = 1;
                console = Math.Max(0, Math.Min(sistemas.Count - 1, console + passo));
                if (tecla == Keys.Enter) { tela = Tela.Jogos; jogo = 0; consulta = ""; soFavoritos = false; jogos.Clear(); Recarregar(); }
            }
            else if (tela == Tela.Jogos && jogos.Count > 0)
            {
                jogo = Math.Max(0, Math.Min(jogos.Count - 1, jogo + passo));
                if (tecla == Keys.Enter)
                {
                    if (sessao == null) Iniciar(sistemas[console], jogos[jogo]);
                    else PedirTroca();
                }
            }
        }
        Invalidate();
    }

    static void Texto(Graphics g, string s, float tamanho, Color cor, float x, float y, float largura, float altura, bool negrito = false)
    {
        using (var fonte = new Font("Segoe UI", tamanho, negrito ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (var pincel = new SolidBrush(cor))
        using (var formato = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            g.DrawString(s, fonte, pincel, new RectangleF(x, y, largura, altura), formato);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if ((sessao != null && !noMenu) || fechando || tela == Tela.Sair || e.Button != MouseButtons.Left) return;
        float escala = Math.Min(ClientSize.Width / 1280f, ClientSize.Height / 720f);
        float x = (e.X - (ClientSize.Width - 1280 * escala) / 2) / escala;
        float y = (e.Y - (ClientSize.Height - 720 * escala) / 2) / escala;
        if (confirmar)
        {
            int linha = (int)((y - 270) / 70);
            if (x >= 64 && x <= 1216 && y >= 270 && linha < 3 && (y - 270) % 70 < 55)
            { escolha = linha; Decidir(Keys.Enter); }
            return;
        }
        if (teclado)
        {
            for (int l = 0; l < linhas.Length; l++)
                for (int c = 0; c < linhas[l].Length; c++)
                    if (AreaTecla(l, c).Contains((int)x, (int)y))
                    { linhaTecla = l; colunaTecla = c; UsarTecla(); return; }
            return;
        }
        if (tela == Tela.Consoles)
        {
            for (int i = InicioGaleria; i < Math.Min(sistemas.Count, InicioGaleria + 3); i++)
                if (Cartao(i - InicioGaleria).Contains((int)x, (int)y)) { console = i; Acao(Keys.Enter); return; }
        }
        if (tela == Tela.Jogos && y >= 177 && y <= 227)
        {
            if (x >= 64 && x < 214) AbaFavoritos(false);
            if (x >= 214 && x < 408) AbaFavoritos(true);
            if (x >= 408 && x < 910) AbrirBusca();
            return;
        }
        if (tela == Tela.Jogos && x >= 64 && x < 1216 && y >= 242 && y < 557)
        {
            int indice = Math.Max(0, jogo - 4) + (int)(y - 242) / 63;
            if (indice < jogos.Count && (y - 242) % 63 < 55)
            {
                jogo = indice;
                if (x >= 1136) Favoritar(); else Invalidate();
            }
            return;
        }
        if (y < 30 || y > 85) return;
        if (x >= 865 && x < 1080) Acao(Keys.F2);
        else if (x >= 1095 && x <= 1200 && tela != Tela.Help) Acao(Keys.Tab);
        else if (x >= 700 && x < 855 && tela != Tela.Consoles) Acao(Keys.Escape);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        float escala = Math.Min(ClientSize.Width / 1280f, ClientSize.Height / 720f);
        if (escala <= 0) return;
        g.TranslateTransform((ClientSize.Width - 1280 * escala) / 2, (ClientSize.Height - 720 * escala) / 2);
        g.ScaleTransform(escala, escala);
        PintarFundo(g);
        Texto(g, "GAMEFLIX", 24, verde, 64, 40, 220, 42, true);
        Texto(g, Pad.Fonte ?? "", 19, gelo, 260, 44, 460, 36);
        Texto(g, "Biblioteca", 22, tela == Tela.Help ? gelo : branco, 700, 40, 150, 42);
        Texto(g, "Configurações", 22, gelo, 865, 40, 215, 42);
        Texto(g, "Help", 22, tela == Tela.Help ? branco : gelo, 1095, 40, 105, 42);
        if (confirmar)
        {
            bool sair = proximo == null;
            Texto(g, sair ? "Salvar antes de sair do Gameflix?" : "Salvar antes de trocar?", 50, branco, 64, 111, 1152, 72, true);
            Texto(g, Sistema.Titulo(romAtiva) + (sair ? "  •  O emulador também será fechado." : "  →  " + Sistema.Titulo(proximaRom)), 25, gelo, 64, 195, 1152, 60);
            string[] opcoes = { salvarDisponivel ? (sair ? "Salvar no slot 9 e fechar os dois" : "Salvar no slot 9 e trocar") : "Voltar ao jogo para salvar manualmente", sair ? "Fechar os dois sem salvar" : "Fechar e trocar sem salvar", "Cancelar" };
            for (int i = 0; i < opcoes.Length; i++)
            {
                int y = 270 + i * 70;
                if (i == escolha) using (var pincel = new SolidBrush(verde)) g.FillRectangle(pincel, 64, y, 1152, 55);
                Texto(g, opcoes[i], 27, i == escolha ? BackColor : branco, 84, y + 7, 1120, 44);
            }
            return;
        }
        if (teclado) { DesenharTeclado(g); return; }
        string titulo = tela == Tela.Jogos ? sistemas[console].Nome : tela == Tela.Help ? titulos[pagina] : tela == Tela.Sair ? "Sair do Gameflix?" : "Seus consoles";
        Texto(g, titulo, 52, branco, 62, 110, 1154, 78, true);
        string rodape = "↑ ↓  Selecionar     A / Enter  Abrir     B / Esc  Voltar     LB / Tab  Help     RB / F2  Config.     Y / F5  Atualizar";
        if (tela == Tela.Help)
        {
            Texto(g, guias[pagina], 29, branco, 64, 225, 1100, 370);
            rodape = "← →  Página " + (pagina + 1) + " de " + titulos.Length + "      B / Esc  Biblioteca";
        }
        else if (tela == Tela.Consoles && sistemas.Count > 0)
        {
            Galeria(g);
            Texto(g, aviso, 21, Color.Wheat, 64, 565, 1152, 77);
            rodape = "← →  Escolher console     A / Enter  Abrir     B / Esc  Sair     LB / Tab  Help     RB / F2  Config.";
        }
        else if (tela == Tela.Sair) rodape = "A / Enter  Sair      B / Esc  Continuar";
        else
        {
            bool lista = tela == Tela.Consoles;
            int total = lista ? sistemas.Count : jogos.Count;
            int atual = lista ? console : jogo;
            if (lista) Texto(g, total + " consoles", 22, gelo, 64, 186, 1100, 36);
            else
            {
                Texto(g, "Todos", 24, soFavoritos ? gelo : verde, 64, 184, 140, 42, !soFavoritos);
                Texto(g, "Favoritos", 24, soFavoritos ? verde : gelo, 214, 184, 170, 42, soFavoritos);
                Texto(g, consulta.Length == 0 ? "Buscar…" : "Busca: " + consulta, 24, branco, 408, 184, 500, 42);
                Texto(g, total + " jogos", 22, gelo, 1024, 186, 192, 42);
                rodape = "← →  Abas     × / A  Jogar     Options / F3  Buscar     Create / F4  ★ Favoritar     ○ / B  Voltar";
            }
            if (total == 0 && aviso.Length == 0)
                Texto(g, lista ? "Cadastre seu primeiro console. Veja o Help." : consulta.Length > 0 ? "Nenhum jogo encontrado. Volte para limpar a busca." : soFavoritos ? "Seus favoritos aparecerão aqui. Marque um jogo na aba Todos." : "Adicione uma ROM a esta biblioteca. Veja o Help.", 30, branco, 64, 290, 1140, 90);
            int inicio = Math.Max(0, atual - 4);
            for (int i = inicio; i < Math.Min(total, inicio + 5); i++)
            {
                int y = 242 + (i - inicio) * 63;
                bool foco = i == atual;
                using (var pincel = new SolidBrush(foco ? verde : Color.FromArgb(33, 53, 68)))
                    g.FillRectangle(pincel, 64, y, 1152, 55);
                Texto(g, lista ? sistemas[i].Nome : Sistema.Titulo(jogos[i]), 27, foco ? BackColor : branco, 86, y + 8, lista ? 1080 : 1030, 42, foco);
                if (!lista) Texto(g, sistemas[console].Favoritos.Contains(sistemas[console].ChaveJogo(jogos[i])) ? "★" : "☆", 29,
                    foco ? BackColor : verde, 1152, y + 7, 54, 43);
            }
            Texto(g, aviso, 21, Color.Wheat, 64, 565, 1152, 77);
        }
        if (Pad.Fonte == "Controle PlayStation")
            rodape = rodape.Replace("A /", "× /").Replace("B /", "○ /").Replace("LB /", "L1 /").Replace("RB /", "R1 /").Replace("Y /", "△ /");
        Texto(g, rodape, 21, gelo, 64, 649, 1170, 52);
    }
}
