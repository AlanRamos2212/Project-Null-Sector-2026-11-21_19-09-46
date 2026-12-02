using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Secuencia simple de despertar/inicio.
/// </summary>
public class IntroSequence : MonoBehaviour
{
    private static bool hasPlayed;

    [SerializeField] private Image fadeImage;
    [SerializeField] private Text introText;
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private float holdDuration = 1.2f;
    [SerializeField] private string[] lines = {
        "SISTEMA REINICIANDO...",
        "NULL-13 ONLINE",
        "OBJETIVO: AVANZA Y RECUPERA TU EQUIPO"
    };

    private void Start()
    {
        GameManager manager = GameManager.Instance;
        if (hasPlayed || (manager != null && manager.CurrentState == GameState.TerminalMenu))
        {
            hasPlayed = true;
            if (fadeImage != null) fadeImage.gameObject.SetActive(false);
            if (introText != null) introText.gameObject.SetActive(false);
            return;
        }

        hasPlayed = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        var player = FindAnyObjectByType<PlayerController>();
        if (player != null) player.EnableInput(false);

        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            var c = fadeImage.color; c.a = 1f; fadeImage.color = c;
        }

        if (introText != null)
        {
            introText.gameObject.SetActive(true);
            foreach (var line in lines)
            {
                introText.text = line;
                yield return new WaitForSeconds(holdDuration);
            }
        }

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            if (fadeImage != null)
            {
                var c = fadeImage.color;
                c.a = Mathf.Lerp(1f, 0f, t / fadeDuration);
                fadeImage.color = c;
            }
            yield return null;
        }

        if (fadeImage != null) fadeImage.gameObject.SetActive(false);
        if (introText != null) introText.gameObject.SetActive(false);
        if (player != null) player.EnableInput(true);
        gm?.TransitionToState(GameState.Playing);
    }
}
