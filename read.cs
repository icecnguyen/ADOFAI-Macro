using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace AdofaiMacro
{
    public static class Reader
    {
        public static string ReadFile(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"Không tìm thấy file: {path}");

            if (!path.EndsWith(".adofai", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("File phải có đuôi .adofai");

            byte[] bytes = File.ReadAllBytes(path);
            string text = Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');

            // Xoá trailing comma để JSON hợp lệ (ADOFAI thường có trailing comma)
            text = Regex.Replace(text, @",(\s*[}\]])", "$1");

            return text;
        }
    }
}