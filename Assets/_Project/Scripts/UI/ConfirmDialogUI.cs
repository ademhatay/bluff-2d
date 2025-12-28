using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ConfirmDialogUI : MonoBehaviour
{
    [SerializeField] private GameObject overlayRoot;     // ConfirmOverlay
    [SerializeField] private RectTransform dialogRoot;   // ConfirmDialog
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("Anim")]
    [SerializeField] private float popDuration = 0.14f;
    [SerializeField] private float startScale = 0.90f;

    private Action pendingYes;
    private Action pendingNo;
    private bool isOpen = false;

    private void Awake()
    {
        if (overlayRoot != null)
            overlayRoot.SetActive(false);

        if (yesButton != null)
        {
            yesButton.onClick.RemoveAllListeners();
            yesButton.onClick.AddListener(OnYesClicked);
        }

        if (noButton != null)
        {
            noButton.onClick.RemoveAllListeners();
            noButton.onClick.AddListener(OnNoClicked);
        }
    }

    private void OnYesClicked()
    {
        if (!isOpen) return;
        
        // Aksiyonu kaydet, sonra kapat, sonra cagir
        var action = pendingYes;
        Close();
        action?.Invoke();
    }

    private void OnNoClicked()
    {
        if (!isOpen) return;
        
        // Aksiyonu kaydet, sonra kapat, sonra cagir
        var action = pendingNo;
        Close();
        action?.Invoke();
    }

    public void Show(string title, string message, Action yes, Action no = null)
    {
        pendingYes = yes;
        pendingNo = no;

        if (titleText != null)
            titleText.text = title;
        
        if (messageText != null)
            messageText.text = message;

        if (overlayRoot != null)
            overlayRoot.SetActive(true);
        
        isOpen = true;

        StopAllCoroutines();
        StartCoroutine(PopIn());
    }

    public void Close()
    {
        isOpen = false;
        pendingYes = null;
        pendingNo = null;
        
        if (overlayRoot != null)
            overlayRoot.SetActive(false);
    }

    private IEnumerator PopIn()
    {
        if (dialogRoot == null) yield break;
        
        dialogRoot.localScale = Vector3.one * startScale;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / popDuration;
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            dialogRoot.localScale = Vector3.Lerp(Vector3.one * startScale, Vector3.one, eased);
            yield return null;
        }

        dialogRoot.localScale = Vector3.one;
    }
}
