using System.Collections;
using TMPro;
using UnityEngine;

public class ResultPopupUI : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text text;
    [SerializeField] private float showTime = 0.9f;

    public IEnumerator Show(string message)
    {
        root.SetActive(true);
        text.text = message;

        // basit pop anim
        var rt = root.GetComponent<RectTransform>();
        rt.localScale = Vector3.one * 0.9f;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.15f;
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            rt.localScale = Vector3.Lerp(Vector3.one * 0.9f, Vector3.one, eased);
            yield return null;
        }

        yield return new WaitForSeconds(showTime);
        root.SetActive(false);
    }
}
