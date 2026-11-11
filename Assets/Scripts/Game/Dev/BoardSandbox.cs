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
        [Tooltip("Level file name without .txt, e.g. 04_hai_loi or 12_hai_dang_cuoi.")]
        [SerializeField] string levelId = "04_hai_loi";
        [SerializeField] BoardView board;
        // Uncommented when the view exists:
        // [SerializeField] WaterView water;     // step 3.2
        // [SerializeField] PlayerView player;   // step 4.1
        // [SerializeField] RaftView rafts;      // step 4.2

        // ---- State ----
        LevelSession session;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start() => Load(levelId);

        // Update removed until step 3.2 (Space = Wait) and 4.1 (arrows/WASD = Move, Z = Undo, R = Reset).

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
        }
    }
}
