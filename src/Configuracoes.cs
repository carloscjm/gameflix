using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class Configuracoes : Panel
{
    readonly string arquivo;
    readonly Action<string> voltar;
    readonly FlowLayoutPanel campos = new FlowLayoutPanel();
    readonly Label mensagem = new Label();
    List<Sistema> sistemas = new List<Sistema>();
    ComboBox seletor;
    TextBox nome, exe, pasta, formatos, argumentos;
    string original;
    bool editando, ocupado;
    readonly Color destaque = Color.FromArgb(108, 235, 192);

    internal Configuracoes(string caminho, string selecionado, Action<string> fechar)
    {
        arquivo = caminho;
        voltar = fechar;
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(18, 36, 48);
        ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 12);
        Padding = new Padding(36, 20, 36, 16);
        campos.Dock = DockStyle.Fill;
        campos.FlowDirection = FlowDirection.TopDown;
        campos.WrapContents = false;
        campos.AutoScroll = true;
        mensagem.Dock = DockStyle.Bottom;
        mensagem.Height = 60;
        mensagem.ForeColor = destaque;
        Controls.Add(campos);
        Controls.Add(mensagem);
        Menu(selecionado);
    }

    void Limpar()
    {
        while (campos.Controls.Count > 0) campos.Controls[0].Dispose();
        mensagem.Text = "";
        campos.AutoScrollPosition = Point.Empty;
    }

    Label Rotulo(string texto, bool titulo = false)
    {
        var label = new Label { Text = texto, AutoSize = true, Margin = new Padding(3, titulo ? 0 : 7, 3, 2) };
        if (titulo) label.Font = new Font(Font.FontFamily, 22, FontStyle.Bold);
        campos.Controls.Add(label);
        return label;
    }

    Button Botao(string texto, Action acao)
    {
        var b = new Button { Text = texto, AutoSize = true, FlatStyle = FlatStyle.Flat, ForeColor = ForeColor,
            BackColor = Color.FromArgb(37, 64, 77), Padding = new Padding(10, 2, 10, 2) };
        b.Click += delegate { acao(); };
        campos.Controls.Add(b);
        return b;
    }

    TextBox Campo(string titulo, string valor, bool varias = false)
    {
        Rotulo(titulo);
        var t = new TextBox { Text = valor, Multiline = varias, Width = Math.Min(620, Math.Max(240, Screen.PrimaryScreen.WorkingArea.Width - 110)),
            Height = varias ? 64 : 32, AcceptsReturn = varias, ScrollBars = varias ? ScrollBars.Vertical : ScrollBars.None };
        campos.Controls.Add(t);
        return t;
    }

    Sistema Atual { get { return seletor.SelectedIndex >= 0 ? sistemas[seletor.SelectedIndex] : null; } }

    void Menu(string selecionado)
    {
        Limpar();
        editando = false;
        Rotulo("Configurações", true);
        Button novo = Botao("Adicionar console", delegate { Editar(null); });
        Rotulo("Console da biblioteca");
        seletor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 330 };
        campos.Controls.Add(seletor);
        try { sistemas = File.Exists(arquivo) ? Sistema.Ler(arquivo) : new List<Sistema>(); }
        catch (Exception e) { sistemas.Clear(); mensagem.Text = e.Message; }
        seletor.Items.AddRange(sistemas.Select(s => s.Nome).ToArray());
        if (sistemas.Count > 0) seletor.SelectedIndex = Math.Max(0, seletor.FindStringExact(selecionado ?? ""));
        Botao("Editar console", delegate { Editar(Atual); }).Enabled = Atual != null;
        Botao("Adicionar ROMs…", Importar).Enabled = Atual != null;
        Botao("Voltar à biblioteca", delegate { voltar(Atual == null ? null : Atual.Nome); });
        novo.Select();
    }

    void Editar(Sistema s)
    {
        Limpar();
        editando = true;
        original = s == null ? null : s.Nome;
        Rotulo(s == null ? "Adicionar console" : "Editar console", true);
        nome = Campo("Nome do console", original ?? "");
        exe = Campo("Executável do emulador", s == null ? "" : s.CaminhoExe);
        Botao("Escolher executável…", delegate {
            using (var dlg = new OpenFileDialog { Filter = "Emuladores (*.exe)|*.exe" })
                if (dlg.ShowDialog(this) == DialogResult.OK) exe.Text = dlg.FileName;
        });
        pasta = Campo("Pasta dos jogos", s == null ? "" : s.CaminhoRoms);
        Botao("Escolher pasta…", delegate {
            using (var dlg = new FolderBrowserDialog { Description = "Escolha a pasta da biblioteca deste console" })
                if (dlg.ShowDialog(this) == DialogResult.OK) pasta.Text = dlg.SelectedPath;
        });
        formatos = Campo("Formatos de ROM (exemplo: .sfc, .smc)", s == null ? "" : string.Join(", ", s.Extensoes));
        argumentos = Campo("Argumentos do emulador (um por linha)", s == null ? "{rom}" : string.Join(Environment.NewLine, s.Argumentos), true);
        Botao("Salvar console", delegate {
            try
            {
                string salvo = nome.Text.Trim();
                Sistema.Salvar(arquivo, original, salvo, exe.Text.Trim(), pasta.Text.Trim(), formatos.Text, argumentos.Lines);
                Menu(salvo);
                mensagem.Text = "Console salvo. Você já pode adicionar ROMs.";
            }
            catch (Exception e) { mensagem.Text = e.Message; }
        });
        Botao("Cancelar", delegate { Menu(original); });
        nome.Select();
    }

    async void Importar()
    {
        var s = Atual;
        if (s == null || ocupado) return;
        string[] arquivos;
        using (var dlg = new OpenFileDialog { Title = "Adicionar ROMs a " + s.Nome, Multiselect = true,
            Filter = "Jogos de " + s.Nome.Replace("|", "") + "|" + string.Join(";", s.Extensoes.Select(x => "*" + x)) })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            arquivos = dlg.FileNames;
        }
        ocupado = true;
        campos.Enabled = false;
        mensagem.Text = "Copiando jogos para " + s.Nome + "…";
        try
        {
            int novos = 0, existentes = 0;
            var erros = new List<string>();
            await Task.Run(delegate {
                foreach (string arq in arquivos)
                {
                    try { if (s.Importar(arq)) novos++; else existentes++; }
                    catch (Exception e) { erros.Add(Path.GetFileName(arq) + " — " + e.Message); }
                }
            });
            mensagem.Text = string.Format("Adicionados: {0}   •   Já presentes: {1}", novos, existentes);
            if (erros.Count > 0) mensagem.Text += "   •   Falhas: " + erros.Count + ". " + erros[0];
        }
        finally { ocupado = false; campos.Enabled = true; }
    }

    internal void Comando(Keys tecla)
    {
        if (ocupado) return;
        if (tecla == Keys.Escape)
        {
            if (editando) Menu(original); else voltar(Atual == null ? null : Atual.Nome);
        }
        else if (tecla == Keys.Up || tecla == Keys.Down)
        {
            var atual = campos.Controls.Cast<Control>().FirstOrDefault(c => c.Focused);
            campos.SelectNextControl(atual, tecla == Keys.Down, true, false, true);
        }
        else if (!editando && seletor.Focused && (tecla == Keys.Right || tecla == Keys.Left) && sistemas.Count > 0)
            seletor.SelectedIndex = Math.Max(0, Math.Min(sistemas.Count - 1, seletor.SelectedIndex + (tecla == Keys.Right ? 1 : -1)));
        else if (tecla == Keys.Enter)
        {
            var botao = campos.Controls.OfType<Button>().FirstOrDefault(b => b.Focused);
            if (botao != null) botao.PerformClick();
            else Comando(Keys.Down);
        }
    }
}
