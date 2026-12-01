using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class VHHealthFeedback : MonoBehaviour
{
    public const float DrainDuration = .44f;

    private sealed class Heart
    {
        public RectTransform Root;
        public Image Empty;
        public Image Fill;
        public Outline Glow;
        public float DrainStarted;
        public float InitialFill;
        public bool Draining;
        public bool Full;
    }

    private readonly List<Heart> hearts = new();
    private Image shield;
    private RawImage vignette;
    private Texture2D vignetteTexture;
    private float flashAge = float.PositiveInfinity;
    private const float Spacing = 50f;

    public void Show(Transform container, Sprite full, Sprite empty, Sprite shieldSprite, int health, int maximum,
        bool hasShield)
    {
        bool rebuilt = hearts.Count != maximum || !shield;
        if (rebuilt) BuildHearts(container, full, empty, shieldSprite, maximum);

        for (int i = 0; i < hearts.Count; i++)
        {
            Heart heart = hearts[i];
            bool shouldBeFull = i < health;
            if (rebuilt || shouldBeFull && !heart.Full)
            {
                heart.Draining = false;
                heart.Root.localScale = Vector3.one;
                heart.Fill.fillAmount = shouldBeFull ? 1f : 0f;
                heart.Empty.enabled = !shouldBeFull;
                heart.Glow.enabled = false;
            }
            else if (heart.Full && !shouldBeFull)
            {
                heart.Draining = true;
                heart.Empty.enabled = true;
                heart.InitialFill = heart.Fill.fillAmount;
                heart.DrainStarted = Time.unscaledTime;
                flashAge = 0f;
                if (!vignette) CreateVignette();
            }
            heart.Full = shouldBeFull;
        }
        shield.enabled = hasShield;
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        foreach (Heart heart in hearts)
        {
            if (!heart.Draining) continue;
            float t = Mathf.Clamp01((now - heart.DrainStarted) / DrainDuration);
            float fill = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, 1f, t));
            heart.Fill.fillAmount = heart.InitialFill * (1f - fill);
            heart.Root.localScale = Vector3.one * (1f + Mathf.Sin(Mathf.PI * t) * .36f);
            heart.Glow.effectColor = new Color(1f, .22f, .29f, Mathf.Sin(Mathf.PI * t));
            heart.Glow.enabled = t < 1f;
            heart.Draining = t < 1f;
        }

        if (!vignette) return;
        flashAge += Time.unscaledDeltaTime;
        float p = Mathf.Clamp01(flashAge / .52f);
        vignette.enabled = p < 1f;
        vignette.color = new Color(1f, .025f, .09f, .77f * (1f - p) * (1f - p));
    }

    private void BuildHearts(Transform parent, Sprite full, Sprite empty, Sprite shieldSprite, int maximum)
    {
        foreach (Heart existing in hearts)
        {
            existing.Root.gameObject.SetActive(false);
            Destroy(existing.Root.gameObject);
        }
        hearts.Clear();
        if (shield)
        {
            shield.enabled = false;
            Destroy(shield.gameObject);
        }

        for (int i = 0; i < maximum; i++)
        {
            Image backdrop = AddIcon("Corazón " + (i + 1), parent, empty);
            backdrop.rectTransform.anchoredPosition = Vector2.right * (i * Spacing);
            Image fill = AddIcon("Rojo", backdrop.transform, full);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical;
            fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            var glow = fill.gameObject.AddComponent<Outline>();
            glow.effectDistance = new Vector2(2f, -2f);
            glow.enabled = false;
            hearts.Add(new Heart { Root = backdrop.rectTransform, Empty = backdrop, Fill = fill, Glow = glow });
        }

        shield = AddIcon("Escudo", parent, shieldSprite);
        shield.rectTransform.anchoredPosition = Vector2.right * (maximum * Spacing);
    }

    private static Image AddIcon(string name, Transform parent, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = Vector2.one * 50f;
        image.rectTransform.anchoredPosition = Vector2.zero;
        return image;
    }

    private void CreateVignette()
    {
        const int size = 128;
        vignetteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        vignetteTexture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Abs(2f * x / (size - 1) - 1f);
            float dy = Mathf.Abs(2f * y / (size - 1) - 1f);
            float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.52f, 1f, Mathf.Max(dx, dy)));
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * edge));
        }
        vignetteTexture.SetPixels32(pixels);
        vignetteTexture.Apply(false, true);

        var overlay = new GameObject("Impacto de Van Helsing", typeof(RectTransform), typeof(Canvas));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 12;
        var image = new GameObject("Borde rojo", typeof(RectTransform), typeof(RawImage));
        image.transform.SetParent(overlay.transform, false);
        vignette = image.GetComponent<RawImage>();
        vignette.texture = vignetteTexture;
        vignette.color = new Color(1f, .025f, .09f, .77f);
        vignette.raycastTarget = false;
        RectTransform rect = vignette.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (vignetteTexture) Destroy(vignetteTexture);
    }
}
