using ConNuoc.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ConNuoc.Game
{
    /// <summary>
    /// Title screen (3D remake, owner's request, NOTES.md): Chơi opens the island map, Cài đặt the settings,
    /// Thoát asks "Thoát trò chơi?". Android Back here asks to quit (§9, the title screen).
    /// </summary>
    public class MenuView : MonoBehaviour
    {
        public const string MenuScene = "Menu";
        public const string MapScene = "LevelSelect";

        // ---- Inspector ----
        [SerializeField] Button playButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;
        [SerializeField] SettingsView settings;
        [SerializeField] GameObject quitDialog;
        [SerializeField] Button quitYesButton;
        [SerializeField] Button quitNoButton;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            ProgressService.ApplySettings();
            playButton.onClick.AddListener(() => SceneManager.LoadScene(MapScene));
            settingsButton.onClick.AddListener(settings.Open);
            quitButton.onClick.AddListener(() => quitDialog.SetActive(true));
            quitYesButton.onClick.AddListener(Quit);
            quitNoButton.onClick.AddListener(() => quitDialog.SetActive(false));
            quitDialog.SetActive(false);
        }

        // Update is called once per frame
        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnBack();
        }

        // ---- Helpers ----
        void OnBack()
        {
            if (settings.IsOpen) settings.Close();
            else if (quitDialog.activeSelf) quitDialog.SetActive(false);
            else if (BackButton.Resolve(AppScreen.Title) == BackResult.AskQuit) quitDialog.SetActive(true);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; // Application.Quit does nothing in the Editor
#else
            Application.Quit();
#endif
        }
    }
}
