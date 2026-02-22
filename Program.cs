using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AdofaiMacro
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "ADOFAI Macro";
            Console.WriteLine("=== ADOFAI Macro ===");
            Console.WriteLine();

            // ── 1. Load config ────────────────────────────────────────────────
            Config config = Config.Load();

            // Cho phép truyền đường dẫn file qua argument
            if (args.Length > 0)
                config.LevelPath = args[0];

            // Hỏi đường dẫn nếu chưa có hoặc file không tồn tại
            while (string.IsNullOrWhiteSpace(config.LevelPath) || !File.Exists(config.LevelPath))
            {
                if (!string.IsNullOrWhiteSpace(config.LevelPath))
                    Console.WriteLine($"[Main] Không tìm thấy: \"{config.LevelPath}\"");

                Console.Write("Nhập đường dẫn file .adofai: ");
                string? input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input)) continue;

                // Trim BOM, dấu ngoặc kép, khoảng trắng, ký tự ẩn
                config.LevelPath = input
                    .Trim()
                    .Trim('"')
                    .Trim('\u202A', '\u202C', '\uFEFF')
                    .Trim();
            }

            config.Save();

            // ── 2. Đọc file ───────────────────────────────────────────────────
            Console.WriteLine($"[Main] Đọc: {config.LevelPath}");

            string json;
            try { json = Reader.ReadFile(config.LevelPath); }
            catch (Exception ex)
            {
                Console.WriteLine($"[Main] Lỗi đọc file: {ex.Message}");
                Exit(); return;
            }

            // ── 3. Parse ──────────────────────────────────────────────────────
            LevelData level;
            try { level = Parser.Parse(json); }
            catch (Exception ex)
            {
                Console.WriteLine($"[Main] Lỗi parse: {ex.Message}");
                Exit(); return;
            }

            string dataType = json.Contains("\"angleData\"") ? "angleData" : "pathData";
            Console.WriteLine($"[Main] Level OK — {level.AngleData.Length} tiles | BPM {level.Bpm} | offset {level.Offset}ms | [{dataType}]");
            Console.WriteLine($"[Main] SetSpeed={level.SetSpeeds.Count} | Twirl={level.Twirls.Count} | Pause={level.Pauses.Count} | Hold={level.Holds.Count}");

            // In danh sách BPM changes để user biết chọn TriggerFloor
            if (level.SetSpeeds.Count > 0)
            {
                Console.WriteLine("[Main] BPM thay đổi:");
                double bpm = level.Bpm;
                foreach (var ss in level.SetSpeeds)
                {
                    double newBpm = ss.SpeedType == "Bpm"
                        ? ss.BeatsPerMinute
                        : bpm * ss.BpmMultiplier;
                    Console.WriteLine($"       floor {ss.Floor,5}: {bpm,7:F1} → {newBpm,7:F1} BPM");
                    bpm = newBpm;
                }
            }

            Console.WriteLine();

            // ── 4. Tính timestamps ────────────────────────────────────────────
            List<HitEvent> hits;
            try { hits = Calculator.Calculate(level); }
            catch (Exception ex)
            {
                Console.WriteLine($"[Main] Lỗi tính timing: {ex.Message}");
                Exit(); return;
            }

            if (hits.Count == 0)
            {
                Console.WriteLine("[Main] Không có hit nào sau khi tính. Kiểm tra lại file.");
                Exit(); return;
            }

            // Thống kê gap để cảnh báo
            var gaps = new List<double>(hits.Count - 1);
            for (int i = 1; i < hits.Count; i++)
                gaps.Add(hits[i].TimeMs - hits[i - 1].TimeMs);
            gaps.Sort();
            Console.WriteLine($"[Main] Gap: min={gaps[0]:F1}ms | median={gaps[gaps.Count / 2]:F1}ms | max={gaps[^1]:F1}ms");

            int fastCount = gaps.FindAll(g => g < 20).Count;
            if (fastCount > 0)
                Console.WriteLine($"[Main] Cảnh báo: {fastCount} hits có gap < 20ms");

            Console.WriteLine();

            // ── 5. Tìm cửa sổ game ───────────────────────────────────────────
            if (!GameWindow.Find())
            {
                Console.WriteLine("[Main] Mở game ADOFAI trước rồi chạy lại.");
                Exit(); return;
            }

            Console.WriteLine();

            // ── 6. Chạy macro ─────────────────────────────────────────────────
            Executor.Start(hits, config);

            Console.WriteLine();
            Console.WriteLine("Nhấn Enter để thoát...");
            Console.ReadLine();
        }

        private static void Exit()
        {
            Console.WriteLine("Nhấn Enter để thoát...");
            Console.ReadLine();
        }
    }
}