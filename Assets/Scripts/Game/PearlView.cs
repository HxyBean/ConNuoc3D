using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>One pearl: spins slowly, hidden once collected (Undo shows it again).</summary>
    public class PearlView : MonoBehaviour
    {
        // ---- Inspector ----
        [SerializeField] float spinDegreesPerSecond = 45f;

        // Update is called once per frame
        void Update() => transform.Rotate(0f, spinDegreesPerSecond * Time.unscaledDeltaTime, 0f, Space.World);

        // ---- Public API ----
        public void Show(bool collected) => gameObject.SetActive(!collected);
    }
}
