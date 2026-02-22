using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace AdofaiMacro
{
    // ═══════════════════════════════════════════════════════════════════════════
    // Data models
    // ═══════════════════════════════════════════════════════════════════════════

    public class LevelData
    {
        /// <summary>
        /// Góc từng tile (degrees). Giá trị đặc biệt:
        ///   0   → đi thẳng (180°, 1 beat)
        ///   999 → midspin (không cần nhấn, 1 beat)
        ///   âm  → góc ngược chiều (Twirl)
        /// </summary>
        public double[] AngleData { get; set; } = Array.Empty<double>();
        public double Bpm { get; set; }
        public double Offset { get; set; }
        public List<SetSpeedEvent> SetSpeeds { get; set; } = new();
        public HashSet<int> Twirls { get; set; } = new();
        public List<PauseEvent> Pauses { get; set; } = new();
        public List<HoldEvent> Holds { get; set; } = new();
        public List<(int Start, int End)> AutoPlayRanges { get; set; } = new();
    }

    public class SetSpeedEvent
    {
        public int Floor { get; set; }
        public string SpeedType { get; set; } = "Bpm";   // "Bpm" | "Multiplier"
        public double BeatsPerMinute { get; set; }
        public double BpmMultiplier { get; set; } = 1.0;
        public double AngleOffset { get; set; }
    }

    public class PauseEvent
    {
        public int Floor { get; set; }
        public double Duration { get; set; }  // beats
        public int CountdownTicks { get; set; }
    }

    public class HoldEvent
    {
        public int Floor { get; set; }
        public double Duration { get; set; }  // beats
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Parser
    // ═══════════════════════════════════════════════════════════════════════════

    public static class Parser
    {
        // Mapping pathData ký tự → absolute angle (degrees)
        // Dùng cho level cũ không có angleData
        private static readonly Dictionary<char, double> PathMap = new()
        {
            // 8 hướng chính
            ['R'] = 0,
            ['E'] = 45,
            ['U'] = 90,
            ['Q'] = 135,
            ['L'] = 180,
            ['G'] = 225,
            ['D'] = 270,
            ['H'] = 315,
            // 8 hướng phụ (12-directional)
            ['F'] = 30,
            ['N'] = 60,
            ['Z'] = 120,
            ['B'] = 150,
            ['T'] = 210,
            ['M'] = 240,
            ['V'] = 300,
            ['C'] = 330,
            // Special
            ['J'] = 333.333333,  // ratio 5/3 tile
            ['p'] = 999,         // midspin
            ['!'] = 999,         // forced midspin
        };

        public static LevelData Parse(string cleanedJson)
        {
            JsonNode root = JsonNode.Parse(cleanedJson)
                ?? throw new Exception("Không parse được JSON.");

            var level = new LevelData();

            // Hỗ trợ cả angleData (level mới) và pathData (level cũ)
            if (root["angleData"] is JsonArray angleArr)
                ParseAngleData(angleArr, level);
            else if (root["pathData"] is JsonNode pathNode)
                ParsePathData(pathNode.GetValue<string>(), level);
            else
                throw new Exception("Không tìm thấy angleData hoặc pathData trong file.");

            ParseSettings(root, level);
            ParseActions(root, level);

            return level;
        }

        // ── angleData ─────────────────────────────────────────────────────────

        private static void ParseAngleData(JsonArray arr, LevelData level)
        {
            level.AngleData = new double[arr.Count];
            for (int i = 0; i < arr.Count; i++)
                level.AngleData[i] = arr[i]?.GetValue<double>() ?? 0;
        }

        // ── pathData → angleData ──────────────────────────────────────────────

        private static void ParsePathData(string pathStr, LevelData level)
        {
            // Bước 1: chuyển ký tự → absolute direction
            var absDirs = new double[pathStr.Length];
            for (int i = 0; i < pathStr.Length; i++)
            {
                char c = pathStr[i];
                if (PathMap.TryGetValue(c, out double angle))
                    absDirs[i] = angle;
                else
                {
                    Console.WriteLine($"[Parser] Ký tự pathData không rõ: '{c}', dùng 0.");
                    absDirs[i] = 0;
                }
            }

            // Bước 2: tính delta angle giữa 2 tile liên tiếp (tương đương angleData)
            var result = new double[pathStr.Length];
            for (int i = 0; i < pathStr.Length; i++)
            {
                if (absDirs[i] == 999)
                {
                    result[i] = 999;
                    continue;
                }

                if (i == 0)
                {
                    result[i] = absDirs[i];
                    continue;
                }

                // Tìm tile trước không phải midspin
                double prev = absDirs[0];
                for (int j = i - 1; j >= 0; j--)
                {
                    if (absDirs[j] != 999) { prev = absDirs[j]; break; }
                }

                double delta = (absDirs[i] - prev + 360) % 360;
                if (delta == 0) delta = 180;  // đi thẳng

                result[i] = delta;
            }

            level.AngleData = result;
        }

        // ── settings ──────────────────────────────────────────────────────────

        private static void ParseSettings(JsonNode root, LevelData level)
        {
            JsonNode s = root["settings"]
                ?? throw new Exception("Thiếu trường settings.");

            level.Bpm = s["bpm"]?.GetValue<double>() ?? throw new Exception("Thiếu bpm.");
            level.Offset = s["offset"]?.GetValue<double>() ?? 0;
        }

        // ── actions ───────────────────────────────────────────────────────────

        private static void ParseActions(JsonNode root, LevelData level)
        {
            JsonArray actions = root["actions"]?.AsArray() ?? new JsonArray();

            int autoPlayStart = -1;

            foreach (JsonNode? node in actions)
            {
                if (node == null) continue;

                string type = node["eventType"]?.GetValue<string>() ?? "";
                int floor = node["floor"]?.GetValue<int>() ?? 0;

                switch (type)
                {
                    case "SetSpeed":
                        level.SetSpeeds.Add(new SetSpeedEvent
                        {
                            Floor = floor,
                            SpeedType = node["speedType"]?.GetValue<string>() ?? "Bpm",
                            BeatsPerMinute = node["beatsPerMinute"]?.GetValue<double>() ?? level.Bpm,
                            BpmMultiplier = node["bpmMultiplier"]?.GetValue<double>() ?? 1.0,
                            AngleOffset = node["angleOffset"]?.GetValue<double>() ?? 0,
                        });
                        break;

                    case "Twirl":
                        level.Twirls.Add(floor);
                        break;

                    case "Pause":
                        level.Pauses.Add(new PauseEvent
                        {
                            Floor = floor,
                            Duration = node["duration"]?.GetValue<double>() ?? 0,
                            CountdownTicks = node["countdownTicks"]?.GetValue<int>() ?? 0,
                        });
                        break;

                    case "Hold":
                        level.Holds.Add(new HoldEvent
                        {
                            Floor = floor,
                            Duration = node["duration"]?.GetValue<double>() ?? 0,
                        });
                        break;

                    case "AutoPlayTiles":
                        bool enabled = node["enabled"]?.GetValue<bool>() ?? false;
                        if (enabled)
                            autoPlayStart = floor;
                        else if (autoPlayStart >= 0)
                        {
                            level.AutoPlayRanges.Add((autoPlayStart, floor));
                            autoPlayStart = -1;
                        }
                        break;
                }
            }

            // Sắp xếp SetSpeed theo floor để simulate đúng thứ tự
            level.SetSpeeds.Sort((a, b) => a.Floor.CompareTo(b.Floor));
        }
    }
}