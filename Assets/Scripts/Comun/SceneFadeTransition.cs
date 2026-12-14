using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Transición con fundido a negro entre escenas usando corrutinas — Autor: Allan Becerra
/// <summary>
/// Transición suave de fundido a negro entre escenas (DontDestroyOnLoad).
/// </summary>
public class SceneFadeTransition : MonoBehaviour
{
    public static SceneFadeTransition Instance { get; private set; }

    [SerializeField] private float fadeDuration = 0.35f;
    [SerializeField] private Color fadeColor = new Color(0.03f, 0.03f, 0.07f, 1f);

    private CanvasGroup _canvasGroup;
    private bool _isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        PlayerController.CustomSceneLoader = TransitionToScene;
        BuildOverlayIfNeeded();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void BuildOverlayIfNeeded()
    {
        if (_canvasGroup != null)
        {
            return;
        }

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        gameObject.AddComponent<CanvasScaler>();

        GameObject panel = new GameObject("FadeOverlay");
        panel.transform.SetParent(transform, false);

        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = panel.AddComponent<Image>();
        img.color = fadeColor;
        img.raycastTarget = false;

        _canvasGroup = panel.AddComponent<CanvasGroup>();
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
    }

    public void TransitionToScene(string sceneName)
    {
        if (_isTransitioning || string.IsNullOrEmpty(sceneName))
        {
            return;
        }

        StartCoroutine(TransitionRoutine(sceneName));
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        _isTransitioning = true;
        _canvasGroup.blocksRaycasts = true;

        yield return Fade(0f, 1f);

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (_isTransitioning)
        {
            StartCoroutine(FadeInAfterLoad());
        }
    }

    private IEnumerator FadeInAfterLoad()
    {
        yield return Fade(1f, 0f);
        _canvasGroup.blocksRaycasts = false;
        _isTransitioning = false;
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            _canvasGroup.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }

        _canvasGroup.alpha = to;
    }
}
