using System;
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

    internal static int Ler()
    {
        int botoes = 0;
        for (uint i = 0; i < 4; i++)
        {
            Estado e;
            if (XInputGetState(i, out e) != 0) continue;
            botoes |= e.botoes;
            if (e.ly > 18000) botoes |= 1;
            if (e.ly < -18000) botoes |= 2;
            if (e.lx < -18000) botoes |= 4;
            if (e.lx > 18000) botoes |= 8;
        }
        return botoes;
    }
}
