using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VHGothicHUD : MonoBehaviour
{
    public static readonly Color Ivory = new Color(1f, .89f, .73f);
    public static readonly Color Gold = new Color(1f, .76f, .39f);
    public static readonly Color FrameNormal = new Color(.88f, .79f, .84f, .96f);

    private readonly Dictionary<Transform, AmmoPulse> ammoPulses = new();

    private sealed class AmmoPulse
    {
        public TMP_Text Amount;
        public Coroutine Motion;
    }

    public bool StyleStats(Transform root, TMP_Text attempts, TMP_Text time)
    {
        if (!root || !attempts || !time) return false;
        var plate = Plate("Tiempo e intentos", root, Vector2.right, new Vector2(-26f, 22f), new Vector2(348f, 91f));
        PlaceStat(plate, attempts, "INTENTOS", 88f);
        PlaceStat(plate, time, "TIEMPO", 257f);
        return true;
    }

    private static void PlaceStat(RectTransform plate, TMP_Text value, string title, float x)
    {
        var caption = NewLabel(title, plate, value.font);
        Place(caption.rectTransform, Vector2.zero, new Vector2(.5f, .5f), new Vector2(x, 66f), new Vector2(144f, 23f));
        StyleLabel(caption, 18f, Gold, TextAlignmentOptions.Center);

        value.transform.SetParent(plate, false);
        Place(value.rectTransform, Vector2.zero, new Vector2(.5f, .5f), new Vector2(x, 33f), new Vector2(146f, 49f));
        StyleLabel(value, 44f, Ivory, TextAlignmentOptions.Center);
    }

    public static void StyleObjectives(Transform root, params TMP_Text[] lines)
    {
        if (!root) return;
        int count = 0;
        foreach (var line in lines)
            if (line) count++;
        if (count == 0) return;

        var plate = Plate("Objetivos", root, Vector2.one, new Vector2(-26f, -22f),
            new Vector2(472f, 34f + count * 49f));
        int row = 0;
        foreach (var line in lines)
        {
            if (!line) continue;
            line.transform.SetParent(plate, false);
            Place(line.rectTransform, Vector2.one, Vector2.one, new Vector2(-23f, -16f - row * 49f),
                new Vector2(426f, 49f));
            StyleLabel(line, 41f, Ivory, TextAlignmentOptions.MidlineLeft);
            row++;
        }
    }

    public static void StyleWeapon(Transform slot, Image backdrop, Image icon, TMP_Text count, bool hasCount)
    {
        if (!slot || !backdrop || !icon || !count) return;
        ApplyFrame(backdrop);
        backdrop.rectTransform.sizeDelta = new Vector2(99f, 96f);
        var selected = backdrop.gameObject.AddComponent<Outline>();
        selected.effectColor = new Color(1f, .69f, .30f, .90f);
        selected.effectDistance = new Vector2(2f, -2f);
        selected.enabled = false;
        icon.preserveAspect = true;
        icon.rectTransform.sizeDelta = Vector2.one * (hasCount ? 63f : 70f);
        icon.rectTransform.anchoredPosition = hasCount ? new Vector2(-8f, 6f) : Vector2.zero;
        if (!hasCount) return;

        Place(count.rectTransform, Vector2.one, Vector2.one, new Vector2(-9f, -47f), new Vector2(65f, 44f));
        StyleLabel(count, 41f, Gold, TextAlignmentOptions.MidlineRight);
    }

    public static void StyleModal(GameObject panel, TMP_Text title, params (GameObject Option, string Caption)[] options)
    {
        if (panel && panel.TryGetComponent<Image>(out var scrim))
            scrim.color = new Color(.064f, .041f, .080f, .88f);
        if (title)
        {
            title.fontStyle |= FontStyles.Bold;
            title.characterSpacing = 2f;
        }
        foreach (var (option, caption) in options)
        {
            if (!option || !option.TryGetComponent<Button>(out var button)) continue;
            if (button.targetGraphic is Image image) ApplyFrame(image);
            var palette = button.colors;
            palette.normalColor = Color.white;
            palette.highlightedColor = new Color(1f, .82f, .63f);
            palette.selectedColor = new Color(1f, .86f, .72f);
            palette.pressedColor = new Color(.72f, .55f, .55f);
            palette.disabledColor = new Color(.51f, .45f, .49f);
            button.transition = Selectable.Transition.ColorTint;
            button.colors = palette;
            var label = option.GetComponentInChildren<TMP_Text>(true);
            if (!label)
            {
                label = NewLabel(caption, option.transform, title ? title.font : null);
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(18f, 6f);
                label.rectTransform.offsetMax = new Vector2(-18f, -6f);
            }
            label.text = caption;
            StyleLabel(label, 34f, Ivory, TextAlignmentOptions.Center);
        }
    }

    public static void LayoutModal(params GameObject[] options)
    {
        int shown = 0;
        foreach (var option in options)
            if (option && option.activeSelf) shown++;
        float y = -34f + (shown - 1) * 49f;
        var center = Vector2.one * .5f;
        foreach (var option in options)
        {
            if (!option || !option.activeSelf || option.transform is not RectTransform rect) continue;
            Place(rect, center, center, new Vector2(0f, y), new Vector2(438f, 80f));
            y -= 98f;
        }
    }

    public void AnimateAmmo(Transform slot, TMP_Text counter, int amount)
    {
        if (!slot || !counter || !isActiveAndEnabled) return;
        if (!ammoPulses.TryGetValue(slot, out AmmoPulse pulse))
        {
            var delta = NewLabel("+", slot, counter.font);
            StyleLabel(delta, 35f, Gold, TextAlignmentOptions.Center);
            pulse = new AmmoPulse { Amount = delta };
            ammoPulses.Add(slot, pulse);
        }
        if (pulse.Motion != null) StopCoroutine(pulse.Motion);
        pulse.Amount.text = $"+{amount}";
        pulse.Amount.gameObject.SetActive(true);
        pulse.Motion = StartCoroutine(PulseAmmo(counter, pulse));
    }

    private static IEnumerator PulseAmmo(TMP_Text counter, AmmoPulse pulse)
    {
        const float duration = .84f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float t = elapsed / duration;
            float bump = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 2.8f));
            counter.rectTransform.localScale = Vector3.one * (1f + .29f * bump);
            pulse.Amount.color = new Color(1f, .84f, .46f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.47f, 1f, t)));
            Place(pulse.Amount.rectTransform, Vector2.one, new Vector2(.5f, .5f),
                new Vector2(-17f, Mathf.Lerp(-17f, 28f, t)), new Vector2(84f, 40f));
            yield return null;
        }
        counter.rectTransform.localScale = Vector3.one;
        pulse.Amount.gameObject.SetActive(false);
        pulse.Motion = null;
    }

    public static void ApplyFrame(Image image)
    {
        Sprite frame = Resources.Load<Sprite>("N1/UI/GothicFrame");
        if (frame)
        {
            image.sprite = frame;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.75f;
        }
        image.color = frame ? Color.white : new Color(.17f, .10f, .17f, .96f);
    }

    private static RectTransform Plate(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        var image = obj.GetComponent<Image>();
        image.raycastTarget = false;
        ApplyFrame(image);
        var rect = image.rectTransform;
        Place(rect, corner, corner, position, size);
        return rect;
    }

    private static TMP_Text NewLabel(string value, Transform parent, TMP_FontAsset font)
    {
        var obj = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        var label = obj.GetComponent<TextMeshProUGUI>();
        if (font) label.font = font;
        label.text = value;
        return label;
    }

    private static void StyleLabel(TMP_Text label, float size, Color color, TextAlignmentOptions alignment)
    {
        label.color = color;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .72f;
        label.fontSizeMax = size;
        label.fontStyle |= FontStyles.Bold;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.margin = Vector4.zero;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
