using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ConNuoc.Game
{
    /// <summary>
    /// Settings screen: sound, music and haptics on/off (§9). Each change is applied at once and saved in
    /// the progress JSON. Lives on an always-active object; <see cref="panel"/> is what shows and hides.
    /// </summary>
    public sealed class SettingsView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Button soundButton;
        [SerializeField] Button musicButton;
        [SerializeField] Button hapticsButton;
        [SerializeField] Button closeButton;
        [SerializeField] Color onColor = new Color(0.18f, 0.53f, 0.76f);
        [SerializeField] Color offColor = new Color(0.25f, 0.3f, 0.36f);

        public event Action Closed;

        public bool IsOpen => panel.activeSelf;

        void Awake()
        {
            soundButton.onClick.AddListener(() => Change(s => s.sound = !s.sound));
            musicButton.onClick.AddListener(() => Change(s => s.music = !s.music));
            hapticsButton.onClick.AddListener(() => Change(s => s.haptics = !s.haptics));
            closeButton.onClick.AddListener(Close);
            panel.SetActive(false);
        }

        public void Open()
        {
            Refresh();
            panel.SetActive(true);
        }

        public void Close()
        {
            if (!panel.activeSelf) return;
            panel.SetActive(false);
            Closed?.Invoke();
        }

        void Change(Action<SettingsData> edit)
        {
            edit(ProgressService.Current.settings);
            ProgressService.ApplySettings();
            ProgressService.Save();
            Refresh();
        }

        void Refresh()
        {
            var settings = ProgressService.Current.settings;
            Show(soundButton, settings.sound);
            Show(musicButton, settings.music);
            Show(hapticsButton, settings.haptics);
        }

        void Show(Button button, bool on)
        {
            ((Image)button.targetGraphic).color = on ? onColor : offColor;
            button.GetComponentInChildren<TMP_Text>().text = on ? "Bật" : "Tắt";
        }
    }
}
