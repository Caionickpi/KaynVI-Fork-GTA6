using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KaynVI;

internal static class Borderless
{
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetStyle(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern nint SetStyle(nint window, int index, nint style);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    internal static Task ApplyWhenReady(Process game) => Task.Run(async () =>
    {
        while (!game.HasExited)
        {
            await Task.Delay(500);
            game.Refresh();
            if (game.HasExited)
                return;
            nint window = game.MainWindowHandle;
            if (window == 0 || !game.MainWindowTitle.Contains(" fps ", StringComparison.OrdinalIgnoreCase))
                continue;
            const int styleIndex = -16;
            nint style = GetStyle(window, styleIndex);
            if (style == 0)
                return;
            var bounds = Screen.FromHandle(window).Bounds;
            const uint overlappedWindow = 0x00CF0000;
            const uint popup = 0x80000000;
            const uint frameChangedNoActivateNoZOrder = 0x0234;
            SetStyle(window, styleIndex, (nint)(((uint)style & ~overlappedWindow) | popup));
            if (!SetWindowPos(window, 0, bounds.X, bounds.Y, bounds.Width, bounds.Height, frameChangedNoActivateNoZOrder))
                SetStyle(window, styleIndex, style);
            return;
        }
    });
}
