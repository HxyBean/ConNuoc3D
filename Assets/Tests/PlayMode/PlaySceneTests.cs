using System.Collections;
using System.IO;
using ConNuoc.Core;
using ConNuoc.Game;
using ConNuoc.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ConNuoc.Tests
{
    /// <summary>
    /// Step 11.1: drives the real 3D Play scene (wiring, turn pacing, pause, rafts, pearls, tile picking, layout on a
    /// simulated 20:9 phone). Needs Play in the build scene list (Tools > Con Nuoc > Build Menu Scene sets it).
    /// </summary>
    public class PlaySceneTests
    {
        const float Tolerance = 0.002f;
        GameController controller;
        BoardView board;
        string progressPath;
        RenderTexture target;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            ScreenInfo.ClearOverride();
            // Never touch the real save file: each test gets its own progress JSON.
            progressPath = Path.Combine(Path.GetTempPath(), $"ConNuocPlayTest_{System.Guid.NewGuid():N}.json");
            ProgressService.UsePath(progressPath);
            LevelSelection.SelectedIndex = LevelSelection.None;
            SceneManager.LoadScene("Play");
            yield return null;
            yield return null;
            controller = Object.FindAnyObjectByType<GameController>();
            board = Object.FindAnyObjectByType<BoardView>();
            Assert.That(controller, Is.Not.Null, "Play scene has no GameController");
            controller.LoadLevel("4"); // these tests are written against level 4 (the rules fixture)
        }

        [TearDown]
        public void Clear()
        {
            ScreenInfo.ClearOverride();
            if (Camera.main != null) Camera.main.targetTexture = null;
            if (target != null) target.Release();
            target = null;
            Haptics.Enabled = true;
            if (File.Exists(progressPath)) File.Delete(progressPath);
        }

        // ---- helpers ----

        IEnumerator Play(params GameAction[] actions)
        {
            foreach (var action in actions)
            {
                controller.Submit(action);
                yield return new WaitForSecondsRealtime(0.25f);
            }
            yield return new WaitForSecondsRealtime(0.4f);
        }

        static GameObject Find(string name)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == name) return t.gameObject;
            return null;
        }

        /// <summary>A 1080×2400 @ 420 dpi phone with a camera cutout (120 px top) and a gesture bar (66 px bottom).</summary>
        IEnumerator UsePhone20x9()
        {
            ScreenInfo.Override(new Vector2(1080, 2400), new Rect(0, 66, 1080, 2400 - 66 - 120), 420f);
            target = new RenderTexture(1080, 2400, 24);
            Camera.main.targetTexture = target; // the camera's pixel size must match the simulated screen
            yield return null;
            yield return null;
        }

        // ---- the turn loop through the real controller ----

        [UnityTest]
        public IEnumerator Level4_LowerRoute_WinsAtBeat9_AndShowsTheWinPanel()
        {
            yield return Play(GameAction.Down, GameAction.Down, GameAction.Right, GameAction.Wait,
                GameAction.Right, GameAction.Right, GameAction.Right, GameAction.Up, GameAction.Up);
            Assert.That(controller.Session.State.Won, Is.True);
            Assert.That(controller.Session.State.Steps, Is.EqualTo(9));
            Assert.That(Find("Win Panel").activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator ThreeInputsDuringOneAnimation_OnlyTwoRun()
        {
            controller.Submit(GameAction.Down);
            controller.Submit(GameAction.Down);
            controller.Submit(GameAction.Down);
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.That(controller.Session.State.Steps, Is.EqualTo(2));
            Assert.That(controller.Session.State.Player, Is.EqualTo(new GridPos(1, 3)));
        }

        [UnityTest]
        public IEnumerator SweptMove_LeavesStateUnchanged_AndMayBackHomeOnHerTile()
        {
            yield return Play(GameAction.Right, GameAction.Right);
            var state = controller.Session.State;
            Assert.That(state.Steps, Is.EqualTo(1));
            Assert.That(state.Player, Is.EqualTo(new GridPos(2, 1)));
            var may = Object.FindAnyObjectByType<PlayerView>().transform.position;
            var home = board.TopOf(state.Player);
            Assert.That(Vector3.Distance(may, home), Is.LessThan(Tolerance), $"Mây at {may}, tile top {home}");
        }

        [UnityTest]
        public IEnumerator UndoAndReset_SpendNoBeat()
        {
            yield return Play(GameAction.Down, GameAction.Down, GameAction.Undo);
            Assert.That(controller.Session.State.Steps, Is.EqualTo(1));
            yield return Play(GameAction.Reset);
            Assert.That(controller.Session.State.Steps, Is.EqualTo(0));
            Assert.That(controller.Session.State.Player, Is.EqualTo(controller.Session.Level.Start));
        }

        [UnityTest]
        public IEnumerator Back_OpensPause_StateUnchanged_InputIgnoredUntilResumed()
        {
            yield return Play(GameAction.Down);
            var before = controller.Session.State;
            var router = Object.FindAnyObjectByType<TouchInputRouter>();
            router.SubmitBack();
            yield return null;
            Assert.That(controller.IsPaused, Is.True);
            Assert.That(Find("Pause Panel").activeSelf, Is.True);

            yield return Play(GameAction.Down);
            Assert.That(controller.Session.State, Is.SameAs(before), "moves are ignored while paused");

            router.SubmitBack();
            yield return null;
            Assert.That(controller.IsPaused, Is.False);
        }

        [UnityTest]
        public IEnumerator SwitchingToAnotherApp_OpensThePauseMenu()
        {
            yield return Play(GameAction.Down);
            var before = controller.Session.State;
            controller.SendMessage("OnApplicationPause", true); // what Android sends when the app goes to the background
            yield return null;
            Assert.That(controller.IsPaused, Is.True);
            Assert.That(controller.Session.State, Is.SameAs(before));
        }

        // ---- 3D views ----

        const string RaftLevelText =
            "name: Bè (thử)\nphase: 1 up\ngrid:\n" +
            "# # # # # # #\n# S 0 0 0 H #\n# 4 3 0 0 4 #\n# # # # # # #\n" +
            "objects:\nraft 2,1\nraft 2,2\n";

        [UnityTest]
        public IEnumerator Rafts_FloatOnTheWater_OrRestOnADryTile_AndMayRidesAcross()
        {
            controller.LoadLevel(LevelParser.Parse(RaftLevelText, "raft_test"));
            yield return null;
            var metrics = board.Metrics;
            float boardY = board.transform.position.y;
            // water 1: raft 0 on h0 floats (RaftDraft under the surface), raft 1 on a dry h3 tile is grounded
            Assert.That(RaftBottomY(0) - boardY, Is.EqualTo(metrics.WaterY(1) - metrics.raftDraft).Within(0.03f), "floating");
            Assert.That(RaftBottomY(1) - boardY, Is.EqualTo(metrics.TopY(3)).Within(Tolerance), "grounded on its tile");

            yield return Play(GameAction.Right, GameAction.Right, GameAction.Right, GameAction.Right);
            Assert.That(controller.Session.State.Won, Is.True);
            Assert.That(controller.Session.State.Rafts[0], Is.EqualTo(new GridPos(4, 1)));
            Assert.That(controller.Session.State.Rafts[1], Is.EqualTo(new GridPos(2, 2)), "the grounded raft never moved");
        }

        static float RaftBottomY(int index) => Find($"Raft {index}").transform.position.y;

        [UnityTest]
        public IEnumerator Pearl_DisappearsWhenTaken_AndUndoBringsItBack()
        {
            controller.LoadLevel("5"); // pearl on 4,1, crossed on the raft by the third move
            yield return Play(GameAction.Right, GameAction.Right, GameAction.Right);
            Assert.That(controller.Session.State.PearlCount, Is.EqualTo(1));
            Assert.That(Find("Pearl 4,1").activeSelf, Is.False);
            yield return Play(GameAction.Undo);
            Assert.That(Find("Pearl 4,1").activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator TapOnATile_PicksTheBlockSeenThere()
        {
            yield return UsePhone20x9();
            Physics.SyncTransforms();
            var camera = Camera.main;
            foreach (var tile in new[] { new GridPos(1, 1), new GridPos(2, 1), new GridPos(3, 3), new GridPos(5, 2) })
            {
                Vector2 screen = camera.WorldToScreenPoint(board.TopOf(tile));
                Assert.That(board.TryScreenToTile(screen, camera, out var picked), Is.True, $"nothing under {tile}");
                Assert.That(picked, Is.EqualTo(tile));
            }
        }

        [UnityTest]
        public IEnumerator TapOnTheAdjacentTile_IsAMove()
        {
            yield return UsePhone20x9();
            Physics.SyncTransforms();
            var camera = Camera.main;
            Vector2 screen = camera.WorldToScreenPoint(board.TopOf(new GridPos(1, 2)));
            Assert.That(controller.TryScreenToTile(screen, out var tile), Is.True);
            Assert.That(TapMapper.Map(tile, controller.PlayerTile, insideBoard: true).Action, Is.EqualTo(GameAction.Down));
        }

        // ---- layout on a simulated phone (§11, 7.6) ----

        [UnityTest]
        public IEnumerator Layout_20x9_BoardInsideBoardArea_TilesAtLeast48dpWide([Values("4", "12")] string id)
        {
            controller.LoadLevel(id);
            yield return UsePhone20x9();
            var camera = Camera.main;
            var fitter = camera.GetComponent<CameraFitter>();
            Assert.That(fitter.TileDp, Is.GreaterThanOrEqualTo(48f), $"tiles are {fitter.TileDp:0.0} dp wide");

            var area = BoardAreaPixels(camera);
            var bounds = board.WorldBounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y, (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                Vector2 p = camera.WorldToScreenPoint(corner);
                Assert.That(area.Contains(p), Is.True, $"corner {corner} at {p} outside the board area {area}");
            }
        }

        static Rect BoardAreaPixels(Camera camera)
        {
            var area = (RectTransform)Find("Board Area").transform;
            var corners = new Vector3[4];
            area.GetWorldCorners(corners);
            Vector2 min = camera.WorldToScreenPoint(corners[0]), max = camera.WorldToScreenPoint(corners[2]);
            return Rect.MinMaxRect(min.x - 1f, min.y - 1f, max.x + 1f, max.y + 1f);
        }
    }

    /// <summary>The title Menu leads to the island map (owner's request, NOTES.md).</summary>
    public class MenuSceneTests
    {
        [UnityTest]
        public IEnumerator PlayButton_OpensTheMap()
        {
            SceneManager.LoadScene(MenuView.MenuScene);
            yield return null;
            yield return null;
            var play = GameObject.Find("Play Button");
            Assert.That(play, Is.Not.Null, "Menu scene has no Play Button (Tools > Con Nuoc > Build Menu Scene)");
            play.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(MenuView.MapScene));
            Assert.That(Object.FindAnyObjectByType<LevelSelectView>(), Is.Not.Null);
        }
    }
}
