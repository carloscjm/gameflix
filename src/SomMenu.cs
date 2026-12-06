using System;
using System.Media;
using System.Windows.Forms;

internal static class SomMenu
{
    internal static void Navegar(Keys tecla)
    {
        try
        {
            switch (tecla)
            {
                case Keys.Enter: case Keys.Space: case Keys.F3: case Keys.F4: case Keys.F5: case Keys.F6:
                    SystemSounds.Asterisk.Play();
                    break;
                case Keys.Escape: case Keys.Back:
                    SystemSounds.Exclamation.Play();
                    break;
                case Keys.Up: case Keys.Down: case Keys.Left: case Keys.Right: case Keys.Tab: case Keys.F2:
                    SystemSounds.Beep.Play();
                    break;
            }
        }
        catch (Exception) { }
    }
}
