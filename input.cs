using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace AdofaiMacro
{
    public static class Input
    {
        // ── Win32 API ─────────────────────────────────────────────────────────

        [DllImport("user32.dll")]
        private static extern ushort VkKeyScan(char ch);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        private const uint KEYEVENTF_KEYUP = 0x0002;

        // ── VK Map ────────────────────────────────────────────────────────────

        private static readonly Dictionary<string, ushort> VkMap = new(StringComparer.OrdinalIgnoreCase)
        {
            // Function keys
            ["F1"] = 0x70,
            ["F2"] = 0x71,
            ["F3"] = 0x72,
            ["F4"] = 0x73,
            ["F5"] = 0x74,
            ["F6"] = 0x75,
            ["F7"] = 0x76,
            ["F8"] = 0x77,
            ["F9"] = 0x78,
            ["F10"] = 0x79,
            ["F11"] = 0x7A,
            ["F12"] = 0x7B,

            // Common
            ["Space"] = 0x20,
            ["Return"] = 0x0D,
            ["Enter"] = 0x0D,
            ["Tab"] = 0x09,
            ["Escape"] = 0x1B,
            ["Esc"] = 0x1B,
            ["Back"] = 0x08,
            ["Backspace"] = 0x08,
            ["Delete"] = 0x2E,
            ["Del"] = 0x2E,
            ["Home"] = 0x24,
            ["End"] = 0x23,
            ["Prior"] = 0x21,
            ["PageUp"] = 0x21,
            ["Next"] = 0x22,
            ["PageDown"] = 0x22,
            ["Left"] = 0x25,
            ["Up"] = 0x26,
            ["Right"] = 0x27,
            ["Down"] = 0x28,

            // Modifier
            ["Shift"] = 0x10,
            ["Control"] = 0x11,
            ["Ctrl"] = 0x11,
            ["Alt"] = 0x12,

            // Punctuation / OEM
            ["OemMinus"] = 0xBD,
            ["-"] = 0xBD,
            ["OemPlus"] = 0xBB,
            ["="] = 0xBB,
            ["Oem4"] = 0xDB,
            ["["] = 0xDB,
            ["Oem6"] = 0xDD,
            ["]"] = 0xDD,
            ["Oem5"] = 0xDC,
            ["\\"] = 0xDC,
            ["Oem1"] = 0xBA,
            [";"] = 0xBA,
            ["Oem7"] = 0xDE,
            ["'"] = 0xDE,
            ["Oem3"] = 0xC0,
            ["`"] = 0xC0,
            ["Oem2"] = 0xBF,
            ["/"] = 0xBF,
            ["OemComma"] = 0xBC,
            [","] = 0xBC,
            ["OemPeriod"] = 0xBE,
            ["."] = 0xBE,

            // Numpad
            ["NumPad0"] = 0x60,
            ["NumPad1"] = 0x61,
            ["NumPad2"] = 0x62,
            ["NumPad3"] = 0x63,
            ["NumPad4"] = 0x64,
            ["NumPad5"] = 0x65,
            ["NumPad6"] = 0x66,
            ["NumPad7"] = 0x67,
            ["NumPad8"] = 0x68,
            ["NumPad9"] = 0x69,
        };

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>Chuyển tên phím (string) sang Virtual Key code.</summary>
        public static ushort ToVk(string keyName)
        {
            if (VkMap.TryGetValue(keyName, out ushort vk))
                return vk;

            // Thử convert 1 ký tự đơn
            if (keyName.Length == 1)
            {
                ushort result = VkKeyScan(keyName[0]);
                if (result != 0xFFFF)
                    return (ushort)(result & 0xFF);
            }

            throw new ArgumentException($"Không nhận ra phím: \"{keyName}\". Kiểm tra lại HitKeys trong config.json.");
        }

        public static void KeyDown(ushort vk)
            => keybd_event((byte)vk, 0, 0, UIntPtr.Zero);

        public static void KeyUp(ushort vk)
            => keybd_event((byte)vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);

        public static void PressKey(ushort vk, int holdMs = 30)
        {
            KeyDown(vk);
            Thread.Sleep(holdMs);
            KeyUp(vk);
        }

        /// <summary>Kiểm tra phím đang được giữ hay không (realtime).</summary>
        public static bool IsKeyDown(ushort vk)
            => (GetAsyncKeyState(vk) & 0x8000) != 0;
    }
}