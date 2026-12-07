using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

internal sealed partial class Gameflix
{
    readonly Dictionary<string, Bitmap> imagens = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

    internal static Color CorTema(string valor, Color padrao)
    {
        int rgb;
        if (valor != null && valor.Length == 7 && valor[0] == '#' &&
            int.TryParse(valor.Substring(1), System.Globalization.NumberStyles.HexNumber, null, out rgb))
            return Color.FromArgb(255, Color.FromArgb(rgb));
        return padrao;
    }

    void LimparImagens()
    {
        foreach (var bitmap in imagens.Values) if (bitmap != null) bitmap.Dispose();
        imagens.Clear();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { timer.Dispose(); LimparImagens(); }
        base.Dispose(disposing);
    }

    Bitmap Imagem(string caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho)) return null;
        Bitmap bitmap;
        if (imagens.TryGetValue(caminho, out bitmap)) return bitmap;
        try
        {
            using (var img = Image.FromFile(CaminhoImagem(caminho)))
            {
                double fator = Math.Min(1, 1600.0 / Math.Max(img.Width, img.Height));
                bitmap = new Bitmap(img, Math.Max(1, (int)(img.Width*fator)), Math.Max(1, (int)(img.Height*fator)));
            }
        }
        catch (Exception e)
        {
            if (!(e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is OutOfMemoryException)) throw;
            bitmap = null;
        }
        imagens[caminho] = bitmap;
        return bitmap;
    }

    internal string CaminhoImagem(string caminho)
    {
        return Path.IsPathRooted(caminho) ? caminho : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(arquivo), caminho));
    }

    static void PreencherImagem(Graphics g, Image img, Rectangle area)
    {
        float escala = Math.Max((float)area.Width / img.Width, (float)area.Height / img.Height);
        float w = area.Width / escala, h = area.Height / escala;
        g.DrawImage(img, area, (img.Width-w)/2, (img.Height-h)/2, w, h, GraphicsUnit.Pixel);
    }

    void PintarFundo(Graphics g)
    {
        var s = sistemas.Count > console ? sistemas[console] : null;
        var area = new Rectangle(0, 0, 1280, 720);
        var img = s == null ? null : Imagem(s.Fundo);
        if (img != null) PreencherImagem(g, img, area);
        var inicio = CorTema(s == null ? "" : s.CorInicio, Color.FromArgb(29,52,71));
        var fim = CorTema(s == null ? "" : s.CorFim, BackColor);
        using (var fundo = new LinearGradientBrush(area, Color.FromArgb(img == null ? 255 : 205, inicio),
            Color.FromArgb(img == null ? 255 : 158, fim), 30f)) g.FillRectangle(fundo, area);
    }

    int InicioGaleria { get { return Math.Max(0, console - 2); } }

    static Rectangle Cartao(int indice)
    {
        int distancia = indice - GameflixConsoleAtual;
        if (distancia == 0) return new Rectangle(430, 205, 420, 366);
        if (distancia < 0) return new Rectangle(56 + Math.Max(-1, distancia + 1) * 34, 278, 300, 258);
        return new Rectangle(924 + Math.Min(1, distancia - 1) * 34, 278, 300, 258);
    }

    static int GameflixConsoleAtual;

    void Galeria(Graphics g)
    {
        GameflixConsoleAtual = console;
        Texto(g, "ESCOLHA SEU CONSOLE", 20, gelo, 64, 184, 420, 32, true);
        Texto(g, (console + 1) + " / " + sistemas.Count, 20, gelo, 1090, 184, 126, 32, true);
        int inicio = Math.Max(0, console - 2);
        int fim = Math.Min(sistemas.Count, console + 3);
        for (int i = inicio; i < fim; i++)
        {
            var s = sistemas[i];
            var r = Cartao(i);
            bool foco = i == console;
            using (var sombra = new SolidBrush(Color.FromArgb(foco ? 150 : 105, 0, 0, 0)))
                g.FillRectangle(sombra, new Rectangle(r.X + 8, r.Y + 10, r.Width, r.Height));
            using (var tinta = new SolidBrush(Color.FromArgb(foco ? 235 : 210, 16, 24, 40))) g.FillRectangle(tinta, r);
            var arte = new Rectangle(r.X, r.Y, r.Width, r.Height - (foco ? 72 : 55));
            var img = Imagem(s.Capa);
            if (img != null) PreencherImagem(g, img, arte);
            else using (var grad = new LinearGradientBrush(arte, CorTema(s.CorInicio, BackColor), CorTema(s.CorFim, BackColor), 45f))
            {
                g.FillRectangle(grad, arte);
                Texto(g, s.Nome.Substring(0,1), foco ? 112 : 82, gelo, r.X + 28, r.Y + 48, 160, 135, true);
            }
            using (var faixa = new SolidBrush(Color.FromArgb(foco ? 225 : 205, 10, 16, 28)))
                g.FillRectangle(faixa, r.X, r.Bottom - (foco ? 72 : 55), r.Width, foco ? 72 : 55);
            Texto(g, s.Nome.ToUpperInvariant(), foco ? 30 : 21, branco, r.X + 18, r.Bottom - (foco ? 63 : 48), r.Width - 36, 34, foco);
            if (foco)
            {
                Texto(g, "BIBLIOTECA", 17, verde, r.X + 18, r.Bottom - 30, 170, 22, true);
                using (var contorno = new Pen(verde, 5)) g.DrawRectangle(contorno, r);
            }
            else using (var contorno = new Pen(Color.FromArgb(115, 111, 164, 190), 2)) g.DrawRectangle(contorno, r);
        }
        if (console > 0) Texto(g, "‹", 54, branco, 16, 390, 42, 66, true);
        if (console < sistemas.Count - 1) Texto(g, "›", 54, branco, 1220, 390, 42, 66, true);
    }
}
