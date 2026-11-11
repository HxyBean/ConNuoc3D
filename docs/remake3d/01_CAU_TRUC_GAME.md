# 01 — Cấu trúc game Con Nước (để dựng lại bằng 3D)

> Tài liệu này mô tả game **đúng như bản 2D đang có** (luật, vòng lặp lượt, kiến trúc, dữ liệu) và
> **những gì phải đổi khi chuyển sang 3D**. Luật và vòng lặp **không đổi**; chỉ tầng hiển thị và cách
> chọn ô bằng tay được làm lại.
>
> Nguồn sự thật về luật vẫn là `docs/CORE_MECHANICS.md`. Mục 2 dưới đây liệt kê các quyết định bạn đã
> chốt thêm trong lúc làm bản 2D; chúng cũng là luật.

---

## 1. Một lượt chơi đi qua những đâu

```
 Ngón tay / bàn phím / nút HUD
        │
        ▼
 TouchInputRouter ──(GameAction: Move(dir) | Wait | Undo | Reset | Hint)──┐
 HudView (nút Chờ, Undo giữ, Reset giữ 0,6 s, Gợi ý) ─────────────────────┤
                                                                           ▼
                                                                  GameController.Submit
                                                                           │
                                       đang tự chạy gợi ý? → chỉ dừng tự chạy, hết
                                                                           │
                                                                    TurnQueue.Submit
                                    (đang có hoạt ảnh: giữ 1 lệnh chờ, lệnh thứ 2 bị bỏ;
                                     Undo/Reset: xóa hàng đợi, kết thúc hoạt ảnh ngay)
                                                                           │
                                                                           ▼
                                                       LevelSession.Apply(action)
                                       Undo / Reset / Hint xử lý tại đây (không tốn nhịp)
                                       Move / Wait → TideRules.Step(state, level, action)
                                                                           │
                                                                           ▼
                                StepResult { Outcome, Previous, Next, Attempted, Events }
                                                                           │
                    ┌───────────────┬───────────────┬──────────────┬───────┴───────┐
                    ▼               ▼               ▼              ▼               ▼
              PlayerView       WaterView        RaftView      BoardView       TideGaugeView / HUD
           (đi 0,2 s, nảy   (nước dâng/rút   (bè đi theo,  (cần gạt, viền   (dải 6 nhịp, nhịp/par,
            0,12 s, bị cuốn     0,2 s)         nổi/cạn)       vùng)          thông báo)
            0,3 s)
                                                                           │
                                         hết thời gian hoạt ảnh (GameController.Update)
                                                                           ▼
                           bị cuốn → đưa mọi view về trạng thái trước lượt
                           đã thắng → ghi tiến trình, hiện bảng thắng
                           còn lệnh chờ → chạy lệnh đó
```

**Thứ tự trong `TideRules.Step` (§4)**, đúng như code hiện tại:

1. **Phân loại**: Wait · Move · gạt cần (Move về phía ô cần gạt kề bên) · bị chặn (`#` hoặc ra ngoài lưới → nảy, không tốn nhịp).
2. **Mây đi** (hoặc gạt cần, Mây đứng yên). Bè đi theo nếu: Mây đang trên bè **nổi**, ô đích **ngập**, ô đích **chưa có bè**. "Nổi" và "ngập" xét theo nước **trước** khi đổi ở nhịp này.
3. **Nước đổi 1 nấc** (vùng đang khóa giữ nguyên mức).
4. Trạng thái bè (nổi/cạn) **không lưu**, luôn suy ra từ mực nước nên không cần cập nhật.
5. **An toàn**: Mây phải ở ô khô hoặc trên bè. Nếu không → **bị cuốn**: hủy cả lượt (không tốn nhịp, không vào Undo, không vào log).
6. **Nhặt ngọc** nếu Mây kết thúc lượt trên ô có ngọc; **thắng** nếu Mây ở `H`.

---

## 2. Luật đã chốt thêm (ngoài CORE_MECHANICS.md)

| Chủ đề | Quyết định |
|---|---|
| Pha ở điểm quay đầu | `phase: 3 up` và `phase: 0 down` được chấp nhận và tự đảo chiều. `TidePhase` lưu "hướng của lần đổi kế tiếp". |
| Lượt bị cuốn / bị chặn | Không để lại dấu vết: không tốn nhịp, không lưu Undo, không ghi log, số nhịp giữ nguyên. |
| Tường `#` | Tính là "khô" (không bao giờ ngập) nhưng không bao giờ đi vào được. |
| Sau khi thắng | `TideRules` bỏ qua mọi hành động. |
| Bè gặp bè | Mây trên bè nổi đi sang ô ngập đã có bè khác → Mây bước sang bè kia, bè cũ ở lại. Hợp lệ, tốn 1 nhịp. |
| Bè nổi khi nào | **Nổi khi nước tại ô ≥ h** (ô của bè đang ngập), mắc cạn khi nước < h (ô khô). Đổi ngày 2026-11-12 (trước là > h). Bè đi được giữa các ô ngập liền nhau, kể cả ô có nước đúng bằng độ cao (vd. h0 lúc nước 0). |
| Bè khi Chờ | Chờ không bao giờ làm bè di chuyển. Bè mắc cạn không bao giờ di chuyển. |
| Đứng trên bè | Luôn an toàn. Bè mắc cạn (trên ô khô) = bậc cao `h + 1`, luôn khô. |
| Gạt cần | Là một Move về phía ô cần gạt. Mây không di chuyển, tốn 1 nhịp, không bao giờ bước vào ô cần gạt. Chạm vào ô cần gạt kề bên cũng là Move đó. |
| Gạt lần 1 | Vùng khóa ở mức nước **lúc gạt** (trước khi nước đổi ở nhịp này). |
| Gạt lần 2 | Vùng nhập lại nước chung **ngay trong nhịp đó** (sau lượt đã có mức chung mới). |
| Gạt làm ngập chỗ Mây đứng | Bị cuốn như mọi lượt khác; vùng giữ nguyên. |
| Nhiều cần một vùng | Được. Mỗi lần gạt đổi trạng thái khóa/mở. Gạt từ trên bè không làm bè đi. |
| Ngọc | Nhặt ở bước 6 (cả khi Mây đứng trên bè ở ô đó). Lượt bị cuốn không nhặt; Undo trả ngọc lại. Chỉ ghi vào tiến trình **khi thắng màn**. |
| Gợi ý | Mở sau 2 phút chơi trong màn **hoặc** 5 lần Reset. Mỗi lần bấm mở tầng kế (1 → 2 → 3); tầng đã mở giữ đến khi rời màn. |
| Tầng gợi ý | 1 = tô các ô trên đường đi ngắn nhất; 2 = vòng sáng ở ô của lần Chờ / gạt cần đầu tiên + ô nhịp đó trên thanh thủy triều; 3 = tự chơi, mỗi lượt một hành động, chạm bất kỳ đâu để dừng. Nếu từ trạng thái hiện tại không thể thắng: gợi ý tính từ đầu màn (tầng 3 reset trước). |
| Sao | Không bị ảnh hưởng bởi gợi ý (kể cả thắng nhờ tự chơi). 3★ = par, 2★ ≤ par + 3, 1★ = qua màn. |
| Bản đồ | Màn thường mở lần lượt (qua N mở N + 1). Màn bonus mở khi có 10 ngọc. |
| Undo / Reset | Log chỉ chứa lượt Move/Wait được chấp nhận. Undo bỏ phần tử cuối của cả Undo stack lẫn log. Reset xóa cả hai (Reset không undo được). Độ sâu Undo luôn bằng độ dài log. |
| Chạm | Chạm ô của chính Mây: không làm gì. Chạm ô không kề: hiện dải 6 nhịp của ô đó 1,5 s. Giữ ≥ 0,35 s: hiện tới khi nhả tay. Cử chỉ bắt đầu trên HUD thì bàn cờ bỏ qua. |
| Vuốt | Khoảng cách đường thẳng ≥ 40 dp, hướng = trục dài hơn, chéo đúng 45° tính là ngang. Kích hoạt ngay khi ngón tay vượt 40 dp. |
| Nút | Undo giữ: 1 lần khi nhấn, rồi mỗi 0,15 s. Reset: giữ 0,6 s có vòng tiến độ, chạm nhanh chỉ hiện "giữ để chơi lại". Trong 0,3 s bị cuốn: bỏ **mọi** lệnh, kể cả Undo/Reset. Bị chặn: nảy 0,12 s, không khóa nhập. |
| Back Android | Trong màn: mở/đóng tạm dừng. Cài đặt đang mở thì Back đóng Cài đặt trước. Ở bản đồ: hỏi "Thoát trò chơi?". |
| Rung | `View.performHapticFeedback` (CONFIRM từ API 30, VIRTUAL_KEY dưới đó), không cần quyền. Hiện chỉ rung khi gạt cần. |

---

## 3. Kiến trúc: 4 assembly + editor + test

| Assembly | Thư mục | Phụ thuộc | Vai trò |
|---|---|---|---|
| `ConNuoc.Core` | `Assets/Scripts/Core` | không gì cả (`noEngineReferences: true`) | Toàn bộ luật, trạng thái, solver, gợi ý, kiểm tra màn. C# thuần, xác định (deterministic). |
| `ConNuoc.Input` | `Assets/Scripts/Input` | Core, Unity.InputSystem, UnityEngine.UI | Cử chỉ chạm → `GameAction`. Không biết gì về hình ảnh: hỏi "ô nào dưới điểm chạm" qua interface `IBoardPicker`. |
| `ConNuoc.Game` | `Assets/Scripts/Game` | Core, Input, Unity.InputSystem, Unity.TextMeshPro, UnityEngine.UI | MonoBehaviour: điều phối lượt, các view, HUD, tiến trình, cài đặt. **Phần 3D nằm ở đây.** |
| (Assembly-CSharp-Editor) | `Assets/Editor` | tự thấy mọi assembly (không có asmdef) | Level Checker, làm mới danh sách màn, thiết lập Android, build. |
| `ConNuoc.Tests.EditMode` | `Assets/Tests/EditMode` | Core, Input, Game | 266 test luật, solver, parser, nhập liệu, hàng đợi, tiến trình, thiết kế màn. |
| `ConNuoc.Tests.PlayMode` | `Assets/Tests/PlayMode` | Core, Input, Game, UnityEngine.UI | Test chạy scene thật. Phải viết lại cho 3D. |

**Quy tắc vàng:** luật chỉ nằm trong `TideRules` (Core). View chỉ **đọc** `GameState` và **diễn**
`StepResult`; không bao giờ tự quyết định ô nào khô, bè nào nổi. Muốn biết thì gọi
`TideRules.WaterLevelAt / IsDry / IsRaftFloating`.

---

## 4. Số phận từng file khi sang 3D

### 4.1 Chép nguyên (không sửa một dòng)

| Nhóm | File |
|---|---|
| Core (tất cả) | `GridPos`, `TidePhase`, `GameAction`, `LevelData`, `LevelParser`, `GameState`, `StepResult`, `TideRules`, `UndoStack`, `ActionLog`, `LevelSession`, `Solver`, `StarRating`, `TideForecast`, `HintPlanner`, `LevelChecker` |
| Input (tất cả) | `GestureMath`, `TapMapper`, `GestureTracker`, `HoldGestures`, `BackButton`, `ScreenInfo`, `TouchInputRouter` (có `IBoardPicker`), `EditorKeyboardInput` |
| Game, không dính hình | `TurnQueue`, `HintTracker`, `Progress` (LevelProgress, SettingsData, ProgressData, ProgressStore, ProgressService, GameAudio), `LevelDatabase` (+ `LevelSelection`), `Haptics`, `PlaytestOptions`, `SafeAreaPanel`, `HoldButton`, `HudView`, `SettingsView`, `HintDirector` |
| Editor | `ProjectSetup`, `AndroidBuilder`, `LevelDatabaseTools` |
| Test | toàn bộ `Assets/Tests/EditMode` |
| Dữ liệu | `Assets/Levels/*.txt` (01, 04–12; `13_man_moi.txt` là màn nháp tạo bằng nút "Tạo màn mới", chỉ chép nếu bạn đang làm dở nó) |
| Tài liệu | `docs/CORE_MECHANICS.md`, `NOTES.md` |

> Chép **cả file `.meta`** của màn và script để giữ GUID (không bắt buộc, nhưng tránh mất liên kết).

### 4.2 Chép rồi sửa nhỏ

| File | Sửa gì |
|---|---|
| `GameController` | Tham chiếu tới view 3D mới; `PlayerView` nhận `GameState` thay vì `GridPos` (vì độ cao đứng phụ thuộc bè/nước); `BoardPalette` → `BoardStyle`. Luồng lượt giữ nguyên. |
| `TideGaugeView` | `BindLevel(LevelData, BoardPalette)` → `BindLevel(LevelData, BoardStyle)` (chỉ dùng màu vùng). |
| `LevelSelectView` | Giữ bản uGUI 2D (đảo là hình UI). Sprite đảo/sao/chấm do bạn gán trong Inspector. Bản đồ 3D để sau nếu muốn. |
| `LevelCheckerWindow` | Nút "Chơi thử" mở scene qua `PlaySceneBuilder.ScenePath` → thay bằng hằng `"Assets/Scenes/Play.unity"`. |

> Lưu ý phụ thuộc khi chép: `HudView` dùng `TideGaugeView.ZoneStripHeight` (chép hai file cùng lúc);
> `HintDirector` cần `GameController`, `HintOverlayView`, `TideGaugeView`, `HudView` (chép ở giai đoạn 6).
> Test EditMode chỉ cần thêm `TurnQueue`, `HintTracker`, `Progress`, `LevelDatabase` từ Game.

### 4.3 Viết mới cho 3D

| File | Thay cho | Vai trò |
|---|---|---|
| `BoardMetrics` | `TileArt` | Mọi con số của thế giới 3D: kích thước ô, độ cao bậc, mặt nước, bè, chỗ đứng của Mây. Hàm thuần, test được. |
| `BoardStyle` (ScriptableObject) | `BoardPalette` | Material theo độ cao, tường, nước; prefab khối, bè, cần gạt, hải đăng, ngọc, đánh dấu; màu vùng; các số đo của `BoardMetrics` để tinh chỉnh. |
| `TileBlock` | — | Gắn trên prefab khối: biết mình là ô nào (để raycast trả về `GridPos`). |
| `BoardView` | `BoardView` (Tilemap/sprite) | Dựng khối đất, tường, hải đăng, ngọc, cần gạt; `TryScreenToTile` bằng raycast; ô xem trước. |
| `WaterView` | `WaterView` (sprite theo mức) | Một "khối nước" cho nước chung + một khối cho mỗi vùng; dâng/rút mượt 0,2 s. |
| `RaftView` | `RaftView` | Bè đặt trên mặt nước khi nổi, trên mặt ô khi mắc cạn; nhấp nhô khi nổi. |
| `PlayerView` | `PlayerView` | Mây: đi (nhảy nhẹ) 0,2 s, nảy 0,12 s, bị cuốn 0,3 s, đứng đúng độ cao (ô / bè). |
| `LeverView` | phần cần gạt trong `BoardView` | Tay gạt xoay khi khóa, khóa móc, tô màu vùng. |
| `ZoneBorderView` | phần viền vùng trong `BoardView` | Viền màu quanh vùng (mờ khi mở, đậm khi khóa). |
| `PearlView` | phần ngọc | Ngọc hiện/ẩn theo `PearlsCollected`, xoay nhẹ. |
| `HintOverlayView` | `HintOverlayView` | Dấu đường đi (tầng 1) và vòng sáng ô then chốt (tầng 2) đặt trên mặt ô/mặt nước. |
| `CameraFitter` | `CameraFitter` | Camera trực giao nghiêng, khớp cả khối cao nhất vào vùng bàn cờ giữa HUD (lề 16 dp). |
| `SessionSaver` | — (chưa làm ở bản 2D) | §10: lưu `levelId` + log khi app bị tạm dừng, hỏi "Chơi tiếp?" khi mở lại. |

### 4.4 Bỏ

`TileArt`, `BoardPalette`, `PlaceholderArt`, `PlaySceneBuilder`, `UiBuilder`, `TileArtTools`, `docs/ART_GUIDE.md`,
`docs/art/khoi_mau_h2_w1.png`, `PlaySceneTests` (viết lại).

> Bản 2D **sinh scene bằng code** (`PlaySceneBuilder`). Bản 3D thì **bạn tự dựng scene, prefab, material
> trong Editor**; script chỉ dựng phần thay đổi theo màn (khối đất, nước, bè…) lúc chạy. Đây là chỗ bạn
> tham gia nhiều nhất.

---

## 5. Core — những kiểu dữ liệu bạn sẽ gặp

| Kiểu | Ý chính |
|---|---|
| `GridPos (X, Y)` | Gốc (0,0) góc trên trái, X sang phải, Y xuống dưới. `Step(dir)`, `IsAdjacentTo`. |
| `Direction` | `Up, Down, Left, Right`. |
| `TidePhase (Level 0..3, Rising)` | `Next()`, `Advance(beats)`; chu kỳ 6 nhịp. |
| `GameAction` | `Move(dir)`, `Wait`, `Undo`, `Reset`, `Hint`; `AdvancesTide`. Log dạng chữ `U D L R W`. |
| `LevelData` | `Width, Height, Start, Goal, StartPhase, Par, Rafts, Pearls, Gates, Zones`; `HeightAt` (−1 = tường), `IsWall`, `IsWalkable`, `GateAt`, `ZoneIndexAt`. `RockHeight = 4`, tối đa 7 × 11. |
| `GameState` (bất biến) | `Player, Tide, Steps, Won, Rafts, ZoneLockLevels (−1 = mở), PearlsCollected`; `RaftAt(tile)`, `IsOnRaft`, `IsZoneLocked`, `PearlCount`; `SameSituation` (so sánh bỏ qua số nhịp, dùng cho Solver). |
| `StepResult` | `Outcome` (Ignored, Blocked, Swept, Moved, Waited, LeverPulled, Undone, Restarted), `Previous`, `Next`, `Attempted` (trạng thái "lẽ ra" của lượt bị cuốn), `Events` (PlayerBumped, PlayerMoved, RaftMoved, PlayerWaited, LeverPulled, TideChanged, PearlCollected, Swept, Won), `SpentBeat`, `Won`. |
| `TideRules` | `Step`, `WaterLevelAt(state, level, tile)` (tính cả vùng khóa), `IsDry`, `IsRaftFloating`. |
| `LevelSession` | `Level, State, Undo, Log`; `Apply(action)` xử lý cả Undo/Reset. |
| `ActionLog` | `Serialize()` / `Deserialize()` / `Replay(level, actions)` → `LevelSession` giống hệt. |
| `Solver` | BFS; `Solve(level)` hoặc `Solve(level, fromState)` → `Solved, Par, Solution`. Giới hạn 1 000 000 trạng thái. |
| `TideForecast` | `SharedLevels`, `LevelsAt(tile)`, `DryAt(tile)`, `RaftFloatingAt(tile)` cho 6 nhịp tới (thanh thủy triều). |
| `HintPlanner` | `Plan(level, state)` → `HintPlan` (Route, KeyTile, KeyBeat, Solution, FromStart). |
| `StarRating` | `For(steps, par)`. |
| `LevelChecker` | `Check(text, source)` → `LevelReport` (lỗi, par, lời giải). |

---

## 6. Hợp đồng giữa GameController và các view

`GameController` chỉ gọi đúng các hàm dưới đây. View 3D mới **phải có đúng các hàm này** (tên giữ
nguyên để `GameController` chỉ cần sửa ít nhất).

| View | Hàm `GameController` gọi |
|---|---|
| `BoardView` | `Build(LevelData)`, `Level`, `Style`, `CenterOf(GridPos)`, `TopOf(GridPos)`, `WorldBounds`, `TryScreenToTile(Vector2 screen, Camera, out GridPos)`, `ShowGates(GameState)` (cần gạt + viền vùng), `ShowPearls(GameState)` (mới), `ShowPreview(GridPos)`, `HidePreview()` |
| `WaterView` (cho các view khác) | `SurfaceYAt(GridPos)`: mặt nước tại ô **ngay lúc này** (kể cả giữa hoạt ảnh), để dấu gợi ý và viền vùng bám theo |
| `WaterView` | `Build(LevelData)`, `Show(GameState, bool animate)`, `FinishNow()`, `IsAnimating` |
| `RaftView` | `Build(LevelData)`, `Show(GameState, bool animate)`, `FinishNow()`, `IsAnimating` |
| `PlayerView` | `Place(GameState)`, `AnimateMove(GameState from, GameState to)`, `AnimateBump(GameState, Direction)`, `AnimateSwept(GameState home, GameState attempted)`, `FinishNow()`, `IsAnimating` |
| `TideGaugeView` | `BindLevel(LevelData, BoardStyle)`, `Show(GameState)`, `ShowPreview(GameState, LevelData, GridPos)`, `ClearPreview(GameState)`, `MarkHintBeat(int)` |
| `HintOverlayView` | `ShowRoute(IReadOnlyList<GridPos>)`, `ShowKey(GridPos)`, `Clear()` |
| `HudView` | giữ nguyên bản 2D |

---

## 7. Quy ước thế giới 3D (mới)

Đây là phần **giải quyết đúng vấn đề của bản 2D**: nhìn vào là biết ô nào khô, ô nào ngập, bè nổi hay mắc cạn.

### 7.1 Tọa độ

- 1 ô = **1 đơn vị Unity** theo X và Z. Ô `(x, y)` có tâm ở `(x, 0, −y)` trong không gian của `Board`
  (hàng 0 ở xa camera nhất, đúng như nhìn bản đồ chữ từ trên xuống).
- Trục Y của Unity là chiều cao. Mọi khối đặt đáy ở `Y = 0`.
- Camera nhìn **thẳng từ phía Nam** (yaw = 0°), nghiêng xuống. **Không xoay chéo kiểu isometric 45°**,
  vì vuốt lên phải luôn là "lên trên lưới"; xoay chéo làm hướng vuốt mơ hồ.

### 7.2 Độ cao khối và mặt nước

Ký hiệu: `B` = độ dày nền (ô độ cao 0), `S` = một bậc độ cao, `G = S / 2` = khe nửa bậc.
Giá trị mặc định (tinh chỉnh được trong `BoardStyle`): **B = 0,2 · S = 0,25**.

| Thứ | Công thức | Mặc định |
|---|---|---|
| Mặt trên ô độ cao `h` | `B + h·S` | h0 0,20 · h1 0,45 · h2 0,70 · h3 0,95 · h4 1,20 |
| Tường `#` | `B + 5·S` nếu ô ngay sau (hàng y − 1) là tường hoặc ngoài lưới, ngược lại `B + 4·S` (bằng đá, màu tối); xem NOTES.md bước 0.5 | 1,45 / 1,20 |
| Mặt nước ở mức `w` | `B + w·S + G` | w0 0,325 · w1 0,575 · w2 0,825 · w3 1,075 |

Vì mặt nước luôn nằm **giữa hai bậc**, nên:
- `h ≤ w` → mặt ô thấp hơn mặt nước ít nhất `G` → **ngập** (thấy nước phủ lên mặt ô).
- `h > w` → mặt ô cao hơn mặt nước ít nhất `G` → **khô** (thấy thành khối nhô lên khỏi nước).

Đây chính là luật `height > waterLevel` dựng thành hình. Test EditMode của `BoardMetrics` khóa điều này.

### 7.3 Bè — nổi và mắc cạn nhìn khác nhau

| Trạng thái (luật) | Đặt bè ở đâu | Nhìn thấy gì |
|---|---|---|
| **Nổi** (nước tại ô ≥ h, ô ngập) | đáy bè cách mặt nước `RaftDraft` bên dưới; mặt bè = mặt nước + (`RaftThickness` − `RaftDraft`) | có **lớp nước dưới đáy bè**, bè nhấp nhô chậm |
| **Mắc cạn** (nước < h, ô khô) | đáy bè **chạm mặt ô** | bè nằm trên ô khô, không nhấp nhô, mặt nước thấp hơn mặt ô |

Mặc định `RaftThickness = 0,18`, `RaftDraft = 0,08`. Điều kiện để luôn đọc được: `RaftDraft < G`
(bè nổi trên ô vừa ngập, w = h, vẫn có lớp nước dưới đáy: đáy = mặt ô + G − RaftDraft = mặt ô + 0,045) và
`RaftThickness > RaftDraft` (mặt bè luôn trên mặt nước). Test khóa các điều kiện này.

Bè mắc cạn là "bậc h + 1" trong luật; trong hình mặt bè (`top + 0,18`) thấp hơn mặt ô h + 1 (`top + 0,25`) một chút, chấp nhận được.

### 7.4 Mây đứng ở đâu

`StandY(state, tile)` = mặt bè nếu có bè ở ô đó, ngược lại = mặt trên ô. Khi bị cuốn, Mây đi tới
ô định đến, **chìm xuống tới mặt nước**, rồi bị đẩy về ô cũ.

### 7.5 Nước

- Mỗi "khối nước" là một nhóm hộp trong suốt, mỗi ô một hộp từ `Y = 0` tới mặt nước của nhóm.
  Có **một nhóm cho nước chung** (ô không thuộc vùng nào) và **một nhóm cho mỗi vùng** (`zone A`, `B`…).
- Nước chung và vùng đang mở luôn cùng mức; vùng khóa giữ mức riêng, nên ở ranh giới vùng sẽ thấy
  **một bậc nước** (rất rõ trong 3D).
- Đổi mức: dịch mặt nước của nhóm trong 0,2 s (ease in-out, bằng thời gian một lượt). Undo/Reset: nhảy ngay.
- Tường không có nước bên trên (luật coi là khô). Tùy chọn: một mặt biển lớn quanh bàn cờ theo mức nước chung.

### 7.6 Camera, ánh sáng, chọn ô

- **Camera trực giao (Orthographic)**, nghiêng `pitch` mặc định 60° (tinh chỉnh 55–70°). Nghiêng ít thì
  thấy rõ độ cao nhưng khối cao che ô phía sau; nghiêng nhiều thì ngược lại. Bước 2.5 trong lộ trình
  dành riêng để bạn chỉnh cái này.
- `CameraFitter` chiếu 8 góc của hộp bao bàn cờ (gồm khối cao nhất) lên mặt phẳng camera và chọn
  `orthographicSize` để vừa `boardArea` của HUD với lề 16 dp.
- Một đèn Directional chiếu chếch từ trước-trái, bóng mềm (URP Mobile: 1 cascade) để đọc độ cao.
- **Chọn ô**: raycast từ điểm chạm, chỉ trúng layer `Board` (collider của khối đất/tường); nước không có
  collider. Trúng khối nào thì là ô đó (là cái người chơi đang nhìn thấy).
- Kiểm tra cỡ chạm ≥ 48 dp: chiều ngang ô = chiều rộng; chiều dọc ô trên màn = rộng × sin(pitch).

### 7.7 Vật thể

| Vật | Hình tạm (placeholder) | Thể hiện trạng thái |
|---|---|---|
| Ô đất h0–h4 | Cube, mỗi độ cao một material (độ sáng khác hẳn nhau) | chiều cao khối |
| Tường `#` | Cube tối, cao `B + 5S` hoặc `B + 4S` theo vị trí (mục 7.2) | — |
| Xuất phát `S` / hải đăng `H` | khối đá h4; hải đăng = cột trụ + đèn trên ô `H` | — |
| Nước | Cube trong suốt (URP Lit, Transparent) | mặt nước dâng/rút |
| Bè | Cube dẹt màu tre | độ cao bè (mục 7.3), nhấp nhô khi nổi |
| Cần gạt | trụ + tay gạt, tô màu vùng | tay gạt xoay ±35°; khóa móc nổi lên khi khóa |
| Viền vùng | 4 thanh mảnh quanh mỗi cạnh ngoài của vùng, đặt ngay trên mặt nước/mặt ô cao hơn | mờ (mở) / đậm (khóa) |
| Ngọc | Sphere nhỏ trắng ngà | ẩn khi đã nhặt |
| Mây | Capsule nhỏ | vị trí + độ cao đứng |
| Ô xem trước, gợi ý | Quad vòng/khung nổi trên mặt ô | bật/tắt |

### 7.8 Bảng "đọc được gì, nhìn ở đâu"

| Người chơi cần biết | Bản 3D cho thấy bằng |
|---|---|
| Ô này cao mấy | chiều cao khối + màu mặt trên |
| Ô này đang khô hay ngập | mặt ô nằm trên hay dưới mặt nước |
| Nhịp sau ô có ngập không | thanh thủy triều (giữ ô để xem 6 nhịp) |
| Bè nổi hay mắc cạn | có lớp nước dưới bè hay không, có nhấp nhô hay không |
| Bè chèo qua được ô kia không | ô kia có bị nước phủ không (nước > độ cao ô) |
| Vùng đang khóa ở mức nào | bậc nước ở ranh giới vùng + dải "Vùng A khóa ở mức N" |

---

## 8. Dữ liệu

- **File màn**: định dạng §12 của CORE_MECHANICS, `Assets/Levels/NN_ten.txt`, bonus ở `Assets/Levels/Bonus/`.
  Nạp dạng `TextAsset` qua `LevelDatabase` (ScriptableObject ở `Assets/Data/LevelDatabase.asset`), tự làm mới khi thêm/xóa file.
- **Tiến trình**: `Application.persistentDataPath/progress.json`, ghi file tạm rồi `File.Replace`.
  Mỗi màn: `cleared, bestStars, bestSteps, pearls[]`; cộng `settings { sound, music, haptics }`.
- **Phiên đang chơi** (mới, `SessionSaver`): `levelId` + chuỗi log `U D L R W`; phát lại bằng `ActionLog.Replay`.
- **Tùy chọn chơi thử** (chỉ trong Editor, EditorPrefs): mở khóa mọi màn; "Chơi thử" từ Level Checker.

---

## 9. Scene

### Play

```
Play
├── Main Camera        Camera (Orthographic) · CameraFitter · Universal Additional Camera Data
├── Directional Light
├── Board              BoardView
│   ├── Ground         (khối đất/tường sinh lúc chạy; layer Board)
│   ├── Water          WaterView
│   ├── Objects        (hải đăng, ngọc, cần gạt, viền vùng sinh lúc chạy)
│   ├── Rafts          RaftView
│   ├── Player         PlayerView (+ model Mây làm con)
│   └── Overlays       HintOverlayView (+ ô xem trước)
├── Game               GameController · TouchInputRouter · EditorKeyboardInput · HintDirector
├── EventSystem        EventSystem · InputSystemUIInputModule
└── HUD                Canvas (Screen Space - Camera, 1080×1920, match 0.5) · CanvasScaler · GraphicRaycaster
    └── SafeArea       SafeAreaPanel
        ├── TopBar         tên màn · nhịp/par · nút tạm dừng
        ├── TideGauge      TideGaugeView (7 ô: hiện tại + 6 nhịp) · dải vùng khóa
        ├── BoardArea      RectTransform trống — CameraFitter khớp bàn cờ vào đây
        ├── BottomBar      Undo (HoldButton Repeat) · Chờ (to nhất, giữa) · Reset (HoldButton Confirm) · Gợi ý
        ├── Toast
        ├── WinPanel       chi tiết · 3 sao · Undo · Chơi lại · Màn sau · Bản đồ
        ├── PausePanel     Tiếp tục · Cài đặt · Bản đồ
        ├── AutoPlayLayer  nút trong suốt toàn màn "Chạm để dừng"
        └── Settings       SettingsView (Âm thanh · Nhạc · Rung · Đóng)
```

### LevelSelect

Giữ như bản 2D: Canvas · ScrollRect dọc với các đảo (`LevelSelectView` tự sinh), số ngọc, nút Cài đặt,
hộp thoại thoát. Build Settings: `[LevelSelect, Play]`.

---

## 10. Hằng số thời gian và ngưỡng

| Hằng số | Giá trị | Nằm ở |
|---|---|---|
| Hoạt ảnh lượt | 0,2 s | `PlayerView.MoveSeconds` |
| Bị cuốn | 0,3 s | `PlayerView.SweptSeconds` |
| Nảy (bị chặn / gạt cần) | 0,12 s | `PlayerView.BumpSeconds` |
| Nước đổi | 0,2 s | `WaterView.FadeSeconds` (đổi tên thành `RiseSeconds`) |
| Vuốt | ≥ 40 dp | `GestureMath.SwipeThresholdDp` |
| Nhấn giữ xem trước | 0,35 s | `GestureMath.LongPressSeconds` |
| Xem nhanh (chạm ô xa) | 1,5 s | `GameController.QuickPreviewSeconds` |
| Giữ Reset | 0,6 s | `HoldToConfirm.DefaultSeconds` |
| Undo lặp | 0,15 s | `HoldToRepeat.DefaultInterval` |
| Mở gợi ý | 120 s hoặc 5 Reset | `HintTracker` |
| Khung hình | 60 khi có hoạt ảnh, 30 khi đứng yên | `GameController` |
| Lề bàn cờ | 16 dp | `CameraFitter.MarginDp` |

---

## 11. Bản 2D còn thiếu (đưa vào lộ trình 3D)

- `SessionSaver` (§10: lưu khi app bị tạm dừng, chơi tiếp khi mở lại).
- Âm thanh/nhạc: cờ `GameAudio.SoundEnabled / MusicEnabled` đã có, chưa có tiếng.
- Rung khi bị cuốn và khi thắng (§9) — mới rung khi gạt cần.
- HUD gọn cho màn cao 11 hàng (màn 11, 12 hiện chỉ còn 40–46 dp mỗi ô). Ở 3D càng cần vì ô bị "dẹt" theo `sin(pitch)`.
- PlaytestLogger và build phát hành (prompt có sẵn trong CORE_MECHANICS).
