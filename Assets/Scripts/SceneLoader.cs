using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    [Header("Optional Transition Overlay")]
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private float fadeDuration = 0.3f;

    private bool isLoading;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Call this from UI buttons or triggers
    public void LoadScene(string sceneName)
    {
        if (!isLoading)
        {
            StartCoroutine(LoadSceneRoutine(sceneName));
        }
    }

    // Helpful for a "Restart Level" button
    public void ReloadCurrentScene()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        isLoading = true;

        // 1. Fade out if an overlay is assigned
        if (fadeOverlay != null)
        {
            yield return StartCoroutine(Fade(1f));
        }

        // 2. Load the new scene asynchronously
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        while (!operation.isDone)
        {
            yield return null;
        }

        // 3. Fade back in
        if (fadeOverlay != null)
        {
            yield return StartCoroutine(Fade(0f));
        }

        isLoading = false;
    }

    private IEnumerator Fade(float targetAlpha)
    {
        fadeOverlay.blocksRaycasts = targetAlpha > 0.5f;
        float startAlpha = fadeOverlay.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeOverlay.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
            yield return null;
        }

        fadeOverlay.alpha = targetAlpha;
    }
}