using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

internal sealed class Gameflix : Form
{
    enum Tela { Consoles, Jogos, Help, Sair }
    Tela tela;
    List<Sistema> sistemas = new List<Sistema>();
    List<string> jogos = new List<string>();
    int console, jogo, pagina, anterior;
    string aviso = "";
    Process sessao;
    readonly Timer timer = new Timer { Interval = 32 };
    readonly string arquivo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "consoles.xml");
    static readonly Color branco = Color.FromArgb(238, 245, 248), gelo = Color.FromArgb(163, 189, 202), verde = Color.FromArgb(108, 235, 192);
    readonly string[] titulos = { "Adicionar um console", "Adicionar uma ROM", "Jogar pela Steam" };
    readonly string[] guias = {
        "Abra consoles.xml ao lado de Gameflix.exe e copie o bloco <console> de exemplo. Dê um nome único ao console. Em emulador, informe o caminho do executável. Em roms, indique a pasta dos jogos. Em extensoes, liste os formatos separados por vírgula.\n\nUse um <arg> por argumento e mantenha <arg>{rom}</arg> para o arquivo do jogo. Salve e pressione Y na biblioteca para recarregar.",
        "Crie a pasta indicada em roms e copie o arquivo do jogo diretamente para ela. A extensão precisa constar em extensoes e ser aceita pelo emulador. Para discos com arquivos auxiliares, liste apenas o formato que inicia o jogo.\n\nAbra o console ou pressione Y na lista de jogos. O nome do arquivo aparece na biblioteca. Selecione o título e pressione A.",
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
                jogos = sistemas[console].Jogos();
                jogo = Math.Min(jogo, Math.Max(0, jogos.Count - 1));
            }
            else
            {
                sistemas = Sistema.Ler(arquivo);
                console = Math.Min(console, Math.Max(0, sistemas.Count - 1));
            }
        }
        catch (Exception e)
        {
            if (tela == Tela.Jogos) jogos.Clear(); else sistemas.Clear();
            aviso = e is DirectoryNotFoundException ? "Crie a pasta de ROMs indicada em consoles.xml." : e.Message;
        }
        Invalidate();
    }

    void Atualizar()
    {
        string fonteAnterior = Pad.Fonte;
        int botoes = Pad.Ler();
        if (Pad.Fonte != fonteAnterior) Invalidate();
        int novos = botoes & ~anterior;
        anterior = botoes;
        if (sessao != null)
        {
            if (!sessao.HasExited) return;
            if (sessao.ExitCode != 0) aviso = "O emulador encerrou com código " + sessao.ExitCode + ". Confira a configuração no Help.";
            sessao.Dispose();
            sessao = null;
            Activate();
            Invalidate();
            return;
        }
        if (!ContainsFocus) return;
        if ((novos & 4096) != 0) Acao(Keys.Enter);
        else if ((novos & 8192) != 0) Acao(Keys.Escape);
        else if ((novos & 32768) != 0) Acao(Keys.F5);
        else if ((novos & 768) != 0) Acao(Keys.Tab);
        else if ((novos & 1) != 0) Acao(Keys.Up);
        else if ((novos & 2) != 0) Acao(Keys.Down);
        else if ((novos & 4) != 0) Acao(Keys.Left);
        else if ((novos & 8) != 0) Acao(Keys.Right);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (sessao == null) Acao(keyData);
        return true;
    }

    void Acao(Keys tecla)
    {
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
            if (tela == Tela.Consoles) tela = Tela.Sair;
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
                console = Math.Max(0, Math.Min(sistemas.Count - 1, console + passo));
                if (tecla == Keys.Enter) { tela = Tela.Jogos; jogo = 0; Recarregar(); }
            }
            else if (tela == Tela.Jogos && jogos.Count > 0)
            {
                jogo = Math.Max(0, Math.Min(jogos.Count - 1, jogo + passo));
                if (tecla == Keys.Enter)
                {
                    try { aviso = ""; sessao = sistemas[console].Iniciar(jogos[jogo]); }
                    catch (Exception e) { aviso = e.Message; }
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

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        float escala = Math.Min(ClientSize.Width / 1280f, ClientSize.Height / 720f);
        if (escala <= 0) return;
        g.TranslateTransform((ClientSize.Width - 1280 * escala) / 2, (ClientSize.Height - 720 * escala) / 2);
        g.ScaleTransform(escala, escala);
        using (var fundo = new LinearGradientBrush(new Rectangle(0, 0, 1280, 720), Color.FromArgb(23, 48, 60), BackColor, 35f))
            g.FillRectangle(fundo, 0, 0, 1280, 720);
        Texto(g, "GAMEFLIX", 24, verde, 64, 40, 220, 42, true);
        Texto(g, Pad.Fonte ?? "", 19, gelo, 260, 44, 460, 36);
        Texto(g, "Biblioteca", 22, tela == Tela.Help ? gelo : branco, 876, 40, 140, 42);
        Texto(g, "Help", 22, tela == Tela.Help ? branco : gelo, 1040, 40, 120, 42);
        string titulo = tela == Tela.Jogos ? sistemas[console].Nome : tela == Tela.Help ? titulos[pagina] : tela == Tela.Sair ? "Sair do Gameflix?" : "Seus consoles";
        Texto(g, titulo, 52, branco, 62, 110, 1154, 78, true);
        string rodape = "↑ ↓  Selecionar     A / Enter  Abrir     B / Esc  Voltar     LB / Tab  Help     Y / F5  Atualizar";
        if (tela == Tela.Help)
        {
            Texto(g, guias[pagina], 29, branco, 64, 225, 1100, 370);
            rodape = "← →  Página " + (pagina + 1) + " de 3      B / Esc  Biblioteca";
        }
        else if (tela == Tela.Sair) rodape = "A / Enter  Sair      B / Esc  Continuar";
        else
        {
            bool lista = tela == Tela.Consoles;
            int total = lista ? sistemas.Count : jogos.Count;
            int atual = lista ? console : jogo;
            Texto(g, total + (lista ? " consoles" : " jogos"), 22, gelo, 64, 186, 1100, 36);
            if (total == 0 && aviso.Length == 0)
                Texto(g, lista ? "Cadastre seu primeiro console. Veja o Help." : "Adicione uma ROM a esta biblioteca. Veja o Help.", 30, branco, 64, 290, 1140, 90);
            int inicio = Math.Max(0, atual - 4);
            for (int i = inicio; i < Math.Min(total, inicio + 5); i++)
            {
                int y = 242 + (i - inicio) * 63;
                bool foco = i == atual;
                using (var pincel = new SolidBrush(foco ? verde : Color.FromArgb(33, 53, 68)))
                    g.FillRectangle(pincel, 64, y, 1152, 55);
                Texto(g, lista ? sistemas[i].Nome : Path.GetFileNameWithoutExtension(jogos[i]), 27, foco ? BackColor : branco, 86, y + 8, 1080, 42, foco);
            }
            Texto(g, aviso, 21, Color.Wheat, 64, 565, 1152, 77);
        }
        if (Pad.Fonte == "Controle PlayStation")
            rodape = rodape.Replace("A /", "× /").Replace("B /", "○ /").Replace("LB /", "L1 /").Replace("Y /", "△ /");
        Texto(g, rodape, 21, gelo, 64, 649, 1170, 52);
    }
}
