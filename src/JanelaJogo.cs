using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

internal static class JanelaJogo
{
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr janela);
    [DllImport("user32.dll")] internal static extern bool ShowWindowAsync(IntPtr janela, int comando);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr janela);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr janela, out uint processo);

    internal static bool EmPrimeiroPlano(Process jogo)
    {
        uint id;
        GetWindowThreadProcessId(GetForegroundWindow(), out id);
        return id == jogo.Id;
    }

    internal static bool Focar(Process jogo)
    {
        IntPtr frente = GetForegroundWindow();
        uint id;
        GetWindowThreadProcessId(frente, out id);
        if (id == jogo.Id && !IsIconic(frente)) return true;
        jogo.Refresh();
        if (jogo.HasExited) return false;
        IntPtr janela = jogo.MainWindowHandle;
        if (janela == IntPtr.Zero) return false;
        if (IsIconic(janela)) ShowWindowAsync(janela, 9);
        SetForegroundWindow(janela);
        return false; // Verify the foreground owner on the next UI tick.
    }
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr janela, uint mensagem, IntPtr comando,
        IntPtr dados, uint flags, uint tempo, out UIntPtr resultado);
    [DllImport("user32.dll")] static extern void keybd_event(byte tecla, byte scan, uint flags, UIntPtr dados);

    internal static bool SalvaSlot9(Sistema sistema)
    {
        var versao = FileVersionInfo.GetVersionInfo(sistema.Executavel);
        return string.Equals(versao.ProductName, "Snes9x SNES Emulator", StringComparison.OrdinalIgnoreCase)
            && versao.FileVersion == "1.60";
    }

    static string PastaEstados(string config, string pasta)
    {
        if (!File.Exists(config)) return pasta;
        bool secao = false;
        foreach (string linha in File.ReadLines(config))
        {
            string texto = linha.Split('#')[0].Trim();
            if (texto.StartsWith("[")) secao = texto.Equals(@"[Settings\Win\Files]", StringComparison.OrdinalIgnoreCase);
            int i = texto.IndexOf('=');
            if (secao && i >= 0 && texto.Substring(0, i).Trim().Equals("Dir:Savestates", StringComparison.OrdinalIgnoreCase))
                pasta = texto.Substring(i + 1).Trim().Trim('"');
        }
        return pasta;
    }

    internal static void EstadoSlot9(Process processo, Sistema sistema, string rom, bool salvar)
    {
        string baseDir = Path.GetDirectoryName(sistema.Executavel);
        string pasta = PastaEstados(Path.Combine(baseDir, "snes9x.conf"), "Saves");
        for (int i = 0; i + 1 < sistema.Argumentos.Length; i++)
            if (string.Equals(sistema.Argumentos[i], "-conf", StringComparison.OrdinalIgnoreCase))
                pasta = PastaEstados(Path.Combine(baseDir, sistema.Argumentos[++i]), pasta);
        string destino = Path.Combine(baseDir, pasta, Path.GetFileNameWithoutExtension(rom) + ".009");
        DateTime antes = File.GetLastWriteTimeUtc(destino);
        if (!salvar && !File.Exists(destino)) throw new IOException("Ainda não há um save no slot 9 deste jogo.");
        // Snes9x 1.60 for Windows: ID_FILE_SAVE9 invokes FreezeUnfreezeSlot(9, TRUE).
        UIntPtr resultado;
        if (SendMessageTimeout(processo.MainWindowHandle, 0x111, (IntPtr)(salvar ? 44009 : 44029), IntPtr.Zero, 2, 4000, out resultado) == IntPtr.Zero)
            throw new IOException("O Snes9x não respondeu ao comando de estado.");
        var estado = new FileInfo(destino);
        if (salvar && (!estado.Exists || estado.Length == 0 || estado.LastWriteTimeUtc == antes))
            throw new IOException("O Gameflix não conseguiu confirmar o save no slot 9. Retome o jogo para conferir.");
    }

    static string[] PastasEstado(Sistema sistema, string rom)
    {
        string exe = Path.GetFileName(sistema.Executavel).ToLowerInvariant();
        string baseDir = Path.GetDirectoryName(sistema.Executavel);
        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (exe == "rmg.exe") return new[] { Path.Combine(baseDir, "Save", "State") };
        if (exe == "pcsx2.exe" || exe == "pcsx2-qt.exe") return new[] { Path.Combine(docs, "PCSX2", "sstates"), Path.Combine(docs, "PCSX2", "sstate"), Path.Combine(baseDir, "sstates") };
        if (exe.StartsWith("duckstation")) return new[] { Path.Combine(baseDir, "savestates"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DuckStation", "savestates"), Path.Combine(docs, "DuckStation", "savestates") };
        if (exe == "dolphin.exe") return new[] { Path.Combine(baseDir, "User", "StateSaves"), Path.Combine(docs, "Dolphin Emulator", "StateSaves") };
        if (exe == "blastem.exe") return new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "blastem"), Path.Combine(baseDir, "blastem"), Path.Combine(baseDir, Path.GetFileNameWithoutExtension(rom)) };
        if (exe == "rpcs3.exe") return new[] { Path.Combine(baseDir, "savestates") };
        throw new IOException("Salvamento automático não configurado para " + sistema.Nome + ". A partida continua aberta.");
    }

    static byte TeclaEstado(Sistema sistema, bool salvar, out bool controle, out bool shift)
    {
        string exe = Path.GetFileName(sistema.Executavel).ToLowerInvariant();
        controle = shift = false;
        if (exe == "rmg.exe") return salvar ? (byte)0x74 : (byte)0x76; // F5 / F7
        if (exe == "pcsx2.exe" || exe == "pcsx2-qt.exe") return salvar ? (byte)0x70 : (byte)0x72; // F1 / F3
        if (exe.StartsWith("duckstation")) return salvar ? (byte)0x71 : (byte)0x70; // F2 / F1
        if (exe == "dolphin.exe") { shift = salvar; return 0x70; } // Shift+F1 / F1
        if (exe == "blastem.exe") return salvar ? (byte)0xC0 : (byte)0x4C; // ` / L
        if (exe == "rpcs3.exe" && salvar) { controle = true; return 0x53; } // Ctrl+S
        throw new IOException("Carregamento pelo controle não configurado para " + sistema.Nome + ".");
    }

    static void Teclar(byte tecla, bool controle, bool shift)
    {
        if (controle) keybd_event(0x11, 0, 0, UIntPtr.Zero);
        if (shift) keybd_event(0x10, 0, 0, UIntPtr.Zero);
        keybd_event(tecla, 0, 0, UIntPtr.Zero);
        keybd_event(tecla, 0, 2, UIntPtr.Zero);
        if (shift) keybd_event(0x10, 0, 2, UIntPtr.Zero);
        if (controle) keybd_event(0x11, 0, 2, UIntPtr.Zero);
    }

    internal static void Carregar(Process processo, Sistema sistema, string rom)
    {
        if (SalvaSlot9(sistema)) { EstadoSlot9(processo, sistema, rom, false); return; }
        bool controle, shift;
        byte tecla = TeclaEstado(sistema, false, out controle, out shift);
        if (!EmPrimeiroPlano(processo)) throw new IOException("Ative a janela do jogo para carregar.");
        Teclar(tecla, controle, shift);
    }

    internal static void Salvar(Process processo, Sistema sistema, string rom)
    {
        if (SalvaSlot9(sistema)) { EstadoSlot9(processo, sistema, rom, true); return; }
        bool controle, shift;
        byte tecla = TeclaEstado(sistema, true, out controle, out shift);
        string[] pastas = PastasEstado(sistema, rom);
        IntPtr anterior = GetForegroundWindow();
        bool estavaNoJogo = EmPrimeiroPlano(processo);
        if (!estavaNoJogo)
        {
            ShowWindowAsync(processo.MainWindowHandle, 9);
            SetForegroundWindow(processo.MainWindowHandle);
            System.Threading.Thread.Sleep(350);
        }
        if (!EmPrimeiroPlano(processo)) throw new IOException("Não foi possível ativar o jogo para salvar. A partida continua aberta.");
        try
        {
            DateTime antes = DateTime.UtcNow;
            Teclar(tecla, controle, shift);
            var espera = Stopwatch.StartNew();
            string encontrado = null;
            long tamanho = -1;
            long estavelDesde = 0;
            int limite = Path.GetFileName(sistema.Executavel).Equals("rpcs3.exe", StringComparison.OrdinalIgnoreCase) ? 60000 : 10000;
            while (espera.ElapsedMilliseconds < limite)
            {
                foreach (string pasta in pastas)
                    if (Directory.Exists(pasta))
                        foreach (string arquivo in Directory.EnumerateFiles(pasta, "*", SearchOption.AllDirectories))
                        {
                            var estado = new FileInfo(arquivo);
                            if (estado.LastWriteTimeUtc < antes || estado.Length == 0) continue;
                            if (arquivo != encontrado || estado.Length != tamanho)
                            { encontrado = arquivo; tamanho = estado.Length; estavelDesde = espera.ElapsedMilliseconds; }
                            else if (espera.ElapsedMilliseconds - estavelDesde >= 1200) return;
                        }
                System.Threading.Thread.Sleep(100);
            }
            throw new IOException("O save não foi confirmado em " + sistema.Nome + ". A partida continua aberta.");
        }
        finally
        {
            if (!estavaNoJogo)
            { ShowWindowAsync(processo.MainWindowHandle, 6); SetForegroundWindow(anterior); }
        }
    }
}
