using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HandUI : MonoBehaviour
{
    [SerializeField] private Transform container;
    [SerializeField] private CardView cardViewPrefab;

    private readonly List<CardView> spawned = new List<CardView>();

    public event Action<CardView> CardClicked;

    public Transform Container => container;
    public RectTransform ContainerRect => container as RectTransform;

    public void Clear()
    {
        for (int i = 0; i < spawned.Count; i++)
        {
            if (spawned[i] != null)
                Destroy(spawned[i].gameObject);
        }
        spawned.Clear();
    }

    public void ShowCards(List<CardDefinition> cards, bool faceDown)
    {
        Clear();

        foreach (var card in cards)
        {
            var view = Instantiate(cardViewPrefab, container);
            view.Bind(card, faceDown);

            // Click event
            view.Clicked += OnCardViewClicked;

            spawned.Add(view);
        }
    }

    public CardView SpawnCard(CardDefinition card, bool faceDown, bool clickable)
    {
        var view = Instantiate(cardViewPrefab, container);
        view.Bind(card, faceDown);

        if (clickable)
        {
            view.Clicked += OnCardViewClicked;
        }
        else
        {
            // Rakip kartlarinin tiklanmasin
            var btn = view.GetComponent<Button>();
            if (btn != null) btn.interactable = false;
        }

        spawned.Add(view);
        return view;
    }

    public void Unregister(CardView view)
    {
        if (view == null) return;

        view.Clicked -= OnCardViewClicked; // unsubscribe click event
        spawned.Remove(view);              // detach from list so Clear will not destroy
    }

    public void UnregisterMany(List<CardView> views)
    {
        for (int i = 0; i < views.Count; i++)
            Unregister(views[i]);
    }

    private void OnCardViewClicked(CardView view)
    {
        CardClicked?.Invoke(view);
    }

    public List<CardView> GetSpawnedViews() => spawned;

    public Vector3 GetWorldPositionForIndex(int index, int total)
    {
        var rt = container as RectTransform;
        if (rt == null) return container.position;

        // Container’ýn geniþliði içinde eþit aralýkla daðýt
        float width = rt.rect.width;
        float padding = width * 0.08f;
        float usable = Mathf.Max(10f, width - padding * 2f);

        float t = (total <= 1) ? 0.5f : (float)index / (total - 1);
        float xLocal = Mathf.Lerp(-usable / 2f, usable / 2f, t);

        Vector3 local = new Vector3(xLocal, 0f, 0f);
        return rt.TransformPoint(local);
    }


}
