# 04 — Quy ước script và khung cho từng script mới

## 1. Template của dự án

Thư mục [`ScriptTemplates/`](ScriptTemplates) chứa 3 template ghi đè template gốc của Unity 6, **giữ nguyên
cấu trúc gốc** (`using UnityEngine;`, class, `Start`, `Update` và comment gốc), chỉ thêm các mục chia phần.
Chép vào `Assets/ScriptTemplates/` của project mới rồi khởi động lại Unity.

| Menu trong Unity | Template | Dùng cho |
|---|---|---|
| Create → Scripting → **MonoBehaviour Script** | `1-Scripting__MonoBehaviour Script-…` | Component gắn lên GameObject (view, controller, input) |
| Create → Scripting → **ScriptableObject Script** | `2-Scripting__ScriptableObject Script-…` | Asset dữ liệu (`BoardStyle`, `LevelDatabase`) |
| Create → Scripting → **Empty C# Script** | `3-Scripting__Empty C# Script-…` | Class thường, class `static`, dữ liệu `[Serializable]` (`BoardMetrics`) |
| Create → Testing → **C# Test Script** | template gốc của Unity | Test EditMode/PlayMode |

Nhờ **Root Namespace** trong asmdef, file tạo trong `Assets/Scripts/Game` tự nằm trong `namespace ConNuoc.Game`.

## 2. Thứ tự các phần trong một MonoBehaviour

```
using …                         // System, ConNuoc.Core, ConNuoc.Input, UnityEngine…
/// <summary>                   // một câu: file này làm gì trong vòng lặp lượt
public class X : MonoBehaviour
    const …                     // thời gian hoạt ảnh, ngưỡng (đặt tên có đơn vị: MoveSeconds, MarginDp)
    // ---- Inspector ----       // [SerializeField] private, không dùng field public
    // ---- Events ----          // public event Action…
    // ---- State ----           // field private, property chỉ-đọc (IsAnimating, Level…)
    Awake / OnEnable / Start / Update / LateUpdate / OnDisable / OnDestroy
    OnApplicationPause / OnApplicationFocus / OnValidate / OnDrawGizmosSelected
    // ---- Public API ----      // đúng hợp đồng mục 6 của 01_CAU_TRUC_GAME.md
    // ---- Helpers ----         // private
```

Thêm hoặc bớt hàm Unity cho đúng vai trò:

| Hàm | Khi nào giữ / thêm |
|---|---|
| `Awake` | lấy component **của chính mình** (`GetComponent<Camera>()`) |
| `OnEnable` / `OnDisable` | luôn đi **thành cặp**: đăng ký / hủy đăng ký event |
| `Start` | việc cần object khác đã `Awake` xong (nạp màn đầu tiên) |
| `Update` | chỉ khi thật sự có việc mỗi khung hình (hoạt ảnh, đọc phím). **Xóa nếu rỗng**: Update rỗng vẫn tốn một lần gọi mỗi khung hình. |
| `LateUpdate` | việc phải chạy sau khi mọi thứ đã di chuyển (dấu bám theo mặt nước) |
| `OnApplicationPause` / `OnApplicationFocus` | chỉ `SessionSaver` |
| `OnValidate` | kiểm tra giá trị nhập trong Inspector (ScriptableObject, số tinh chỉnh) |
| `OnDrawGizmosSelected` | vẽ hỗ trợ trong Scene view (khung bàn cờ) |

Quy tắc chung:
- View **không tự tính luật**: hỏi `TideRules.WaterLevelAt / IsDry / IsRaftFloating`, đọc `GameState`.
- Hoạt ảnh dùng `Time.unscaledTime`, không dùng coroutine (để `FinishNow()` dừng được ngay).
- Không cấp phát trong `Update` (không `new List`, không LINQ, không nối chuỗi).
- Không `FindObjectOfType` / `GameObject.Find`: mọi tham chiếu kéo trong Inspector.
- Hàm ngắn; tên theo thuật ngữ game.

## 3. Khung từng script mới

Mỗi khung **biên dịch được ngay** ở bước của nó (thân hàm trả giá trị mặc định, có `TODO <bước>`),
miễn là các script nó nhắc tới đã có: tạo file theo đúng thứ tự trong lộ trình. Bạn tạo file bằng
menu Create, xóa nội dung template, dán khung, rồi dán prompt của bước để Claude điền
(hoặc tự điền phần được giao).

### 3.1 `BoardMetrics` (Empty C# Script, `Assets/Scripts/Game`) — bước 2.1

```csharp
using System;
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Every number of the 3D board (01_CAU_TRUC_GAME.md §7). Pure maths on LevelData/GameState,
    /// no scene access, so EditMode tests can lock the "looks flooded ⇔ is flooded" contract.
    /// </summary>
    [Serializable]
    public class BoardMetrics
    {
        // ---- Tunable (shown inside BoardStyle) ----
        [Tooltip("B: top of a height-0 tile.")] public float baseHeight = 0.2f;
        [Tooltip("S: one height level.")] public float step = 0.25f;
        [Tooltip("A wall with nothing behind it to hide (row y-1 is wall or outside) stands this many steps above B; other walls match rock.")] public int wallSteps = 5;
        public float raftThickness = 0.18f;
        [Tooltip("How deep a floating raft sits in the water.")] public float raftDraft = 0.08f;

        /// <summary>G: the water surface sits half a step above a tile of the same level.</summary>
        public float Gap => step / 2f;

        // ---- Positions (board space: tile (x, y) → (x, 0, -y)) ----
        public Vector3 CellCenter(GridPos tile) => default;                         // TODO 2.1
        public float TopY(int height) => 0f;                                        // TODO 2.1 (ground 0..4; walls use WallTopY)
        public float WallTopY(LevelData level, GridPos tile) => 0f;                 // TODO 2.1 (tall if row y-1 is wall/outside, else TopY(4))
        public float WaterY(int waterLevel) => 0f;                                  // TODO 2.1
        public float RaftBottomY(int tileHeight, int waterLevel) => 0f;             // TODO 2.1 (floating vs grounded)
        public float RaftDeckY(int tileHeight, int waterLevel) => 0f;               // TODO 2.1
        public float StandY(LevelData level, GameState state, GridPos tile) => 0f;  // TODO 2.1 (raft deck or tile top)

        // ---- Checks ----
        public bool IsValid(out string reason)
        {
            reason = null; // TODO 2.1: raftThickness > Gap, step > 0, raftDraft < raftThickness
            return true;
        }
    }
}
```

### 3.2 `BoardMetricsTests` (C# Test Script, `Assets/Tests/EditMode`) — bước 2.1, **bạn viết**

```csharp
using ConNuoc.Game;
using NUnit.Framework;

namespace ConNuoc.Tests
{
    public class BoardMetricsTests
    {
        readonly BoardMetrics metrics = new BoardMetrics();

        [Test]
        public void TileLooksFlooded_ExactlyWhenHeightIsAtMostWater()
        {
            // TODO (bạn): với mọi h 0..4 và w 0..3:
            //   bool looksFlooded = metrics.TopY(h) < metrics.WaterY(w);
            //   Assert.AreEqual(h <= w, looksFlooded, $"h{h} w{w}");
        }

        [Test]
        public void GroundedRaftOnJustFloodedTile_DeckStaysAboveWater()
        {
            // TODO (bạn): ô cao h, nước w = h (ô vừa ngập, bè mắc cạn) → RaftDeckY > WaterY
        }

        [Test]
        public void FloatingRaft_HasWaterUnderIt()
        {
            // TODO (bạn): nước w = h + 1 (bè nổi) → RaftBottomY > TopY(h)
        }

        [Test]
        public void DefaultMetrics_AreValid() => Assert.IsTrue(metrics.IsValid(out var reason), reason);
    }
}
```

### 3.3 `BoardStyle` (ScriptableObject Script, `Assets/Scripts/Game`) — bước 2.3

```csharp
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// The look of the board: materials per height, prefabs, zone colours and the tunable metrics.
    /// Swap art here; code never changes for new art.
    /// </summary>
    [CreateAssetMenu(fileName = "BoardStyle", menuName = "Con Nuoc/Board Style")]
    public class BoardStyle : ScriptableObject
    {
        // ---- Data (edited in the Inspector) ----
        public BoardMetrics metrics = new BoardMetrics();

        [Header("Ground")]
        public Material[] groundMaterials = new Material[5]; // height 0..4 (4 = rock, S, H)
        public Material wallMaterial;
        public GameObject blockPrefab;
        [Tooltip("Optional: own model per height 0..4; empty = blockPrefab + material.")]
        public GameObject[] groundPrefabOverrides = new GameObject[5];

        [Header("Water and objects")]
        public GameObject waterCellPrefab;
        public GameObject raftPrefab;
        public GameObject leverPrefab;
        public GameObject lighthousePrefab;
        public GameObject pearlPrefab;

        [Header("Markers")]
        public GameObject previewMarkerPrefab;
        public GameObject routeMarkerPrefab;
        public GameObject keyMarkerPrefab;

        [Header("Zones (order of the level file)")]
        public Color[] zoneColors =
        {
            new Color(1.00f, 0.62f, 0.11f), // A orange
            new Color(0.88f, 0.34f, 0.99f), // B magenta
            new Color(0.18f, 0.90f, 0.84f), // C cyan
            new Color(0.72f, 0.95f, 0.36f), // D lime
        };

        // ---- Lookups ----
        public Color ZoneColor(int zoneIndex) => zoneColors[zoneIndex % zoneColors.Length];
        public Material GroundMaterial(int height) => null; // TODO 2.3

        // OnValidate is called in the Editor when the asset is loaded or a value changes in the Inspector
        void OnValidate()
        {
            // TODO 2.3: warn when metrics.IsValid fails or a required prefab is missing
        }
    }
}
```

### 3.4 `TileBlock` (MonoBehaviour Script) — bước 2.4

```csharp
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>On every ground block, so a raycast from a touch knows which tile it hit.</summary>
    public class TileBlock : MonoBehaviour
    {
        // ---- State ----
        public GridPos Tile { get; private set; }

        // Start / Update removed: a block only stores its tile.

        // ---- Public API ----
        public void Init(GridPos tile)
        {
            // TODO 2.4
        }
    }
}
```

### 3.5 `BoardView` (MonoBehaviour Script) — bước 2.4, 6.1, 6.2, 7.1, 8.1

```csharp
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Builds the 3D ground of a level (blocks, walls, lighthouse, levers, pearls) and answers
    /// "which tile is under this screen point". Never decides rules.
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        // ---- Inspector ----
        [SerializeField] BoardStyle style;
        [SerializeField] Transform groundRoot;
        [SerializeField] Transform objectsRoot;
        [SerializeField] LayerMask boardLayer;

        // ---- State ----
        public LevelData Level { get; private set; }
        public BoardStyle Style => style;
        public BoardMetrics Metrics => style.metrics;

        // Start / Update removed: the board only changes when GameController calls Build / Show*.

        void OnDrawGizmosSelected()
        {
            // TODO 2.4 (bạn): draw WorldBounds with Gizmos.DrawWireCube
        }

        // ---- Public API ----
        public void Build(LevelData level)
        {
            Level = level;
            // TODO 2.4: clear old blocks, one block per tile (height, material, layer, TileBlock), lighthouse
        }

        public Vector3 CenterOf(GridPos tile) => default;   // TODO 2.4 (world space)
        public Vector3 TopOf(GridPos tile) => default;      // TODO 2.4 (centre of the top face)
        public Bounds WorldBounds => default;               // TODO 2.4 (includes the tallest block)

        public bool TryScreenToTile(Vector2 screenPosition, Camera camera, out GridPos tile)
        {
            tile = default; // TODO 6.1: Physics.Raycast on boardLayer → TileBlock
            return false;
        }

        public void ShowGates(GameState state) { }   // TODO 7.1
        public void ShowPearls(GameState state) { }  // TODO 8.1
        public void ShowPreview(GridPos tile) { }    // TODO 6.2
        public void HidePreview() { }                // TODO 6.2

        // ---- Helpers ----
    }
}
```

### 3.6 `WaterView` (MonoBehaviour Script) — bước 3.1

```csharp
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// One body of water for the shared tide plus one per zone; each rises or falls to its level
    /// in RiseSeconds. Tiles under the surface read as flooded (BoardMetrics).
    /// </summary>
    public class WaterView : MonoBehaviour
    {
        public const float RiseSeconds = 0.2f; // = PlayerView.MoveSeconds (NOTES 3D remake, step 0.5)

        // ---- Inspector ----
        [SerializeField] BoardView board;

        // ---- State ----
        public bool IsAnimating { get; private set; }

        // Update is called once per frame
        void Update()
        {
            if (!IsAnimating) return;
            // TODO 3.1: move each body's surface toward its target
        }

        // ---- Public API ----
        public void Build(LevelData level) { }                 // TODO 3.1
        public void Show(GameState state, bool animate) { }    // TODO 3.1
        public void FinishNow() { IsAnimating = false; }       // TODO 3.1: snap every body to its target

        /// <summary>Surface height at a tile right now (also mid-animation), for markers and borders.</summary>
        public float SurfaceYAt(GridPos tile) => 0f;           // TODO 3.1

        // ---- Helpers ----
    }
}
```

### 3.7 `CameraFitter` (MonoBehaviour Script, trên Main Camera) — bước 2.5, 5.3

```csharp
using ConNuoc.Input;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Tilted orthographic camera (yaw 0, so a swipe up is "up the grid") that fits the whole board,
    /// tallest block included, into the HUD's board area with a 16 dp margin.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFitter : MonoBehaviour
    {
        public const float MarginDp = 16f;

        // ---- Inspector ----
        [SerializeField, Range(45f, 80f)] float pitch = 60f;
        [SerializeField] BoardView board;
        [Tooltip("Empty = whole safe area.")]
        [SerializeField] RectTransform boardArea;

        // ---- State ----
        Camera cam;
        public float TilePixels { get; private set; }
        public float TileDp => 0f; // TODO 2.5

        void Awake() => cam = GetComponent<Camera>();

        // Update is called once per frame
        void Update()
        {
            // TODO 2.5: Fit() again when the screen size, safe area or pitch changed
        }

        // ---- Public API ----
        public void Fit()
        {
            // TODO 2.5: rotation, project the 8 corners of board.WorldBounds, orthographicSize, position
        }

        // ---- Helpers ----
    }
}
```

### 3.8 `PlayerView` (MonoBehaviour Script) — bước 4.1

```csharp
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>Mây: stands on the tile top or the raft deck; hops, bumps and gets swept.</summary>
    public class PlayerView : MonoBehaviour
    {
        public const float MoveSeconds = 0.2f;
        public const float SweptSeconds = 0.3f;
        public const float BumpSeconds = 0.12f;

        // ---- Inspector ----
        [SerializeField] BoardView board;
        [SerializeField] float hopHeight = 0.3f;
        [SerializeField] AnimationCurve hopCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        // ---- State ----
        public bool IsAnimating { get; private set; }

        // Update is called once per frame
        void Update()
        {
            if (!IsAnimating) return;
            // TODO 4.1: advance the current motion (move / bump / swept)
        }

        // ---- Public API ----
        public void Place(GameState state) { }                                  // TODO 4.1
        public void AnimateMove(GameState from, GameState to) { }               // TODO 4.1
        public void AnimateBump(GameState state, Direction direction) { }       // TODO 4.1
        public void AnimateSwept(GameState home, GameState attempted) { }       // TODO 4.1
        public void FinishNow() { IsAnimating = false; }                        // TODO 4.1: snap to the end pose

        // ---- Helpers ----
    }
}
```

### 3.9 `RaftView` (MonoBehaviour Script) — bước 4.2

```csharp
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Rafts: a floating raft has water under it and bobs; a grounded raft rests on the tile top.
    /// Floating/grounded always comes from TideRules.IsRaftFloating.
    /// </summary>
    public class RaftView : MonoBehaviour
    {
        // ---- Inspector ----
        [SerializeField] BoardView board;
        [SerializeField] float bobAmplitude = 0.02f;
        [SerializeField] float bobSeconds = 1.6f;

        // ---- State ----
        public bool IsAnimating { get; private set; }

        // Update is called once per frame
        void Update()
        {
            // TODO 4.2: follow / rise animation, then bob the floating rafts
        }

        // ---- Public API ----
        public void Build(LevelData level) { }                 // TODO 4.2
        public void Show(GameState state, bool animate) { }    // TODO 4.2
        public void FinishNow() { IsAnimating = false; }       // TODO 4.2

        // ---- Helpers ----
    }
}
```

### 3.10 `LeverView` (MonoBehaviour Script, trên `Lever.prefab`) — bước 7.1

```csharp
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>One lever: tinted in its zone colour; handle thrown and padlock shown while the zone is locked.</summary>
    public class LeverView : MonoBehaviour
    {
        public const float ThrowSeconds = 0.2f;
        public const float ThrowDegrees = 35f;

        // ---- Inspector ----
        [SerializeField] Transform handle;
        [SerializeField] GameObject padlock;
        [SerializeField] Renderer[] tinted;

        // ---- State ----
        bool locked;

        // Update is called once per frame
        void Update()
        {
            // TODO 7.1: rotate the handle toward its target angle
        }

        // ---- Public API ----
        public void SetZoneColor(Color color) { }               // TODO 7.1
        public void SetLocked(bool isLocked, bool animate) { }  // TODO 7.1

        // ---- Helpers ----
    }
}
```

### 3.11 `ZoneBorderView` (MonoBehaviour Script, trên `Board/Objects`) — bước 7.2

```csharp
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>Thin bars along each zone's outer edges, at the zone's water surface; faint when open, solid when locked.</summary>
    public class ZoneBorderView : MonoBehaviour
    {
        public const float OpenAlpha = 0.35f;

        // ---- Inspector ----
        [SerializeField] BoardView board;
        [SerializeField] WaterView water;
        [SerializeField] GameObject barPrefab;

        // LateUpdate runs after WaterView moved the surface this frame
        void LateUpdate()
        {
            // TODO 7.2: keep the bars on the zone's surface while the water moves
        }

        // ---- Public API ----
        public void Build(LevelData level) { }      // TODO 7.2
        public void Show(GameState state) { }       // TODO 7.2

        // ---- Helpers ----
    }
}
```

### 3.12 `PearlView` (MonoBehaviour Script, trên `Pearl.prefab`) — bước 8.1

```csharp
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>One pearl: spins slowly, hidden once collected (Undo shows it again).</summary>
    public class PearlView : MonoBehaviour
    {
        // ---- Inspector ----
        [SerializeField] float spinDegreesPerSecond = 45f;

        // Update is called once per frame
        void Update()
        {
            // TODO 8.1: spin
        }

        // ---- Public API ----
        public void Show(bool collected) { }   // TODO 8.1
    }
}
```

### 3.13 `HintOverlayView` (MonoBehaviour Script, trên `Board/Overlays`) — bước 6.2

```csharp
using System.Collections.Generic;
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>Hint tier 1 (route markers) and tier 2 (pulsing ring on the key tile), resting on ground or water.</summary>
    public class HintOverlayView : MonoBehaviour
    {
        // ---- Inspector ----
        [SerializeField] BoardView board;
        [SerializeField] WaterView water;

        // LateUpdate runs after the water moved this frame
        void LateUpdate()
        {
            // TODO 6.2: follow the surface, pulse the key marker
        }

        // ---- Public API ----
        public void ShowRoute(IReadOnlyList<GridPos> route) { }  // TODO 6.2
        public void ShowKey(GridPos tile) { }                    // TODO 6.2
        public void Clear() { }                                  // TODO 6.2

        // ---- Helpers ----
    }
}
```

### 3.14 `BoardSandbox` (MonoBehaviour Script, `Assets/Scripts/Game/Dev`) — bước 2.4 → 4.2, bỏ ở 6.3

```csharp
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Dev only: loads one level and drives the 3D views with the keyboard before GameController
    /// and the HUD exist. Disabled at step 6.3.
    /// </summary>
    public class BoardSandbox : MonoBehaviour
    {
        // ---- Inspector ----
        [SerializeField] LevelDatabase database;
        [SerializeField] string levelId = "04_hai_loi";
        [SerializeField] BoardView board;
        // Bỏ dấu // khi file đó đã tồn tại (nếu bỏ sớm sẽ lỗi biên dịch):
        // [SerializeField] WaterView water;     // bước 3.2
        // [SerializeField] PlayerView player;   // bước 4.1
        // [SerializeField] RaftView rafts;      // bước 4.2

        // ---- State ----
        LevelSession session;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            // TODO 2.4: load levelId, build the board
        }

        // Update is called once per frame
        void Update()
        {
            // TODO 3.2 / 4.1: Space = Wait, arrows/WASD = Move, Z = Undo, R = Reset
        }

        // ---- Helpers ----
    }
}
```

### 3.15 `SessionSaver` (MonoBehaviour Script, trên `Game`) — bước 10

```csharp
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// §10: when the app is paused or loses focus, saves the level id + action log; on the next launch
    /// offers to resume by replaying the log. Details decided at step 10 (see NOTES.md).
    /// </summary>
    public class SessionSaver : MonoBehaviour
    {
        // ---- Inspector ----
        [SerializeField] GameController game;

        // OnApplicationPause is called when the app goes to the background (true) or comes back (false)
        void OnApplicationPause(bool paused)
        {
            // TODO 10
        }

        // OnApplicationFocus is called when the app loses (false) or gains (true) focus
        void OnApplicationFocus(bool focused)
        {
            // TODO 10
        }

        // ---- Public API ----
        // TODO 10: Save, TryLoad, Clear (after the owner's decisions)

        // ---- Helpers ----
    }
}
```

## 4. File chép từ bản 2D

File chép sang (Core, Input, `GameController`, `HudView`…) **giữ nguyên cấu trúc cũ**, không cần đổi về
template: chúng đã được test. Khi cần sửa một file chép, chỉ sửa đúng chỗ cần. Nếu muốn sắp xếp lại
cho giống template, làm thành một bước riêng, chạy lại toàn bộ test trước và sau khi sắp xếp.
