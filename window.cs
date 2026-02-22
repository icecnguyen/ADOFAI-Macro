using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AdofaiMacro
{
    public static class GameWindow
    {
        // ── Win32 API ─────────────────────────────────────────────────────────

        [DllImport("user32.dll")]
        private static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private const int SW_RESTORE = 9;

        // ── State ─────────────────────────────────────────────────────────────

        private static readonly string[] KnownTitles =
        {
            "A Dance of Fire and Ice",
            "ADOFAI",
        };

        private static IntPtr _hwnd = IntPtr.Zero;

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>Tìm cửa sổ ADOFAI. Trả về true nếu thành công.</summary>
        public static bool Find()
        {
            foreach (string title in KnownTitles)
            {
                IntPtr hwnd = FindWindow(null, title);
                if (hwnd != IntPtr.Zero)
                {
                    _hwnd = hwnd;
                    Console.WriteLine($"[Window] Tìm thấy: \"{title}\" (handle: {hwnd})");
                    return true;
                }
            }

            // Fallback: tìm qua tên process
            foreach (Process proc in Process.GetProcessesByName("ADOFAI"))
            {
                IntPtr hwnd = proc.MainWindowHandle;
                if (hwnd != IntPtr.Zero)
                {
                    _hwnd = hwnd;
                    Console.WriteLine($"[Window] Tìm thấy qua process: \"{proc.MainWindowTitle}\"");
                    return true;
                }
            }

            Console.WriteLine("[Window] Không tìm thấy cửa sổ ADOFAI.");
            return false;
        }

        /// <summary>Focus cửa sổ ADOFAI. Trả về true nếu thành công.</summary>
        public static bool Focus()
        {
            if (_hwnd == IntPtr.Zero || !IsWindow(_hwnd))
            {
                if (!Find()) return false;
            }

            if (IsIconic(_hwnd))
                ShowWindow(_hwnd, SW_RESTORE);

            bool ok = SetForegroundWindow(_hwnd);
            if (!ok)
                Console.WriteLine("[Window] SetForegroundWindow thất bại.");

            return ok;
        }

        public static bool IsAlive()
            => _hwnd != IntPtr.Zero && IsWindow(_hwnd);

        public static IntPtr Handle => _hwnd;
    }
}