namespace ConNuoc.Input
{
    public enum AppScreen { Title, Level, PauseMenu, Map }

    public enum BackResult { OpenPause, ClosePause, AskQuit, GoBack }

    /// <summary>
    /// Android Back / back gesture (§9): pause in a level, never Undo; on the map (a menu) go back to the title
    /// screen; on the title screen ask whether to quit (3D remake: the title Menu scene, NOTES.md).
    /// </summary>
    public static class BackButton
    {
        public static BackResult Resolve(AppScreen screen)
        {
            switch (screen)
            {
                case AppScreen.Level: return BackResult.OpenPause;
                case AppScreen.PauseMenu: return BackResult.ClosePause;
                case AppScreen.Map: return BackResult.GoBack;
                default: return BackResult.AskQuit;
            }
        }
    }
}
