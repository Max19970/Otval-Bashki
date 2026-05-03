using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Credits")]
    [Tooltip("Панель-оверлей, покрывающая весь экран (Image с чёрным фоном + дочерний Image с credits PNG).")]
    [SerializeField] private GameObject creditsPanel;

    [Tooltip("RectTransform самого вытянутого PNG-изображения авторов.")]
    [SerializeField] private RectTransform creditsImage;

    [Tooltip("CanvasGroup на creditsPanel для плавного появления/исчезновения.")]
    [SerializeField] private CanvasGroup creditsCanvasGroup;

    [Header("Credits — Scroll Settings")]
    [Tooltip("Обычная скорость прокрутки (пикселей/сек).")]
    [SerializeField] private float scrollSpeed = 80f;

    [Tooltip("Скорость при зажатой мышке (пикселей/сек).")]
    [SerializeField] private float fastScrollSpeed = 300f;

    [Tooltip("Задержка после окончания прокрутки перед тем как можно закрыть (сек).")]
    [SerializeField] private float endDelay = 3f;

    [Tooltip("Дополнительный оффсет прокрутки (подкрути если не доматывает до конца).")]
    [SerializeField] private float scrollEndOffset = 100f;

    [Header("Credits — Fade")]
    [SerializeField] private float fadeDuration = 0.5f;

    private Coroutine creditsCoroutine;

    // ── Buttons ─────────────────────────────────────────────────

    public void ExitButton()
    {
        Debug.Log("Exit");
        Application.Quit();
    }

    public void OpenCredits()
    {
        if (creditsCoroutine != null) return;
        creditsCoroutine = StartCoroutine(CreditsRoutine());
    }

    // ── Credits coroutine ───────────────────────────────────────

    private IEnumerator CreditsRoutine()
    {
        // Activate panel.
        creditsPanel.SetActive(true);

        // Wait two frames + force layout rebuild so RectTransform sizes are valid.
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();

        RectTransform viewport = creditsPanel.GetComponent<RectTransform>();
        LayoutRebuilder.ForceRebuildLayoutImmediate(viewport);
        LayoutRebuilder.ForceRebuildLayoutImmediate(creditsImage);

        // Fade in.
        if (creditsCanvasGroup != null)
        {
            creditsCanvasGroup.alpha = 0f;
            yield return FadeCanvasGroup(creditsCanvasGroup, 0f, 1f, fadeDuration);
        }

        // Calculate how far we need to scroll.
        float viewportHeight = viewport.rect.height;

        // Use sizeDelta.y for the image — more reliable when anchors are not stretched vertically.
        float imageHeight = creditsImage.sizeDelta.y;

        // If sizeDelta looks wrong (e.g. negative from stretched anchors), fall back to rect.
        if (imageHeight <= 0f)
        {
            imageHeight = creditsImage.rect.height;
        }

        float totalScroll = Mathf.Max(0f, imageHeight - viewportHeight + scrollEndOffset);

        Debug.Log($"[Credits] viewport={viewportHeight}, image={imageHeight}, totalScroll={totalScroll}");

        // Reset image position: top of image at top of viewport.
        // Pivot must be (0.5, 1), anchor top-stretch or top-center.
        creditsImage.anchoredPosition = new Vector2(creditsImage.anchoredPosition.x, 0f);

        // Scroll phase.
        float scrolled = 0f;
        while (scrolled < totalScroll)
        {
            bool holding = Mouse.current != null && Mouse.current.leftButton.isPressed;
            float speed = holding ? fastScrollSpeed : scrollSpeed;

            scrolled += speed * Time.unscaledDeltaTime;
            scrolled = Mathf.Min(scrolled, totalScroll);

            creditsImage.anchoredPosition = new Vector2(creditsImage.anchoredPosition.x, scrolled);

            yield return null;
        }

        // Wait delay after scroll finishes.
        yield return new WaitForSecondsRealtime(endDelay);

        // Wait for mouse click to dismiss.
        // First, skip frames while mouse is still held from fast-scroll.
        while (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            yield return null;
        }

        // Now wait for a fresh click.
        while (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
        {
            yield return null;
        }

        // Fade out & hide.
        if (creditsCanvasGroup != null)
        {
            yield return FadeCanvasGroup(creditsCanvasGroup, 1f, 0f, fadeDuration);
        }

        creditsPanel.SetActive(false);

        // Reset image position for next opening.
        creditsImage.anchoredPosition = new Vector2(creditsImage.anchoredPosition.x, 0f);

        creditsCoroutine = null;
    }

    // ── Fade helper ─────────────────────────────────────────────

    private static IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration)
    {
        float elapsed = 0f;
        cg.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        cg.alpha = to;
    }
}
