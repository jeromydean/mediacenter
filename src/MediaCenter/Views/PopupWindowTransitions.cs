using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MediaCenter.Views
{
  internal static class PopupWindowTransitions
  {
    private const int TRANSITIONS_FORCE_DISABLED = 3;

    internal static void Disable(object? sender, EventArgs e)
    {
      if (sender is Window window)
      {
        var disabled = 1;
        var result = DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, TRANSITIONS_FORCE_DISABLED, ref disabled, sizeof(int));

        if (result < 0)
        {
          Debug.WriteLine($"Could not disable the popup window transition (HRESULT 0x{result:X8}).");
        }
      }
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, uint valueSize);
  }
}
