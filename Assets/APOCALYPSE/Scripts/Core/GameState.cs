namespace Apocalypse.Core
{
    public enum GameState
    {
        Boot,
        MainMenu,
        Loading,
        Playing,
        Paused,
        GameOver,
        Victory // reserved; survival mode ends on death
    }
}
