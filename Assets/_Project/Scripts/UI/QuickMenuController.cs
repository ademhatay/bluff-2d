using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class QuickMenuController : MonoBehaviour
{
    [Header("Toggle Button")]
    [SerializeField] private Button menuToggleButton;
    [SerializeField] private Image menuToggleIcon;
    [SerializeField] private Sprite barsSprite;
    [SerializeField] private Sprite closeSprite;

    [Header("Panel")]
    [SerializeField] private RectTransform panel;

    [Header("Menu Items")]
    [SerializeField] private QuickMenuItem[] menuItems;

    [Header("Animation")]
    [SerializeField] private float animDuration = 0.18f;
    [SerializeField] private float dropDistance = 24f;

    [Header("Icon Animation")]
    [SerializeField] private float iconAnimDuration = 0.10f;
    [SerializeField] private float iconMinScale = 0.85f;
    [SerializeField] private float iconRotateDeg = 0f;
    private Coroutine iconCo;

    // ConfirmDialog lazy loading ile bulunur
    private ConfirmDialogUIToolkit _confirmDialog;
    private bool _confirmDialogSearched = false;

    private ConfirmDialogUIToolkit GetConfirmDialog()
    {
        if (!_confirmDialogSearched)
        {
            _confirmDialog = FindAnyObjectByType<ConfirmDialogUIToolkit>(FindObjectsInactive.Include);
            _confirmDialogSearched = true;
        }
        return _confirmDialog;
    }

    private bool isOpen = false;
    private bool isAnimating = false;

    // Panel pozisyonlari (drift onleme)
    private Vector2 panelClosedPos;
    private Vector2 panelOpenPos;

    // Ayarlar
    private const string PREF_AUDIO = "audio_enabled";

    private void Awake()
    {

        if (menuToggleButton != null)
        {
            menuToggleButton.onClick.RemoveAllListeners();
            menuToggleButton.onClick.AddListener(Toggle);
        }

        // Menu item'lari bagla
        if (menuItems != null)
        {
            foreach (var item in menuItems)
            {
                if (item == null || item.button == null) continue;

                item.button.onClick.RemoveAllListeners();

                // Capture for lambda
                var capturedItem = item;

                // Action tipine gore listener ekle
                switch (item.actionType)
                {
                    case QuickMenuActionType.ToggleAudio:
                        item.button.onClick.AddListener(() => ToggleAudio(capturedItem));
                        break;
                    case QuickMenuActionType.RestartGame:
                        item.button.onClick.AddListener(() => DoRestartGame(capturedItem));
                        break;
                    case QuickMenuActionType.ExitToMenu:
                        item.button.onClick.AddListener(() => GoToMenu(capturedItem));
                        break;
                    case QuickMenuActionType.Custom:
                        item.button.onClick.AddListener(() => DoCustomAction(capturedItem));
                        break;
                }
            }
        }

        // Audio durumunu baslat
        bool audioEnabled = PlayerPrefs.GetInt(PREF_AUDIO, 1) == 1;
        ApplyAudioState(audioEnabled);

        // Panel pozisyonlarini bir kere hesapla
        if (panel != null)
        {
            panelClosedPos = panel.anchoredPosition;
            panelOpenPos = panelClosedPos + new Vector2(0f, -dropDistance);

            // Panel kapali baslasin
            panel.gameObject.SetActive(false);
            panel.localScale = Vector3.zero;
            panel.anchoredPosition = panelClosedPos;
        }

        isOpen = false;
        if (menuToggleIcon != null)
            menuToggleIcon.sprite = barsSprite;
    }

    public void Toggle()
    {
        if (isAnimating) return;
        StartCoroutine(AnimateOpenClose(!isOpen));
    }

    private IEnumerator AnimateOpenClose(bool open)
    {
        isAnimating = true;

        if (open)
        {
            panel.gameObject.SetActive(true);
            panel.localScale = Vector3.zero;
            panel.anchoredPosition = panelClosedPos;
        }

        Vector3 startScale = open ? Vector3.zero : Vector3.one;
        Vector3 endScale = open ? Vector3.one : Vector3.zero;

        Vector2 fromPos = open ? panelClosedPos : panelOpenPos;
        Vector2 toPos = open ? panelOpenPos : panelClosedPos;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / animDuration;
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            panel.localScale = Vector3.Lerp(startScale, endScale, eased);
            panel.anchoredPosition = Vector2.Lerp(fromPos, toPos, eased);

            yield return null;
        }

        isOpen = open;
        SetIcon(isOpen);

        if (!isOpen)
        {
            panel.localScale = Vector3.zero;
            panel.anchoredPosition = panelClosedPos;
            panel.gameObject.SetActive(false);
        }

        isAnimating = false;
    }

    private void SetIcon(bool open)
    {
        if (menuToggleIcon == null) return;

        if (iconCo != null) StopCoroutine(iconCo);
        iconCo = StartCoroutine(AnimateIconSwap(open ? closeSprite : barsSprite));
    }

    private IEnumerator AnimateIconSwap(Sprite target)
    {
        var rt = menuToggleIcon.rectTransform;
        Vector3 startScale = rt.localScale;
        Quaternion startRot = rt.localRotation;

        // 1) kucult
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / iconAnimDuration;
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            float s = Mathf.Lerp(1f, iconMinScale, eased);
            rt.localScale = new Vector3(s, s, 1f);

            if (iconRotateDeg != 0f)
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(0f, iconRotateDeg, eased));

            yield return null;
        }

        // 2) sprite degistir
        menuToggleIcon.sprite = target;

        // 3) geri buyut
        t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / iconAnimDuration;
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            float s = Mathf.Lerp(iconMinScale, 1f, eased);
            rt.localScale = new Vector3(s, s, 1f);

            if (iconRotateDeg != 0f)
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(iconRotateDeg, 0f, eased));

            yield return null;
        }

        rt.localScale = startScale;
        rt.localRotation = startRot;
        iconCo = null;
    }

    // ========== ACTION HANDLERS ==========

    private void ToggleAudio(QuickMenuItem item)
    {
        // Audio toggle onay gerektirmez
        bool audioEnabled = PlayerPrefs.GetInt(PREF_AUDIO, 1) == 1;
        audioEnabled = !audioEnabled;

        PlayerPrefs.SetInt(PREF_AUDIO, audioEnabled ? 1 : 0);
        PlayerPrefs.Save();

        ApplyAudioState(audioEnabled);

        // Icon degistir (sadece toggle item icin)
        if (item.toggleSettings != null && item.toggleSettings.icon != null)
        {
            item.toggleSettings.icon.sprite = audioEnabled 
                ? item.toggleSettings.onSprite 
                : item.toggleSettings.offSprite;
        }
    }

    private void ApplyAudioState(bool enabled)
    {
        AudioListener.volume = enabled ? 1f : 0f;

        // Tum audio toggle item'larinin iconlarini guncelle
        if (menuItems == null) return;
        
        foreach (var item in menuItems)
        {
            if (item == null) continue;
            if (item.actionType == QuickMenuActionType.ToggleAudio && 
                item.toggleSettings != null && 
                item.toggleSettings.icon != null)
            {
                item.toggleSettings.icon.sprite = enabled 
                    ? item.toggleSettings.onSprite 
                    : item.toggleSettings.offSprite;
            }
        }
    }

    private void DoRestartGame(QuickMenuItem item)
    {
        CloseMenuInstant();

        var dialog = GetConfirmDialog();

        // Onay gerektiriyorsa dialog goster
        if (item.requiresConfirm && dialog != null)
        {
            // Dialog GameObject'ini aktif et
            dialog.gameObject.SetActive(true);
            
            dialog.Show(
                title: item.confirmTitle,
                message: item.confirmMessage,
                yes: () =>
                {
                    var gm = FindFirstObjectByType<GameManager>();
                    if (gm != null) gm.RestartGamePublic();
                },
                no: null
            );
            return;
        }

        // Onay gerekmiyorsa direkt calistir
        var gameManager = FindFirstObjectByType<GameManager>();
        if (gameManager != null) gameManager.RestartGamePublic();
    }

    private void GoToMenu(QuickMenuItem item)
    {
        CloseMenuInstant();

        var dialog = GetConfirmDialog();

        // Onay gerektiriyorsa dialog goster
        if (item.requiresConfirm && dialog != null)
        {
            // Dialog GameObject'ini aktif et
            dialog.gameObject.SetActive(true);
            
            dialog.Show(
                title: item.confirmTitle,
                message: item.confirmMessage,
                yes: () => SceneLoader.LoadMainMenu(),
                no: null
            );
            return;
        }

        // Onay gerekmiyorsa direkt git
        SceneLoader.LoadMainMenu();
    }

    private void DoCustomAction(QuickMenuItem item)
    {
        CloseMenuInstant();

        var dialog = GetConfirmDialog();

        // Onay gerektiriyorsa dialog goster
        if (item.requiresConfirm && dialog != null)
        {
            // Dialog GameObject'ini aktif et
            dialog.gameObject.SetActive(true);
            
            dialog.Show(
                title: item.confirmTitle,
                message: item.confirmMessage,
                yes: () => item.customAction?.Invoke(),
                no: null
            );
            return;
        }

        // Onay gerekmiyorsa direkt calistir
        item.customAction?.Invoke();
    }

    private void CloseMenuInstant()
    {
        if (!isAnimating)
        {
            isOpen = false;
            if (menuToggleIcon != null)
                menuToggleIcon.sprite = barsSprite;
            if (panel != null)
            {
                panel.localScale = Vector3.zero;
                panel.anchoredPosition = panelClosedPos;
                panel.gameObject.SetActive(false);
            }
        }
    }
}

// ========== ENUM ==========
public enum QuickMenuActionType
{
    ToggleAudio,
    RestartGame,
    ExitToMenu,
    Custom
}

// ========== TOGGLE SETTINGS (sadece toggle'lar icin) ==========
[Serializable]
public class ToggleSettings
{
    public Image icon;
    public Sprite onSprite;
    public Sprite offSprite;
}

// ========== MENU ITEM ==========
[Serializable]
public class QuickMenuItem
{
    public string label;
    public Button button;
    public QuickMenuActionType actionType;

    [Header("Toggle Settings (Audio, Vibration etc.)")]
    public ToggleSettings toggleSettings;

    [Header("Confirm Dialog (Optional)")]
    public bool requiresConfirm;
    public string confirmTitle;
    public string confirmMessage;

    [Header("Custom Action")]
    public UnityEvent customAction;
}
