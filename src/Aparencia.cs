using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

internal sealed partial class Configuracoes
{
    Bitmap Miniatura(string caminho)
    {
        if (string.IsNullOrEmpty(caminho)) return null;
        using (var imagem = Image.FromFile(Path.IsPathRooted(caminho) ? caminho : Path.Combine(Path.GetDirectoryName(arquivo), caminho)))
        {
            double fator = Math.Min(1, 500.0 / Math.Max(imagem.Width, imagem.Height));
            return new Bitmap(imagem, Math.Max(1, (int)(imagem.Width * fator)), Math.Max(1, (int)(imagem.Height * fator)));
        }
    }

    void Aparencia(Sistema s)
    {
        Limpar();
        editando = true;
        original = s.Nome;
        string capa = s.Capa, fundo = s.Fundo;
        Color inicio = Gameflix.CorTema(s.CorInicio, BackColor), fim = Gameflix.CorTema(s.CorFim, BackColor);
        Rotulo("Aparência · " + s.Nome, true);
        var preview = new Panel { Width = 470, Height = 128, Margin = new Padding(4, 12, 4, 10) };
        campos.Controls.Add(preview);
        Bitmap arte = null, mural = null;
        try { arte = Miniatura(capa); mural = Miniatura(fundo); }
        catch (Exception e) { mensagem.Text = e.Message; }
        preview.Disposed += delegate { if (arte != null) arte.Dispose(); if (mural != null) mural.Dispose(); };
        preview.Paint += delegate(object sender, PaintEventArgs e) {
            var area = preview.ClientRectangle;
            if (mural != null) e.Graphics.DrawImage(mural, area);
            using (var grad = new LinearGradientBrush(area, Color.FromArgb(mural == null ? 255 : 205, inicio),
                Color.FromArgb(mural == null ? 255 : 158, fim), 30f)) e.Graphics.FillRectangle(grad, area);
            if (arte != null) e.Graphics.DrawImage(arte, new Rectangle(12, 12, 152, 104));
            TextRenderer.DrawText(e.Graphics, s.Nome, Font, new Rectangle(178, 12, 280, 104), Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        Action<bool> escolher = delegate(bool ehCapa) {
            using (var dlg = new OpenFileDialog { Filter = "Imagens|*.jpg;*.jpeg;*.png;*.bmp", Title = ehCapa ? "Escolher capa" : "Escolher fundo" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    Bitmap proxima = Miniatura(dlg.FileName);
                    if (ehCapa) { if (arte != null) arte.Dispose(); arte = proxima; capa = dlg.FileName; }
                    else { if (mural != null) mural.Dispose(); mural = proxima; fundo = dlg.FileName; }
                    mensagem.Text = "";
                    preview.Invalidate();
                }
                catch (Exception e) { mensagem.Text = "Não foi possível abrir a imagem. " + e.Message; }
            }
        };
        var primeiro = Botao("Escolher capa…", delegate { escolher(true); });
        Botao("Escolher imagem de fundo…", delegate { escolher(false); });
        Botao("Usar somente degradê", delegate {
            fundo = ""; if (mural != null) { mural.Dispose(); mural = null; } preview.Invalidate();
        });
        Action<bool> cor = delegate(bool primeira) {
            using (var dlg = new ColorDialog { Color = primeira ? inicio : fim, FullOpen = true })
                if (dlg.ShowDialog(this) == DialogResult.OK)
                { if (primeira) inicio = dlg.Color; else fim = dlg.Color; preview.Invalidate(); }
        };
        Botao("Cor inicial do degradê…", delegate { cor(true); });
        Botao("Cor final do degradê…", delegate { cor(false); });
        Botao("Salvar aparência", delegate {
            try
            {
                s.SalvarAparencia(arquivo, capa, fundo, "#" + (inicio.ToArgb() & 0xffffff).ToString("X6"),
                    "#" + (fim.ToArgb() & 0xffffff).ToString("X6"));
                Menu(s.Nome);
                mensagem.Text = "Aparência salva.";
            }
            catch (Exception e) { mensagem.Text = e.Message; }
        });
        Botao("Cancelar", delegate { Menu(s.Nome); });
        primeiro.Select();
    }
}
