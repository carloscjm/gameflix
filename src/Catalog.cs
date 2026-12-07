using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

internal sealed class Sistema
{
    internal string Nome, Executavel, Pasta, CaminhoExe, CaminhoRoms;
    internal string[] Argumentos;
    internal HashSet<string> Extensoes;
    internal HashSet<string> Favoritos;
    internal string Capa, Fundo, CorInicio, CorFim;
    bool pastasPs3;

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
            s.Capa = (string)el.Attribute("capa") ?? "";
            s.Fundo = (string)el.Attribute("fundo") ?? "";
            s.CorInicio = (string)el.Attribute("corInicio") ?? "#213D50";
            s.CorFim = (string)el.Attribute("corFim") ?? "#101522";
            s.pastasPs3 = (string)el.Attribute("estrutura") == "ps3";
            s.Favoritos = new HashSet<string>(el.Elements("favorito").Select(f => f.Value), StringComparer.OrdinalIgnoreCase);
            if (!nomes.Add(s.Nome)) throw new FormatException("Console repetido: " + s.Nome);
            s.CaminhoExe = Campo(el, "emulador");
            s.CaminhoRoms = Campo(el, "roms");
            s.Executavel = Path.GetFullPath(Path.Combine(baseDir, s.CaminhoExe));
            s.Pasta = Path.GetFullPath(Path.Combine(baseDir, s.CaminhoRoms));
            s.Extensoes = new HashSet<string>(Campo(el, "extensoes").Split(',').Select(e => e.Trim()), StringComparer.OrdinalIgnoreCase);
            s.Argumentos = el.Elements("arg").Select(a => a.Value).ToArray();
            if (!s.Argumentos.Contains("{rom}")) throw new FormatException("Inclua <arg>{rom}</arg> em " + s.Nome);
            sistemas.Add(s);
        }
        return sistemas.OrderBy(s => s.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    internal List<string> Jogos()
    {
        var arquivos = Directory.EnumerateFiles(Pasta).Where(f => Extensoes.Contains(Path.GetExtension(f)));
        if (pastasPs3)
        {
            var pastas = Directory.EnumerateDirectories(Pasta).Concat(new[] { Pasta });
            arquivos = arquivos.Concat(pastas.SelectMany(p => new[] {
                Path.Combine(p, "PS3_GAME", "USRDIR", "EBOOT.BIN"), Path.Combine(p, "USRDIR", "EBOOT.BIN")
            }).Where(File.Exists));
        }
        return arquivos.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(Titulo, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    internal static string Titulo(string caminho)
    {
        if (!string.Equals(Path.GetFileName(caminho), "EBOOT.BIN", StringComparison.OrdinalIgnoreCase))
            return Path.GetFileNameWithoutExtension(caminho);
        var dir = new FileInfo(caminho).Directory;
        if (!dir.Name.Equals("USRDIR", StringComparison.OrdinalIgnoreCase)) return "EBOOT";
        dir = dir.Parent;
        if (dir.Name.Equals("PS3_GAME", StringComparison.OrdinalIgnoreCase) && dir.Parent != null) dir = dir.Parent;
        return dir.Name;
    }

    internal string ChaveJogo(string caminho)
    {
        return caminho.Substring(Pasta.TrimEnd(Path.DirectorySeparatorChar).Length + 1);
    }

    internal void SalvarAparencia(string arquivo, string capa, string fundo, string inicio, string fim)
    {
        AtualizarCadastro(arquivo, Nome, delegate(XElement raiz, XElement el) {
            el.SetAttributeValue("capa", capa);
            el.SetAttributeValue("fundo", fundo);
            el.SetAttributeValue("corInicio", inicio);
            el.SetAttributeValue("corFim", fim);
        });
    }

    internal static void Salvar(string arquivo, string original, string nome, string exe, string pasta, string formatos, string[] args)
    {
        nome = nome.Trim();
        if (nome.Length == 0 || string.IsNullOrWhiteSpace(pasta))
            throw new FormatException("Informe o nome do console e a pasta dos jogos.");
        string baseDir = Path.GetDirectoryName(Path.GetFullPath(arquivo));
        if (!File.Exists(Path.Combine(baseDir, exe)) || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            throw new FormatException("Escolha um executável de emulador (.exe) que exista neste PC.");
        if (!Directory.Exists(Path.Combine(baseDir, pasta))) throw new DirectoryNotFoundException("Escolha uma pasta de ROMs disponível.");
        var ext = formatos.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(e => "." + e.TrimStart('.').ToLowerInvariant()).Distinct().ToArray();
        if (ext.Length == 0 || ext.Any(e => e.Length < 2 || e.Skip(1).Any(c => !char.IsLetterOrDigit(c))))
            throw new FormatException("Informe os formatos dos jogos, por exemplo .sfc, .smc.");
        if (!args.Contains("{rom}")) throw new FormatException("Inclua {rom} em uma linha dos argumentos.");
        AtualizarCadastro(arquivo, original, delegate(XElement raiz, XElement el) {
            if (raiz.Elements("console").Any(c => c != el && string.Equals(((string)c.Attribute("nome") ?? "").Trim(), nome, StringComparison.OrdinalIgnoreCase)))
                throw new FormatException("Já existe um console com esse nome.");
            if (el == null) { el = new XElement("console"); raiz.Add(el); }
            el.SetAttributeValue("nome", nome);
            el.SetAttributeValue("emulador", exe);
            el.SetAttributeValue("roms", pasta);
            el.SetAttributeValue("extensoes", string.Join(",", ext));
            el.Elements("arg").Remove();
            el.Add(args.Select(a => new XElement("arg", a)));
        });
    }

    internal static void VincularPasta(string arquivo, string nome, string pasta)
    {
        if (!Directory.Exists(pasta)) throw new DirectoryNotFoundException("Escolha uma pasta de ROMs disponível.");
        AtualizarCadastro(arquivo, nome, delegate(XElement raiz, XElement el) {
            el.SetAttributeValue("roms", Path.GetFullPath(pasta));
        });
    }

    internal void DefinirFavorito(string arquivo, string jogo, bool marcar)
    {
        string nome = ChaveJogo(jogo);
        AtualizarCadastro(arquivo, Nome, delegate(XElement raiz, XElement el) {
            el.Elements("favorito").Where(f => string.Equals(f.Value, nome, StringComparison.OrdinalIgnoreCase)).Remove();
            if (marcar) el.Add(new XElement("favorito", nome));
        });
        if (marcar) Favoritos.Add(nome); else Favoritos.Remove(nome);
    }

    static void AtualizarCadastro(string arquivo, string original, Action<XElement, XElement> atualizar)
    {
        // Serialize read-modify-write across Gameflix instances.
        using (var trava = new FileStream(arquivo + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
        {
            var doc = File.Exists(arquivo) ? XDocument.Load(arquivo) : new XDocument(new XElement("biblioteca"));
            if (doc.Root.Name != "biblioteca") throw new FormatException("Catálogo inválido.");
            var consoles = doc.Root.Elements("console");
            var el = consoles.FirstOrDefault(c => string.Equals(((string)c.Attribute("nome") ?? "").Trim(), original, StringComparison.OrdinalIgnoreCase));
            if (original != null && el == null) throw new IOException("O cadastro mudou. Reabra Configurações.");
            atualizar(doc.Root, el);
            string temp = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(arquivo)), Path.GetRandomFileName());
            try
            {
                doc.Save(temp);
                Ler(temp);
                if (File.Exists(arquivo)) File.Replace(temp, arquivo, null);
                else File.Move(temp, arquivo);
            }
            finally { File.Delete(temp); }
        }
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
        if (!File.Exists(Executavel)) throw new FileNotFoundException("Emulador de " + Nome + " não encontrado. Em Configurações → Editar console, escolha o executável e salve.");
        if (!File.Exists(jogo)) throw new FileNotFoundException("ROM ausente: " + jogo);
        string rom = jogo;
        if (string.Equals(Path.GetExtension(jogo), ".zip", StringComparison.OrdinalIgnoreCase)) rom = ExtrairRom(jogo);
        return Process.Start(new ProcessStartInfo(Executavel, string.Join(" ", Argumentos.Select(a => Citar(a == "{rom}" ? rom : a))))
        {
            WorkingDirectory = Path.GetDirectoryName(Executavel), UseShellExecute = false, CreateNoWindow = true
        });
    }

    string ExtrairRom(string arquivo)
    {
        using (var stream = File.OpenRead(arquivo))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
        {
            var entrada = zip.Entries.FirstOrDefault(e => !string.IsNullOrEmpty(e.Name) && Extensoes.Contains(Path.GetExtension(e.Name)) && !string.Equals(Path.GetExtension(e.Name), ".zip", StringComparison.OrdinalIgnoreCase));
            if (entrada == null) throw new InvalidDataException("O ZIP não contém uma ROM compatível com " + Nome + ".");
            string pasta = Path.Combine(Path.GetTempPath(), "Gameflix", Path.GetFileNameWithoutExtension(arquivo) + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pasta);
            string destino = Path.Combine(pasta, Path.GetFileName(entrada.Name));
            using (var origem = entrada.Open())
            using (var saida = File.Create(destino)) origem.CopyTo(saida);
            return destino;
        }
    }
}
