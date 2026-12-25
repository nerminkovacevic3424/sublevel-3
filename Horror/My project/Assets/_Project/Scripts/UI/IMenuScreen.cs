namespace HorrorGame.UI
{
    /// <summary>A full-screen UI (note, inventory, pause menu, settings, ending) driven by MenuStack.</summary>
    public interface IMenuScreen
    {
        /// <summary>Freeze the game (Time.timeScale = 0) while this screen is open.</summary>
        bool PausesGame { get; }
        /// <summary>Show the mouse cursor (screens with buttons and sliders).</summary>
        bool UsesCursor { get; }
        /// <summary>-1 = up, +1 = down. Screens with buttons can ignore it (the EventSystem navigates).</summary>
        void OnNavigate(int direction);
        void OnSubmit();
        void OnBack();
    }
}
