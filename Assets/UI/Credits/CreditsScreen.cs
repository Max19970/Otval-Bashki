using System;
using System.Collections;
using Otval.SceneLoading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Самодостаточный компонент экрана авторов.
/// Повесь на корневой GameObject панели (префаб).
/// Вызывай <see cref="Show"/> / <see cref="Hide"/> снаружи.
/// </summary>
public class CreditsScreen : MonoBehaviour
{
    [Header("References")]
    [Tooltip("RectTransform вытянутого PNG-изображения авторов.")]
    [SerializeField] private RectTransform creditsImage;

    [Tooltip("CanvasGroup на этом же объекте для fade.")]
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Scroll Settings")]
    [Tooltip("Обычная скорость прокрутки (пикселей/сек).")]
    [SerializeField] private float scrollSpeed = 80f;

    [Tooltip("Скорость при зажатой мышке (пикселей/сек).")]
    [SerializeField] private float fastScrollSpeed = 300f;

    [Tooltip("Задержка после окончания прокрутки перед тем как можно закрыть (сек).")]
    [SerializeField] private float endDelay = 3f;

    [Tooltip("Дополнительный оффсет прокрутки (подкрути если не доматывает до конца).")]
    [SerializeField] private float scrollEndOffset = 100f;

    [Header("Fade")]
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Scene Transition")]
    [SerializeField] private bool transitionOnClose;
    [SerializeField] private string transitionTargetSceneName = "Menu";
    [SerializeField] private string transitionLoadingSceneName = SceneTransitionRequest.DefaultLoadingSceneName;
    [SerializeField] private float transitionMinimumLoadingSeconds = SceneTransitionRequest.DefaultMinimumLoadingSeconds;

    private Coroutine routine;
    private bool transitionStarted;

    /// <summary>
    /// true пока экран авторов активен (включая fade-анимации).
    /// </summary>
    public bool IsActive => routine != null;

    /// <summary>
    /// Вызывается когда экран авторов закрывается (после fade-out).
    /// </summary>
    public event Action OnClosed;

    // ── Public API ──────────────────────────────────────────────

    /// <summary>
    /// Показать экран авторов. Если уже показан — игнорирует.
    /// </summary>
    public void Show()
    {
        if (routine != null) return;
        transitionStarted = false;
        gameObject.SetActive(true);
    }

    private void OnEnable()
    {
        if (routine == null)
        {
            transitionStarted = false;
            routine = StartCoroutine(CreditsRoutine());
        }
    }

    private void OnDisable()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
            OnClosed?.Invoke();
        }

        StartCloseTransitionIfNeeded();
    }

    /// <summary>
    /// Принудительно скрыть экран (без fade).
    /// </summary>
    public void Hide()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 0f;
        if (creditsImage != null) creditsImage.anchoredPosition = new Vector2(creditsImage.anchoredPosition.x, 0f);
        gameObject.SetActive(false);

        CompleteClose();
    }

    // ── Core routine ────────────────────────────────────────────

    private IEnumerator CreditsRoutine()
    {        // Wait two frames + force layout rebuild so RectTransform sizes are valid.
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();

        RectTransform viewport = GetComponent<RectTransform>();
        LayoutRebuilder.ForceRebuildLayoutImmediate(viewport);
        LayoutRebuilder.ForceRebuildLayoutImmediate(creditsImage);

        // Fade in.
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            yield return Fade(1f);
        }

        // Calculate scroll distance.
        float viewportHeight = viewport.rect.height;
        float imageHeight = creditsImage.sizeDelta.y;
        if (imageHeight <= 0f) imageHeight = creditsImage.rect.height;

        float totalScroll = Mathf.Max(0f, imageHeight - viewportHeight + scrollEndOffset);

        // Reset position.
        creditsImage.anchoredPosition = new Vector2(creditsImage.anchoredPosition.x, 0f);

        // Scroll phase.
        float scrolled = 0f;
        while (scrolled < totalScroll)
        {
            if (!transitionOnClose && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Hide();
                yield break;
            }

            bool holding = Mouse.current != null && Mouse.current.leftButton.isPressed;
            float speed = holding ? fastScrollSpeed : scrollSpeed;

            scrolled += speed * Time.unscaledDeltaTime;
            scrolled = Mathf.Min(scrolled, totalScroll);

            creditsImage.anchoredPosition = new Vector2(creditsImage.anchoredPosition.x, scrolled);
            yield return null;
        }

        // Wait after reaching the end.
        yield return new WaitForSecondsRealtime(endDelay);

        if (!transitionOnClose)
        {
            // Wait for click to dismiss.
            while (Mouse.current != null && Mouse.current.leftButton.isPressed)
                yield return null;

            while (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
                yield return null;
        }

        // Fade out.
        if (canvasGroup != null)
        {
            yield return Fade(0f);
        }

        // Cleanup.
        creditsImage.anchoredPosition = new Vector2(creditsImage.anchoredPosition.x, 0f);
        gameObject.SetActive(false);
        routine = null;

        CompleteClose();
    }

    private void CompleteClose()
    {
        OnClosed?.Invoke();
        StartCloseTransitionIfNeeded();
    }

    private void StartCloseTransitionIfNeeded()
    {
        if (!transitionOnClose || transitionStarted)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(transitionTargetSceneName))
        {
            Debug.LogWarning("CreditsScreen: No transition target scene assigned.", this);
            return;
        }

        var request = SceneTransitionRequest.Create(
            transitionTargetSceneName,
            transitionLoadingSceneName,
            transitionMinimumLoadingSeconds);

        if (!SceneTransitionService.LoadScene(request))
        {
            Debug.LogWarning("CreditsScreen: Scene transition is already in progress.", this);
            return;
        }

        transitionStarted = true;
    }

    // ── Fade helper ─────────────────────────────────────────────

    private IEnumerator Fade(float target)
    {
        float from = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, target, Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        canvasGroup.alpha = target;
    }
}
