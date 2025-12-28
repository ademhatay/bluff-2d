using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class ConfirmDialogUIToolkit : MonoBehaviour
{
    private UIDocument doc;
    private VisualElement root;
    private VisualElement overlay;
    private VisualElement dialog;
    private Label titleLabel;
    private Label messageLabel;
    private Button yesButton;
    private Button noButton;

    private Action pendingYes;
    private Action pendingNo;
    private bool isOpen = false;

    [Header("Animation")]
    [SerializeField] private float popDuration = 0.14f;
    [SerializeField] private float startScale = 0.90f;

    private void Awake()
    {
        doc = GetComponent<UIDocument>();
        if (doc == null)
        {
            Debug.LogWarning("[ConfirmDialog] UIDocument component bulunamadi!");
            return;
        }

        root = doc.rootVisualElement;
        if (root == null)
        {
            Debug.LogWarning("[ConfirmDialog] rootVisualElement null!");
            return;
        }

        // UXML'deki GERCEK name'ler ile eslesme
        overlay = root.Q<VisualElement>("ConfirmOverlay");
        
        // overlay icinden ara (nested elements)
        if (overlay != null)
        {
            dialog = overlay.Q<VisualElement>("ConfirmPanel");
            titleLabel = overlay.Q<Label>("titleLabel");
            messageLabel = overlay.Q<Label>("messageLabel");
            yesButton = overlay.Q<Button>("yesButton");
            noButton = overlay.Q<Button>("noButton");
        }

        // Debug: Hangileri bulundu?
        Debug.Log($"[ConfirmDialog] overlay={overlay != null} dialog={dialog != null} title={titleLabel != null} msg={messageLabel != null} yes={yesButton != null} no={noButton != null}");

        // PickingMode ayarla - tiklamalarin calismasi icin
        if (overlay != null)
        {
            overlay.pickingMode = PickingMode.Position;
            overlay.style.display = DisplayStyle.None;
        }

        if (dialog != null)
        {
            dialog.pickingMode = PickingMode.Position;
        }
    }

    private void OnEnable()
    {
        // Overlay'i gizle (flicker onleme)
        if (overlay != null)
            overlay.style.display = DisplayStyle.None;
        isOpen = false;

        // Butonlari OnEnable'da bagla
        if (yesButton != null)
            yesButton.clicked += OnYesClicked;

        if (noButton != null)
            noButton.clicked += OnNoClicked;
    }

    private void OnDisable()
    {
        // Butonlari OnDisable'da coz
        if (yesButton != null)
            yesButton.clicked -= OnYesClicked;

        if (noButton != null)
            noButton.clicked -= OnNoClicked;
    }

    private void OnYesClicked()
    {
        Debug.Log("[ConfirmDialog] YES clicked");
        
        if (!isOpen) return;
        var action = pendingYes;
        Close();
        action?.Invoke();
    }

    private void OnNoClicked()
    {
        Debug.Log("[ConfirmDialog] NO clicked");
        
        if (!isOpen) return;
        var action = pendingNo;
        Close();
        action?.Invoke();
    }

    public void Show(string title, string message, Action yes, Action no = null)
    {
        Debug.Log($"[ConfirmDialog] Show called: {title}");
        
        pendingYes = yes;
        pendingNo = no;

        if (titleLabel != null)
            titleLabel.text = title;
        else
            Debug.LogWarning("[ConfirmDialog] titleLabel null!");

        if (messageLabel != null)
            messageLabel.text = message;
        else
            Debug.LogWarning("[ConfirmDialog] messageLabel null!");

        if (overlay != null)
        {
            overlay.style.display = DisplayStyle.Flex;
            Debug.Log("[ConfirmDialog] Overlay gosterildi");
        }
        else
        {
            Debug.LogWarning("[ConfirmDialog] overlay null!");
        }

        isOpen = true;
        StartCoroutine(PopIn());
    }

    public void Close()
    {
        Debug.Log("[ConfirmDialog] Close called");
        
        isOpen = false;
        pendingYes = null;
        pendingNo = null;

        if (overlay != null)
            overlay.style.display = DisplayStyle.None;
    }

    private IEnumerator PopIn()
    {
        if (dialog == null) yield break;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / popDuration;
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float scale = Mathf.Lerp(startScale, 1f, eased);
            dialog.style.scale = new Scale(new Vector2(scale, scale));
            yield return null;
        }
        dialog.style.scale = new Scale(Vector2.one);
    }
}
