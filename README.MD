# ADOFAI Macro

> **Disclaimer**
>
> Tool này được tạo ra với mục đích **học tập và nghiên cứu** về lập trình, xử lý timing và Win32 API.
>
> - Việc dùng macro trong ADOFAI **vi phạm điều khoản sử dụng** của game và có thể bị ban tài khoản nếu dùng trên leaderboard online.
> - Tác giả **không chịu trách nhiệm** về bất kỳ hậu quả nào phát sinh từ việc sử dụng tool này.
> - Chỉ dùng cho mục đích cá nhân, offline, hoặc nghiên cứu. **Không dùng để gian lận hoặc đăng tải kết quả lên ranking.**

Macro tự động nhấn phím cho game **A Dance of Fire and Ice**, hỗ trợ tốc độ cao bằng cách xen kẽ nhiều phím.

---

## Yêu cầu

- Windows 10/11
- [.NET 8 Runtime](https://dotnet.microsoft.com/download)
- Game ADOFAI đang chạy

---

## Cài đặt

1. Build project bằng Visual Studio hoặc `dotnet build`
2. Copy tất cả file `.cs` vào project
3. Chạy `adofai macro.exe`

---

## Cấu trúc file

| File | Chức năng |
|------|-----------|
| `read.cs` | Đọc file `.adofai`, xử lý encoding |
| `parse.cs` | Parse JSON, hỗ trợ `angleData` và `pathData` |
| `calculation.cs` | Tính timestamp từng hit |
| `config.cs` | Load/save `config.json` |
| `input.cs` | Gửi phím qua Win32 API |
| `window.cs` | Tìm và focus cửa sổ game |
| `executor.cs` | Vòng lặp timing chính |
| `Program.cs` | Entry point |

---

## config.json

File được tạo tự động lần đầu chạy. Xoá file cũ nếu cần reset.

```json
{
  "HitKeys":      ["E", "P", "2", "=", "1", "Back", "Tab", "\\"],
  "TriggerKey":   "P",
  "StartKey":     "Space",
  "StopKey":      "Escape",
  "UserOffsetMs": 0,
  "KeyUpDelayMs": 20,
  "TriggerFloor": 0,
  "LevelPath":    "C:\\Users\\...\\level.adofai",
  "DebugLog":     false
}
```

### Giải thích từng field

#### HitKeys
Danh sách phím macro nhấn **xen kẽ tuần tự**. Nên xếp tay trái / phải luân phiên:

```
E(trái) → P(phải) → 2(trái) → =(phải) → 1(trái) → Back(phải) → Tab(trái) → \(phải)
```

Tên phím đặc biệt: `Space`, `Return`, `Tab`, `Escape`, `Back` (Backspace), `Delete`, `Left`, `Right`, `Up`, `Down`, `F1`–`F12`, `NumPad0`–`NumPad9`, `=`, `\\`, `-`, `[`, `]`, `;`, `'`, `,`, `.`, `/`

#### TriggerKey
Phím bạn **tự nhấn tay** tại `TriggerFloor` để làm mốc T=0. Macro bắt đầu tự nhấn từ floor tiếp theo.

#### StartKey
Nhấn phím này để **focus game** và bắt đầu lắng nghe `TriggerKey`.

#### StopKey
Nhấn để **dừng macro** giữa chừng.

#### UserOffsetMs
Chỉnh độ lệch tay (ms):
- Dương → nhấn **sớm** hơn
- Âm → nhấn **muộn** hơn

Bật `DebugLog`, chạy thử, xem `avg error` trong console rồi điều chỉnh.

#### KeyUpDelayMs
Thời gian giữ phím trước khi thả (ms). Mặc định `20` là phù hợp. Không cần thay đổi.

#### TriggerFloor
> **Quan trọng** — Đây là yếu tố quyết định độ chính xác.

Floor bạn **tự nhấn tay** để làm mốc T=0. Mặc định `0` = dùng floor 1 (tile đầu tiên).

**Vấn đề:** Nếu level có đoạn BPM thấp (ví dụ 50 BPM) ở đầu rồi tăng lên 800 BPM, bạn nhấn tile đầu lệch 100ms vẫn được vì 1 beat = 1200ms. Nhưng khi vào đoạn 800 BPM (1 beat = 75ms), 100ms lệch = hơn 1 beat = miss toàn bộ.

**Giải pháp:** Đặt `TriggerFloor` bằng floor **ngay trước** đoạn BPM cao nhất. Khi chạy macro, console sẽ in ra toàn bộ điểm thay đổi BPM:

```
[Main] BPM thay đổi:
       floor     1:   200.0 →    50.0 BPM
       floor    17:    50.0 →   800.0 BPM   ← BPM tăng cao tại đây
```

→ Đặt `"TriggerFloor": 16` (floor ngay trước floor 17).

Bạn chơi thủ công đến floor 16, nhấn đúng nhịp → macro tự chạy từ floor 17.

#### LevelPath
Đường dẫn đến file `.adofai`. Dùng `\\` thay cho `\`:

```json
"LevelPath": "C:\\Users\\ten\\Downloads\\level.adofai"
```

Hoặc nhập khi chạy nếu để trống.

#### DebugLog
`true` → ghi file `timing_log.csv` sau mỗi lần chạy với các cột:

| Cột | Ý nghĩa |
|-----|---------|
| `floor` | Số floor |
| `target_ms` | Thời điểm cần nhấn |
| `actual_ms` | Thời điểm thực tế nhấn |
| `error_ms` | Độ lệch (dương = muộn, âm = sớm) |

---

## Hướng dẫn sử dụng

### Lần đầu

1. Chạy `adofai macro.exe`
2. Nhập đường dẫn file `.adofai` khi được hỏi
3. Xem console để biết BPM thay đổi ở floor nào
4. Đặt `TriggerFloor` phù hợp trong `config.json`

### Mỗi lần chơi

```
1. Chạy macro
2. Nhấn [Space] → macro focus game
3. Vào level, chơi thủ công đến TriggerFloor
4. Nhấn [P] đúng nhịp tại TriggerFloor
5. Macro tự chạy từ floor tiếp theo
6. Nhấn [Escape] nếu muốn dừng
```

### Chỉnh độ lệch

1. Bật `"DebugLog": true`
2. Chạy một đoạn rồi nhấn Escape
3. Xem console:
   ```
   [Executor] Avg error=3.50ms | Max error=8.20ms
   ```
4. Nếu avg error dương → tăng `UserOffsetMs`; âm → giảm
5. Thử lại đến khi avg error < 1ms

---

## Cơ chế tính timing

### Grace note
Tile có góc cực nhỏ (ví dụ 5.625° = 1.1ms ở BPM 1700) không thể nhấn riêng. Macro tự động **bỏ qua** tile này và nhấn tại tile tiếp theo.

### Double hit
Twirl tile cực ngắn (< 5ms) = player phải nhấn 2 phím **gần như đồng thời**. Macro nhấn 2 phím liên tiếp trong vòng xen kẽ cùng lúc.

### Tile dài (angle > 180°)
Tile có góc > 180° cần nhấn thêm **mỗi 1 beat**:
- 270° = 1.5 beats → nhấn thêm 1 lần (tại giữa tile)
- 540° = 3.0 beats → nhấn thêm 2 lần (tại beat 1 và beat 2)

### pathData (level cũ)
Level cũ dùng ký tự thay vì số góc. Macro tự convert:

| Ký tự | Góc | Ký tự | Góc |
|-------|-----|-------|-----|
| `R` | 0° | `L` | 180° |
| `E` | 45° | `G` | 225° |
| `U` | 90° | `D` | 270° |
| `Q` | 135° | `H` | 315° |
| `F` | 30° | `B` | 150° |
| `N` | 60° | `T` | 210° |
| `Z` | 120° | `M` | 240° |
| `C` | 330° | `V` | 300° |
| `J` | 333.33° | `p` / `!` | midspin |

---

## Kỹ thuật tối ưu

- **`timeBeginPeriod(1)`** — đặt Windows timer resolution xuống 1ms (mặc định ~15ms), giúp `Thread.Sleep` chính xác hơn
- **`HIGH_PRIORITY_CLASS`** — OS ít ngắt process hơn, giảm jitter
- **Pre-compute** toàn bộ target timestamps trước khi loop — không tính toán trong hot path
- **SpinWait** 2ms cuối mỗi hit thay vì Sleep — đạt độ chính xác ~0.1ms
- **KeyUp trên ThreadPool** — tách hoàn toàn khỏi timing loop, không block

---

## Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|-----|-------------|----------|
| `Không tìm thấy cửa sổ ADOFAI` | Game chưa mở | Mở game trước |
| `Không nhận ra phím "X"` | Tên phím sai trong config | Xem bảng tên phím ở trên |
| Lỗi JSON khi đọc config | Ký tự ẩn trong đường dẫn | Gõ tay đường dẫn, không copy từ Explorer |
| Macro sai từ đoạn BPM cao | `TriggerFloor` = 0 | Đặt `TriggerFloor` ngay trước đoạn BPM cao |
| Miss nhưng timing đúng | `UserOffsetMs` lệch | Bật `DebugLog` và chỉnh |
