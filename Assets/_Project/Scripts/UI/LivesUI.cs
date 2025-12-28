using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LivesUI : MonoBehaviour
{
    [SerializeField] private Transform container;
    [SerializeField] private Image heartPrefab;

    [Header("Colors")]
    [SerializeField] private Color filledColor = new Color(0.9f, 0.2f, 0.2f, 1f);
    [SerializeField] private Color emptyColor = new Color(0.3f, 0.3f, 0.3f, 1f);

    private readonly List<Image> hearts = new List<Image>();

    public void Build(int maxLives)
    {
        Clear();
        for (int i = 0; i < maxLives; i++)
        {
            var h = Instantiate(heartPrefab, container);
            hearts.Add(h);
        }
    }

    public void SetLives(int currentLives)
    {
        for (int i = 0; i < hearts.Count; i++)
        {
            bool filled = i < currentLives;
            hearts[i].color = filled ? filledColor : emptyColor;
        }
    }

    private void Clear()
    {
        for (int i = 0; i < hearts.Count; i++)
        {
            if (hearts[i] != null) Destroy(hearts[i].gameObject);
        }
        hearts.Clear();
    }
}
