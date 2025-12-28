using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardView : MonoBehaviour
{
    [Header("UI Refs")]
    [SerializeField] private Image cardImage;
    [SerializeField] private TMP_Text nameText;

    [Header("Fallback Colors (if no sprites)")]
    [SerializeField] private Color frontColor = Color.white;
    [SerializeField] private Color backColor = new Color(0.15f, 0.15f, 0.15f, 1f);

    [Header("Selection")]
    [SerializeField] private Color selectedTint = new Color(1f, 0.95f, 0.6f, 1f);
    private Color normalTint = Color.white;

    public CardDefinition Data { get; private set; }
    public bool IsFaceDown { get; private set; }

    public event Action<CardView> Clicked;


    private Color originalColor = Color.white;


    public void Bind(CardDefinition data, bool faceDown)
    {
        Data = data;
        if (cardImage != null) originalColor = cardImage.color;
        SetFaceDown(faceDown);

        if (nameText != null)
            nameText.text = data != null ? data.displayName : "";
    }

    public void SetFaceDown(bool faceDown)
    {
        IsFaceDown = faceDown;
        if (cardImage == null) return;

        // Sprite varsa sprite, yoksa renkle goster
        Sprite spriteToUse = null;

        if (Data != null)
            spriteToUse = faceDown ? Data.backSprite : Data.frontSprite;

        if (spriteToUse != null)
        {
            cardImage.sprite = spriteToUse;
            cardImage.color = Color.white;
        }
        else
        {
            cardImage.sprite = null;
            cardImage.color = faceDown ? backColor : frontColor;
        }

        // Isim metni gorunurlugu
        if (nameText != null)
        {
            nameText.gameObject.SetActive(!faceDown);
            nameText.color = Color.black;
        }
    }

    public void SetSelectedVisual(bool selected)
    {
        if (cardImage == null) return;
        if (IsFaceDown) return; // kapaliyken tint istemiyorsan
        cardImage.color = selected ? selectedTint : normalTint;
    }

    public void HandleClick()
    {
        Clicked?.Invoke(this);
    }


    public void SetResultTint(Color c)
    {
        if (cardImage == null) return;
        cardImage.color = c;
    }

    public void ResetTint()
    {
        if (cardImage == null) return;
        cardImage.color = Color.white; // sprite yoksa beyaz; istersen originalColor da kullanabiliriz
    }
}
