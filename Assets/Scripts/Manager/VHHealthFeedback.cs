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
        public float TargetFill;
    }

    private readonly List<Heart> hearts = new();
    private Image shield;
    private RawImage vignette;
    private Texture2D vignetteTexture;
    private float flashAge = float.PositiveInfinity;
    private const float HeartSize = 70f;
    private const float Spacing = 86f;

    public void Show(Transform container, Sprite full, Sprite empty, Sprite shieldSprite, int health, int maximum,
        bool hasShield, int healthUnitsPerHeart)
    {
        int unitsPerHeart = Mathf.Max(1, healthUnitsPerHeart);
        int maximumHearts = Mathf.CeilToInt((float)maximum / unitsPerHeart);
        bool rebuilt = hearts.Count != maximumHearts || !shield;
        if (rebuilt) BuildHearts(container, full, empty, shieldSprite, maximumHearts);

        for (int i = 0; i < hearts.Count; i++)
        {
            Heart heart = hearts[i];
            float target = Mathf.Clamp01((health - i * unitsPerHeart) / (float)unitsPerHeart);
            if (rebuilt || target > heart.TargetFill)
            {
                heart.Draining = false;
                heart.Root.localScale = Vector3.one;
                heart.Fill.fillAmount = target;
                heart.Empty.enabled = target < 1f;
                heart.Glow.enabled = false;
            }
            else if (target < heart.TargetFill)
            {
                heart.Draining = true;
                heart.Empty.enabled = true;
                heart.InitialFill = heart.Fill.fillAmount;
                heart.DrainStarted = Time.unscaledTime;
                flashAge = 0f;
                if (!vignette) CreateVignette();
            }
            heart.TargetFill = target;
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
            heart.Fill.fillAmount = Mathf.Lerp(heart.InitialFill, heart.TargetFill, fill);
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
        var gothicFull = Resources.Load<Sprite>("Interface/HeartFull");
        var gothicEmpty = Resources.Load<Sprite>("Interface/HeartEmpty");
        if (gothicFull && gothicEmpty)
        {
            full = gothicFull;
            empty = gothicEmpty;
        }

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
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            var glow = fill.gameObject.AddComponent<Outline>();
            glow.effectDistance = new Vector2(2f, -2f);
            glow.enabled = false;
            hearts.Add(new Heart { Root = backdrop.rectTransform, Empty = backdrop, Fill = fill, Glow = glow });
        }

        shield = AddIcon("Escudo", parent, shieldSprite, 50f);
        shield.rectTransform.anchoredPosition = Vector2.right * (maximum * Spacing);
    }

    private static Image AddIcon(string name, Transform parent, Sprite sprite, float size = HeartSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = Vector2.one * size;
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
