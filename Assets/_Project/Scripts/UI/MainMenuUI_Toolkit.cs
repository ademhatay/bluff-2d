using UnityEngine;
using UnityEngine.UIElements;

public class MainMenuUI_Toolkit : MonoBehaviour
{
    private UIDocument doc;

    private void Awake()
    {
        doc = GetComponent<UIDocument>();
        var root = doc.rootVisualElement;

        var btnQuick = root.Q<Button>("btnQuick");
        var btnCreateRoom = root.Q<Button>("btnCreateRoom");
        var btnTutorial = root.Q<Button>("btnTutorial");

        if (btnQuick != null)
            btnQuick.clicked += OnQuickGame;

        if (btnCreateRoom != null)
            btnCreateRoom.clicked += OnCreateRoom;

        if (btnTutorial != null)
            btnTutorial.clicked += OnTutorial;
    }

    private void OnQuickGame()
    {
        // senin SceneLoader
        SceneLoader.LoadGame();
    }

    private void OnCreateRoom()
    {
        Debug.Log("Oda Kur - şimdilik offline");
        // ileride online menüsü
    }

    private void OnTutorial()
    {
        Debug.Log("Öğretici - sonra ekleriz");
        // tutorial panel aç
    }
}
