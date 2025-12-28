using UnityEngine;

[CreateAssetMenu(menuName = "Cards/Card Definition", fileName = "Card_")]
public class CardDefinition : ScriptableObject
{
    [Header("Identity")]
    public string id;
    public string displayName;

    [Header("Visuals (later)")]
    public Sprite frontSprite;
    public Sprite backSprite;
}
