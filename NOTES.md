## 3D remake (bắt đầu 2026-11-12)

### Step 0.5: owner decisions (2026-11-12)

- **Occlusion and wall/rock heights.** At the default pitch 60° an ortho camera hides `ΔY · cot(pitch)`
  of the tile behind a taller block (h4 rock in front of h0: 58 %; a 1.45 wall in front of h0: 72 %).
  Owner decision: wall and rock *visual* heights may vary with their position on the board — tallest
  in the back row (nothing behind them to hide), just tall enough in the front rows so they do not hide
  the water level behind them. Camera pitch stays tunable for the whole project, not fixed at step 2.5.
  Rules are unchanged: walls and rock still never flood and are never walkable / always dry.
  Formula (confirmed by the owner, 2026-11-12), implemented in `BoardMetrics` at step 2.1:
  - Rock h4 (and `S`, `H`) stays at `TopY(4) = B + 4S` (1.20) everywhere: lower would sit too close
    to the highest water surface (1.075) and look like h3; higher would look like a wall.
  - A wall is tall, `B + wallSteps·S` (1.45), when the tile right behind it (row `y − 1`) is a wall
    or outside the grid: there is nothing behind it to hide (the whole back row, inner wall runs).
  - Any other wall is `TopY(4)` (1.20), told apart from rock by its dark material. That is the
    lowest top that still stands G above the highest water, so it reads as "never floods".
  - So `WallTopY` becomes `WallTopY(LevelData, GridPos)` instead of a fixed number.
  - Rock in front of a low tile still hides part of it (h4 before h0: 58 % at 60°, 36 % at 70°);
    only the pitch can reduce that.
- **Water rise time = 0.2 s** (was 0.25 s): `WaterView.RiseSeconds = 0.2`, the same as the turn
  animation (`PlayerView.MoveSeconds`). The 2D `GameController` ends a turn after `MoveSeconds`, so
  the water now reaches its level exactly when the next queued turn starts; Mây on a raft never
  floats off the deck at the end of a turn.
- **Swept turn shows the water too** (option a): during the 0.3 s swept animation the water bodies
  move to the levels of `StepResult.Attempted`, then back to `Previous`, alongside Mây sinking to that
  surface and being pushed home, so the player sees *why* the move failed. View only; no rule change.
- **Git without LFS** (owner, 2026-11-12, as in prompt P0.2): `.gitattributes` comes from the Unity
  template but every `lfs` rule was turned into `binary` (no diff, no merge, no line-ending change)
  and the macro removed; the repo's LFS hooks and local LFS config were removed with
  `git lfs uninstall --local`. Global git-lfs on the machine is untouched. Revisit only if binary art
  makes the repo too large (then LFS needs a remote that supports it).

### Stage 1: rules core carried over (2026-11-12)

- Asmdefs made in the Editor reference by GUID ("Use GUIDs" on); checked that each GUID is the right
  assembly. Their Root Namespace was empty and was set to `ConNuoc.Core / .Input / .Game` so the script
  templates wrap new files in the right namespace. Test asmdefs copied from 2D (reference by name).
- Copied unchanged from the 2D project, with `.meta` (GUIDs kept): all of `Scripts/Core` and
  `Scripts/Input`; from `Scripts/Game` only `TurnQueue, HintTracker, Progress, LevelDatabase, Haptics,
  PlaytestOptions`; `Editor/ProjectSetup, AndroidBuilder, LevelDatabaseTools`; all EditMode tests;
  levels 01, 04–12. `13_man_moi.txt` (unfinished draft) was left out. None of these reference a 2D view.
- **Refresh Level List creates the database**: in 2D, `Assets/Data/LevelDatabase.asset` was made by
  `PlaySceneBuilder` and the menu only refreshed an existing asset, so in 3D the menu did nothing.
  `LevelDatabaseTools.RefreshMenu` now creates the asset when it is missing, then fills it.
- **Working mode changed** (owner, 2026-11-12): Claude now creates and writes every code file (scripts,
  tests, asmdef edits) itself; the owner only does Editor work (scenes, GameObjects, prefabs, materials,
  layers, Inspector references, running Test Runner). This replaces "the owner creates scripts from the
  template" in P0 / 02_LO_TRINH; new scripts still follow the template layout of 04_KHUNG_SCRIPT.md.

### Step 2.1: BoardMetrics

- `BoardMetrics` adds `BlockTopY(level, tile)` (wall → `WallTopY`, else `TopY(height)`) so BoardView
  and the camera bounds never pass the wall height −1 into `TopY`.
- `IsValid` also requires `wallSteps >= 4` (a tall wall is never lower than rock) and `raftDraft >= 0`.
- The owner no longer writes tests either (2026-11-12): Claude wrote `BoardMetricsTests` (flooded ⇔
  `h ≤ w`, surface ≥ G from every top, grounded raft deck above water, floating raft has water under it,
  thin-raft numbers reported invalid, level 04 wall heights, StandY on tile / raft).

### Steps 2.3–2.5: BoardStyle, BoardView, Sandbox, CameraFitter

- `BoardStyle.GroundPrefab(h)` returns the per-height override or `blockPrefab`; an override model keeps
  its own size and materials, the default block is scaled to `BlockTopY` and painted.
- `BoardView` sets every block to the `boardLayer` layer when the mask holds exactly one layer, and adds
  a `TileBlock` if the prefab has none. Until `Lighthouse.prefab` exists (8.1) the goal gets a white
  cylinder without collider. `WorldBounds` is cached at `Build`.
- `BoardSandbox` has a context-menu **Rebuild** (reload `levelId`, re-read BoardStyle numbers) for
  tuning in Play Mode, because `Build` only runs at Start.
- `CameraFitter` (done with 2.4 so the board is visible right away): pitch from the Inspector, yaw 0;
  re-fits when screen size, safe area, pitch or board bounds change; fits the whole safe area minus
  16 dp until the HUD's BoardArea exists (5.3). Camera sits 10 units in front of the nearest corner.
- Light direction: 01_CAU_TRUC_GAME §7.6 says "from front-left", 02_LO_TRINH 2.5 says rotation
  (50, −30, 0), which lights from front-right. Suggested (50, 30, 0) to match §7.6; the owner used it.
- **Camera pitch = 66.5°** (owner, tuned in Play Mode on 2026-11-12; default in `CameraFitter` and the
  Play scene). At 66.5° a block 1 unit taller than the tile behind hides `cot(66.5°) ≈ 43 %` of it
  (h4 rock before h0), a 1.45 wall before h0 ≈ 54 % (only back-row walls are that tall, and nothing is
  behind them); on screen a tile is `sin(66.5°) ≈ 0.92` as tall as it is wide.
  Base 0.2 / Step 0.25 kept. Stays tunable for the rest of the project.
- Default materials: h0 `3B2E22`, h1 `7A6445`, h2 `C9AE73`, h3 `A6D86A`, h4 `E0E0E0`, wall `1E1E24`,
  raft `E3B341`, water `2F7FD0` (transparent). Light rotation (50, 30, 0), soft shadows.
- EditMode: 277/277 green (266 carried over + 11 BoardMetricsTests).

### Stage 3: water

- `WaterView`: body 0 = shared tide, body `z + 1` = zone `z` (file order); one `WaterCell` per non-wall
  tile, scaled from Y = 0 to the body's surface. Each body's level comes from
  `TideRules.WaterLevelAt` on one of its tiles (the view never works out locks itself). Rise/fall is a
  SmoothStep over `RiseSeconds = 0.2` in unscaled time; `Show` restarts from the current height, so a
  new turn mid-animation never jumps. `SurfaceYAt` on a wall returns the wall top.
- **Ground blocks touch (width 1)** — owner, 2026-11-12: the 0.98 gaps showed water between blocks.
  Water cells are 1.002 wide instead (`WaterView.CellWidth`), so a cell's sides never lie in the plane
  of the block inside it (that caused z-fighting); the 0.001 overlap between neighbouring cells is far
  below a pixel.
- **Decorative wall ring** (owner, 2026-11-12): every level is surrounded by `BoardStyle.ringTiles`
  (default 1) rows of wall blocks *outside* the grid, so levels without a `#` border (e.g. 12) still sit
  in rock. View only: no collider, no TileBlock, not part of `LevelData`, not in `WorldBounds`, so the
  camera still fits the grid (tiles stay ≥ 48 dp) and the ring may be cut by the screen edge. Ring
  heights follow the same wall rule (`WallTopY` also works off the grid): tall where nothing is behind,
  rock height in front of open ground. Level files are unchanged; rules unchanged.
- **Camera pitch changed to 50°** (owner, 2026-11-12, after seeing the water; replaces 66.5°). Trade-off
  to watch: at 50° a block 1 unit taller hides `cot 50° ≈ 84 %` of the tile behind (h4 rock before h0;
  a 1.45 wall before h0 hides all of it), and a tile is only `sin 50° ≈ 0.77` as tall as wide on screen
  (a 54 dp wide tile ≈ 41 dp tall, under the 48 dp touch target vertically). Heights read better, rows
  behind tall blocks read worse; revisit at stage 6 (touch) and 11 (tall levels).
- EditMode before stage 4: 282 expected (281 last run + the ring test, not yet run when stage 3 was committed).

### Stage 4: Mây and rafts in the Sandbox

- `PlayerView` takes `GameState` (contract §6). Mây stands at `BoardMetrics.StandY`; whenever the latest
  state has her on a raft she is **glued to that raft's deck** (`RaftView.DeckPoint`, live, bob
  included): riding, waiting on a raft while the water moves, and idling all follow the raft exactly.
  PlayerView runs in `LateUpdate` so it reads the raft after it moved that frame.
  Move = hop along `hopCurve` with a `sin` lift of `hopHeight` (no lift when the tile does not change,
  e.g. Wait); Bump / lever pull = 0.18 push and back in 0.12 s; Swept = lunge 55 % toward the tile,
  sink to where she would stand there (under the surface), shake, back home, 0.3 s.
- `RaftView`: raft bottom at `RaftBottomY` (floating: `RaftDraft` under the surface; grounded: on the
  tile top), SmoothStep over `MoveSeconds` — the same 0.2 s and easing as the water, so a raft and its
  water arrive together. Only floating rafts bob (`bobAmplitude` 0.02, `bobSeconds` 1.6); a grounded raft
  is perfectly still, which is part of telling the two apart.
- Sandbox now mirrors `GameController`'s turn flow with the real `TurnQueue` (1 queued Move/Wait,
  Undo/Reset interrupt, swept locks input 0.3 s, water/rafts go to `Attempted` then back). Keys:
  arrows/WASD move, Space wait, Z undo, R reset; every action logs beat, water and Mây's tile.
- `BoardLookTests`: along every level's Solver solution Mây never stands below the water, floating rafts
  have water under them, grounded rafts lie on their tile, decks stay above water; a swept turn does
  look under water.

### Stage 4: raft rule change (owner, 2026-11-12)

- **A raft floats when the water at its tile is ≥ h, i.e. whenever its tile is flooded** (was: > h). It is
  grounded only on a dry tile (water < h). Asked by the owner after playing the Sandbox: a raft on h0 next
  to h0 at water 0 must move (h0 is always flooded), and h1 → h0 at water 1, rising or falling, must move.
  Code: `TideRules.IsRaftFloating(h, w) => !IsDry(h, w)` (one line in Core, changed on explicit request).
  CORE_MECHANICS §6 and 01_CAU_TRUC_GAME §2/§7.3 updated.
- Unchanged: the raft follows only if floating *and* the target is flooded *and* free, judged before this
  beat's water change; Wait never moves a raft; standing on a raft is always safe; grounded = step h + 1.
- Look: a floating raft on a just-flooded tile (w = h) has only G (0.125) of water above the tile top, so
  `BoardMetrics.IsValid` now requires `raftDraft < Gap` (default 0.08: 0.045 of water under the raft) and
  `raftThickness > raftDraft`; the old `raftThickness > Gap` condition is gone (a grounded raft now always
  sits on a dry tile, above the water).
- **Levels re-checked with the new rule** (owner: "Claude sửa màn luôn"). A throwaway out-of-Unity runner
  (Core compiled with Unity's own Roslyn + .NET 6, NUnit from the package cache, a tiny AssetDatabase shim)
  ran the EditMode rule tests, and a search tool tried every start phase × every ±1 height change of one or
  two tiles against a mirror of `LevelDesignTests`. With the new rule, 08, 09, 12 had a lever that was no
  longer needed, 07 no longer needed gate B for two stars, 10/12 sailed with the zone at 2 instead of 3, and
  11 dropped to par 36. Fixed with **one tile each, start phases unchanged, pars unchanged**:
  07 (4,4) 2→3 · 08 (4,3) 2→3 · 09 (5,2) 1→2 · 10 (2,0) 2→3 · 11 (1,3) 2→3 · 12 (2,0) 2→3.
  05 keeps its layout; its par becomes 10 (was 11). Every design check passes again
  (each object needed, chapter order 7 · 9 · 10 · 16 · 19 and 12 · 22 · 33 · 40 · 42, 11 and 12 ≥ 40).
- Rule tests rewritten for the new rule (RaftTests: floating table, tide switching, forecast, the owner's
  three cases as new tests, grounded raft only on dry tiles); BoardMetricsTests follow the new look rules.
- Not run outside Unity: HintPearlProgressTests, InputMappingTests, TurnQueueTests, WaterViewTests (they
  need UnityEngine); their raft cases (pearl on a raft over h0, raft stranded behind S rock) do not depend on
  the change. Unity's Test Runner is the final check.

- Water look tuned by the owner: `M_Water` alpha ≈ 0.29 (was 0.55), colour `2F7FD0`.
- Stage 4 committed with EditMode 298/298 green; level 07 played to a win in the Sandbox.

### Stage 5: HUD

- Copied unchanged from 2D (GUIDs kept): `HudView`, `HoldButton`, `SafeAreaPanel`, `SettingsView`, and
  `TideGaugeView` with the one planned edit (`BindLevel(LevelData, BoardStyle)`, zone colours from the
  style). The raft preview caption of the gauge still reads right under the new raft rule.
- **The HUD is built by a menu** (owner's choice, 2026-11-12, instead of by hand — overrides the 02_LO_TRINH
  5.2 plan): **Tools > Con Nuoc > Build HUD** (`Assets/Editor/HudBuilder.cs`, with the 2D `UiBuilder`
  helper copied over). It builds the 2D layout into the open scene (reference 1080×1920, match 0.5,
  Screen Space - Camera at plane distance 5 on the CameraFitter camera, sorting order 100), wires every
  HudView / TideGaugeView / HoldButton / SettingsView slot and CameraFitter.boardArea, adds an EventSystem
  with InputSystemUIInputModule if missing. Re-running replaces the old "HUD" (hand edits to it are lost).
  Placeholder sprites: Unity's built-in `UISprite` (rounded / fill) and `Knob` (Reset ring, stars). Font:
  dynamic TMP asset from LiberationSans with ASCII + every Vietnamese letter, at
  `Assets/Fonts/UI Font (LiberationSans Dynamic).asset`. Pause button label is "II" (no ‖ glyph).
- Layout (from the 2D builder): top bar 150, tide gauge 190 under it, bottom bar 280, BoardArea between
  (top 340, bottom 280), toast 290 above the bottom; Wait 270×230 in the middle, Undo/Reset 190×180,
  Hint 140×180. HudView.ReserveZoneStrips lowers BoardArea's top by 52 per zone.
- `CameraFitter` (5.3) fits the board into BoardArea (measured in the root canvas's space, scaled to
  ScreenInfo.Size) minus 16 dp, and refits in LateUpdate whenever that rectangle, the screen, the pitch or
  the board bounds change. Empty BoardArea = whole safe area as before.
- Sandbox got optional `Gauge` / `Hud` slots: it binds the level (name, zone strips reserved) and updates
  the gauge and "Nhịp n / par p" after every action, so the HUD can be checked before GameController (6.1).
  The HUD buttons do nothing until 6.1.
- Checked outside Unity: Game and Editor assemblies compile against Unity's own DLLs with no error.

### Stage 6: full turn loop

- `GameController` and `HintDirector` copied from 2D (GUIDs kept). GameController edits, exactly the ones
  planned in 01_CAU_TRUC_GAME §4.2: `BindLevel(level, board.Style)`; PlayerView gets `GameState`
  (`Place(State)`, `AnimateMove(Previous, Next)`, `AnimateBump(state, dir)`, `AnimateSwept(Previous,
  Attempted)`); `board.ShowPearls` called next to `ShowGates`; **haptics** (§9): `Haptics.Pulse()` when
  swept and once when a win is recorded (lever pull already pulsed). Turn flow unchanged.
- `BoardView.TryScreenToTile`: ray from the touch, `boardLayer` only, first block hit → its `TileBlock`
  (walls included, so a tap on an adjacent wall is a bump as before). The decorative ring has no collider.
- `BoardView.SurfaceYAt(tile)` = max(block top, water surface); the preview marker (BoardView) and the hint
  markers (`HintOverlayView`, rewritten for 3D) rest there + 0.01 and follow the water in LateUpdate; the
  key ring pulses ±12 %. BoardView got a `water` slot for that.
- `Markers`: uses `BoardStyle.previewMarkerPrefab / routeMarkerPrefab / keyMarkerPrefab` when set, otherwise a
  tinted flat quad without collider, so step 6 works before the Marker_* prefabs exist.
- The Sandbox must be switched off once the Game object exists (both read the keyboard and build the board).
- "Bản đồ" / "Về bản đồ" load the LevelSelect scene, which arrives at stage 9: until then they log an error.
- Checked outside Unity: Game, Editor and EditMode test assemblies compile against Unity's DLLs.
- **Level files renamed by the owner** (2026-11-12): `01_buoc_dau.txt` → `1.txt`, `04_hai_loi` → `4`,
  `05_be_tre` → `5`, `06_cua_cong` → `6`, `07_nuoc_cao_be_xa` → `7`, `08_loi_di_hoa_kenh` → `8`,
  `09_giu_nuoc_cho_trieu` → `9`, `10_mot_cong_hai_lan` → `10`, `11_ba_cua_cong` → `11`, `12_hai_dang_cuoi` → `12`
  (GUIDs kept). The file name is the level id (progress keys, Sandbox `levelId`). Kept at the owner's
  choice; `LevelDatabaseTools` now sorts in **natural order** (numbers by value: 1, 4, 5 … 12, not
  1, 10, 11, 12, 4 …). Tests use the new ids. The in-game title still comes from the `name:` line. When
  `LevelCheckerWindow` comes over (stage 9), its "Tạo màn mới" must create `13.txt`-style names, not
  `NN_man_moi.txt`. Older notes in this file still use the old ids.

### Stage 7: gates and zones

- `LeverView`: handle rotates on its local Z, −35° open / +35° locked, SmoothStep over 0.2 s when the lock
  changes (snap otherwise); padlock shown while locked; tint by `MaterialPropertyBlock` (`_BaseColor`), so
  materials are never duplicated. `Configure(...)` lets a code-built lever work without a prefab.
- `BoardView` spawns one lever per `gate` on the lever tile's top (prefab `BoardStyle.leverPrefab`, or a
  placeholder: cylinder post + tilting stick + padlock cube, no colliders), and `ShowGates(state)` updates
  levers and zone borders — still the single call GameController makes (§6 contract).
- `ZoneBorderView` (on Board/Objects, wired into BoardView's new `zoneBorders` slot): one bar on every edge of
  a zone tile whose neighbour is not in the same zone (`OuterEdges`, tested), lying on that tile's visible
  surface (`BoardView.SurfaceYAt`: water or ground) and following the water in LateUpdate. Open: 0.04 thick,
  zone colour darkened to 55 %, alpha 0.35; locked: 0.08 thick, full colour, alpha 1. Placeholder bars are
  opaque cubes, so the alpha only shows with a transparent `barPrefab`; thickness and brightness carry it.
- Zone water bodies were already split per zone in stage 3, so a locked zone shows a water step at its
  border. TideGaugeView's locked-zone strips are unchanged from 2D.

### Stage 8: pearls, lighthouse, effects

- `PearlView` (spins, `Show(collected)` hides it); BoardView spawns one per `pearl` line, 0.2 above the tile
  top — so a pearl on a flooded tile is seen under the water (you need a raft to reach it). Prefab
  `BoardStyle.pearlPrefab`, or an ivory sphere placeholder. `ShowPearls(state)` follows `PearlsCollected`, so
  Undo shows a pearl again. The "Nhặt được ngọc!" toast was already in GameController (2D).
- **Pearls placed** (owner asked, 2026-11-12): 13 pearls, ≥ 10 needed for the bonus levels. Levels `1` and `4`
  stay object-free (intro, and the rules fixture of CORE_MECHANICS §12 / `Level04_HasNoObjects`).
  5: 4,1 (crossed on the raft) · 6: 3,1 (walkway A) · 7: 4,5 (raft canal) · 8: 4,1, 4,3 (the walkway the raft
  sails) · 9: 1,2 (side rock, +6 beats), 2,4 · 10: 3,0, 3,4 · 11: 6,0, 2,6 · 12: 6,0, 3,8.
  Chosen with a throwaway BFS "fewest beats to win with every pearl": the levels are tight corridors, so almost
  every tile is on the par route (pearl free); only 9's side rock costs a detour. Every level's pearls can be
  taken in one winning run and par never changes — locked by `LevelDesignTests`
  (`RegularLevels_HoldAtLeastTheTenPearls…`, `EveryPearlOfALevel_CanBeTakenInOneWin…`).
- `LighthouseView`: a point light and a lamp that glow softly (intensity 0.6) and flash to 6 over 1.2 s on
  a win. Placeholder: white column + lamp sphere + point light; prefab `BoardStyle.lighthousePrefab` with a
  LighthouseView child works the same. GameController calls `board.FlashLighthouse()` once per recorded win.
- `Ripples` (on Board/Water): pooled LineRenderer rings lying on the water, ease-out growth, fading out; no
  package, no allocation while playing. Uses `BoardStyle.effectMaterial`, else `Sprites/Default`.
  - Swept: `WaterView.Splash` — a ring 0.1 → 0.7 in 0.6 s on the would-be water level of the tile (toggle
    `splashWhenSwept`). GameController calls it next to `AnimateSwept`.
  - Floating rafts: a faint ring 0.45 → 0.65 once per bob (`RaftView.ringsWhenFloating`); grounded rafts
    never ring — one more way to tell the two apart.
- Owner keeps or drops each effect with those Inspector toggles; colours / sizes are Inspector fields.
- Ripple rings live under the Board root, not under Board/Water: `WaterView.Build` clears Water's children on
  every level load, which destroyed the pooled rings (MissingReferenceException); destroyed rings are pruned too.

### Stage 9: level-select map, settings, progress

- Copied from 2D: `LevelSelectView` (unchanged) and `LevelCheckerWindow` with two edits: "Chơi thử" opens the
  constant `LevelCheckerWindow.PlayScenePath = Assets/Scenes/Play.unity` (no PlaySceneBuilder in 3D), and
  "Tạo màn mới" now creates the next `N.txt` (e.g. `13.txt`) to match the renamed level files.
- **The map scene is built by a menu** (same choice as the HUD): **Tools > Con Nuoc > Build Level Select Scene**
  (`LevelSelectBuilder`, reusing HudBuilder's canvas / Settings / wiring helpers, now `internal`). It creates
  `Assets/Scenes/LevelSelect.unity` with the 2D layout (top bar: title, "Ngọc: n/10", Cài đặt; vertical scroll
  of islands filled at runtime; toast; "Thoát trò chơi?" dialog; Settings), wires LevelSelectView, and sets
  the build scenes to [LevelSelect, Play]. Rebuilding asks before overwriting the scene.
- Placeholder map sprites: Unity's built-in `Knob` for islands, stars and path dots (the 2D island/star/dot
  PNGs were generated by PlaceholderArt, which is not carried over).
- Progress JSON, star rating, unlock order, bonus at 10 pearls: unchanged from 2D (`Progress`, `LevelDatabase`).

### Stage 10 replaced: pause on app switch (owner, 2026-11-12)

- **No session save** (overrides CORE_MECHANICS §10 / 02_LO_TRINH stage 10): a level is not saved when the app
  is killed. Instead, `GameController` opens the pause menu on `OnApplicationPause(true)` and on
  `OnApplicationFocus(false)` while a level is being played (not after a win); hint auto-play stops and an
  open Settings closes first. In the Editor, focus loss is ignored unless `pauseOnFocusLossInEditor` is on
  (otherwise clicking another Editor window would pause play). `SessionSaver` is not written.

### Title menu (owner, 2026-11-12)

- New scene **Menu** (`Assets/Scenes/Menu.unity`, built by **Tools > Con Nuoc > Build Menu Scene**,
  `MenuBuilder`): title "Con Nước / Tide Steps", **Chơi** (opens the map), **Cài đặt**, **Thoát** (asks
  "Thoát trò chơi?"), Settings panel. `MenuView` (Game). Build scenes are now **[Menu, LevelSelect, Play]**
  (`BuildScenes.Apply`, used by both scene builders; scenes not built yet are left out; saves the setting).
- Back (§9): the Menu is the title screen → asks to quit. The map is now a menu under it → **Back goes to the
  Menu** (`AppScreen.Map` → `BackResult.GoBack`, new in `BackButton`; tested). In a level → pause, as before.
  The map still owns its old quit dialog object, unused.

### Stage 11: PlayMode tests

- `Assets/Tests/PlayMode/PlaySceneTests.cs` rewritten for 3D (the 2D file captured sprites): level 4 win at
  beat 9 + win panel, 3 inputs → 2 turns, swept turn leaves state and puts Mây back on her tile top,
  Undo/Reset spend no beat, Back pauses and blocks input, app switch pauses, rafts float at `WaterY − draft`
  or rest on a dry tile and carry Mây, pearl hides and Undo shows it, tap → raycast picks the visible tile,
  tap on the adjacent tile = Move, and on a simulated 1080×2400 @ 420 dpi phone (cutout + gesture bar) levels
  4 and 12 fit inside BoardArea with tiles ≥ 48 dp **wide**. `MenuSceneTests`: Chơi opens the map.
- Tile height on screen is ≈ 0.77 × width at pitch 50° (≈ 41 dp); not asserted, it is the known pitch trade-off.
  At 1080×2400 the width binds for both 4 and 12, so the compact HUD of step 11.2 is not needed for now.

### Stage 12: art

- `docs/ART_GUIDE_3D.md`: block sizes per height from the current metrics, pivots, Blender FBX export,
  every prefab slot in BoardStyle and what its view expects, mobile budgets, readability at 48 dp, and an
  appendix with a step-by-step Shader Graph water shader (12.2, optional, owner builds it).

### Art: ground blocks from Blender (owner, 2026-11-12)

- Owner asked Claude to make the graphics in Blender; first batch = ground blocks h0–h4, style "low-poly with
  texture". Blender 5.3 (`E:/Blender/blender.exe`) runs headless with a script kept in the repo:
  `Tools/Blender/make_ground_blocks.py` (run line in its header). It writes `Assets/Art/Models/GroundBlocks.fbx`
  (meshes Ground_h0..h4: 1 × top × 1, pivot bottom centre, 12 triangles each, axes baked for Unity, scale 1),
  `Assets/Art/Textures/T_GroundAtlas.png` (512², 4 × 4 cells of 128 px with 4 px edge-extended padding; tops in
  the upper half, sides in the lower half) and `ArtSource/ground_blocks.blend` (outside Assets, so Unity does not
  import it). Re-running gives the same result (fixed random seed).
- Atlas: procedural (no hand painting) — mud blotches, wet sand patches, dry sand ripples, grass speckles,
  rock cracks, in the project's base colours so brightness still rises with height; a darker 3 px rim on every
  top. Sides are 28 % darker and **mapped by world height**, with a dark line at every step (0.20, 0.45, 0.70,
  0.95): the number of lines under a block's top edge is its height. Checked by re-importing the FBX.
- Used through `BoardStyle.groundPrefabOverrides` (one prefab per height, with its own Box Collider and the
  `M_GroundAtlas` material); walls keep `Block` + `M_Wall`.

- Level 12 was briefly edited by hand (a row removed, which shifted every object line below it and put
  a lever on a wall); restored to the committed version at the owner's request.
  Known placeholder limit: inner faces between neighbouring transparent water cells can show as faint
  seams; a single mesh per body or the water shader (step 12.2) removes them.
- Sandbox keys (Input System): Space = Wait (animated), Z = Undo, R = Reset (instant, §9); each logs
  `beat n: water w, next rises/falls`. Arrows/WASD come with PlayerView (4.1).
- Swept-turn water (step 0.5 decision a) is not in WaterView yet: it needs the swept animation (4.1/6.1).
# Con Nuoc — implementation notes

Short log of decisions and rule interpretations. The rules themselves live in
`docs/CORE_MECHANICS.md`; if a note here contradicts that file, the file wins.

## Environment

- Editor installed is **Unity 6000.3.6f1 (Unity 6.3)**, not 6.6 as written in the brief.
  Nothing in the plan needs a 6.6-only feature; target API 36 is available (SDK platform
  android-36 ships with this editor's Android module).
- Template: Universal 2D (URP 17.3). Input System 1.18 is installed and set as the only
  active input handler. TextMeshPro ships inside uGUI 2.0; Device Simulator is built in.

## Project settings (step 1)

Applied by `Assets/Editor/ProjectSetup.cs` (menu **Tools > Con Nuoc > Apply Android Settings**)
so the settings are reproducible and reviewable in code:

- Active build target Android; portrait only (no autorotate to other orientations).
- IL2CPP, ARM64 only. Target API 36. Minimum API left at the editor default.
- Package name `com.tranphuonghoa.connuoc` is a placeholder — to be confirmed before release.
- Internet permission forced off (Auto); no other permissions requested.

## Rule interpretations

- **Phase at a turning point** (decided by the owner, 2026-11-05): `phase: 3 up` and
  `phase: 0 down` are accepted and turned around, since at 3 the tide can only fall and at 0
  it can only rise. `TidePhase` stores "direction of the next change".
- **Swept and blocked turns leave no trace**: no beat, no undo snapshot, no log entry, step
  count unchanged (§4.5 says the state returns to how it was before the turn).
- **Walls `#` count as dry** ("never flood") but are never walkable.
- **Actions after winning** are ignored by `TideRules` (the level is over).
- **Pearl pickup** is not placed in the §4 turn order yet, so it is not implemented; the
  extension point is in `TideRules.Accept`. To decide when pearls are added.

## Design decisions (not gameplay rules)

- `LevelSession` (pure C#) owns state + `UndoStack` + `ActionLog` and handles Undo/Reset/Hint;
  `TideRules.Step` only resolves Move/Wait and returns `Ignored` for the other three.
- The action log holds only accepted Move/Wait turns. Undo pops both the undo stack and the
  log; Reset clears both and returns to the start. So undo depth always equals log length and
  replaying the log rebuilds the identical state and undo depth (§13). Reset is therefore not
  undoable — say if you want it to be.
- Log text form: one letter per action, `U D L R W`.
- Parser: `name:` and `phase:` are required, `par:` is optional (0 = unknown). Tiles are single
  characters separated by spaces. `objects:` must come after the grid and is the last section.
  It also rejects: unequal row widths, a second `S`/`H`, objects on walls or outside the grid,
  two rafts/pearls/gates on one tile, a tile in two zones, and a gate whose zone is undefined.
  Object lines (rafts, gates, zones, pearls) are parsed and validated now; their rules come later.
- `Assets/Scripts/Core` is the `ConNuoc.Core` assembly with `noEngineReferences: true`, so the
  compiler itself keeps UnityEngine out of the rules.

## Step 5: playable scene

- The scene is generated: **Tools > Con Nuoc > Build Play Scene** (`Assets/Editor/PlaySceneBuilder.cs`)
  writes the placeholder PNGs (`Assets/Art/Placeholder`), `Assets/Data/BoardPalette.asset`,
  `Assets/Data/LevelDatabase.asset` (every `.txt` in `Assets/Levels`), the UI font and
  `Assets/Scenes/Play.unity`, and makes Play the only scene in the build. Re-running overwrites
  them. To use real art, change the sprites in BoardPalette instead of editing code.
- Placeholder art: the GDD art table is not in this repo, so the height colours are my own
  (mud → sand → dry sand → grass → grey rock). Height also shows as a side band that grows with
  height (shadow offset) and one tick per level.
- Font: TMP Essential Resources were extracted into `Assets/TextMesh Pro` (GUIDs kept). The UI
  uses a **dynamic** font asset made from LiberationSans (OFL), which has every Vietnamese letter.
  It has no ★, so the win panel says "3 / 3 sao" until star images exist. Swap in Be Vietnam Pro
  later by building a new dynamic font asset.
- Canvas is Screen Space - Camera (so headless tests can capture the UI). `ScreenInfo` wraps
  screen size / safe area / dpi so tests can simulate a phone.

### Input interpretations (please confirm or correct)

- Swipe length is the straight-line distance (≥ 40 dp); direction = longer axis; an exact
  diagonal counts as horizontal. The swipe fires as soon as the finger crosses 40 dp.
- Tapping Mây's own tile does nothing (Wait is button-only, §5). A non-adjacent tap shows that
  tile's 6-beat strip for 1.5 s; a long press shows it until release.
- Gestures that start on a HUD element are ignored by the board.
- Undo hold: one undo on press, then one every 0.15 s (no extra initial delay).
- During the 0.3 s swept wave every input is dropped, Undo/Reset included ("no new commands").
- Blocked moves (into `#`) play a 0.12 s bump that does not lock input.
- Hint only shows "Gợi ý chưa có trong bản thử này" until the hint rules are implemented.
- The pause menu has only "Tiếp tục"; Back again also resumes.

### Not done yet (in the architecture but not in the first-session steps)

- **Haptics**: Android's Vibrator API needs the VIBRATE permission, which conflicts with "no
  permissions". `View.performHapticFeedback()` needs no permission — proposed for the Haptics
  wrapper. To decide.
- SessionSaver (pause → save level id + action log; resume offer), progress JSON.
- Level Checker editor window, settings screen, hints.

## Rafts (§6)

- **Raft meets raft** (decided by the owner, 2026-11-06): when Mây on a floating raft moves onto a
  flooded tile that already holds another raft, she steps onto that raft and her own raft stays
  behind. The move is legal and costs one beat. (Suggest adding this sentence to CORE_MECHANICS §6.)
- **When things are judged**: in §4 step 2 the raft decides whether to follow using the water
  *before* this beat's change: it follows only if it is floating now, the target is flooded now,
  and the target has no raft. So a tile that is dry now but floods this beat makes Mây step off
  and then get swept; a tile that is flooded now but dries this beat takes the raft along, which
  then grounds there.
- **Floating/grounded is derived**, not stored: floating ⇔ water at the raft's tile > its height.
  *(Superseded 2026-11-12: floating ⇔ water ≥ height, see "3D remake / Stage 4: raft rule change".)*
  Step 4 therefore has nothing to update.
- **Safety**: standing on any raft is safe (§4.5). A grounded raft acts as a step of height h + 1,
  which is always dry because grounded means water ≤ h.
- Wait never moves a raft. A grounded raft never moves.
- View: floating rafts use a foam-rimmed sprite and bob slightly; grounded rafts sit on a dark
  shadow. Long-press on a raft tile colours the gauge blue (floating, can carry) / green (grounded).
- Readability was checked on a simulated 1080×2400 @ 420 dpi phone (tile ≈ 141 px ≈ 54 dp) and at
  half that size; the two raft states stay distinct.

## Gates and zones (§7)

- **Pull** = a Move toward a lever tile; Mây is always adjacent because a Move looks one tile
  ahead. Mây does not move, one beat is spent, the lever tile is never entered. A tap on the
  adjacent lever is the same Move (TapMapper), so no extra input code was needed.
- **1st pull** locks the zone at the level it has *when pulled* (before this beat's water change):
  step 3 then moves the shared tide but not the zone.
- **2nd pull** (decided by the owner, 2026-11-10): the zone rejoins the shared tide *in that same
  beat* — after the pull it already has the new shared level. No extra "unlocking" state needed.
- A pull that would flood Mây's tile (e.g. unlocking the zone she stands in) is swept like any
  turn: cancelled, the zone stays as it was.
- Pulling from a raft never moves the raft. Several gates may control one zone; each pull toggles.
- View: zone borders in the zone colour (faint when unlocked, solid when locked), levers tinted in
  the zone colour with the handle thrown and a padlock when locked. Each locked zone shows a strip
  "Vùng A khóa ở mức N" under the tide gauge; the HUD reserves one strip height per zone so the
  board does not jump. Long-press on a locked-zone tile shows that zone's held level in the gauge.
- **Haptics** (decided by the owner, 2026-11-10): `View.performHapticFeedback` (CONFIRM on API 30+,
  VIRTUAL_KEY below) — no permission. It follows the phone's own touch-feedback setting. Only the
  lever pull pulses for now; swept and win (§9) can call `Haptics.Pulse()` too.

## Player support: hints, stars, pearls, map, settings

Owner decisions (2026-11-10):
- **Hints open** after 2 minutes of play in the level *or* 5 resets; then each press of Gợi ý opens
  the next tier (1 → 2 → 3); opened tiers stay until the level is left.
- **Stars are not affected by hints**, including a win reached by tier-3 auto-play.
- **Pearls** are picked up in §4 step 6: an accepted turn that ends with Mây on the pearl's tile
  (also on a raft there). Swept turns never pick up; Undo puts a pearl back. Pearls go into the
  progress file **only when the level is won**.
- **Map**: regular levels open in order (clear N to open N + 1); bonus levels open at 10 pearls.

Implementation notes:
- Hints come from `HintPlanner` (Core): the Solver's shortest solution from the current state, or
  from the level start if the current state can no longer win (then the hint says to restart and
  tier 3 resets first). Tier 1 = the distinct tiles of that route; tier 2 = the first Wait or lever
  pull (ring on the tile + the gauge cell of that beat); tier 3 = auto-play, one action per turn
  animation. Any input during auto-play only stops it (a see-through full-screen button catches
  taps). Tiers 1–2 refresh after every turn.
- Progress JSON: `Application.persistentDataPath/progress.json`, written to `progress.json.tmp`
  then swapped in with `File.Replace` (atomic rename). Unreadable/missing file → fresh progress.
  Stores per level: cleared, best stars, best steps, pearl indices; plus settings.
- Bonus levels live in `Assets/Levels/Bonus/*.txt` (none yet). The map shows them above the
  regular islands with "cần 10 ngọc".
- Settings: haptics switch drives `Haptics.Enabled`. Sound and music are stored and exposed as
  `GameAudio.SoundEnabled / MusicEnabled`, but **the project has no audio yet** — future players
  must read those flags.
- Scenes: `LevelSelect` is the first scene in the build, `Play` second. Back on the map asks
  "Thoát trò chơi?"; Back closes Settings first wherever it is open.
- The placeholder font has no ★, so stars are sprites (placeholder art) and bonus islands are
  labelled B1, B2…

## Level design tools

- **Tools > Con Nuoc > Level Checker**: one row per level file (regular + bonus) with grid size,
  phase, object counts, par in the file vs. the Solver's par, the shortest solution (U D L R W) and
  every problem: parse errors with their line (including the 7×11 limit), unsolvable, Solver state
  limit reached, par missing (warning) or different (error). Buttons: open the file at the error
  line, play the level right away, write the Solver's par into the file. "Tạo màn mới" creates the
  next `NN_man_moi.txt` from a small template. Rechecks when the project changes.
- **Level list**: `Assets/Data/LevelDatabase.asset` refreshes itself whenever a `.txt` in
  `Assets/Levels` is added, removed, renamed or moved (no scene rebuild needed).
  Manual: Tools > Con Nuoc > Refresh Level List.
- **Playtest: Unlock All Levels** (menu toggle or the checker's toolbar): opens every island on the
  map in the editor only (EditorPrefs; never in a build, never written to progress.json).
- Test guard: `EveryLevelFile_ParsesIsSolvableAndHasTheRightPar` fails if any level file has an
  error, so a broken or wrong-par level cannot slip through unnoticed. Missing par is allowed.
- The checking logic is `LevelChecker` / `LevelText` in Core (pure), shared by the window and tests.

## Shipped levels (design intent)

| File | Difficulty | Teaches | Par | Key idea |
|---|---|---|---|---|
| 01_buoc_dau | easy | tide + heights | 7 | climb while the tide rises, come down as it falls |
| 04_hai_loi | easy+ | Wait | 9 | upper path impossible; one Wait before the height-2 tile |
| 05_be_tre | medium | raft | 10 | ride a channel of h0/h1 and step off onto dry land (par was 11 before the 2026-11-12 raft rule: the raft no longer grounds on h0 at water 0) |
| 06_cua_cong | hard | gates | 16 | wait for low tide, lock zone A at 0, cross, lock zone B at 1 the moment you arrive |
| 07_nuoc_cao_be_xa | super hard | raft + gates | 19 | lock zone A **low** to walk, lock the raft zone B **high** (3) so the raft floats over the canal's h3 (tile 4,4 raised 2→3 on 2026-11-12) |

`LevelDesignTests` locks these in: par, ascending difficulty, each new mechanic required (no raft /
no gate → unsolvable), and for 07 skipping gate B costs more than the 2-star slack. Levels were
sketched with a throwaway Python mirror of the rules, then verified by the Unity Solver.

### Chapter 2 (levels 08–12)

| File | Difficulty | Par | Key idea |
|---|---|---|---|
| 08_loi_di_hoa_kenh | medium | 12 | pull the lever **from the raft at high tide**: the walkway is held at 3 and becomes water the raft can sail to the lighthouse (tile 4,3 raised 2→3 on 2026-11-12) |
| 09_giu_nuoc_cho_trieu | hard | 22 | hold the canal at 2 (raft floats over h2; tile 5,2 raised 1→2 on 2026-11-12), then, still on the raft, wait for low tide and lock the walkway at 0 |
| 10_mot_cong_hai_lan | very hard | 33 | one zone, two levers: lock it at 3 to sail the canal (tile 2,0 raised 2→3 on 2026-11-12), then unlock and re-lock it at 0 to walk |
| 11_ba_cua_cong | super hard | 40 | three zones: walkway A low, canal C high, and walkway B locked low from the raft mid-canal (tile 1,3 raised 2→3 on 2026-11-12) |
| 12_hai_dang_cuoi | super hard | 42 | zone C high → low → high with three levers, two rafts, and walkway D locked low from the second raft (tile 2,0 raised 2→3 on 2026-11-12) |

Design method: a fixed layout per idea (canals of alternating 0/2 so only a raft crosses them and
only a high lock lets it float over the 2s), heights and start phase searched with a Python mirror
of the rules, scored to punish waiting/back-and-forth and to require every object. Removing any
object makes the level unsolvable or costs more than par + 3 (checked by `LevelDesignTests`, where
a removed lever's tile becomes a wall). The shortest solutions often "wait" by stepping on and off
the raft or toggling a lever; that is equivalent to pressing Chờ.

Known issue: 11 and 12 are 11 rows tall. With their 3 / 2 zone strips the HUD leaves about
40–46 dp per tile on 16:9–20:9 phones (the width alone allows ~54 dp). A compact HUD for tall
levels would fix it.

## Decision: remake in 3D (2026-11-12)

The owner decided the 2D/2.5D view cannot show water level against tile height clearly enough (when a
raft is grounded, when it can be paddled across). The game will be remade as a 3D project (`ConNuoc3D`,
URP Universal 3D) with box tiles; rules and turn loop unchanged. Plan, structure, prompts and script
skeletons: `docs/remake3d/`. The tile-art work below is superseded.

## Tile art (2.5D pixel art)

Owner decisions (2026-11-11): pixel art 64 px per cell; 2.5D tiles whose front side face hangs into
the row below. Convention in `docs/ART_GUIDE.md` and `TileArt.cs`: canvas 64×96, top face = rows
0–63, side face 4 + 6·height px, water surface 3 px above the top of a same-level tile (so "flooded
⟺ height ≤ water" holds in pixels too). One drawing per (height, water level) plus a dry drawing.
- The ground is no longer a Tilemap (deviation from the original brief): every tile is its own
  SpriteRenderer pair in `WaterView`, sorted so upper rows draw over lower rows, and the new water
  drawing cross-fades over the old one in 0.25 s. A Tilemap cannot sort per row this way.
- `BoardView.WorldBounds` includes the side faces below the last row, so the camera fits them.
- Art pipeline: PNGs in `Assets/Art/Tiles` get import settings automatically and are assigned to
  the BoardPalette by name (`TileArtTools`); Build Play Scene never overwrites them. Missing
  drawings fall back to the old flat placeholders, and a flooded tile without water art is tinted
  blue. No 2.5D placeholder set was generated on purpose (the owner draws them); one sample block
  is in `docs/art/khoi_mau_h2_w1.png`.
