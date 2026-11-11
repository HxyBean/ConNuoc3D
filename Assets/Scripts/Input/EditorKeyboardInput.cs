using ConNuoc.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ConNuoc.Input
{
    /// <summary>
    /// Editor-only keyboard fallback for fast iteration in Play Mode: WASD/arrows move, Space waits,
    /// Z undo, R reset (instant, no hold), H hint. Feeds the same router as touch. Escape = Back
    /// is handled by the router itself on every platform.
    /// </summary>
    public sealed class EditorKeyboardInput : MonoBehaviour
    {
        [SerializeField] TouchInputRouter router;

#if UNITY_EDITOR
        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || router == null) return;
            var action = Read(keyboard);
            if (action.HasValue) router.Submit(action.Value);
        }

        static GameAction? Read(Keyboard k)
        {
            if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) return GameAction.Up;
            if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) return GameAction.Down;
            if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) return GameAction.Left;
            if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) return GameAction.Right;
            if (k.spaceKey.wasPressedThisFrame) return GameAction.Wait;
            if (k.zKey.wasPressedThisFrame) return GameAction.Undo;
            if (k.rKey.wasPressedThisFrame) return GameAction.Reset;
            if (k.hKey.wasPressedThisFrame) return GameAction.Hint;
            return null;
        }
#endif
    }
}
