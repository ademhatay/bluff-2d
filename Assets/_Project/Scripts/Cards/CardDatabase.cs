using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Cards/Card Database", fileName = "CardDatabase")]
public class CardDatabase : ScriptableObject
{
    public List<CardDefinition> allCards;
}
