using System.Collections;
using UnityEngine;

public class ShuffleAnimator : MonoBehaviour
{
    [SerializeField] private RectTransform card1;
    [SerializeField] private RectTransform card2;
    [SerializeField] private RectTransform card3;

    [SerializeField] private float duration = 0.6f;
    [SerializeField] private float spreadX = 90f;
    [SerializeField] private float rot = 18f;

    public IEnumerator Play()
    {
        gameObject.SetActive(true);

        // reset
        ResetCard(card1);
        ResetCard(card2);
        ResetCard(card3);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float s = Mathf.Sin(t * Mathf.PI * 2f); // ileri geri

            // card1 sola, card3 saða, card2 merkezde
            card1.anchoredPosition = new Vector2(-spreadX * s, 0f);
            card3.anchoredPosition = new Vector2(spreadX * s, 0f);

            card1.localRotation = Quaternion.Euler(0, 0, -rot * s);
            card3.localRotation = Quaternion.Euler(0, 0, rot * s);

            // ortadaki hafif scale pulse
            float pulse = 1f + 0.06f * Mathf.Abs(s);
            card2.localScale = Vector3.one * pulse;

            yield return null;
        }

        // kapanýþ
        ResetCard(card1);
        ResetCard(card2);
        ResetCard(card3);

        gameObject.SetActive(false);
    }

    private void ResetCard(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchoredPosition = Vector2.zero;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
        rt.SetAsLastSibling();
    }
}
