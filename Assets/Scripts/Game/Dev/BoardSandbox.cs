using ConNuoc.Core;
using UnityEngine;
using UnityEngine.InputSystem;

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
        [Tooltip("Level file name without .txt, e.g. 04_hai_loi or 12_hai_dang_cuoi.")]
        [SerializeField] string levelId = "04_hai_loi";
        [SerializeField] BoardView board;
        // Uncommented when the view exists:
        [SerializeField] WaterView water;
        // [SerializeField] PlayerView player;   // step 4.1
        // [SerializeField] RaftView rafts;      // step 4.2

        // ---- State ----
        LevelSession session;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start() => Load(levelId);

        // Update is called once per frame
        void Update()
        {
            var keys = Keyboard.current;
            if (session == null || keys == null) return;
            if (keys.spaceKey.wasPressedThisFrame) Play(GameAction.Wait, animate: true);
            else if (keys.zKey.wasPressedThisFrame) Play(GameAction.Undo, animate: false);
            else if (keys.rKey.wasPressedThisFrame) Play(GameAction.Reset, animate: false);
            // TODO 4.1: arrows / WASD = Move
        }

        // ---- Public API ----

        /// <summary>While tuning in Play Mode: right-click the component header → Rebuild (reloads levelId, re-reads BoardStyle).</summary>
        [ContextMenu("Rebuild")]
        public void Rebuild()
        {
            if (Application.isPlaying) Load(levelId);
        }

        // ---- Helpers ----
        void Load(string id)
        {
            int index = database.IndexOf(id);
            if (index < 0)
            {
                Debug.LogError($"[ConNuoc] Sandbox: no level '{id}' in {database.name}. Run Tools > Con Nuoc > Refresh Level List?", this);
                return;
            }
            session = new LevelSession(database.Load(index));
            board.Build(session.Level);
            water.Build(session.Level);
            water.Show(session.State, animate: false);
            LogBeat();
        }

        /// <summary>Undo / Reset jump straight to the result (§9), turns animate.</summary>
        void Play(GameAction action, bool animate)
        {
            session.Apply(action);
            water.Show(session.State, animate);
            LogBeat();
        }

        void LogBeat()
        {
            var tide = session.State.Tide;
            Debug.Log($"[Sandbox] beat {session.State.Steps}: water {tide.Level}, next {(tide.Rising ? "rises" : "falls")}");
        }
    }
}
