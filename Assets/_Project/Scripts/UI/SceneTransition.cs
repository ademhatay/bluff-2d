using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransition : MonoBehaviour
{
    public static SceneTransition I { get; private set; }

    [Header("Refs")]
    [SerializeField] private Image fadeImage;    // full screen black alpha
    [SerializeField] private Image radialImage;  // optional filled radial

    [Header("Logo (optional)")]
    [SerializeField] private GameObject logoRoot;
    [SerializeField] private CanvasGroup logoGroup; // LogoRoot uzerindeki CanvasGroup

    [Header("Timing")]
    [SerializeField] private float closeDuration = 0.22f;
    [SerializeField] private float openDuration = 0.28f;
    [SerializeField] private float logoFadeOutDuration = 0.18f;
    [SerializeField] private float holdAfterLoadSeconds = 1.2f;

    private bool isTransitioning = false;

    // Dışarıdan erişim için
    public bool IsTransitioning => isTransitioning;

    private void Awake()
    {
        if (I != null)
        {
            Destroy(gameObject);
            return;
        }
        I = this;
        DontDestroyOnLoad(gameObject);

        // Başlangıç: açık (görünmez)
        if (fadeImage != null) SetAlpha(fadeImage, 0f);
        if (radialImage != null) radialImage.fillAmount = 0f;
        if (logoRoot != null) logoRoot.SetActive(false);
        if (logoGroup != null) logoGroup.alpha = 0f;
    }

    public void LoadScene(string sceneName)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine(sceneName));
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        isTransitioning = true;

        // 1) Close (fade to black + show logo)
        yield return Close();

        // 2) Load scene
        yield return SceneManager.LoadSceneAsync(sceneName);

        // 3) Hold (logo + siyah ekranda bekle)
        if (holdAfterLoadSeconds > 0f)
            yield return new WaitForSecondsRealtime(holdAfterLoadSeconds);

        // 4) Open (fade from black + hide logo)
        yield return Open();

        isTransitioning = false;
    }

    public IEnumerator Close()
    {
        if (fadeImage != null) fadeImage.gameObject.SetActive(true);
        if (logoRoot != null) logoRoot.SetActive(true);
        if (logoGroup != null) logoGroup.alpha = 1f;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / closeDuration;
            float eased = EaseInOut(Mathf.Clamp01(t));

            if (fadeImage != null) SetAlpha(fadeImage, Mathf.Lerp(0f, 1f, eased));
            yield return null;
        }

        if (fadeImage != null) SetAlpha(fadeImage, 1f);
    }

    public IEnumerator Open()
    {
        // Logo, acilma sirasinda da bir sure gorunsun
        if (logoRoot != null) logoRoot.SetActive(true);
        if (logoGroup != null) logoGroup.alpha = 1f;

        // Fade from black
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / openDuration;
            float eased = EaseInOut(Mathf.Clamp01(t));

            if (fadeImage != null) SetAlpha(fadeImage, Mathf.Lerp(1f, 0f, eased));
            yield return null;
        }

        if (fadeImage != null) SetAlpha(fadeImage, 0f);

        // Logo'yu ayrica yumusak sondur
        if (logoGroup != null)
        {
            float lt = 0f;
            while (lt < 1f)
            {
                lt += Time.unscaledDeltaTime / logoFadeOutDuration;
                float eased = EaseInOut(Mathf.Clamp01(lt));
                logoGroup.alpha = Mathf.Lerp(1f, 0f, eased);
                yield return null;
            }
            logoGroup.alpha = 0f;
        }

        if (logoRoot != null) logoRoot.SetActive(false);
    }

    // GameManager gibi scriptlerin beklemesi icin
    public IEnumerator WaitUntilFinished()
    {
        while (isTransitioning)
            yield return null;
    }

    private void SetAlpha(Image img, float a)
    {
        var c = img.color;
        c.a = a;
        img.color = c;
    }

    private float EaseInOut(float t)
    {
        // Smoothstep benzeri
        return t * t * (3f - 2f * t);
    }
}
