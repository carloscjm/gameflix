using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

internal sealed partial class Gameflix
{
    List<string> biblioteca = new List<string>();
    bool soFavoritos, teclado;
    string consulta = "", digitado = "";
    int linhaTecla, colunaTecla;
    static readonly string[][] linhas = {
        "1234567890".Select(c => c.ToString()).ToArray(),
        "QWERTYUIOP".Select(c => c.ToString()).ToArray(),
        "ASDFGHJKL".Select(c => c.ToString()).ToArray(),
        "ZXCVBNM".Select(c => c.ToString()).ToArray(),
        new[] { "Espaço", "Apagar", "Limpar", "Buscar" }
    };

    void Filtrar(string manter = null)
    {
        var favoritos = sistemas[console].Favoritos;
        jogos = biblioteca.Where(caminho =>
            (!soFavoritos || favoritos.Contains(sistemas[console].ChaveJogo(caminho))) &&
            CultureInfo.CurrentCulture.CompareInfo.IndexOf(Sistema.Titulo(caminho),
                consulta.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).ToList();
        int indice = manter == null ? -1 : jogos.IndexOf(manter);
        jogo = indice >= 0 ? indice : Math.Min(jogo, Math.Max(0, jogos.Count - 1));
        Invalidate();
    }

    void AbaFavoritos(bool favoritos)
    {
        if (soFavoritos == favoritos) return;
        soFavoritos = favoritos;
        jogo = 0;
        Filtrar();
    }

    void Favoritar()
    {
        if (jogos.Count == 0) return;
        var sistema = sistemas[console];
        string caminho = jogos[jogo];
        try
        {
            sistema.DefinirFavorito(arquivo, caminho, !sistema.Favoritos.Contains(sistemas[console].ChaveJogo(caminho)));
            aviso = "";
            Filtrar(caminho);
        }
        catch (Exception e) { aviso = e.Message; Invalidate(); }
    }

    void AbrirBusca()
    {
        digitado = consulta;
        linhaTecla = 1;
        colunaTecla = 0;
        teclado = true;
        retomar.Visible = false;
        Focus();
        Invalidate();
    }

    void FecharBusca(bool aplicar)
    {
        teclado = false;
        if (aplicar) { consulta = digitado.Trim(); jogo = 0; Filtrar(); }
        retomar.Visible = noMenu;
        Invalidate();
    }

    void UsarTecla()
    {
        string valor = linhas[linhaTecla][colunaTecla];
        switch (valor)
        {
            case "Buscar": FecharBusca(true); return;
            case "Limpar": digitado = ""; break;
            case "Apagar": ApagarLetra(); break;
            default: digitado += valor == "Espaço" ? " " : valor; break;
        }
        Invalidate();
    }

    void ApagarLetra()
    {
        if (digitado.Length > 0) digitado = digitado.Substring(0, digitado.Length - 1);
    }

    void NavegarTeclado(Keys tecla)
    {
        switch (tecla)
        {
            case Keys.Up: linhaTecla = Math.Max(0, linhaTecla - 1); break;
            case Keys.Down: linhaTecla = Math.Min(linhas.Length - 1, linhaTecla + 1); break;
            case Keys.Left: colunaTecla--; break;
            case Keys.Right: colunaTecla++; break;
            case Keys.Enter: UsarTecla(); return;
            case Keys.Back: ApagarLetra(); break;
            case Keys.F3: FecharBusca(true); return;
            case Keys.Escape: FecharBusca(false); return;
        }
        colunaTecla = Math.Max(0, Math.Min(linhas[linhaTecla].Length - 1, colunaTecla));
        Invalidate();
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (teclado && !confirmar && !char.IsControl(e.KeyChar))
        {
            digitado += e.KeyChar;
            e.Handled = true;
            Invalidate();
        }
        base.OnKeyPress(e);
    }

    static Rectangle AreaTecla(int linha, int coluna)
    {
        int passo = 1152 / linhas[linha].Length;
        return new Rectangle(64 + coluna * passo, 246 + linha * 66, passo - 6, 57);
    }

    void DesenharTeclado(Graphics g)
    {
        Texto(g, "Buscar jogo", 48, branco, 64, 103, 1152, 65, true);
        Texto(g, digitado.Length == 0 ? "Digite parte do título" : digitado, 30, digitado.Length == 0 ? gelo : verde, 64, 181, 1152, 50);
        for (int l = 0; l < linhas.Length; l++)
            for (int c = 0; c < linhas[l].Length; c++)
            {
                Rectangle r = AreaTecla(l, c);
                bool foco = l == linhaTecla && c == colunaTecla;
                using (var pincel = new SolidBrush(foco ? verde : Color.FromArgb(33, 53, 68))) g.FillRectangle(pincel, r);
                Texto(g, linhas[l][c], 26, foco ? BackColor : branco, r.X + 16, r.Y + 10, r.Width - 18, 40, foco);
            }
        Texto(g, "Direcional  Navegar     × / A  Digitar     Options / Menu  Buscar     ○ / B  Cancelar", 22, gelo, 64, 642, 1152, 52);
    }
}
