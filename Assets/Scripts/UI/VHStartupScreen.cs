using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class VHStartupScreen : MonoBehaviour
{
    private static bool shown;
    private static readonly int Aperture = Shader.PropertyToID("_Aperture");
    private static readonly int Aspect = Shader.PropertyToID("_Aspect");

    private CanvasGroup menu;
    private bool menuWasInteractable;
    private Material iris;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStartup() => shown = false;

    internal static void Show(GameObject mainPanel)
    {
        if (shown || !mainPanel) return;
        var banner = Resources.Load<Texture2D>("Interface/StartupBanner");
        if (!banner) return;
        shown = true;

        var overlay = new GameObject("Inicio · Van Helsing", typeof(Canvas), typeof(GraphicRaycaster),
            typeof(VHStartupScreen));
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var startup = overlay.GetComponent<VHStartupScreen>();
        startup.StartCoroutine(startup.Play(mainPanel, banner));
    }

    private IEnumerator Play(GameObject mainPanel, Texture2D banner)
    {
        if (!mainPanel.TryGetComponent(out menu)) menu = mainPanel.AddComponent<CanvasGroup>();
        menuWasInteractable = menu.interactable;
        menu.interactable = false;

        var backdrop = Layer("Fondo", Texture2D.whiteTexture, Color.black);
        var artwork = Layer("Arte de inicio", banner, Color.white);
        var aspect = artwork.gameObject.AddComponent<AspectRatioFitter>();
        aspect.aspectRatio = 16f / 9f;
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        var curtain = Layer("Eclipse", Texture2D.whiteTexture, Color.black);
        curtain.raycastTarget = true;

        const float bannerDuration = 2.65f;
        for (float elapsed = 0f; elapsed < bannerDuration; elapsed += Time.unscaledDeltaTime)
        {
            float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .68f));
            float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.05f, bannerDuration, elapsed));
            curtain.color = new Color(0f, 0f, 0f, 1f - fadeIn + fadeOut);
            artwork.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.035f, 1f, elapsed / bannerDuration);
            yield return null;
        }

        curtain.color = Color.black;
        artwork.gameObject.SetActive(false);
        backdrop.gameObject.SetActive(false);
        var shader = Resources.Load<Shader>("Interface/StartupEclipse");
        if (shader && shader.isSupported)
        {
            iris = new Material(shader);
            curtain.material = iris;
            iris.SetFloat(Aperture, -.09f);
        }

        const float revealDuration = .92f;
        for (float elapsed = 0f; elapsed < revealDuration; elapsed += Time.unscaledDeltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / revealDuration);
            if (iris)
            {
                float ratio = Screen.width / (float)Mathf.Max(1, Screen.height);
                float maxRadius = .5f * Mathf.Sqrt(ratio * ratio + 1f);
                iris.SetFloat(Aspect, ratio);
                iris.SetFloat(Aperture, Mathf.Lerp(-.09f, maxRadius + .09f, progress));
            }
            else curtain.color = new Color(0f, 0f, 0f, 1f - progress);
            yield return null;
        }

        Destroy(gameObject);
    }

    private RawImage Layer(string label, Texture texture, Color color)
    {
        var layer = new GameObject(label, typeof(RectTransform), typeof(RawImage));
        var image = layer.GetComponent<RawImage>();
        var rect = image.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        image.texture = texture;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void OnDestroy()
    {
        if (menu) menu.interactable = menuWasInteractable;
        if (iris) Destroy(iris);
    }
}
