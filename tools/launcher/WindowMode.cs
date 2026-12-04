using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RizzAmd
{
    /// <summary>
    /// Switches the running title between windowed, borderless and borderless fullscreen.
    /// The runtime has no window-mode switch of its own, so the window style is changed
    /// from outside, the way the community launchers do it.
    /// </summary>
    internal static class WindowMode
    {
        private const int GWL_STYLE = -16;
        private const int WS_CAPTION = 0x00C00000;
        private const int WS_THICKFRAME = 0x00040000;
        private const int WS_SYSMENU = 0x00080000;
        private const int WS_MINIMIZEBOX = 0x00020000;
        private const int WS_MAXIMIZEBOX = 0x00010000;
        private const int WS_POPUP = unchecked((int)0x80000000);
        private const int WS_VISIBLE = 0x10000000;

        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const uint SWP_NOZORDER = 0x0004;

        private const int SW_RESTORE = 9;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int index, int value);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int cmd);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

        [DllImport("user32.dll")]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

        public static IntPtr FindGameWindow()
        {
            Process[] all;
            try { all = Process.GetProcessesByName("RIZZ_AMD"); }
            catch { return IntPtr.Zero; }
            foreach (Process p in all)
            {
                try
                {
                    if (p.MainWindowHandle != IntPtr.Zero) return p.MainWindowHandle;
                }
                catch { }
            }
            return IntPtr.Zero;
        }

        /// <summary>Borderless: strips the frame and covers the monitor the game is on.</summary>
        public static bool BorderlessFullscreen()
        {
            IntPtr h = FindGameWindow();
            if (h == IntPtr.Zero) return false;

            int style = GetWindowLong(h, GWL_STYLE);
            style = style | WS_POPUP | WS_VISIBLE;
            style = style & ~(WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX);
            SetWindowLong(h, GWL_STYLE, style);

            MONITORINFO info = new MONITORINFO();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            IntPtr monitor = MonitorFromWindow(h, 2);
            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
            {
                SetWindowPos(h, IntPtr.Zero, info.rcMonitor.Left, info.rcMonitor.Top,
                    info.rcMonitor.Right - info.rcMonitor.Left, info.rcMonitor.Bottom - info.rcMonitor.Top,
                    SWP_FRAMECHANGED | SWP_SHOWWINDOW | SWP_NOZORDER);
                return true;
            }
            return false;
        }

        /// <summary>Borderless: strips the frame but keeps the window where it is.</summary>
        public static bool BorderlessWindow()
        {
            IntPtr h = FindGameWindow();
            if (h == IntPtr.Zero) return false;

            RECT rect;
            GetWindowRect(h, out rect);
            int style = GetWindowLong(h, GWL_STYLE);
            style = style & ~(WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX);
            SetWindowLong(h, GWL_STYLE, style);
            SetWindowPos(h, IntPtr.Zero, rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top,
                SWP_FRAMECHANGED | SWP_SHOWWINDOW | SWP_NOZORDER);
            return true;
        }

        /// <summary>Back to a normal resizable window.</summary>
        public static bool Windowed()
        {
            IntPtr h = FindGameWindow();
            if (h == IntPtr.Zero) return false;

            int style = GetWindowLong(h, GWL_STYLE);
            style = style & ~WS_POPUP;
            style = style | WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX;
            SetWindowLong(h, GWL_STYLE, style);
            ShowWindow(h, SW_RESTORE);
            SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, SWP_FRAMECHANGED | SWP_NOZORDER | 0x0001 | 0x0002);
            return true;
        }

        public static bool Apply(string mode)
        {
            if (mode == "borderless") return BorderlessFullscreen();
            if (mode == "borderless-window") return BorderlessWindow();
            if (mode == "windowed") return Windowed();
            return false;
        }

        /// <summary>Waits for the game window (up to the given seconds) and applies the mode.</summary>
        public static bool ApplyWhenReady(string mode, int seconds)
        {
            for (int i = 0; i < seconds * 4; i++)
            {
                if (FindGameWindow() != IntPtr.Zero)
                {
                    // let the title finish its loading screen before the window style changes
                    System.Threading.Thread.Sleep(25000);
                    return Apply(mode);
                }
                System.Threading.Thread.Sleep(250);
            }
            return false;
        }
    }
}
