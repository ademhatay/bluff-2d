using UnityEngine;

public class MainMenuUI : MonoBehaviour
{
    public void OnPlayPressed()
    {
        SceneLoader.LoadGame();
    }
}
