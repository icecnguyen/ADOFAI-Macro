using System;
using System.Collections.Generic;

namespace AdofaiMacro
{
    public class HitEvent
    {
        public int Floor { get; set; }
        public double TimeMs { get; set; }
        /// <summary>
        /// True = nhấn 2 phím cùng lúc.
        /// Xảy ra khi Twirl tile cực ngắn (< DoubleHitThresholdMs) đứng liền với tile tiếp.
        /// </summary>
        public bool IsDouble { get; set; }
    }

    public static class Calculator
    {
        // Tile không có Twirl, gap tới hit tiếp < ngưỡng này → grace note, bỏ qua
        private const double GraceThresholdMs = 10.0;

        // Twirl tile, gap tới hit tiếp < ngưỡng này → double hit (2 phím cùng lúc)
        // Twirl tile 11.25° @ BPM 1700 = 2.2ms — không thể nhấn riêng
        private const double DoubleThresholdMs = 5.0;

        public static List<HitEvent> Calculate(LevelData level)
        {
            // ── Build lookups ─────────────────────────────────────────────────

            var speedMap = new Dictionary<int, List<SetSpeedEvent>>();
            foreach (var ss in level.SetSpeeds)
            {
                if (!speedMap.ContainsKey(ss.Floor))
                    speedMap[ss.Floor] = new();
                speedMap[ss.Floor].Add(ss);
            }

            var pauseMap = new Dictionary<int, double>();  // floor → duration (beats)
            foreach (var p in level.Pauses)
                if (p.Duration > 0) pauseMap[p.Floor] = p.Duration;

            var holdMap = new Dictionary<int, double>();   // floor → duration (beats)
            foreach (var h in level.Holds)
                if (h.Duration > 0) holdMap[h.Floor] = h.Duration;

            var autoPlay = new HashSet<int>();
            foreach (var (start, end) in level.AutoPlayRanges)
                for (int f = start; f <= end; f++)
                    autoPlay.Add(f);

            // ── Pass 1: tính timestamps ───────────────────────────────────────

            double[] angles = level.AngleData;
            int tileCount = angles.Length;
            double bpm = level.Bpm;
            double t = level.Offset;

            var raw = new List<(int Floor, double TimeMs, bool IsTwirl, bool IsExtra)>(tileCount);

            for (int i = 0; i < tileCount; i++)
            {
                double angle = angles[i];
                bool isMidspin = angle == 999;

                // Apply SetSpeed tại đầu tile này
                if (speedMap.TryGetValue(i, out var ssList))
                {
                    foreach (var ss in ssList)
                    {
                        // angleOffset: delay bổ sung (tính bằng degrees với BPM cũ)
                        if (ss.AngleOffset != 0)
                            t += ss.AngleOffset / 180.0 * (60000.0 / bpm);

                        bpm = ss.SpeedType == "Bpm"
                            ? ss.BeatsPerMinute
                            : bpm * ss.BpmMultiplier;
                    }
                }

                double beatMs = 60000.0 / bpm;
                double tileAngle = (isMidspin || angle == 0) ? 180.0 : Math.Abs(angle);
                double duration = tileAngle / 180.0 * beatMs;
                bool hasTwirl = level.Twirls.Contains(i);

                // Floor 0 không cần nhấn, midspin không cần nhấn, autoplay bỏ qua
                if (i > 0 && !isMidspin && !autoPlay.Contains(i))
                {
                    // Hit chính
                    raw.Add((i, t, hasTwirl, false));

                    // Extra hits cho tile dài hơn 1 beat: mỗi 180° thêm 1 hit
                    // Ví dụ: 540° = 3 beats → 2 extra hits (tại beat 1 và beat 2)
                    int extraCount = (int)(tileAngle / 180.0) - 1;
                    for (int k = 1; k <= extraCount; k++)
                        raw.Add((i, t + k * beatMs, false, true));
                }

                t += duration;

                if (pauseMap.TryGetValue(i, out double pauseBeats))
                    t += pauseBeats * beatMs;
                if (holdMap.TryGetValue(i, out double holdBeats))
                    t += holdBeats * beatMs;
            }

            // Sắp xếp lại (extra hits có thể xen kẽ với hit của tile tiếp theo)
            raw.Sort((a, b) => a.TimeMs.CompareTo(b.TimeMs));

            // ── Pass 2: Grace note merging + Double hit detection ─────────────

            var hits = new List<HitEvent>(raw.Count);
            int skipped = 0;
            int doubles = 0;
            int idx = 0;

            while (idx < raw.Count)
            {
                var (floor, timeMs, isTwirl, isExtra) = raw[idx];

                double gapNext = (idx + 1 < raw.Count)
                    ? raw[idx + 1].TimeMs - timeMs
                    : double.MaxValue;

                // Twirl tile cực ngắn → double hit: nhấn 2 phím cùng lúc
                if (isTwirl && gapNext < DoubleThresholdMs && idx + 1 < raw.Count)
                {
                    hits.Add(new HitEvent { Floor = floor, TimeMs = timeMs, IsDouble = true });
                    doubles++;
                    idx += 2;  // merge luôn hit tiếp vào đây
                    continue;
                }

                // Grace note: tile ngắn không Twirl, không extra → bỏ qua
                if (!isTwirl && !isExtra && gapNext < GraceThresholdMs)
                {
                    skipped++;
                    idx++;
                    continue;
                }

                hits.Add(new HitEvent { Floor = floor, TimeMs = timeMs, IsDouble = false });
                idx++;
            }

            Console.WriteLine($"[Calculator] Raw={raw.Count} | GraceSkip={skipped} | DoubleHit={doubles} | Final={hits.Count}");
            return hits;
        }
    }
}