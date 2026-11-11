using System;
using ConNuoc.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ConNuoc.Game
{
    /// <summary>
    /// A button that acts on hold (§9). Repeat: fires on press, then every 0.15 s (Undo).
    /// Confirm: fires only after 0.6 s with a progress ring; a quick tap raises ShortTapped (Reset).
    /// </summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum HoldMode { Repeat, Confirm }

        [SerializeField] HoldMode mode = HoldMode.Repeat;
        [SerializeField] Image progressRing;

        public event Action Fired;
        public event Action ShortTapped;

        readonly HoldToRepeat repeat = new HoldToRepeat();
        readonly HoldToConfirm confirm = new HoldToConfirm();

        public bool IsHeld => mode == HoldMode.Repeat ? repeat.IsHolding : confirm.IsHolding;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (mode == HoldMode.Repeat) Fire(repeat.Press(Now));
            else confirm.Press(Now);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (mode == HoldMode.Repeat) repeat.Release();
            else if (confirm.Release()) ShortTapped?.Invoke();
            SetRing(0f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            repeat.Release();
            confirm.Cancel();
            SetRing(0f);
        }

        void Update()
        {
            if (mode == HoldMode.Repeat)
            {
                Fire(repeat.Tick(Now));
                return;
            }
            if (!confirm.IsHolding) return;
            SetRing(confirm.Progress(Now));
            if (confirm.Tick(Now)) Fire(1);
        }

        void Fire(int times)
        {
            for (int i = 0; i < times; i++) Fired?.Invoke();
        }

        void SetRing(float amount)
        {
            if (progressRing != null) progressRing.fillAmount = amount;
        }

        static float Now => Time.unscaledTime;
    }
}
