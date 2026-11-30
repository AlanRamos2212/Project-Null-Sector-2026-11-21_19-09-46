using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Cinemática narrativa ligera al inicio (skippable).
/// </summary>
public class StoryIntroController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Text titleText;
    [SerializeField] private Text bodyText;
    [SerializeField] private Text skipHintText;
    [SerializeField] private Button skipButton;

    [Header("Flujo")]
    [SerializeField] private string nextSceneName = "01_MainMenu";
    [SerializeField] private float fadeDuration = 0.8f;
    [SerializeField] private float slideHoldDuration = 3.2f;

    [Header("Historia")]
    [SerializeField] private string[] slides =
    {
        "AÑO 2147 // SECTOR NULL\nLa corporación Heliox apagó la ciudad para ocultar sus experimentos.",
        "NULL-13, unidad androide de mantenimiento, despierta entre ruinas y sistemas corruptos.",
        "Tu lente está dañada. Tu memoria, fragmentada. Pero sigues operativo.",
        "OBJETIVO: Recupera tu equipo, sobrevive a las defensas y alcanza la zona segura."
    };

    private bool skipping;

    private void Awake()
    {
        if (skipButton != null)
        {
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(() => { AudioManager.Instance?.PlayUIClick(); Skip(); });
        }
    }

    private void Start()
    {
        StartCoroutine(PlayRoutine());
    }

    private void Update()
    {
        if (skipping) return;
        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
            pressed = Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame;
        if (!pressed && Mouse.current != null)
            pressed = Mouse.current.leftButton.wasPressedThisFrame;
        if (!pressed && Touchscreen.current != null)
            pressed = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
#else
        pressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
#endif
        if (pressed) Skip();
    }

    public void Skip()
    {
        if (skipping) return;
        skipping = true;
        StopAllCoroutines();
        StartCoroutine(FadeAndLoad());
    }

    private IEnumerator PlayRoutine()
    {
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            SetAlpha(fadeImage, 1f);
        }

        for (int i = 0; i < slides.Length; i++)
        {
            if (skipping) yield break;
            if (bodyText != null) bodyText.text = slides[i];
            if (titleText != null) titleText.text = "PROJECT NULL SECTOR";

            yield return Fade(1f, 0f);
            if (skipping) yield break;

            float t = 0f;
            while (t < slideHoldDuration)
            {
                if (skipping) yield break;
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            if (skipping) yield break;
            yield return Fade(0f, 1f);
        }

        yield return FadeAndLoad();
    }

    private IEnumerator Fade(float from, float to)
    {
        if (fadeImage == null) yield break;
        float t = 0f;
        SetAlpha(fadeImage, from);
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(fadeImage, Mathf.Lerp(from, to, t / fadeDuration));
            yield return null;
        }
        SetAlpha(fadeImage, to);
    }

    private IEnumerator FadeAndLoad()
    {
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            yield return Fade(fadeImage.color.a, 1f);
        }

        if (!string.IsNullOrEmpty(nextSceneName))
            SceneManager.LoadScene(nextSceneName);
    }

    private static void SetAlpha(Image img, float a)
    {
        if (img == null) return;
        var c = img.color;
        c.a = a;
        img.color = c;
    }
}
