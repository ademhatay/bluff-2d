using UnityEngine;

public static class SceneLoader
{
    public const string MainMenu = "MainMenu";
    public const string Game = "Game";

    public static void LoadMainMenu()
    {
        if (SceneTransition.I != null)
            SceneTransition.I.LoadScene(MainMenu);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(MainMenu);
    }

    public static void LoadGame()
    {
        if (SceneTransition.I != null)
            SceneTransition.I.LoadScene(Game);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(Game);
    }
}
