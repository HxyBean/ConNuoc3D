# Con Nước (Tide Steps) — Cơ chế chính & Prompt khởi động (bản Mobile · Android)

> Unity 6.6 · 2D (Universal 2D / URP) · C# · Puzzle theo lượt trên lưới
> Nền tảng đầu tiên: **Android, màn hình dọc, điều khiển cảm ứng**. iOS để sau, không viết code riêng cho Android trừ khi bắt buộc.
> File này là "nguồn sự thật" về luật chơi. Khi luật thay đổi, sửa ở đây trước, rồi mới sửa code.

---

## 1. Luật cốt lõi (một câu)

**Mỗi hành động của người chơi (đi hoặc chờ), mực nước dâng hoặc rút một nấc.**

## 2. Lưới và độ cao

| Ký hiệu | Ý nghĩa |
|---|---|
| `0`–`3` | Ô có độ cao tương ứng |
| `4` | Đá — không bao giờ ngập |
| `#` | Tường/đá viền — không đi được, không ngập |
| `S` | Điểm xuất phát (độ cao 4) |
| `H` | Hải đăng — đích (độ cao 4) |

- Gốc tọa độ (0,0) ở góc trên trái, `x` sang phải, `y` xuống dưới.
- Ô **khô** khi `height > waterLevel`.
- **Kích thước lưới cho màn dọc:** rộng tối đa **7 cột** (kể cả viền `#`), cao tối đa **11 hàng**. Lý do: ở điện thoại rộng 360 dp, 7 cột cho mỗi ô ≈ 48 dp — mức tối thiểu để bấm trúng bằng ngón tay. Màn nào cần rộng hơn thì xoay bản đồ (đổi trục) chứ không thu nhỏ ô.

## 3. Thủy triều

- Chu kỳ con lắc 6 nhịp: `0 → 1 → 2 → 3 → 2 → 1 → 0 → …`
- Mỗi màn khai báo pha bắt đầu: `phase: <level> <up|down>` (vd. `phase: 0 up`).
- Mỗi hành động (Move hoặc Wait) đẩy chu kỳ thêm 1 nhịp. Undo/Reset/Hint/Xem trước ô **không** tốn nhịp.

## 4. Thứ tự xử lý một lượt

1. Kiểm tra nước đi hợp lệ (không đi vào `#`, không ra ngoài lưới; quy tắc bè ở mục 6).
2. Mây di chuyển (hoặc đứng yên nếu Wait). Bè di chuyển theo nếu Mây đang ở trên bè.
3. Mực nước đổi 1 nấc (các vùng bị cống khóa giữ nguyên).
4. Cập nhật trạng thái bè (nổi / mắc cạn).
5. Kiểm tra an toàn: Mây phải đứng trên ô khô **hoặc** trên bè. Nếu không → **bị cuốn**: lượt bị hủy, trạng thái trở về như trước lượt, phát hiệu ứng sóng + rung nhẹ.
6. Nếu Mây ở ô `H` → thắng màn.

> "Bị cuốn" không phải thua: nó chỉ là một nước đi bị từ chối có hiệu ứng, để người chơi thấy tại sao.
> Nước đi vào `#` hoặc ra ngoài lưới: không tốn nhịp, Mây chỉ "nảy" nhẹ tại chỗ.

## 5. Chờ (Wait)

- Mây đứng yên, nước vẫn đổi 1 nấc. Áp dụng đủ bước 3–6 ở mục 4.
- Trên mobile, Chờ **chỉ** kích hoạt bằng nút đồng hồ cát (không gán cho chạm vào Mây), để tránh tốn nhịp vì chạm nhầm.

## 6. Bè tre (Raft)

- Bè nằm trên một ô có độ cao `h`.
- **Nổi** khi mực nước tại ô đó `≥ h` (ô của bè đang ngập); **mắc cạn** khi `< h` (ô khô). *(Đổi ngày 2026-11-12, trước đây là `> h` / `≤ h`; xem NOTES.md.)* Hệ quả: bè luôn đi được giữa các ô h0 liền nhau, vì ô h0 luôn ngập.
- Mây bước vào ô có bè (nổi hoặc mắc cạn) → đứng trên bè. Bè mắc cạn (chỉ xảy ra trên ô khô) được coi như một bậc có độ cao `h + 1` (luôn đứng được miễn là ô bên dưới không phải `#`).
- Khi Mây đang trên bè **nổi** và đi sang ô **ngập** → bè đi theo.
- Bè không bao giờ vào ô khô. Nếu Mây đi sang ô khô → Mây xuống bè, bè ở lại.
- Bè mắc cạn không di chuyển; Mây đi khỏi nó như đi khỏi một ô bình thường.
- Một ô chỉ chứa một bè; bè không đi vào ô đang có bè khác.

## 7. Cống (Gate)

- Mỗi cống gắn với một vùng (`zone A`, `zone B`…), là tập ô liệt kê trong file màn, hiển thị bằng viền màu.
- Mây đứng **cạnh** cần gạt và thực hiện Move về phía ô cần gạt (vuốt về phía đó hoặc chạm vào ô đó) → gạt. Mây không di chuyển, hành động vẫn tốn 1 nhịp.
- Gạt lần 1: vùng **khóa** mực nước ở mức hiện tại. Gạt lần 2: vùng nhập lại chu kỳ chung ngay ở nhịp kế tiếp.

## 8. Vật thể phụ

- **Ngọc (pearl):** nhặt khi Mây đứng lên ô có ngọc. Tùy chọn, 10 ngọc mở 3 màn bonus.
- **Par:** số nhịp tối thiểu do Solver tính. Chấm sao: 1★ qua màn · 2★ ≤ par + 3 · 3★ = par.

## 9. Nhập liệu cảm ứng và nhịp lượt (mới cho mobile)

Mọi cách nhập đều quy về đúng 5 lệnh của logic: `Move(dir)`, `Wait`, `Undo`, `Reset`, `Hint`. Logic (`TideRules`) không biết thiết bị là gì.

| Thao tác | Lệnh | Quy định |
|---|---|---|
| Vuốt lên/xuống/trái/phải ở bất kỳ đâu trên bàn cờ | `Move(dir)` | Quãng vuốt ≥ 40 dp; hướng lấy theo trục có độ dài lớn hơn |
| Chạm 1 lần vào ô **kề** Mây | `Move(dir)` | Chỉ ô kề 4 hướng. **Không tự tìm đường** khi chạm ô xa, vì mỗi bước là một nhịp và người chơi phải tự tính |
| Chạm 1 lần vào ô **không kề** | Không | Chỉ hiện nhanh dải 6 nhịp của ô đó (như bên dưới) |
| Nhấn giữ một ô ≥ 0,35 s | Xem trước | Hiện ô đó khô/ngập ở 6 nhịp sắp tới. Thay cho "rê chuột" của bản PC. Không tốn nhịp |
| Nút đồng hồ cát | `Wait` | Nút lớn nhất, đặt giữa thanh dưới, trong tầm ngón cái |
| Nút ↶ | `Undo` | Giữ nút để undo liên tục (mỗi 0,15 s một bước) |
| Nút ⟳ | `Reset` | **Nhấn giữ 0,6 s** mới reset, có vòng tiến độ; chạm nhanh chỉ hiện chú thích "giữ để chơi lại" |
| Nút ? | `Hint` | Mở theo luật gợi ý trong GDD (sau 2 phút hoặc 5 lần reset) |
| Nút Back của Android / cử chỉ vuốt lùi | Tạm dừng | Trong màn: mở menu tạm dừng (không phải Undo). Ở menu: quay về màn trước. Ở màn tiêu đề: hỏi thoát |

**Nhịp lượt và hàng đợi lệnh:**

- Hoạt ảnh một lượt (Mây đi + nước đổi) dài **0,2 s**.
- Trong lúc hoạt ảnh chạy, giữ tối đa **1 lệnh chờ** trong hàng đợi; lệnh thứ hai bị bỏ. Như vậy vuốt nhanh vẫn mượt mà không "chạy quá" nhiều bước.
- Undo và Reset xóa hàng đợi và bỏ qua hoạt ảnh đang chạy (nhảy thẳng tới trạng thái đích).
- Lượt bị cuốn: hoạt ảnh sóng 0,3 s, rung ngắn, không nhận lệnh mới cho tới khi xong.

**Rung (haptics):** rung nhẹ khi bị cuốn, khi gạt cống, khi thắng. Có công tắc tắt rung trong Cài đặt. Không rung ở mỗi bước đi.

## 10. Vòng đời ứng dụng trên Android (mới cho mobile)

- **Bị gián đoạn là chuyện bình thường** (cuộc gọi, chuyển app, tắt màn hình). Khi `OnApplicationPause(true)` hoặc `OnApplicationFocus(false)`: lưu ngay tiến trình màn đang chơi.
- **Cách lưu màn đang chơi:** lưu `levelId` + **danh sách lệnh đã thực hiện** (không lưu cả GameState). Khi mở lại, phát lại danh sách lệnh từ đầu màn qua `TideRules` để dựng lại trạng thái và cả Undo stack. Cách này dựa vào việc luật hoàn toàn xác định (deterministic) — đó là lý do mọi luật phải nằm trong `TideRules`.
- Tiến trình chung (màn đã qua, sao, ngọc, cài đặt) lưu bằng file JSON trong `Application.persistentDataPath`, ghi theo kiểu "ghi file tạm rồi đổi tên" để không hỏng file khi app bị tắt giữa chừng.
- Không cần mạng, không cần quyền (permission) Android nào.

## 11. Màn hình, khung hình, hiệu năng

- **Khóa màn dọc** (Portrait). Thiết kế theo khung tham chiếu 1080×1920, co giãn cho tỉ lệ 16:9 tới 20:9.
- Tôn trọng **vùng an toàn** (`Screen.safeArea`) để UI không bị tai thỏ, lỗ camera, thanh cử chỉ che.
- Bố cục dọc, từ trên xuống:
  1. Thanh trên: tên màn · nhịp hiện tại / par · nút tạm dừng.
  2. **Thanh thủy triều nằm ngang**: mức hiện tại + 6 nhịp sắp tới (bản PC để dọc bên trái; màn dọc không đủ chiều ngang). Vùng bị khóa có thêm một dải nhỏ cùng màu viền vùng.
  3. Bàn cờ, căn giữa, camera tự khớp để lưới vừa khung với lề 16 dp.
  4. Thanh dưới (vùng ngón cái): Undo · **Chờ** · Reset · Gợi ý.
- Tile art 64×64 px (PPU 64), hiển thị phóng to theo camera; dùng sprite có bộ lọc phù hợp để không bị nhòe.
- `Application.targetFrameRate = 60` khi đang có hoạt ảnh; được phép hạ xuống 30 khi bàn cờ đứng yên để tiết kiệm pin.
- Chữ: TextMeshPro với font hỗ trợ đầy đủ dấu tiếng Việt (vd. Be Vietnam Pro, giấy phép OFL), tạo font asset có đủ bảng ký tự tiếng Việt.

## 12. Định dạng file màn (`Assets/Levels/NN_ten_man.txt`)

```
name: Hai lối
phase: 0 up
par: 9
grid:
# # # # # # #
# S 3 1 1 H #
# 4 # # # 4 #
# 4 4 2 4 4 #
# # # # # # #
objects:
```

Màn 4 không có vật thể (rộng 7 cột — vừa giới hạn màn dọc). Cú pháp cho các màn sau, mỗi dòng một vật thể dưới `objects:`:

- `raft x,y` — bè tại ô (x,y)
- `gate x,y zone A` — cần gạt tại ô (x,y) điều khiển vùng A
- `zone A: x1,y1 x2,y2 …` — danh sách ô thuộc vùng A
- `pearl x,y` — ngọc tại ô (x,y)

Parser phải **báo lỗi** nếu lưới rộng hơn 7 cột hoặc cao hơn 11 hàng.

Trên Android, file trong `Assets/` không đọc trực tiếp được bằng đường dẫn. Các file `.txt` được nạp dưới dạng `TextAsset` và tham chiếu qua `LevelDatabase` (ScriptableObject); không dùng `StreamingAssets` + `File.ReadAllText`.

## 13. Ca kiểm thử bắt buộc

**Luật (màn 4 "Hai lối", không có objects):**

- Đi phải từ S 2 lần → lần 2 bị cuốn (ô độ cao 1, nước mức 2).
- Lối dưới: Down, Down, Right, **Wait**, Right, Right, Right, Up, Up → thắng ở nhịp 9.
- Đi lối dưới nhưng bỏ Wait → nước đi thứ 4 (vào ô độ cao 2) bị cuốn.
- Solver trả về par = 9.

**Nhập liệu và vòng đời (mới):**

- Vuốt ngắn hơn ngưỡng → không có lệnh. Vuốt chéo lệch về trục ngang → `Move` ngang.
- Chạm ô không kề → không tốn nhịp, số nhịp giữ nguyên.
- Gửi 3 lệnh liên tiếp trong lúc hoạt ảnh → chỉ 2 lệnh được thực hiện (1 đang chạy + 1 trong hàng đợi).
- Chạm nhanh nút Reset → không reset; giữ 0,6 s → reset.
- Nút Back trong màn → mở menu tạm dừng, trạng thái màn không đổi.
- Lưu danh sách lệnh giữa chừng màn 4, phát lại → GameState và độ sâu Undo stack giống hệt trước khi lưu.
- Parser từ chối lưới rộng 8 cột với thông báo có số dòng.

---

# Prompt khởi động dự án (Android)

Dán prompt dưới đây vào công cụ AI lập trình (Claude Code, Cursor, Unity AI…) đang mở ở thư mục project Unity. Prompt viết bằng tiếng Anh để tên code và comment nhất quán.

```text
You are helping me build a 2D turn-based grid puzzle game called "Con Nuoc" (Tide Steps)
for MOBILE, targeting ANDROID first (portrait, touch input), in Unity 6.6 using the
Universal 2D (URP) template and C#. This is a 2-week solo portfolio project; the focus is
level design, so code must be clean, testable and easy to iterate on. Keep everything
platform-neutral so iOS can be added later without rewriting logic.

The authoritative rules are in docs/CORE_MECHANICS.md (copy of this file). Read it fully first.
Never invent rules that are not in that file; if something is ambiguous, ask me before coding it.

CORE IDEA: every player action (move or wait) advances the tide one step through a 6-beat
ping-pong cycle 0→1→2→3→2→1→0. A tile is dry when height > waterLevel. The player must
reach the lighthouse tile H. Grids are at most 7 columns x 11 rows (portrait, ~48 dp tiles).

ARCHITECTURE (strict separation of logic, input and view):
- Assets/Scripts/Core/ (pure C#, no UnityEngine dependency except where unavoidable):
  - LevelData: grid heights, start, goal, rafts, gates/zones, pearls, start phase, par.
  - LevelParser: parses the text level format (section 12) into LevelData, with clear
    error messages (line number + reason); rejects grids wider than 7 or taller than 11.
  - GameAction: Move(dir) | Wait | Undo | Reset | Hint. The only vocabulary Core understands.
  - GameState: immutable or cheaply clonable snapshot (player pos, tide level + direction,
    per-zone lock state, raft positions, pearls collected, step count, won flag).
  - TideRules: static Step(GameState, LevelData, GameAction) -> StepResult
    { GameState next; bool swept; bool won; bool blocked; events for the view }.
    Implements section 4's turn order exactly. All gameplay rules live here and nowhere else.
    Must be fully deterministic (no randomness, no time dependence).
  - UndoStack: stack of GameState.
  - ActionLog: list of actions since level start; Replay(LevelData, actions) rebuilds
    GameState and UndoStack. Used to restore a level after the app is paused/killed.
  - Solver: BFS over GameState to find the shortest solution; returns action list and par.
- Assets/Scripts/Input/:
  - TouchInputRouter (new Input System, EnhancedTouch): converts swipe (>= 40 dp, dominant
    axis), tap on an adjacent tile, long-press (>= 0.35 s) for tile preview, and on-screen
    buttons into GameActions or preview requests. Tap on a non-adjacent tile = preview only,
    never pathfinding. Android Back maps to Pause (not Undo).
  - Editor-only keyboard fallback (WASD/arrows, Space, Z, R, H) for fast iteration in Play
    Mode; it must feed the same router.
  - All dp thresholds converted with Screen.dpi (fallback 160 if dpi is 0).
- Assets/Scripts/Game/ (MonoBehaviours):
  - GameController: receives GameActions from the router, keeps a 1-slot action queue while
    a 0.2 s turn animation plays (extra inputs dropped; Undo/Reset clear the queue and
    finish animations instantly), calls TideRules, pushes undo, appends ActionLog, raises
    C# events.
  - SessionSaver: on OnApplicationPause(true)/OnApplicationFocus(false) saves levelId +
    ActionLog; on launch offers to resume. Progress (cleared levels, stars, pearls,
    settings) in JSON at Application.persistentDataPath, written via temp file + rename.
  - BoardView: builds the level with a Tilemap (64x64 px tiles, PPU 64); height shown by
    colour, shadow offset and tick marks (see GDD art table). CameraFitter fits the grid
    inside Screen.safeArea with 16 dp margins.
  - WaterView: semi-transparent water overlay per flooded tile, tweened over 0.25 s.
  - TideGaugeView: HORIZONTAL strip under the top bar showing the current level and the
    next 6 beats; long-press preview highlights one tile's dry/flooded beats.
  - PlayerView / RaftView: move with short tweens; "swept" plays a wave shake, snaps back
    and triggers a short haptic.
  - Haptics: small wrapper; Android implementation via VibrationEffect through
    AndroidJavaObject, no-op elsewhere; respects a Settings toggle.
  - HudView (uGUI, Canvas Scaler reference 1080x1920, match 0.5, SafeAreaPanel): top bar
    (level name, steps/par, pause), bottom thumb bar (Undo with hold-to-repeat, big Wait,
    Reset with 0.6 s hold-to-confirm ring, Hint). TextMeshPro font with full Vietnamese
    glyph coverage.
- Assets/Editor/LevelEditorWindow: menu Tools > Con Nuoc > Level Checker. Lists all level
  files, parses them, runs Solver, shows par and solution, flags unsolvable or oversized levels.
- Assets/Levels/: one .txt per level as TextAsset, referenced by a LevelDatabase
  ScriptableObject (no StreamingAssets / File IO for levels on Android).
- Assets/Tests/EditMode/: Unity Test Framework tests for TideRules, Solver, LevelParser,
  ActionLog replay, and the pure-C# parts of input mapping (swipe -> direction, tap -> action).

PROJECT SETTINGS (Android):
- Switch platform to Android. Orientation: Portrait only.
- Scripting backend IL2CPP, target architecture ARM64.
- Target API level 36 (current Google Play requirement for new apps); minimum API level:
  keep Unity 6.6's default unless I say otherwise.
- Application.targetFrameRate = 60 during animations, 30 when idle.
- Package name placeholder: com.tranphuonghoa.connuoc (ask me before finalising).

PLEASE DO THIS FIRST SESSION, IN ORDER, AND STOP AFTER EACH STEP TO SHOW ME THE RESULT:
1. Propose the folder structure and the .gitignore for Unity, apply the Android project
   settings above, then create the folders.
2. Implement LevelData, LevelParser, GameAction, GameState, TideRules (tide + wait + swept
   only; rafts and gates come later but leave clean extension points), UndoStack, ActionLog.
3. Write EditMode tests covering every rule in sections 2-5, the level-size limits, ActionLog
   replay, and all rule cases in section 13. Run them and report results.
4. Implement Solver and a test that Level 04 has par = 9.
5. Create a minimal playable portrait scene: Tilemap board from 04_hai_loi.txt, coloured
   placeholder tiles, player square, water overlay, horizontal tide gauge, safe-area HUD with
   the 4 buttons, swipe + adjacent-tap + long-press preview, undo/reset (hold), win message.
   Verify in the Device Simulator with at least one 20:9 phone with a camera cutout.
6. Make a development APK build, tell me exactly how to install it on my phone over USB
   (enable USB debugging, Build And Run), and list anything I must check on the device.

CONSTRAINTS:
- No third-party packages except Unity's own (Input System, URP 2D, Test Framework,
  TextMeshPro, Device Simulator); DOTween is allowed only if I approve.
- No ads, IAP, analytics SDKs, network access or Android permissions.
- Placeholder art only (coloured squares); I will add Kenney assets later.
- Keep methods short, name things after the game terms (Tide, Raft, Gate, Pearl, Swept).
- Explain any rule interpretation you had to make in a short NOTES.md.
```

### Prompt tiếp theo theo giai đoạn (dùng sau khi bước trước chạy ổn)

- **Bè:** "Implement rafts exactly as CORE_MECHANICS.md section 6. Add tests for: floating vs grounded, riding across flooded tiles, raft refusing dry tiles, grounded raft as a step of height h+1, two rafts never sharing a tile, and ActionLog replay with rafts. Update Solver and RaftView. Make sure a raft tile is still readable at 48 dp on a phone."
- **Cống:** "Implement gates and zones as section 7, including lever activation by swipe toward the lever or tapping it when adjacent. Add tests for lock/unlock timing and two zones with different phases. Show zone borders in BoardView and an extra strip per locked zone in the horizontal TideGaugeView. Haptic on lever pull."
- **Hỗ trợ người chơi:** "Add 3-tier hints driven by the Solver solution (tier 1 highlight area, tier 2 highlight the key wait/lever beat, tier 3 auto-play with a tap-to-stop), star rating vs par, pearl collection saved in the progress JSON, a vertical scrolling level-select map of islands sized for portrait, and a Settings screen (sound, music, haptics on/off)."
- **Log playtest:** "Add a PlaytestLogger that writes one JSON per session to Application.persistentDataPath: device model, screen size, per level time, resets, undos, hint tiers opened, quit level, steps vs par, and app pauses. Add an in-game 'Share log' button in a hidden debug menu that opens the Android share sheet with the file. Add an editor menu to merge logs into a CSV."
- **Build phát hành thử:** "Prepare a release build for Android: signed with a keystore I create (explain where to keep it safely), App Bundle (.aab) for Google Play internal testing plus a universal APK for sideloading to playtesters, adaptive app icon, splash, title screen, and credits listing Kenney, freesound and font sources. Check build size and cold-start time on a mid-range phone and report them."
