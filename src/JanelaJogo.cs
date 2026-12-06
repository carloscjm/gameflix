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

    internal static void Salvar(Process processo, Sistema sistema, string rom)
    {
        EstadoSlot9(processo, sistema, rom, true);
    }
}
