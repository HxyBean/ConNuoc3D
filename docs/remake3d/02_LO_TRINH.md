# 02 — Lộ trình làm lại Con Nước bằng 3D (từng bước, cùng làm)

Mỗi bước có 4 phần:

- **Mục tiêu**: xong bước thì có gì.
- **🧑 Bạn làm**: việc trong Unity Editor hoặc code bạn tự viết. Đây là phần của bạn, không phải chỉ kiểm tra.
- **🤖 Claude làm**: dán prompt có cùng số trong [`03_PROMPTS.md`](03_PROMPTS.md). Luôn dán **P0** trước, ở đầu mỗi phiên mới.
- **✅ Xong khi**: điều kiện cụ thể. Chưa đạt thì chưa sang bước sau.

Ký hiệu `🤝` nghĩa là làm cặp: bạn tạo file từ template Unity, Claude điền phần chính, rồi bạn viết hoặc sửa một phần nhỏ.

Thứ tự này cho bạn **thấy bàn cờ 3D và kiểm tra bè nổi/cạn sớm** (giai đoạn 2–4, dùng "Sandbox"),
trước khi nối HUD và vòng lặp đầy đủ (giai đoạn 5–6). Lý do: đó chính là vấn đề khiến bạn chuyển sang 3D.

---

## Giai đoạn 0 — Chuẩn bị

### 0.1 Tạo project 🧑
1. Unity Hub → **New project** → editor **6000.3.6f1** → template **Universal 3D** → tên `ConNuoc3D`, đặt ở `E:\Unity project\ConNuoc3D`.
2. Window → Package Manager → cài **Input System** (Unity hỏi bật backend mới → **Yes**, Unity khởi động lại).
   Kiểm tra đã có **Test Framework** và **uGUI** (TextMeshPro nằm trong uGUI).
3. Edit → Project Settings → Player → Other Settings → **Active Input Handling = Input System Package (New)**.
4. Window → TextMeshPro → **Import TMP Essential Resources**.

✅ Project mở được, Console không có lỗi đỏ.

### 0.2 Git 🤖 (nên làm)
Bản 2D chưa có git. Bản mới nên có ngay từ đầu để mỗi bước là một commit, hỏng thì quay lại được.
Prompt **P0.2**. ✅ `git log` có commit đầu tiên, `.gitignore` bỏ `Library/ Temp/ Logs/ UserSettings/ Build/`.

### 0.3 Template script của dự án 🧑
1. Chép thư mục `docs/remake3d/ScriptTemplates` (của project 2D) vào `ConNuoc3D/Assets/ScriptTemplates`.
2. Đóng và mở lại Unity (template chỉ được đọc lúc khởi động).

✅ Chuột phải trong Project → Create → Scripting → **MonoBehaviour Script** ra file có sẵn các mục
`Inspector`, `State`, `Start`, `Update`, `Public API`, `Helpers` (xem [`04_KHUNG_SCRIPT.md`](04_KHUNG_SCRIPT.md)).

### 0.4 Chép tài liệu 🧑
Chép sang `ConNuoc3D`: `docs/CORE_MECHANICS.md`, cả thư mục `docs/remake3d/`, và `NOTES.md`.
Thêm vào đầu `NOTES.md` một dòng: `## 3D remake (bắt đầu <ngày>)` để ghi quyết định mới bên dưới.

### 0.5 Phiên đầu tiên với Claude 🤖
Mở Claude Code ở thư mục `ConNuoc3D`, dán **P0** rồi **P0.5**. Claude đọc tài liệu và **kể lại cho bạn**
hiểu biết của nó về luật và kế hoạch.
✅ Bạn đọc bản tóm tắt đó và sửa chỗ nào sai. Đây là chốt chặn đầu tiên: Claude hiểu sai luật thì mọi bước sau sai theo.

---

## Giai đoạn 1 — Mang lõi luật sang (không đổi luật)

### 1.1 Thư mục và assembly 🧑
Tạo các thư mục: `Assets/Scripts/Core`, `Assets/Scripts/Input`, `Assets/Scripts/Game`, `Assets/Editor`,
`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`, `Assets/Levels`, `Assets/Data`, `Assets/Scenes`,
`Assets/Prefabs`, `Assets/Materials`, `Assets/Art`.

Trong mỗi thư mục script: chuột phải → Create → Scripting → **Assembly Definition**, đặt như bảng
(Inspector của asmdef → **Apply**):

| File | Name | Root Namespace | Tham chiếu | Ghi chú |
|---|---|---|---|---|
| `Core/ConNuoc.Core.asmdef` | ConNuoc.Core | ConNuoc.Core | (không có) | tick **No Engine References** |
| `Input/ConNuoc.Input.asmdef` | ConNuoc.Input | ConNuoc.Input | ConNuoc.Core, Unity.InputSystem, UnityEngine.UI | |
| `Game/ConNuoc.Game.asmdef` | ConNuoc.Game | ConNuoc.Game | ConNuoc.Core, ConNuoc.Input, Unity.InputSystem, Unity.TextMeshPro, UnityEngine.UI | |

`Assets/Editor` **không cần asmdef** (giống bản 2D): thư mục tên `Editor` tự là code chỉ-chạy-trong-Editor và thấy được mọi assembly trên.

Hai asmdef test thì **chép** từ project 2D (`Assets/Tests/EditMode/ConNuoc.Tests.EditMode.asmdef`,
`Assets/Tests/PlayMode/ConNuoc.Tests.PlayMode.asmdef`), vì chúng có thiết lập NUnit dễ sai khi tạo tay.

> Root Namespace giúp template tự bọc `namespace ConNuoc.Game { … }` khi bạn tạo script trong thư mục đó.

### 1.2 Chép code và màn 🧑
Chép **cùng file `.meta`** từ `ConNuoc` sang cùng đường dẫn trong `ConNuoc3D`:
- `Assets/Scripts/Core/*.cs` (tất cả)
- `Assets/Scripts/Input/*.cs` (tất cả)
- `Assets/Scripts/Game/`: `TurnQueue.cs`, `HintTracker.cs`, `Progress.cs`, `LevelDatabase.cs`, `Haptics.cs`, `PlaytestOptions.cs`
- `Assets/Editor/`: `ProjectSetup.cs`, `AndroidBuilder.cs`, `LevelDatabaseTools.cs`
- `Assets/Tests/EditMode/*.cs`
- `Assets/Levels/*.txt` (01, 04–12)

Rồi chạy **Tools → Con Nuoc → Refresh Level List** (tạo `Assets/Data/LevelDatabase.asset`).

Nếu Console báo lỗi biên dịch: dán prompt **P-LOI** kèm lỗi.

### 1.3 Chạy test 🧑
Window → General → **Test Runner** → EditMode → Run All.
✅ **266 test xanh** (bằng bản 2D). Đây là bằng chứng luật đã sang nguyên vẹn.

### 1.4 Đọc hiểu lõi luật 🤖🧑
Prompt **P1.4**. Claude dẫn bạn đi qua `TideRules.Step` bằng màn 04, rồi **đố bạn 5 câu** về luật
(bè, cống, bị cuốn). Bạn trả lời trước khi xem đáp án.
✅ Bạn tự giải thích được vì sao bỏ Wait ở màn 04 thì bị cuốn ở nước đi thứ 4.

### 1.5 Bạn tự viết một test 🤝
Prompt **P1.5**. Claude gợi ý một tình huống chưa có test (ví dụ: bè nổi đứng yên khi Chờ ở màn 05).
**Bạn** viết test trong `Assets/Tests/EditMode/MyFirstTests.cs`; Claude chỉ xem lại và góp ý.
✅ Test của bạn xanh; khi cố ý sửa sai kỳ vọng thì nó đỏ.

---

## Giai đoạn 2 — Bàn cờ 3D đứng yên

### 2.1 BoardMetrics — các con số của thế giới 3D 🤝
1. 🧑 Trong `Assets/Scripts/Game`: Create → Scripting → **Empty C# Script** → `BoardMetrics`. Dán khung từ `04_KHUNG_SCRIPT.md`.
2. 🤖 Prompt **P2.1**: Claude điền các hàm `TopY`, `WallTopY`, `WaterY`, `RaftBottomY`, `StandY`, `CellCenter` theo mục 7.2–7.4 của `01_CAU_TRUC_GAME.md`.
3. 🧑 Bạn viết test `BoardMetricsTests` với ít nhất: "ô ngập trong hình ⇔ `h ≤ w`" cho mọi h 0..4, w 0..3; "bè nổi trên ô vừa ngập (w = h) vẫn có nước dưới đáy".

✅ Test của bạn xanh. Thử đổi `Step` thành 0,1 và `RaftDraft` giữ 0,08 → test bè phải đỏ (`RaftDraft ≥ G`).

### 2.2 Material, layer, prefab khối 🧑
1. Project Settings → Tags and Layers → thêm layer **Board**.
2. `Assets/Materials`: tạo 8 material URP Lit:
   - `M_Ground_h0` … `M_Ground_h4`: bùn → cát ướt → cát khô → cỏ → đá xám. Độ **sáng** khác hẳn nhau.
   - `M_Wall`: rất tối.
   - `M_Water`: Surface Type **Transparent**, xanh, alpha ≈ 0,55, Smoothness cao.
   - `M_Raft`: màu tre.
3. `Assets/Prefabs/Block.prefab`: GameObject → 3D Object → Cube, layer Board.
   Prefab này được scale theo chiều cao lúc chạy, nên để **đáy ở Y = 0**: Cube làm con của một GameObject rỗng, đặt ở `(0, 0.5, 0)`.
   Script `TileBlock` sẽ gắn vào gốc ở bước 2.4.
4. Tương tự: `WaterCell.prefab` (Cube, đáy ở 0, **xóa Box Collider**, material `M_Water`) và `Raft.prefab` (Cube dẹt 0,8 × 0,18 × 0,8, `M_Raft`, không collider).

✅ Kéo thử `Block` vào scene, scale Y = 1,2 → khối cao đúng 1,2 tính từ mặt đất.

### 2.3 BoardStyle 🤝
1. 🧑 Create → Scripting → **ScriptableObject Script** → `BoardStyle` trong `Assets/Scripts/Game`, dán khung.
2. 🤖 Prompt **P2.3**.
3. 🧑 Chuột phải trong `Assets/Data` → Create → **Con Nuoc → Board Style** → `BoardStyle.asset`; kéo material và prefab vào các ô trống.

✅ Inspector của `BoardStyle.asset` hiện đủ: 5 material đất, tường, nước, prefab, màu vùng, mục Metrics.

### 2.4 BoardView + Sandbox: nhìn thấy màn chơi 🤝
1. 🧑 Tạo scene `Assets/Scenes/Play.unity` với cây: `Board` (rỗng) → các con `Ground`, `Water`, `Objects`, `Rafts`, `Player`, `Overlays`.
2. 🧑 Tạo các script (MonoBehaviour Script): `BoardView`, `TileBlock` (trong Game), `BoardSandbox` (trong `Assets/Scripts/Game/Dev`). Dán khung.
3. 🤖 Prompt **P2.4**: Claude điền `BoardView.Build` (khối đất, tường, hải đăng tạm), `CenterOf`, `TopOf`, `WorldBounds`, `TileBlock`, và `BoardSandbox` (ô `levelId` trong Inspector, nạp màn khi Play).
4. 🧑 Gắn `BoardView` vào `Board`, `BoardSandbox` vào một GameObject `Sandbox`; kéo tham chiếu; gõ `levelId = 04_hai_loi`.

✅ Bấm Play thấy lưới khối của màn 04 đúng bản đồ chữ: hàng 0 ở xa, `S` ở trái, hai ô `1` thấp hơn ô `3`.
Đổi `levelId` thành `12_hai_dang_cuoi` → 7 × 11 khối.

### 2.5 Camera, ánh sáng, tinh chỉnh 🧑 (chính) 🤖
1. 🤖 Prompt **P2.5**: `CameraFitter` (trực giao, pitch tinh chỉnh, khớp `WorldBounds` vào một vùng màn hình; tạm thời cả màn).
2. 🧑 Main Camera: Projection Orthographic, gắn `CameraFitter`. Directional Light: xoay khoảng (50, −30, 0), Soft Shadows.
3. 🧑 **Bạn tinh chỉnh khi đang Play**: `pitch` 55–70°, `Base`, `Step` trong `BoardStyle`. Mở Device Simulator (Window → General → Device Simulator) chọn một máy 20:9.
   Tiêu chí: (a) phân biệt 5 độ cao trong 1 giây; (b) khối đá không che quá nửa ô phía sau; (c) mỗi ô ≥ 48 dp chiều ngang.
4. 🧑 Ghi giá trị đã chọn và lý do vào `NOTES.md`.

✅ Chụp màn hình màn 04 và 12 trong Device Simulator; bạn hài lòng với độ đọc.

---

## Giai đoạn 3 — Nước

### 3.1 WaterView 🤝
1. 🧑 Tạo `WaterView` (MonoBehaviour), gắn vào `Board/Water`, kéo `BoardView`.
2. 🤖 Prompt **P3.1**: nhóm nước chung + một nhóm mỗi vùng; mỗi ô (trừ tường) một `WaterCell`; `Show(state, animate)` dịch mặt nước 0,2 s; `FinishNow`, `IsAnimating`.
3. 🧑 Chỉnh `M_Water` cho tới khi nhìn rõ mặt ô ngập dưới nước (alpha, màu), và vẫn thấy được nó cao mấy.

### 3.2 Sandbox: thủy triều chạy thử 🤝
🤖 Prompt **P3.2**: thêm vào `BoardSandbox` phím **Space = Chờ** (gọi `LevelSession.Apply(GameAction.Wait)` rồi `water.Show`).
🧑 Chơi thử màn 01 chỉ bằng Space: đếm 6 nhịp 0→3→0.

✅ Ở mỗi nhịp, ô nào `h ≤ w` thì bị phủ nước, ô nào `h > w` thì nhô lên. Bạn đối chiếu với thanh thủy triều trong đầu: không có ô nào "nhìn khô nhưng luật bảo ngập".

---

## Giai đoạn 4 — Mây và bè trong Sandbox (kiểm tra vấn đề cốt lõi)

### 4.1 PlayerView 🤝
1. 🧑 `Player.prefab` tạm: Capsule scale 0,5, không collider. Đặt làm con của `Board/Player`, gắn `PlayerView`.
2. 🤖 Prompt **P4.1**: `Place(state)`, `AnimateMove(from, to)` (nhảy vòng cung nhẹ 0,2 s), `AnimateBump` (0,12 s), `AnimateSwept` (lao tới, chìm tới mặt nước, bật về; 0,3 s); thêm vào Sandbox phím mũi tên/WASD = Move, Z = Undo, R = Reset.
3. 🧑 Bạn chỉnh độ cao cung nhảy và đường cong cho "đã tay".

✅ Màn 04: đi phải 2 lần → lần 2 bị cuốn và quay về. Lối dưới D, D, R, Chờ, R, R, R, U, U → tới H ở nhịp 9.

### 4.2 RaftView 🤝
1. 🧑 Gắn `RaftView` vào `Board/Rafts`.
2. 🤖 Prompt **P4.2**: đặt bè theo mục 7.3 (nổi: đáy dưới mặt nước `RaftDraft`; cạn: chạm mặt ô), nhấp nhô khi nổi, đi theo Mây 0,2 s; `PlayerView` đứng trên mặt bè.

### 4.3 Kiểm tra đọc bè 🧑 (quan trọng nhất)
Chơi bằng Sandbox các màn 05, 07, 08. Ở mỗi nhịp, **trước khi đi**, tự đoán: bè đang nổi hay cạn? Đi sang ô kia bè có theo không?
Rồi đi và xem có đúng không.

✅ Bạn đoán đúng ≥ 9/10 lần mà không cần nhìn thanh thủy triều. Nếu chưa đạt: quay lại chỉnh `RaftThickness`, `RaftDraft`, `Step`, `pitch`, độ nhấp nhô; prompt **P4.3** nhờ Claude đề xuất thêm dấu hiệu (gợn nước quanh bè nổi, bóng dưới bè cạn).
Ghi kết quả vào `NOTES.md`.

---

## Giai đoạn 5 — HUD (giao diện 2D phía trên thế giới 3D)

### 5.1 Chép script HUD 🧑
Chép từ project 2D: `HudView`, `TideGaugeView`, `HoldButton`, `SafeAreaPanel`, `SettingsView`.
🤖 Prompt **P5.1**: sửa `TideGaugeView.BindLevel` sang `BoardStyle`, kiểm tra không còn tham chiếu 2D.

### 5.2 Dựng Canvas bằng tay 🧑
Theo cây ở mục 9 của `01_CAU_TRUC_GAME.md`. 🤖 Prompt **P5.2** cho bạn **bảng kích thước/anchor từng phần tử**
(theo bố cục bản 2D) và danh sách ô cần kéo trong Inspector của `HudView`, `TideGaugeView`, `SettingsView`.
- Canvas: Screen Space – Camera (camera = Main Camera, Plane Distance nhỏ), Canvas Scaler 1080×1920, Match 0,5.
- Nút Chờ to nhất, ở giữa thanh dưới.
- `BoardArea`: RectTransform trống giữa thanh thủy triều và thanh dưới.

### 5.3 Camera khớp vùng bàn cờ 🤝
🤖 Prompt **P5.3**: `CameraFitter` khớp vào `BoardArea` (lề 16 dp, tôn trọng safe area).
✅ Trong Device Simulator (máy có tai thỏ), bàn cờ nằm gọn giữa thanh trên và thanh dưới ở cả màn 04 và 12.

---

## Giai đoạn 6 — Vòng lặp hoàn chỉnh

### 6.1 GameController và nhập liệu 🤝
1. 🧑 Chép `GameController.cs` từ bản 2D. Tạo GameObject `Game`, gắn `GameController`, `TouchInputRouter`, `EditorKeyboardInput`. Tạo `EventSystem` (UI → Event System, đổi sang **Input System UI Input Module**).
2. 🤖 Prompt **P6.1**: sửa `GameController` theo hợp đồng mục 6 (PlayerView nhận `GameState`), `BoardView.TryScreenToTile` bằng raycast layer Board, rung khi bị cuốn và khi thắng (§9).
3. 🧑 Kéo tham chiếu (Claude đưa danh sách). Tắt `Sandbox`.

### 6.2 Gợi ý và xem trước 🤝
1. 🧑 Chép `HintDirector.cs`. Tạo `HintOverlayView` (MonoBehaviour) trên `Board/Overlays`. Tạo prefab `Marker_Preview`, `Marker_Route`, `Marker_Key` (Quad phẳng, material Unlit trong suốt).
2. 🤖 Prompt **P6.2**: `HintOverlayView` 3D (dấu đặt trên `max(mặt ô, mặt nước)` + 0,01), ô xem trước trong `BoardView`.

### 6.3 Chơi thật 🧑
Xóa `BoardSandbox` (hoặc để trong `Dev` nhưng tắt). Device Simulator: chơi 01 và 04 **chỉ bằng chạm**:
vuốt, chạm ô kề, chạm ô xa (xem nhanh), giữ ô (xem trước), giữ Undo, giữ Reset 0,6 s, Back.
✅ Danh sách ca kiểm thử §13 phần "Nhập liệu và vòng đời" đều đúng.
🤖 Prompt **P6.3**: Claude đưa checklist chạy tay và hỏi bạn kết quả từng mục.

---

## Giai đoạn 7 — Cống và vùng

### 7.1 Cần gạt 🤝
🧑 `Lever.prefab` tạm: trụ (Cylinder) + tay gạt (Cube mảnh, con riêng để xoay) + khóa móc (Cube nhỏ, mặc định tắt). Tạo script `LeverView` trên prefab.
🤖 Prompt **P7.1**: `BoardView` đặt cần gạt ở ô `gate`, `ShowGates(state)` cập nhật từng `LeverView` (màu vùng, xoay tay gạt, bật khóa móc).

### 7.2 Viền vùng và nước theo vùng 🤝
🤖 Prompt **P7.2**: `ZoneBorderView` (thanh mảnh dọc cạnh ngoài vùng, cao theo mặt nước của vùng, mờ/đậm), kiểm tra `WaterView` tách nhóm đúng.
🧑 Chơi 06 và 10: khóa vùng ở mức thấp rồi nhìn bậc nước ở ranh giới.

### 7.3 Dải vùng trên thanh thủy triều 🧑
Đã có trong `TideGaugeView` bản 2D; kiểm tra `HudView.ReserveZoneStrips` chừa chỗ đúng. Chơi 11 (3 vùng).
✅ Chơi qua 06 → 12 bằng lời giải trong Level Checker; rung khi gạt cần (trên máy thật ở giai đoạn 13).

---

## Giai đoạn 8 — Ngọc, hải đăng, cảm giác

### 8.1 Ngọc và hải đăng 🤝
🧑 `Pearl.prefab` (Sphere 0,25), `Lighthouse.prefab` (Cylinder + đèn). Script `PearlView`.
🤖 Prompt **P8.1**. ✅ Nhặt ngọc → ngọc biến mất + "Nhặt được ngọc!"; Undo → ngọc hiện lại.

### 8.2 Hiệu ứng 🤝
🤖 Prompt **P8.2**: sóng khi bị cuốn (vòng gợn trên mặt nước), lóe sáng hải đăng khi thắng, gợn nhẹ quanh bè nổi. Không dùng package ngoài.
🧑 Bạn chọn hiệu ứng nào giữ, chỉnh màu, thời gian.

---

## Giai đoạn 9 — Bản đồ đảo, cài đặt, tiến trình

### 9.1 Scene LevelSelect 🧑🤖
🧑 Chép `LevelSelectView.cs`, `LevelCheckerWindow.cs`. Tạo scene `LevelSelect` theo mục 9 của `01_CAU_TRUC_GAME.md`. Tạo 3 sprite UI (đảo, sao, chấm), hoặc dùng sprite có sẵn của Unity tạm.
🤖 Prompt **P9.1**: danh sách phần tử, anchor, ô Inspector; sửa `LevelCheckerWindow` (`ScenePath`).

### 9.2 Nối scene 🧑
File → Build Profiles → Scene List: `LevelSelect` (0), `Play` (1).
✅ Bản đồ → chọn màn → thắng → "Màn sau" / "Bản đồ"; sao và ngọc còn sau khi tắt Play và mở lại; Tools → Con Nuoc → Playtest: Unlock All Levels hoạt động; Level Checker → "Chơi thử" mở đúng màn.

---

## Giai đoạn 10 — Lưu giữa chừng (§10, mới) 🤝
🤖 Prompt **P10**. Claude **hỏi bạn trước** các điểm chưa có trong luật: "Chơi tiếp?" hiện ở đâu (bản đồ hay vào thẳng màn), lưu khi nào thì xóa.
🧑 Bạn quyết định; Claude ghi vào `NOTES.md` rồi mới code `SessionSaver` + test (log phát lại → cùng `GameState`, cùng độ sâu Undo).
✅ Trong Editor: chơi giữa chừng màn 05, dừng Play, Play lại → được hỏi chơi tiếp, trạng thái và Undo giống hệt.

---

## Giai đoạn 11 — Kiểm thử

### 11.1 Test PlayMode 🤖🧑
🤖 Prompt **P11.1**: viết lại `PlaySceneTests` cho scene 3D (mở scene `Play` bằng `SceneManager`, giả lập màn 20:9 bằng `ScreenInfo.Override`): lời giải màn 04 thắng ở nhịp 9, bị cuốn trả về, bè nổi/cạn đặt đúng độ cao, chạm ô kề = Move, bàn cờ nằm trong `BoardArea`, mỗi ô ≥ 48 dp.
🧑 Chạy Test Runner cả hai tab, dán kết quả cho Claude.

### 11.2 HUD gọn cho màn cao (tùy chọn) 🤝
🤖 Prompt **P11.2**. Màn 11, 12 cao 11 hàng: thu gọn thanh trên/dải vùng để mỗi ô ≥ 48 dp.

---

## Giai đoạn 12 — Đồ họa thật 🧑 (chính)
🤖 Prompt **P12.1**: Claude viết `docs/ART_GUIDE_3D.md`: kích thước khối mẫu (1 × chiều cao × 1, đáy ở gốc), quy ước trục/pivot khi xuất từ Blender (FBX, +Y lên, scale 1), các mặt cần vẽ, giới hạn đa giác cho mobile, cách thay prefab trong `BoardStyle`.
🧑 Bạn làm model (Blender) hoặc dùng bộ Kenney 3D (CC0), thay từng prefab trong `BoardStyle`. Không cần sửa code.
🤖 Prompt **P12.2** (tùy chọn): shader nước bằng Shader Graph (bọt ở mép, nhìn được độ sâu).

---

## Giai đoạn 13 — Android

🤖 Prompt **P13**: chạy `ProjectSetup` (portrait, IL2CPP, ARM64, API 36, không quyền), kiểm tra URP Mobile (1 cascade bóng, MSAA 2×), build APK development.
🧑 Bật USB debugging trên điện thoại, Build And Run, chơi thử: chạm, rung, Back, tắt màn hình giữa chừng rồi mở lại.
Package name `com.tranphuonghoa.connuoc` vẫn là tạm, chốt trước khi phát hành.

---

## Nhịp làm việc mỗi bước

1. Dán **P0** (nếu là phiên mới) → dán prompt của bước.
2. Claude nói kế hoạch → **bạn đồng ý hoặc sửa**.
3. Bạn làm phần 🧑, Claude làm phần 🤖, theo thứ tự Claude đề nghị.
4. Bạn kiểm tra theo ✅, báo Claude kết quả (dán lỗi / ảnh chụp nếu có).
5. Claude cập nhật `NOTES.md`; bạn commit (`git add -A`, `git commit -m "Bước X.Y: …"`).
