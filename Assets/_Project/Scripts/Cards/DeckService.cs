using System;
using System.Collections.Generic;
using UnityEngine;

public class DeckService
{
    private readonly System.Random rng = new System.Random();
    private readonly List<CardDefinition> deck = new List<CardDefinition>();

    public int Count => deck.Count;

    public void BuildStandardDeck(CardDatabase db)
    {
        deck.Clear();

        // Liar's Bar benzeri örnek: 6 Ace, 6 King, 6 Queen, 2 Joker = 20 kart
        CardDefinition ace = db.allCards.Find(c => c.id == "ace");
        CardDefinition king = db.allCards.Find(c => c.id == "king");
        CardDefinition queen = db.allCards.Find(c => c.id == "queen");
        CardDefinition joker = db.allCards.Find(c => c.id == "joker");

        AddMany(ace, 6);
        AddMany(king, 6);
        AddMany(queen, 6);
        AddMany(joker, 2);
    }

    private void AddMany(CardDefinition card, int count)
    {
        if (card == null) return;
        for (int i = 0; i < count; i++)
            deck.Add(card);
    }

    public void Shuffle()
    {
        // Fisher-Yates
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
    }

    public CardDefinition Draw()
    {
        if (deck.Count == 0) return null;
        var top = deck[0];
        deck.RemoveAt(0);
        return top;
    }

    public List<CardDefinition> DrawMany(int n)
    {
        var result = new List<CardDefinition>(n);
        for (int i = 0; i < n; i++)
        {
            var c = Draw();
            if (c != null) result.Add(c);
        }
        return result;
    }
}
