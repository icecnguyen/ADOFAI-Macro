using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AdofaiMacro
{
    public class Config
    {
        // ── Phím ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Các phím macro nhấn xen kẽ theo thứ tự.
        /// Xếp tay trái / phải luân phiên để tốc độ cao nhất.
        /// E(trái) P(phải) 2(trái) =(phải) 1(trái) Back(phải) Tab(trái) \(phải)
        /// </summary>
        public string[] HitKeys { get; set; } = new[]
            { "E", "P", "2", "=", "1", "Back", "Tab", "\\" };

        /// <summary>Phím người dùng tự nhấn tại TriggerFloor để làm mốc T=0.</summary>
        public string TriggerKey { get; set; } = "P";

        /// <summary>Nhấn để focus game và bắt đầu lắng nghe TriggerKey.</summary>
        public string StartKey { get; set; } = "Space";

        /// <summary>Nhấn để dừng macro giữa chừng.</summary>
        public string StopKey { get; set; } = "Escape";

        // ── Timing ───────────────────────────────────────────────────────────

        /// <summary>
        /// Offset chỉnh tay (ms). Dương = nhấn sớm hơn, âm = nhấn muộn hơn.
        /// Bật DebugLog, xem avg error trong console rồi điều chỉnh.
        /// </summary>
        public double UserOffsetMs { get; set; } = 0;

        /// <summary>
        /// Thời gian giữ phím trước khi thả (ms).
        /// 20ms đủ để game nhận. Không nên tăng quá cao ở BPM cao.
        /// </summary>
        public double KeyUpDelayMs { get; set; } = 20;

        // ── Trigger ───────────────────────────────────────────────────────────

        /// <summary>
        /// Floor mà người dùng tự nhấn tay để làm mốc T=0.
        /// 0 = dùng floor 1 (mặc định, tile đầu tiên của level).
        ///
        /// QUAN TRỌNG: Nên chọn floor nằm NGAY TRƯỚC đoạn BPM cao nhất.
        /// Ví dụ: BPM tăng lên 800 tại floor 17 → đặt TriggerFloor=16.
        /// Lý do: nhấn tile ở BPM 50 (beat 1200ms) lệch 100ms vẫn OK,
        /// nhưng ở BPM 800 (beat 75ms) lệch 100ms = 1.3 beats = MISS.
        /// </summary>
        public int TriggerFloor { get; set; } = 0;

        // ── File ─────────────────────────────────────────────────────────────

        /// <summary>Đường dẫn tới file .adofai. Hỗ trợ cả angleData và pathData.</summary>
        public string LevelPath { get; set; } = "";

        // ── Debug ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Ghi timing_log.csv sau mỗi lần chạy.
        /// Xem avg error trong console để chỉnh UserOffsetMs.
        /// </summary>
        public bool DebugLog { get; set; } = false;

        // ── IO ────────────────────────────────────────────────────────────────

        private static readonly string ConfigPath = "config.json";

        public static Config Load()
        {
            if (!File.Exists(ConfigPath))
            {
                Console.WriteLine("[Config] Không tìm thấy config.json, tạo mới.");
                var def = new Config();
                def.Save();
                return def;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(ConfigPath);
                string json = Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');
                JsonNode root = JsonNode.Parse(json) ?? throw new Exception("JSON rỗng.");

                var cfg = new Config();

                if (root["HitKeys"] is JsonArray arr)
                {
                    cfg.HitKeys = new string[arr.Count];
                    for (int i = 0; i < arr.Count; i++)
                        cfg.HitKeys[i] = arr[i]?.GetValue<string>() ?? "X";
                }

                if (root["TriggerKey"] is JsonNode tk) cfg.TriggerKey = tk.GetValue<string>();
                if (root["StartKey"] is JsonNode sk) cfg.StartKey = sk.GetValue<string>();
                if (root["StopKey"] is JsonNode stk) cfg.StopKey = stk.GetValue<string>();
                if (root["UserOffsetMs"] is JsonNode uo) cfg.UserOffsetMs = uo.GetValue<double>();
                if (root["KeyUpDelayMs"] is JsonNode kd) cfg.KeyUpDelayMs = kd.GetValue<double>();
                if (root["TriggerFloor"] is JsonNode tf) cfg.TriggerFloor = tf.GetValue<int>();
                if (root["LevelPath"] is JsonNode lp) cfg.LevelPath = lp.GetValue<string>();
                if (root["DebugLog"] is JsonNode dl) cfg.DebugLog = dl.GetValue<bool>();

                return cfg;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Config] Lỗi đọc config.json: {ex.Message}. Dùng giá trị mặc định.");
                return new Config();
            }
        }

        public void Save()
        {
            using var ms = new MemoryStream();
            using var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = true });

            writer.WriteStartObject();

            writer.WritePropertyName("HitKeys");
            writer.WriteStartArray();
            foreach (var k in HitKeys) writer.WriteStringValue(k);
            writer.WriteEndArray();

            writer.WriteString("TriggerKey", TriggerKey);
            writer.WriteString("StartKey", StartKey);
            writer.WriteString("StopKey", StopKey);
            writer.WriteNumber("UserOffsetMs", UserOffsetMs);
            writer.WriteNumber("KeyUpDelayMs", KeyUpDelayMs);
            writer.WriteNumber("TriggerFloor", TriggerFloor);
            writer.WriteString("LevelPath", LevelPath);
            writer.WriteBoolean("DebugLog", DebugLog);

            writer.WriteEndObject();
            writer.Flush();

            File.WriteAllText(ConfigPath,
                Encoding.UTF8.GetString(ms.ToArray()),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
    }
}