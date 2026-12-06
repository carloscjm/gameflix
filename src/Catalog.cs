using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml.Linq;

internal sealed class Sistema
{
    internal string Nome, Executavel, Pasta;
    internal string[] Argumentos;
    internal HashSet<string> Extensoes;

    static string Campo(XElement el, string chave)
    {
        string valor = ((string)el.Attribute(chave) ?? "").Trim();
        if (valor.Length == 0) throw new FormatException("Preencha o campo " + chave + " em consoles.xml.");
        return valor;
    }

    internal static List<Sistema> Ler(string arquivo)
    {
        XElement raiz = XElement.Load(arquivo);
        if (raiz.Name != "biblioteca") throw new FormatException("Use <biblioteca> como elemento principal.");
        string baseDir = Path.GetDirectoryName(Path.GetFullPath(arquivo));
        var nomes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sistemas = new List<Sistema>();
        foreach (var el in raiz.Elements("console"))
        {
            var s = new Sistema();
            s.Nome = Campo(el, "nome");
            if (!nomes.Add(s.Nome)) throw new FormatException("Console repetido: " + s.Nome);
            s.Executavel = Path.GetFullPath(Path.Combine(baseDir, Campo(el, "emulador")));
            s.Pasta = Path.GetFullPath(Path.Combine(baseDir, Campo(el, "roms")));
            s.Extensoes = new HashSet<string>(Campo(el, "extensoes").Split(',').Select(e => e.Trim()), StringComparer.OrdinalIgnoreCase);
            s.Argumentos = el.Elements("arg").Select(a => a.Value).ToArray();
            if (!s.Argumentos.Contains("{rom}")) throw new FormatException("Inclua <arg>{rom}</arg> em " + s.Nome);
            sistemas.Add(s);
        }
        return sistemas.OrderBy(s => s.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    internal List<string> Jogos()
    {
        return Directory.EnumerateFiles(Pasta).Where(f => Extensoes.Contains(Path.GetExtension(f)))
            .OrderBy(f => Path.GetFileName(f), StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    // Windows CommandLineToArgvW quoting, including trailing backslashes.
    internal static string Citar(string valor)
    {
        var texto = new System.Text.StringBuilder("\"");
        int barras = 0;
        foreach (char c in valor)
        {
            if (c == '\\') { barras++; continue; }
            texto.Append('\\', c == '"' ? barras * 2 + 1 : barras);
            texto.Append(c);
            barras = 0;
        }
        return texto.Append('\\', barras * 2).Append('"').ToString();
    }

    internal Process Iniciar(string jogo)
    {
        if (!File.Exists(Executavel)) throw new FileNotFoundException("Confira o executável em consoles.xml: " + Executavel);
        if (!File.Exists(jogo)) throw new FileNotFoundException("ROM ausente: " + jogo);
        return Process.Start(new ProcessStartInfo(Executavel, string.Join(" ", Argumentos.Select(a => Citar(a == "{rom}" ? jogo : a))))
        {
            WorkingDirectory = Path.GetDirectoryName(Executavel), UseShellExecute = false, CreateNoWindow = true
        });
    }
}
