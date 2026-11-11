using System;
using System.Collections.Generic;
using ConNuoc.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ConNuoc.Input
{
    /// <summary>What the router needs to know about the board: where tiles are and where Mây stands.</summary>
    public interface IBoardPicker
    {
        bool TryScreenToTile(Vector2 screenPosition, out GridPos tile);
        GridPos PlayerTile { get; }
    }

    /// <summary>
    /// The single entry point for player input (§9). Board touches become swipes, adjacent taps,
    /// quick previews (non-adjacent tap) or long-press previews; buttons and the editor keyboard call
    /// <see cref="Submit"/>. Android Back arrives as the Escape key and maps to Pause, never Undo.
    /// </summary>
    public sealed class TouchInputRouter : MonoBehaviour
    {
        public event Action<GameAction> ActionRequested;
        public event Action<GridPos> PreviewStarted;
        public event Action PreviewEnded;
        public event Action<GridPos> QuickPreviewRequested;
        public event Action BackPressed;

        readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        IBoardPicker picker;
        GestureTracker tracker;
        Finger activeFinger;

        public void Bind(IBoardPicker boardPicker) => picker = boardPicker;

        /// <summary>On-screen buttons and the editor keyboard feed actions here.</summary>
        public void Submit(GameAction action) => ActionRequested?.Invoke(action);

        public void SubmitBack() => BackPressed?.Invoke();

        void OnEnable() => EnhancedTouchSupport.Enable();

        void OnDisable()
        {
            EndActiveTouch();
            EnhancedTouchSupport.Disable();
        }

        void Update()
        {
            foreach (var touch in Touch.activeTouches) HandleTouch(touch);
            if (tracker != null && activeFinger != null) Handle(tracker.Update(Time.unscaledTime));
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) SubmitBack();
        }

        void HandleTouch(Touch touch)
        {
            if (activeFinger == null && touch.phase == TouchPhase.Began) TryBegin(touch);
            if (touch.finger != activeFinger) return;

            var pos = touch.screenPosition;
            switch (touch.phase)
            {
                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    Handle(tracker.Move(pos.x, pos.y, Time.unscaledTime));
                    break;
                case TouchPhase.Ended:
                    Handle(tracker.End(pos.x, pos.y, Time.unscaledTime));
                    activeFinger = null;
                    break;
                case TouchPhase.Canceled:
                    EndActiveTouch();
                    break;
            }
        }

        void TryBegin(Touch touch)
        {
            if (picker == null || IsOverUi(touch.screenPosition)) return;
            activeFinger = touch.finger;
            tracker = new GestureTracker(ScreenInfo.DpToPixels(GestureMath.SwipeThresholdDp));
            tracker.Begin(touch.screenPosition.x, touch.screenPosition.y, Time.unscaledTime);
        }

        void EndActiveTouch()
        {
            if (activeFinger == null) return;
            activeFinger = null;
            PreviewEnded?.Invoke(); // harmless if no preview was showing
            tracker?.Cancel();
        }

        void Handle(Gesture gesture)
        {
            switch (gesture.Kind)
            {
                case GestureKind.Swipe: Submit(GameAction.Move(gesture.Direction)); break;
                case GestureKind.Tap: HandleTap(gesture); break;
                case GestureKind.LongPressStart: HandleLongPress(gesture); break;
                case GestureKind.LongPressEnd: PreviewEnded?.Invoke(); break;
            }
        }

        void HandleTap(Gesture gesture)
        {
            bool inside = picker.TryScreenToTile(new Vector2(gesture.StartX, gesture.StartY), out var tile);
            var tap = TapMapper.Map(tile, picker.PlayerTile, inside);
            if (tap.Kind == TapKind.Move) Submit(tap.Action);
            else if (tap.Kind == TapKind.Preview) QuickPreviewRequested?.Invoke(tap.Tile);
        }

        void HandleLongPress(Gesture gesture)
        {
            if (picker.TryScreenToTile(new Vector2(gesture.StartX, gesture.StartY), out var tile))
                PreviewStarted?.Invoke(tile);
        }

        bool IsOverUi(Vector2 screenPosition)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;
            uiHits.Clear();
            eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = screenPosition }, uiHits);
            return uiHits.Count > 0;
        }
    }
}
