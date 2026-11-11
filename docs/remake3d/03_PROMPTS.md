# 03 — Bộ prompt làm cùng Claude

Cách dùng:
- **Mỗi phiên mới** (mở Claude Code mới hoặc sau khi `/clear`): dán **P0**, sửa dòng cuối thành bước định làm.
- Rồi dán prompt của bước (số khớp với [`02_LO_TRINH.md`](02_LO_TRINH.md)).
- Các prompt **P-…** ở cuối dùng bất cứ lúc nào (lỗi biên dịch, test đỏ, nhờ xem code, đổi luật…).
- Chữ trong `<…>` là chỗ bạn điền.

---

## P0 — Mở đầu mỗi phiên

```text
Bạn đang cùng tôi làm lại game "Con Nước" (Tide Steps) thành bản 3D: Unity 6000.3.6f1, URP
(template Universal 3D), C#, Android, màn dọc, cảm ứng. Project ở thư mục hiện tại.

Đọc trước, theo thứ tự:
1. docs/CORE_MECHANICS.md: luật, nguồn sự thật.
2. docs/remake3d/01_CAU_TRUC_GAME.md: cấu trúc game, các luật đã chốt thêm (mục 2), hợp đồng
   giữa GameController và các view (mục 6), quy ước thế giới 3D (mục 7).
3. docs/remake3d/02_LO_TRINH.md: các bước; tìm bước tôi nêu ở cuối prompt này.
4. docs/remake3d/04_KHUNG_SCRIPT.md: quy ước viết script.
5. NOTES.md: nhật ký quyết định (phần "3D remake" là mới nhất).

Cách làm việc:
- Trả lời tôi bằng tiếng Việt. Tên trong code và comment bằng tiếng Anh, đặt theo thuật ngữ game
  (Tide, Raft, Gate, Zone, Pearl, Swept, Lever...). Hàm ngắn.
- Luật và vòng lặp lượt KHÔNG đổi so với bản 2D. Không sửa gì trong Assets/Scripts/Core trừ khi tôi
  yêu cầu rõ. Không tự đặt luật mới; điều gì chưa có trong tài liệu thì hỏi tôi trước khi code.
- Tôi muốn cùng làm, không chỉ kiểm tra cuối:
  * Việc trong Unity Editor (scene, GameObject, prefab, material, layer, kéo tham chiếu Inspector)
    là TÔI làm. Bạn đưa từng bước bấm cụ thể (menu nào, ô nào, giá trị gì). Không viết editor
    script dựng scene thay tôi, trừ khi tôi yêu cầu.
  * Script mới do TÔI tạo bằng menu Create của Unity (template của dự án). Bạn điền vào file đó và
    giữ cấu trúc template theo 04_KHUNG_SCRIPT.md: thêm hoặc bớt hàm Unity (Awake, OnEnable,
    Start, Update...) cho đúng vai trò file, xóa mục không dùng. Nếu file chưa có, nhắc tôi tạo,
    đừng tự tạo.
  * Mỗi bước, để lại cho tôi ít nhất một phần nhỏ tự viết hoặc tự chỉnh (một hàm, một test, một
    giá trị cần tinh chỉnh), nói rõ phần đó là gì, rồi xem lại khi tôi viết xong.
- Trước khi sửa code: nói kế hoạch ngắn (file nào, thêm gì, vì sao) và chờ tôi đồng ý.
- Mỗi lần chỉ làm một bước. Xong thì dừng và báo: (1) đã đổi gì, (2) tôi cần làm gì trong Editor,
  (3) cách kiểm tra (điều kiện ✅ của bước), (4) phần tôi tự làm.
- Không thêm package ngoài Unity (Input System, URP, Test Framework, uGUI/TextMeshPro, Device
  Simulator). DOTween chỉ khi tôi duyệt. Không ads, IAP, analytics, mạng, quyền Android.
- Ghi mọi diễn giải hoặc quyết định mới vào NOTES.md, mục "3D remake".
- Khi Unity đang mở, đừng chạy Unity bằng dòng lệnh. Nhờ tôi chạy Test Runner rồi dán kết quả.

Hôm nay ta làm: Bước <số> — <tên bước>.
```

---

## Giai đoạn 0

### P0.2 — Git

```text
Bước 0.2. Khởi tạo git cho project này: .gitignore chuẩn Unity (Library, Temp, Obj, Logs,
UserSettings, Build, Builds, MemoryCaptures, *.csproj, *.sln, .vs, .idea), .gitattributes cho
file text và LFS-free (chưa dùng LFS). Kiểm tra Project Settings > Editor: Asset Serialization =
Force Text, Version Control = Visible Meta Files. Tạo commit đầu tiên "Empty URP 3D project".
Giải thích ngắn cho tôi 5 lệnh git tôi sẽ dùng hằng ngày.
```

### P0.5 — Kể lại để tôi kiểm tra

```text
Bước 0.5. Chưa viết code. Đọc xong tài liệu, hãy kể lại cho tôi bằng lời của bạn:
1. Luật một lượt theo đúng thứ tự §4, kể cả lúc bè quyết định đi theo dựa trên mực nước nào.
2. Luật bè (nổi/cạn, bè gặp bè) và luật cống (gạt lần 1, lần 2, gạt làm ngập chỗ đứng).
3. Hình 3D thể hiện "khô/ngập" và "bè nổi/cạn" thế nào (công thức mục 7.2–7.3), và vì sao không
   có trường hợp nhìn khô mà luật bảo ngập.
4. Những file nào chép nguyên, sửa nhỏ, viết mới.
5. Ba điều bạn thấy còn mơ hồ hoặc rủi ro trong kế hoạch, mỗi điều kèm câu hỏi cho tôi.
Tôi sẽ sửa chỗ bạn hiểu sai trước khi bắt đầu.
```

---

## Giai đoạn 1

> Bước 1.2 không cần prompt riêng: chép code xong mà Console có lỗi thì dùng **P-LOI** ở cuối file.

### P1.4 — Đọc hiểu lõi luật

```text
Bước 1.4. Không sửa code. Dẫn tôi đọc Assets/Scripts/Core theo thứ tự: TidePhase → GameAction →
LevelData/LevelParser → GameState → TideRules.Step → LevelSession/UndoStack/ActionLog → Solver.
Mỗi file: 3–5 câu nó làm gì, chỉ ra 1 đoạn code quan trọng nhất (kèm số dòng).
Sau đó lấy màn 04_hai_loi, lập bảng từng nhịp của lời giải D D R W R R R U U: vị trí Mây, mực nước
trước/sau, ô đích khô hay ngập. Dừng ở nhịp 4 và hỏi tôi: "nếu bỏ W thì sao?" — chờ tôi trả lời.
Cuối cùng đố tôi 5 câu trắc nghiệm về bè và cống (dựa trên test có sẵn trong RaftTests.cs và
GateTests.cs), hỏi từng câu một, chờ tôi trả lời rồi mới giải thích.
```

### P1.5 — Tôi tự viết test

```text
Bước 1.5. Đề xuất 3 tình huống luật CHƯA có test trong Assets/Tests/EditMode (kiểm tra kỹ trước khi
nói là chưa có), mỗi tình huống: màn dùng (ASCII nhỏ hoặc file có sẵn), chuỗi hành động, kết quả
mong đợi. Tôi chọn 1 và tự viết vào Assets/Tests/EditMode/MyFirstTests.cs. Đừng viết hộ; chỉ cho
tôi biết nên dùng helper nào có sẵn (TestLevels, LevelParser.Parse, LevelSession.Apply...).
Khi tôi dán code, hãy xem lại: đúng luật chưa, tên test có nói rõ ý chưa, có kiểm tra thừa/thiếu không.
```

---

## Giai đoạn 2

### P2.1 — BoardMetrics

```text
Bước 2.1. Tôi đã tạo Assets/Scripts/Game/BoardMetrics.cs từ template (dán khung trong
04_KHUNG_SCRIPT.md). Điền theo 01_CAU_TRUC_GAME.md mục 7.1–7.4:
- [Serializable] class giữ các số tinh chỉnh được: Base, Step, RaftThickness, RaftDraft, WallSteps
  (mặc định 0.2, 0.25, 0.18, 0.08, 5), với Gap = Step / 2.
- Hàm thuần: CellCenter(GridPos) → Vector3 (x, 0, -y); TopY(height); WallTopY(LevelData, GridPos) (cao B + WallSteps·S khi ô ngay sau, hàng y − 1, là tường hoặc ngoài lưới; ngược lại bằng TopY(4); NOTES.md bước 0.5);
  WaterY(waterLevel); RaftBottomY(tileHeight, waterLevel) (nổi: WaterY - RaftDraft; cạn: TopY);
  RaftDeckY(...); StandY(LevelData, GameState, GridPos) (mặt bè nếu có bè, ngược lại mặt ô);
  IsValid(out string reason) kiểm tra RaftDraft < Gap, RaftThickness > RaftDraft và Step > 0.
- Dùng TideRules.WaterLevelAt và TideRules.IsRaftFloating, không tự tính luật.
Để TÔI viết BoardMetricsTests (Assets/Tests/EditMode): bạn chỉ liệt kê các test nên có và một test
mẫu ngắn nhất làm ví dụ. Xem lại khi tôi viết xong.
```

### P2.3 — BoardStyle

```text
Bước 2.3. Tôi đã tạo Assets/Scripts/Game/BoardStyle.cs (template ScriptableObject). Điền:
CreateAssetMenu "Con Nuoc/Board Style"; BoardMetrics metrics; Material[] groundMaterials (5, theo
độ cao 0..4), wallMaterial; GameObject blockPrefab, waterCellPrefab, raftPrefab, leverPrefab,
lighthousePrefab, pearlPrefab, previewMarkerPrefab, routeMarkerPrefab, keyMarkerPrefab;
GameObject[] groundPrefabOverrides (tùy chọn, 5 ô, để sau này thay model riêng cho từng độ cao);
Color[] zoneColors (lấy đúng 4 màu của BoardPalette bản 2D) và ZoneColor(int); hàm
GroundMaterial(int height). OnValidate cảnh báo nếu metrics.IsValid sai hoặc thiếu prefab bắt buộc.
Sau đó đưa tôi các bước tạo asset và gán ô trong Inspector.
```

### P2.4 — BoardView + Sandbox

```text
Bước 2.4. Tôi đã tạo BoardView.cs, TileBlock.cs (Assets/Scripts/Game) và BoardSandbox.cs
(Assets/Scripts/Game/Dev), đều từ template MonoBehaviour, và đã dựng cây Board/Ground, Water,
Objects, Rafts, Player, Overlays trong scene Play.
Điền:
- TileBlock: GridPos Tile, gán lúc dựng; không cần Update.
- BoardView: [SerializeField] BoardStyle style, Transform groundRoot, objectsRoot.
  Build(LevelData): xóa khối cũ, sinh một blockPrefab mỗi ô (scale Y = TopY hoặc WallTopY(level, tile), material
  theo độ cao, layer Board, TileBlock.Tile), hải đăng tạm trên ô Goal.
  Level, Style, CenterOf(tile) (thế giới), TopOf(tile), WorldBounds (gồm khối cao nhất).
  ShowGates/ShowPreview/HidePreview/TryScreenToTile: tạo sẵn, để thân rỗng có TODO ghi bước sẽ làm.
- BoardSandbox (chỉ để thử, sẽ bỏ ở bước 6.3): [SerializeField] LevelDatabase database,
  string levelId, BoardView board; Start nạp màn theo id rồi board.Build.
Đưa danh sách ô Inspector tôi cần kéo. Phần tôi tự làm: thêm Gizmos vẽ khung WorldBounds trong
BoardView (OnDrawGizmosSelected); bạn chỉ gợi ý API.
```

### P2.5 — Camera và tinh chỉnh

```text
Bước 2.5. Tôi đã gắn CameraFitter.cs (template) lên Main Camera. Điền: camera trực giao, yaw 0,
[SerializeField, Range(45, 80)] float pitch = 60; [SerializeField] BoardView board;
[SerializeField] RectTransform boardArea (null = cả màn); Fit(): đặt góc xoay, chiếu 8 góc của
board.WorldBounds vào không gian camera, chọn orthographicSize và vị trí để vừa khung với lề
16 dp (ScreenInfo.DpToPixels), dùng ScreenInfo.SafeArea. Gọi lại khi kích thước màn đổi và khi
pitch đổi lúc đang Play (để tôi tinh chỉnh). Thêm property TilePixels (bề ngang một ô tính bằng
pixel) và TileDp.
Sau đó cho tôi một checklist tinh chỉnh pitch/Base/Step trong Device Simulator, và nhắc tôi ghi giá
trị chọn được vào NOTES.md.
```

---

## Giai đoạn 3

### P3.1 — WaterView

```text
Bước 3.1. Tôi đã tạo WaterView.cs (template), gắn vào Board/Water. Điền theo mục 7.5:
Build(LevelData): một nhóm cho nước chung + một nhóm mỗi vùng (theo LevelData.ZoneIndexAt), mỗi
ô không phải tường một waterCellPrefab làm con của nhóm; chiều cao hộp = mặt nước của nhóm.
Show(GameState, bool animate): mực của nhóm = TideRules.WaterLevelAt của một ô trong nhóm; nếu đổi
thì dịch trong RiseSeconds = 0.2 (ease in-out, Time.unscaledTime), không thì giữ; animate = false
thì nhảy ngay. FinishNow(), IsAnimating. Không cấp phát mỗi khung hình.
Phần tôi tự làm: chọn đường cong ease (bạn đưa 2 công thức để tôi thử).
```

### P3.2 — Sandbox: Chờ

```text
Bước 3.2. Mở rộng BoardSandbox: giữ một LevelSession; phím Space = Apply(GameAction.Wait) rồi
water.Show(state, animate: true); in ra Console mức nước chung và số nhịp sau mỗi lần. Dùng Input
System (Keyboard.current), không dùng Input Manager cũ. Cho tôi bảng mong đợi 6 nhịp của màn 01 để
tôi đối chiếu bằng mắt.
```

---

## Giai đoạn 4

### P4.1 — PlayerView

```text
Bước 4.1. Tôi đã tạo PlayerView.cs (template) trên Board/Player, model Mây tạm là con. Điền theo
hợp đồng mục 6: Place(GameState); AnimateMove(GameState from, GameState to) nhảy vòng cung trong
MoveSeconds 0.2 từ StandY cũ tới StandY mới; AnimateBump(GameState, Direction) nhích về hướng đó
rồi về trong 0.12; AnimateSwept(GameState home, GameState attempted) lao tới ô định đến, chìm tới
mặt nước ở đó, rồi về ô cũ trong 0.3; FinishNow(); IsAnimating. Tất cả bằng Update + Time.unscaledTime.
[SerializeField] float hopHeight và AnimationCurve để tôi tinh chỉnh.
Mở rộng BoardSandbox: mũi tên/WASD = Move, Z = Undo, R = Reset, gọi đúng view theo
StepResult.Outcome (giống GameController bản 2D nhưng tối giản). Phần tôi tự làm: chỉnh hopHeight và
đường cong cho vừa ý.
```

### P4.2 — RaftView

```text
Bước 4.2. Tôi đã tạo RaftView.cs (template) trên Board/Rafts. Điền: Build(LevelData) sinh
raftPrefab mỗi bè; Show(GameState, animate): vị trí ô từ state.Rafts, Y từ BoardMetrics.RaftBottomY
(nổi/cạn theo TideRules.IsRaftFloating), đi theo Mây 0.2 s khi đổi ô, đổi độ cao 0.25 s cùng nước;
khi nổi thì nhấp nhô biên độ nhỏ (tắt khi cạn); FinishNow(); IsAnimating. PlayerView.StandY phải
dùng mặt bè. Thêm vào Sandbox. Cho tôi danh sách nhịp ở màn 05 nơi bè đổi nổi ↔ cạn để tôi nhìn kiểm.
```

### P4.3 — Bè có đọc được không

```text
Bước 4.3. Tôi vừa chơi thử bè ở các màn 05, 07, 08. Kết quả: <tôi đoán đúng X/10; chỗ khó nhìn là ...>.
Ảnh chụp: <đường dẫn ảnh, nếu có>. Đề xuất tối đa 3 thay đổi hình (không đổi luật) để bè nổi/cạn và
"bè có chèo qua ô kia được không" rõ hơn, xếp theo hiệu quả/công sức. Tôi chọn rồi mới làm.
```

---

## Giai đoạn 5

### P5.1 — Chép HUD

```text
Bước 5.1. Tôi đã chép HudView, TideGaugeView, HoldButton, SafeAreaPanel, SettingsView từ bản 2D.
Sửa TideGaugeView.BindLevel sang BoardStyle (chỉ dùng ZoneColor). Rà các file này: còn tham chiếu nào
tới BoardPalette, TileArt, Sprite của bàn cờ, PlaySceneBuilder không? Liệt kê và sửa tối thiểu.
Không đổi hành vi.
```

### P5.2 — Bảng dựng Canvas

```text
Bước 5.2. Tôi sẽ dựng HUD bằng tay. Đọc HudView, TideGaugeView, SettingsView, HoldButton,
SafeAreaPanel (và UiBuilder.cs của bản 2D nếu tôi dán đường dẫn: <đường dẫn tới
ConNuoc/Assets/Editor/UiBuilder.cs>) rồi đưa tôi:
1. Cây GameObject đầy đủ của HUD, đúng tên.
2. Mỗi phần tử: component, anchor/pivot, kích thước (đơn vị tham chiếu 1080×1920), màu, chữ.
3. Danh sách ô Inspector của HudView/TideGaugeView/SettingsView và kéo phần tử nào vào.
Chia thành 3 đợt (thanh trên + thanh thủy triều; thanh dưới; các panel), chờ tôi làm xong đợt
này mới đưa đợt sau.
```

### P5.3 — Camera khớp BoardArea

```text
Bước 5.3. Nối CameraFitter với HudView.BoardArea, tính cả HudView.ReserveZoneStrips (dải vùng
khóa). Kiểm tra trên Device Simulator 16:9 và 20:9 có tai thỏ. Báo tôi TileDp của màn 04 và 12 ở
pitch hiện tại; nếu < 48 dp thì nói rõ màn nào và đề xuất (không tự sửa HUD).
```

---

## Giai đoạn 6

### P6.1 — GameController

```text
Bước 6.1. Tôi đã chép GameController.cs và dựng GameObject Game (GameController, TouchInputRouter,
EditorKeyboardInput) + EventSystem (InputSystemUIInputModule). Sửa GameController theo hợp đồng
mục 6 (PlayerView nhận GameState; BoardStyle thay BoardPalette); giữ nguyên luồng lượt, TurnQueue,
khung hình 60/30. BoardView.TryScreenToTile: Physics.Raycast từ camera, chỉ layer Board, đọc
TileBlock (GetComponentInParent). Thêm Haptics.Pulse() khi bị cuốn và khi thắng (§9).
HintDirector chưa có: tạm để field hints và các lời gọi tới nó được bảo vệ null, ghi TODO bước 6.2.
Đưa tôi danh sách ô Inspector cần kéo.
```

### P6.2 — Gợi ý, xem trước

```text
Bước 6.2. Tôi đã chép HintDirector.cs và tạo HintOverlayView.cs (template) trên Board/Overlays,
cùng 3 prefab dấu. Điền HintOverlayView: ShowRoute(route) đặt routeMarker ở mỗi ô, ShowKey(tile)
đặt keyMarker có nhịp sáng, Clear(); dấu nằm ở max(TopOf, mặt nước tại ô) + 0.01 và cập nhật khi
nước đổi. BoardView.ShowPreview/HidePreview dùng previewMarker tương tự. Bỏ các bảo vệ null tạm ở
6.1. Phần tôi tự làm: hiệu ứng nhịp sáng của keyMarker (bạn gợi ý công thức).
```

### P6.3 — Checklist chơi bằng chạm

```text
Bước 6.3. Tôi đã tắt BoardSandbox. Đưa tôi checklist chạy tay trong Device Simulator cho mọi ca
§13 "Nhập liệu và vòng đời" và các mục chạm/vuốt/giữ ở mục 2 của 01_CAU_TRUC_GAME.md, mỗi dòng:
thao tác → kết quả đúng. Hỏi tôi kết quả từng nhóm. Mục nào sai thì tìm nguyên nhân rồi đề xuất
sửa (chờ tôi đồng ý).
```

---

## Giai đoạn 7

### P7.1 — Cần gạt

```text
Bước 7.1. Tôi đã tạo Lever.prefab (trụ, tay gạt "Handle", khóa móc "Padlock" tắt sẵn) và
LeverView.cs (template) trên prefab. Điền LeverView: SetZoneColor(Color), SetLocked(bool locked,
bool animate) xoay Handle ±35° trong 0.2 s, bật Padlock. BoardView.Build đặt lever ở mỗi
LevelData.Gates (trên mặt ô); ShowGates(state) gọi SetLocked theo state.IsZoneLocked(zoneIndex).
```

### P7.2 — Viền vùng

```text
Bước 7.2. Tôi đã tạo ZoneBorderView.cs (template). Điền: với mỗi vùng, các thanh mảnh dọc cạnh
ngoài của vùng (cạnh giáp ô không thuộc vùng), màu vùng, alpha 0.35 khi mở / 1 khi khóa, nằm ở mặt
nước của vùng + 0.02 (bám theo WaterView.SurfaceYAt). BoardView sở hữu nó: Build gọi
ZoneBorderView.Build, ShowGates gọi ZoneBorderView.Show, để GameController không phải đổi. Kiểm tra
WaterView tách nhóm đúng ở màn 06, 10, 11. Cho tôi các nhịp ở màn 06 nơi nên thấy bậc nước.
```

---

## Giai đoạn 8

### P8.1 — Ngọc, hải đăng

```text
Bước 8.1. Tôi đã tạo Pearl.prefab, Lighthouse.prefab, PearlView.cs (template). Điền: PearlView xoay
chậm, Show(bool collected). BoardView đặt ngọc ở LevelData.Pearls (trên mặt ô; nếu ô ngập thì nổi
trên mặt nước), cập nhật theo state.PearlsCollected trong một hàm ShowPearls(state) mà GameController
gọi cùng chỗ với ShowGates. Hải đăng dùng lighthousePrefab.
```

### P8.2 — Hiệu ứng

```text
Bước 8.2. Đề xuất 3–5 hiệu ứng nhỏ không dùng package ngoài: gợn sóng khi bị cuốn, lóe sáng hải
đăng khi thắng, gợn quanh bè nổi, bụi nước khi Mây nhảy xuống ô ngập (nếu có thể xảy ra trong luật).
Mỗi cái: cách làm (ParticleSystem / mesh / shader), chi phí trên mobile. Tôi chọn rồi mới làm; tôi
sẽ tự chỉnh màu và thời gian trong Inspector.
```

---

## Giai đoạn 9

### P9.1 — LevelSelect

```text
Bước 9.1. Tôi đã chép LevelSelectView.cs và LevelCheckerWindow.cs. Sửa LevelCheckerWindow: thay
PlaySceneBuilder.ScenePath bằng hằng "Assets/Scenes/Play.unity". Sau đó đưa tôi cây GameObject của
scene LevelSelect (ScrollRect dọc, content, số ngọc, nút Cài đặt, Settings, hộp thoại thoát) với
anchor/kích thước và ô Inspector của LevelSelectView, chia 2 đợt, chờ tôi làm xong đợt 1.
```

---

## Giai đoạn 10

### P10 — Lưu giữa chừng

```text
Bước 10. CORE_MECHANICS §10: lưu levelId + log khi OnApplicationPause(true) / OnApplicationFocus(false),
phát lại khi mở lại. Trước khi code, hỏi tôi (mỗi câu kèm phương án bạn khuyên):
- Lời mời "Chơi tiếp?" hiện ở đâu và lúc nào; chọn "Không" thì sao.
- Khi nào xóa phiên đã lưu (thắng, về bản đồ, chọn màn khác...).
- Lưu phiên vào progress.json hay file riêng.
Ghi câu trả lời vào NOTES.md, rồi viết SessionSaver (tôi tạo file từ template) + test EditMode: log
phát lại → GameState giống hệt và độ sâu Undo bằng nhau, cả màn có bè và cống.
```

---

## Giai đoạn 11

### P11.1 — Test PlayMode

```text
Bước 11.1. Viết lại Assets/Tests/PlayMode/PlaySceneTests.cs cho scene 3D: mở scene "Play" bằng
SceneManager.LoadScene (đã có trong Build Profiles), dùng ProgressService.UsePath tới file tạm và
ScreenInfo.Override giả lập 1080×2400 @ 420 dpi có tai thỏ. Ca: lời giải 04 thắng ở nhịp 9; đi phải
2 lần bị cuốn và về chỗ cũ; màn 05 bè nổi thì đáy bè cao hơn mặt ô, cạn thì chạm mặt ô; chạm ô kề =
Move; chạm ô xa không tốn nhịp; bàn cờ nằm trong BoardArea; TileDp ≥ 48 với màn 04. Tham khảo test
bản 2D nếu tôi dán đường dẫn: <ConNuoc/Assets/Tests/PlayMode/PlaySceneTests.cs>. Tôi sẽ chạy và dán kết quả.
```

### P11.2 — HUD gọn cho màn cao

```text
Bước 11.2. Màn 11 và 12 cao 11 hàng; đo TileDp hiện tại trên 16:9 và 20:9. Đề xuất 2 phương án HUD
gọn (ví dụ gộp thanh trên vào thanh thủy triều, dải vùng thu nhỏ), kèm số dp ước tính mỗi phương án.
Tôi chọn rồi mới làm.
```

---

## Giai đoạn 12

### P12.1 — Hướng dẫn model 3D

```text
Bước 12.1. Viết docs/ART_GUIDE_3D.md (tiếng Việt) cho tôi tự làm model: kích thước khối mẫu từng độ
cao theo BoardStyle.metrics hiện tại (bảng số), đáy ở gốc tọa độ, mặt trên phẳng đúng độ cao, quy ước
xuất FBX từ Blender (Apply Transform, +Y up, scale 1, forward -Z), giới hạn tam giác/texture cho mobile,
bè/cần gạt/hải đăng/ngọc/Mây: kích thước và pivot, cách thay prefab trong BoardStyle và
groundPrefabOverrides. Thêm mẹo đọc độ cao ở 48 dp. Không tạo model hay ảnh.
```

### P12.2 — Shader nước (tùy chọn)

```text
Bước 12.2. Hướng dẫn tôi tự làm shader nước bằng Shader Graph (URP): màu theo độ sâu (dùng Scene
Depth), vệt bọt nơi nước chạm thành khối, gợn nhẹ theo thời gian. Từng node một, tôi làm theo; bạn
không tạo file shader. Lưu ý chi phí trên mobile.
```

---

## Giai đoạn 13

### P13 — Android

```text
Bước 13. Chạy lại thiết lập Android (Tools > Con Nuoc > Apply Android Settings), kiểm tra: portrait,
IL2CPP, ARM64, target API 36, không quyền (kể cả INTERNET), URP asset cho mobile (1 cascade bóng,
khoảng cách bóng vừa bàn cờ, MSAA 2x, HDR tắt nếu không cần). Hướng dẫn tôi build APK development và
cài qua USB (bật USB debugging, Build And Run), rồi checklist thử trên máy: chạm, rung, Back, tắt màn
hình giữa chừng, khung hình. Package name vẫn là tạm: hỏi tôi trước khi chốt.
```

---

## Prompt dùng bất cứ lúc nào

### P-LOI — Lỗi biên dịch

```text
Unity báo lỗi biên dịch (dán nguyên văn, kể cả đường dẫn và số dòng):
<lỗi>
Tìm nguyên nhân, giải thích ngắn vì sao lỗi, sửa tối thiểu. Nếu do tôi chép thiếu file, nói rõ file nào
và từ đâu.
```

### P-TEST — Test đỏ

```text
Test bị đỏ:
<tên test + thông báo lỗi + stack trace>
Trước khi sửa: nói cho tôi đây là lỗi ở code, ở test, hay test đang bắt đúng một hành vi sai. Không
được sửa test cho xanh nếu luật nói khác. Không sửa Core trừ khi tôi đồng ý.
```

### P-REVIEW — Xem code tôi viết

```text
Tôi vừa viết <file / hàm>. Xem lại như một người hướng dẫn: đúng luật/hợp đồng chưa, đặt tên, độ dài
hàm, cấp phát mỗi khung hình, trường hợp biên. Đừng sửa thẳng; liệt kê góp ý theo mức quan trọng,
tôi sẽ tự sửa.
```

### P-GIAITHICH — Giải thích một file

```text
Giải thích <file> cho tôi: nó làm gì trong vòng lặp lượt, ai gọi nó, nó gọi ai, 3 dòng quan trọng
nhất, và một thay đổi nhỏ tôi có thể tự thử để hiểu nó (kèm kết quả mong đợi).
```

### P-INSPECTOR — Tôi bị lạc trong Editor

```text
Tôi đang ở bước <số>, làm tới "<việc>" thì không biết làm tiếp. Đây là những gì tôi thấy: <mô tả /
ảnh chụp>. Hướng dẫn từng cú bấm, ngắn.
```

### P-LUAT — Muốn đổi hoặc thêm luật

```text
Tôi muốn đổi luật: <mô tả>. Đừng code ngay. (1) Chỉ ra mục nào trong CORE_MECHANICS.md và mục 2 của
01_CAU_TRUC_GAME.md bị ảnh hưởng, (2) test nào sẽ phải đổi, (3) màn nào có thể hỏng (chạy Level Checker
trong đầu: màn nào dùng cơ chế này), (4) đề xuất câu chữ mới cho CORE_MECHANICS.md. Tôi duyệt câu chữ
trước, rồi mới sửa tài liệu → test → code theo đúng thứ tự đó.
```

### P-MAN — Thiết kế màn mới

```text
Tôi muốn một màn mới: <ý tưởng / cơ chế / độ khó / par mong muốn>. Đưa tôi bản nháp lưới (tối đa 7×11)
theo định dạng §12 và giải thích ý đồ. Tôi sẽ tạo file bằng Level Checker > "Tạo màn mới", dán vào,
chạy Level Checker và báo par, lời giải. Rồi ta chỉnh cùng nhau: mục tiêu là mọi vật thể đều cần thiết
và ít bước "chờ thừa".
```

### P-HETPHIEN — Kết thúc phiên

```text
Kết thúc phiên. Tóm tắt cho tôi: bước đã xong, việc còn dở (nếu có), quyết định mới đã ghi vào
NOTES.md chưa, và đề xuất câu commit. Viết thêm 3 dòng "Bắt đầu phiên sau từ đây" vào cuối NOTES.md.
```
