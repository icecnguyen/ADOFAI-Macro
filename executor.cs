using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace AdofaiMacro
{
    public static class Executor
    {
        // ── Win32 ─────────────────────────────────────────────────────────────

        // Đặt timer resolution xuống 1ms (mặc định Windows = ~15ms)
        [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint p);
        [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint p);

        // Đặt process priority để OS ít preempt hơn
        [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] private static extern bool SetPriorityClass(IntPtr h, uint c);
        private const uint HIGH_PRIORITY_CLASS = 0x0080;

        // ── State ─────────────────────────────────────────────────────────────

        private static volatile bool _running = false;
        private static Thread? _macroThread = null;

        // ── Entry point ───────────────────────────────────────────────────────

        public static void Start(List<HitEvent> hits, Config config)
        {
            if (hits.Count == 0)
            {
                Console.WriteLine("[Executor] Không có hit nào.");
                return;
            }

            // Chuyển tên phím → VK code
            ushort[] hitVks = new ushort[config.HitKeys.Length];
            for (int i = 0; i < config.HitKeys.Length; i++)
                hitVks[i] = Input.ToVk(config.HitKeys[i]);

            ushort startVk = Input.ToVk(config.StartKey);
            ushort stopVk = Input.ToVk(config.StopKey);
            ushort triggerVk = Input.ToVk(config.TriggerKey);

            // Tìm TriggerFloor trong danh sách hits
            // Mặc định = 0 → dùng hits[0] (tile 1)
            // Nên chọn floor ngay trước đoạn BPM cao để T=0 chính xác nhất
            int triggerIdx = 0;
            if (config.TriggerFloor > 0)
            {
                int found = hits.FindIndex(h => h.Floor >= config.TriggerFloor);
                if (found >= 0)
                    triggerIdx = found;
                else
                    Console.WriteLine($"[Executor] Không tìm thấy TriggerFloor {config.TriggerFloor}, dùng floor 1.");
            }

            double triggerTimeMs = hits[triggerIdx].TimeMs;
            int startFloor = hits[triggerIdx].Floor;
            int nextFloor = triggerIdx + 1 < hits.Count ? hits[triggerIdx + 1].Floor : -1;

            Console.WriteLine($"[Executor] {hits.Count} hits tổng cộng.");
            Console.WriteLine($"[Executor] TriggerFloor: {startFloor}  |  Macro bắt đầu từ floor: {nextFloor}");
            Console.WriteLine($"[Executor] HitKeys: {string.Join(" → ", config.HitKeys)}");
            Console.WriteLine($"[Executor] Nhấn [{config.StartKey}] để focus game.");
            Console.WriteLine($"[Executor] Sau đó tự nhấn [{config.TriggerKey}] tại floor {startFloor}.");
            Console.WriteLine($"[Executor] Nhấn [{config.StopKey}] để dừng.");
            Console.WriteLine();

            // ── Bước 1: chờ StartKey, focus game ─────────────────────────────
            WaitForKeyPress(startVk);

            if (!GameWindow.Focus())
            {
                Console.WriteLine("[Executor] Không thể focus game. Hủy.");
                return;
            }

            Thread.Sleep(300);
            Console.WriteLine($"[Executor] Game đã focus. Hãy nhấn [{config.TriggerKey}] tại floor {startFloor}...");

            // ── Bước 2: chờ TriggerKey ───────────────────────────────────────
            while (Input.IsKeyDown(triggerVk)) Thread.Sleep(5);   // đợi thả nếu đang giữ

            while (!Input.IsKeyDown(triggerVk))
            {
                if (Input.IsKeyDown(stopVk)) return;
                Thread.SpinWait(100);
            }

            // ── T=0 ──────────────────────────────────────────────────────────
            timeBeginPeriod(1);
            SetPriorityClass(GetCurrentProcess(), HIGH_PRIORITY_CLASS);

            var sw = Stopwatch.StartNew();
            Console.WriteLine("[Executor] Bắt đầu!");
            _running = true;

            // ── Pre-compute hit list từ triggerIdx+1 ─────────────────────────
            int keyCount = hitVks.Length;
            double keyUpDelayMs = config.KeyUpDelayMs;
            int hitCount = hits.Count - triggerIdx - 1;

            var targets = new double[hitCount];
            var keys = new ushort[hitCount];
            var doubles = new bool[hitCount];

            for (int i = 0; i < hitCount; i++)
            {
                HitEvent h = hits[triggerIdx + 1 + i];
                targets[i] = (h.TimeMs - triggerTimeMs) - config.UserOffsetMs;
                keys[i] = hitVks[i % keyCount];
                doubles[i] = h.IsDouble;
            }

            // Log buffer
            List<string>? logLines = config.DebugLog ? new List<string>(hitCount) : null;

            // ── Macro thread ──────────────────────────────────────────────────
            _macroThread = new Thread(() =>
            {
                // Track thời điểm release của từng phím để tránh nhấn lại khi còn giữ
                var releaseAt = new Dictionary<ushort, double>();
                foreach (var vk in hitVks) releaseAt[vk] = 0;

                for (int i = 0; i < hitCount && _running; i++)
                {
                    // Kiểm tra StopKey
                    if (Input.IsKeyDown(stopVk)) { Stop(); break; }

                    double target = targets[i];
                    ushort currentVk = keys[i];

                    // Nếu phím chưa release → KeyUp ngay để tránh stuck
                    if (releaseAt[currentVk] > sw.Elapsed.TotalMilliseconds)
                        Input.KeyUp(currentVk);

                    // Chờ đến đúng thời điểm
                    WaitUntilMs(sw, target);
                    if (!_running) break;

                    double now = sw.Elapsed.TotalMilliseconds;

                    // Nhấn phím chính
                    Input.KeyDown(currentVk);
                    ScheduleKeyUp(sw, currentVk, now + keyUpDelayMs, releaseAt);

                    // Double hit: nhấn thêm phím tiếp theo cùng lúc
                    if (doubles[i])
                    {
                        ushort nextVk = hitVks[(i + 1) % keyCount];
                        Input.KeyDown(nextVk);
                        ScheduleKeyUp(sw, nextVk, now + keyUpDelayMs, releaseAt);
                    }

                    // Debug log
                    if (logLines != null)
                        logLines.Add($"{hits[triggerIdx + 1 + i].Floor},{target:F3},{now:F3},{now - target:F3}");
                }

                // Thả tất cả phím
                Thread.Sleep((int)keyUpDelayMs + 5);
                foreach (var vk in hitVks) Input.KeyUp(vk);

                // Ghi log nếu bật
                if (logLines != null && logLines.Count > 0)
                    WriteLog(logLines);

                if (_running)
                {
                    _running = false;
                    Console.WriteLine("[Executor] Hoàn thành level!");
                }

                timeEndPeriod(1);
            })
            {
                IsBackground = true,
                Priority = ThreadPriority.Highest,
            };

            _macroThread.Start();
        }

        public static void Stop()
        {
            _running = false;
            timeEndPeriod(1);
            Console.WriteLine("[Executor] Đã dừng.");
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>
        /// Schedule KeyUp trên ThreadPool sau releaseTime ms.
        /// Tách hoàn toàn khỏi main timing loop.
        /// </summary>
        private static void ScheduleKeyUp(
            Stopwatch sw, ushort vk, double releaseTime,
            Dictionary<ushort, double> releaseAt)
        {
            releaseAt[vk] = releaseTime;

            double rt = releaseTime;
            ushort vkC = vk;

            ThreadPool.UnsafeQueueUserWorkItem(_ =>
            {
                double rem = rt - sw.Elapsed.TotalMilliseconds;
                if (rem > 1.0) Thread.Sleep((int)(rem - 1.0));
                while (sw.Elapsed.TotalMilliseconds < rt) Thread.SpinWait(10);
                Input.KeyUp(vkC);
            }, null);
        }

        /// <summary>
        /// Chờ chính xác đến targetMs với Sleep + SpinWait.
        /// timeBeginPeriod(1) phải được gọi trước để Sleep(1) ≈ 1ms.
        /// </summary>
        private static void WaitUntilMs(Stopwatch sw, double targetMs)
        {
            double remaining = targetMs - sw.Elapsed.TotalMilliseconds;
            if (remaining <= 0) return;

            // Sleep khi còn > 2ms
            if (remaining > 2.0)
                Thread.Sleep((int)(remaining - 2.0));

            // SpinWait 2ms cuối để đạt ~0.1ms accuracy
            while (sw.Elapsed.TotalMilliseconds < targetMs)
                Thread.SpinWait(10);
        }

        private static void WaitForKeyPress(ushort vk)
        {
            while (!Input.IsKeyDown(vk)) Thread.Sleep(10);
            while (Input.IsKeyDown(vk)) Thread.Sleep(10);
        }

        private static void WriteLog(List<string> lines)
        {
            const string path = "timing_log.csv";
            File.WriteAllLines(path, new[] { "floor,target_ms,actual_ms,error_ms" });
            File.AppendAllLines(path, lines);

            double total = 0, maxErr = 0;
            int count = 0;

            foreach (var line in lines)
            {
                var p = line.Split(',');
                if (p.Length >= 4 && double.TryParse(p[3], out double err))
                {
                    double abs = Math.Abs(err);
                    total += abs;
                    if (abs > maxErr) maxErr = abs;
                    count++;
                }
            }

            if (count > 0)
            {
                Console.WriteLine($"[Executor] Timing log: {path}");
                Console.WriteLine($"[Executor] Avg error={total / count:F2}ms | Max error={maxErr:F2}ms");
                if (total / count > 2.0)
                    Console.WriteLine("[Executor] Avg error > 2ms → thử chỉnh UserOffsetMs trong config.json");
            }
        }
    }
}