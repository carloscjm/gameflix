using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

internal static class Pad
{
    [StructLayout(LayoutKind.Sequential)]
    struct Estado
    {
        public uint pacote;
        public ushort botoes;
        public byte lt, rt;
        public short lx, ly, rx, ry;
    }

    [DllImport("xinput1_4.dll")]
    static extern uint XInputGetState(uint index, out Estado estado);

    [StructLayout(LayoutKind.Sequential)]
    struct Joystick
    {
        public uint tamanho, flags, x, y, z, r, u, v, botoes, numero, pov, reserva1, reserva2;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Capacidades
    {
        public ushort fabricante, produto;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string nome;
        public uint xmin, xmax, ymin, ymax, zmin, zmax, botoes, periodoMin, periodoMax;
        public uint rmin, rmax, umin, umax, vmin, vmax, flags, maxEixos, eixos, maxBotoes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string registro;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string driver;
    }

    [DllImport("winmm.dll")]
    static extern uint joyGetNumDevs();
    [DllImport("winmm.dll")]
    static extern uint joyGetPosEx(uint id, ref Joystick estado);
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    static extern uint joyGetDevCapsW(UIntPtr id, out Capacidades caps, uint tamanho);

    internal const int Touchpad = 1 << 16;
    internal const int EncerrarJogo = 1 << 17;
    internal const int Carregar = 1 << 18;
    internal const int Salvar = 1 << 19;

    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int tecla);

    static readonly Dictionary<uint, Capacidades> dispositivos = new Dictionary<uint, Capacidades>();
    static readonly Stopwatch relogio = Stopwatch.StartNew();
    static long proximaBusca;
    internal static string Fonte { get; private set; }

    static int Direcao(uint valor, uint min, uint max, int menor, int maior)
    {
        if (max <= min) return 0;
        double pos = ((double)valor - min) / (max - min);
        return pos < 0.23 ? menor : pos > 0.77 ? maior : 0;
    }

    internal static int MapearHid(uint botoes, uint pov, bool sony)
    {
        int resultado = 0;
        if ((botoes & (sony ? 1u : 4u)) != 0) resultado |= 16384;
        if ((botoes & 256) != 0) resultado |= 32;
        if ((botoes & 512) != 0) resultado |= 16;
        if (sony && (botoes & (1u << 13)) != 0) resultado |= Touchpad;
        if (sony && (botoes & (1u << 10)) != 0) resultado |= Carregar;
        if (sony && (botoes & (1u << 11)) != 0) resultado |= Salvar;
        if ((botoes & 768) == 768) resultado |= EncerrarJogo;
        // Sony reports Square, Cross, Circle, Triangle, L1, R1 in that order.
        if ((botoes & (sony ? 2u : 1u)) != 0) resultado |= 4096;
        if ((botoes & (sony ? 4u : 2u)) != 0) resultado |= 8192;
        if ((botoes & 8) != 0) resultado |= 32768;
        if ((botoes & 16) != 0) resultado |= 256;
        if ((botoes & 32) != 0) resultado |= 512;
        if (pov < 36000)
        {
            if (pov >= 31500 || pov <= 4500) resultado |= 1;
            if (pov >= 4500 && pov <= 13500) resultado |= 8;
            if (pov >= 13500 && pov <= 22500) resultado |= 2;
            if (pov >= 22500 && pov <= 31500) resultado |= 4;
        }
        return resultado;
    }

    internal static void AtualizarDispositivos()
    {
        proximaBusca = 0;
    }

    static int LerHid(out int sonyBotoes, out string tipo)
    {
        if (relogio.ElapsedMilliseconds >= proximaBusca)
        {
            dispositivos.Clear();
            uint slots = joyGetNumDevs();
            for (uint i = 0; i < slots; i++)
            {
                Capacidades caps;
                if (joyGetDevCapsW((UIntPtr)i, out caps, (uint)Marshal.SizeOf(typeof(Capacidades))) == 0)
                    dispositivos.Add(i, caps);
            }
            proximaBusca = relogio.ElapsedMilliseconds + 1500;
        }
        int botoes = 0;
        tipo = "Nenhum controle detectado";
        sonyBotoes = 0;
        foreach (var item in dispositivos)
        {
            var e = new Joystick { tamanho = (uint)Marshal.SizeOf(typeof(Joystick)), flags = 0xC3 };
            if (joyGetPosEx(item.Key, ref e) != 0) continue;
            var c = item.Value;
            bool sony = c.fabricante == 0x054c;
            if (sony || tipo != "Controle PlayStation") tipo = sony ? "Controle PlayStation" : "Controle HID";
            int estado = MapearHid(e.botoes, (c.flags & 16) != 0 ? e.pov : 65535u, sony);
            estado |= Direcao(e.x, c.xmin, c.xmax, 4, 8) | Direcao(e.y, c.ymin, c.ymax, 1, 2);
            botoes |= estado;
            if (sony) sonyBotoes |= estado;
        }
        return botoes;
    }

    // Track edges independently: a held virtual button cannot mask a new physical press.
    internal sealed class EntradaMenu
    {
        int hidAnterior, xAnterior;
        internal bool UsouXInput { get; private set; }
        long ultimo = -1000;
        int ultimoComando;

        internal int Novos(int hid, int xinput, long agora)
        {
            int h = hid & ~hidAnterior, x = xinput & ~xAnterior;
            hidAnterior = hid;
            xAnterior = xinput;
            if ((h | x) == 0) return 0;
            // Steam may mirror a single press on the other API one or two frames later.
            if (agora - ultimo < 80 && UsouXInput && x == 0) h &= ~ultimoComando;
            if (agora - ultimo < 80 && !UsouXInput && h == 0) x &= ~ultimoComando;
            if ((h | x) == 0) return 0;
            UsouXInput = x != 0;
            ultimo = agora;
            ultimoComando = UsouXInput ? x : h;
            return ultimoComando;
        }
    }

    static readonly EntradaMenu entradaMenu = new EntradaMenu();
    static int partidaAnterior;

    internal static int Ler(bool emPartida)
    {
        int botoes = 0;
        bool xinput = false;
        for (uint i = 0; i < 4; i++)
        {
            Estado e;
            if (XInputGetState(i, out e) != 0) continue;
            xinput = true;
            botoes |= e.botoes;
            if ((e.botoes & 48) == 48) botoes |= EncerrarJogo;
            if ((e.botoes & 0x40) != 0) botoes |= Carregar;
            if ((e.botoes & 0x80) != 0) botoes |= Salvar;
            if (e.ly > 18000) botoes |= 1;
            if (e.ly < -18000) botoes |= 2;
            if (e.lx < -18000) botoes |= 4;
            if (e.lx > 18000) botoes |= 8;
        }
        string tipo;
        int sony;
        int hid = LerHid(out sony, out tipo);
        int novosMenu = entradaMenu.Novos(xinput ? sony : hid, botoes, relogio.ElapsedMilliseconds);
        if (!xinput) Fonte = tipo;
        else if (tipo != "Controle PlayStation" || entradaMenu.UsouXInput) Fonte = "Controle XInput";
        else Fonte = tipo;
        // Preserve the Steam layout for game shortcuts, including the independent touchpad.
        int partida = xinput ? botoes | (hid & (Touchpad | Carregar | Salvar)) : hid;
        if (GetAsyncKeyState(0x7A) < 0) partida |= Touchpad;
        int novosPartida = partida & ~partidaAnterior;
        partidaAnterior = partida;
        return emPartida ? novosPartida : novosMenu;
    }
}
