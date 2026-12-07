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

    int InicioGaleria { get { return Math.Max(0, Math.Min(console - 1, sistemas.Count - 3)); } }

    static Rectangle Cartao(int coluna) { return new Rectangle(64 + 390 * coluna, 232, 372, 308); }

    void Galeria(Graphics g)
    {
        Texto(g, (console + 1) + " de " + sistemas.Count, 22, gelo, 66, 185, 400, 40);
        for (int i = InicioGaleria; i < Math.Min(sistemas.Count, InicioGaleria + 3); i++)
        {
            var s = sistemas[i];
            var r = Cartao(i - InicioGaleria);
            using (var tinta = new SolidBrush(Color.FromArgb(225, 15, 23, 36))) g.FillRectangle(tinta, r);
            var arte = new Rectangle(r.X, r.Y, r.Width, 246);
            var img = Imagem(s.Capa);
            if (img != null) PreencherImagem(g, img, arte);
            else using (var grad = new LinearGradientBrush(arte, CorTema(s.CorInicio, BackColor), CorTema(s.CorFim, BackColor), 45f))
            {
                g.FillRectangle(grad, arte);
                Texto(g, s.Nome.Substring(0,1), 94, gelo, r.X + 28, r.Y + 53, 160, 135, true);
            }
            Texto(g, s.Nome, 28, branco, r.X+18, r.Bottom-51, r.Width-34, 44, i == console);
            if (i == console) using (var contorno = new Pen(verde, 4)) g.DrawRectangle(contorno,r);
        }
    }
}
