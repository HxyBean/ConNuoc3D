namespace ConNuoc.Input
{
    public enum AppScreen { Title, Level, PauseMenu }

    public enum BackResult { OpenPause, ClosePause, AskQuit }

    /// <summary>Android Back / back gesture (§9): pause in a level, never Undo.</summary>
    public static class BackButton
    {
        public static BackResult Resolve(AppScreen screen)
        {
            switch (screen)
            {
                case AppScreen.Level: return BackResult.OpenPause;
                case AppScreen.PauseMenu: return BackResult.ClosePause;
                default: return BackResult.AskQuit;
            }
        }
    }
}
