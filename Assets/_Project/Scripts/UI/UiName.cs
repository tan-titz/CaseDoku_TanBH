namespace CaseDoku.UI
{
    // Every screen and popup. The enum name is also the Addressables address of the window prefab.
    // Screen codes (S04, S09...) refer to the Wireframe v4 / Skin A frames in Figma.
    public enum UiName
    {
        None = 0,

        Main = 1,           // S01 Home, S02/S03 story and case select, Stats/Daily/Shop tabs, bottom bar
        GameScreen = 3,     // S04
        Solved = 4,         // S10
        Failed = 5,         // S09

        Settings = 20,      // S14
        Confirm = 21,       // S17 and other yes/no dialogs
        HowToPlay = 22,     // S05
        Hearts = 23,        // S08 (out of hearts / hearts from the header)
        Hints = 24,         // S07 (no hints left)
        DailyReward = 25,   // S21 (Daily finished: streak reward)
        RankUp = 26,        // S23 (a new rank after Solved)
        NewSuspect = 27,    // S22 (a collection card unlocked by a solve)
        Collection = 28,    // S16 (suspect collection, full screen)
        Plot = 29,          // S19 (a story's plot, full screen)
        NewStory = 30,      // S20 (the next story opened)
        AdPreview = 31,     // test ad shown in place of a real one (PreviewAdService)
        Tutorial = 32,      // S15 (after the guided first case, Settings)
        GameMenu = 33,      // S14-G (gear in the game's top bar: settings, How to play, Replay, Home)
    }
}
