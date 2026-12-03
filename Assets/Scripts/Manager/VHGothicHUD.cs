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
    internal static readonly Vector2 ModalButtonSize = new Vector2(476f, 83f);
    private const float StaminaCenterY = -138f;
    private const float WeaponRowGap = 18f;
    private static readonly Vector2 StaminaFrameSize = new Vector2(260f, 38f);
    private static readonly Vector2 WeaponFrameSize = new Vector2(99f, 96f);
    private static Sprite leatherFrame;
    private static TMP_FontAsset rightHudFont;

    private readonly Dictionary<Transform, AmmoPulse> ammoPulses = new();

    private sealed class AmmoPulse
    {
        public TMP_Text Amount;
        public Coroutine Motion;
    }

    public static void StyleVitals(Transform hearts, Image stamina)
    {
        var center = Vector2.one * .5f;
        if (hearts is RectTransform row)
            Place(row, Vector2.up, center, new Vector2(60f, -60f), row.sizeDelta);

        if (!stamina || stamina.transform.parent is not RectTransform background ||
            !background.TryGetComponent<Image>(out var frame)) return;

        Place(background, Vector2.up, center, new Vector2(146f, StaminaCenterY), StaminaFrameSize);
        ApplyLeatherFrame(frame);
        frame.raycastTarget = false;

        var fill = stamina.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(23f, 12f);
        fill.offsetMax = new Vector2(-23f, -12f);
        stamina.type = Image.Type.Filled;
        stamina.fillMethod = Image.FillMethod.Horizontal;
        stamina.fillOrigin = (int)Image.OriginHorizontal.Left;
        stamina.color = new Color(.27f, .68f, .40f);
        stamina.raycastTarget = false;
    }

    public bool StyleStats(Transform root, TMP_Text attempts, TMP_Text time)
    {
        if (!root || !attempts || !time) return false;
        var plate = Plate("Tiempo e intentos", root, Vector2.right, new Vector2(-26f, 22f), new Vector2(348f, 91f));
        PlaceStat(plate, attempts, "TENTATIVAS", 88f);
        PlaceStat(plate, time, "TIEMPO", 257f);
        return true;
    }

    private static void PlaceStat(RectTransform plate, TMP_Text value, string title, float x)
    {
        var caption = NewLabel(title, plate, value.font);
        Place(caption.rectTransform, Vector2.zero, new Vector2(.5f, .5f), new Vector2(x, 66f), new Vector2(144f, 23f));
        StyleCaslonLabel(caption, 22f, Gold, TextAlignmentOptions.Center);

        value.transform.SetParent(plate, false);
        Place(value.rectTransform, Vector2.zero, new Vector2(.5f, .5f), new Vector2(x, 33f), new Vector2(146f, 49f));
        StyleCaslonLabel(value, 44f, Ivory, TextAlignmentOptions.Center);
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
            StyleCaslonLabel(line, 40f, Ivory, TextAlignmentOptions.MidlineLeft);
            row++;
        }
    }

    public static void StyleWeapon(Transform slot, Image backdrop, Image icon, TMP_Text count, bool hasCount)
    {
        if (!slot || !backdrop || !icon || !count) return;
        ApplyFrame(backdrop);
        backdrop.rectTransform.sizeDelta = WeaponFrameSize;
        if (slot is RectTransform weapon)
        {
            float rowY = StaminaCenterY - (StaminaFrameSize.y + WeaponFrameSize.y) * .5f - WeaponRowGap;
            weapon.anchoredPosition = new Vector2(weapon.anchoredPosition.x, rowY);
        }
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
            StyleCaslonLabel(title, 88f, Gold, TextAlignmentOptions.Center);
            title.characterSpacing = 1.1f;
            var rule = new GameObject("Línea del título", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            rule.transform.SetParent(title.transform, false);
            var center = Vector2.one * .5f;
            Place(rule.rectTransform, center, center, new Vector2(0f, -57f), new Vector2(300f, 2f));
            rule.color = new Color(.69f, .48f, .25f, .75f);
            rule.raycastTarget = false;
        }
        foreach (var (option, caption) in options)
        {
            if (!option || !option.TryGetComponent<Button>(out var button)) continue;
            StyleModalButton(button);
            var label = option.GetComponentInChildren<TMP_Text>(true);
            if (!label) label = NewLabel(caption, option.transform, title ? title.font : null);
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(43f, 13f);
            rect.offsetMax = new Vector2(-43f, -13f);
            label.text = caption;
            StyleCaslonLabel(label, 39f, Ivory, TextAlignmentOptions.Center);
        }
    }

    internal static void StyleModalButton(Button button)
    {
        if (button.targetGraphic is Image image) ApplyLeatherFrame(image);

        var palette = button.colors;
        palette.normalColor = Color.white;
        palette.highlightedColor = new Color(1f, .87f, .68f);
        palette.selectedColor = palette.highlightedColor;
        palette.pressedColor = new Color(.67f, .53f, .45f);
        palette.disabledColor = new Color(.51f, .45f, .49f);
        button.transition = Selectable.Transition.ColorTint;
        button.colors = palette;
    }

    private static void ApplyLeatherFrame(Image image)
    {
        if (!leatherFrame) leatherFrame = Resources.Load<Sprite>("Interface/VictoryButton");
        if (!leatherFrame)
        {
            ApplyFrame(image);
            return;
        }

        image.sprite = leatherFrame;
        image.overrideSprite = null;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.color = Color.white;
    }

    public static void LayoutModal(TMP_Text title, params GameObject[] options)
    {
        const float rowSpacing = 102f;
        int shown = 0;
        foreach (var option in options)
            if (option && option.activeSelf) shown++;
        float y = -42f + (shown - 1) * rowSpacing * .5f;
        var center = Vector2.one * .5f;
        if (title)
            Place(title.rectTransform, center, center, new Vector2(0f, y + 120f), new Vector2(720f, 110f));
        foreach (var option in options)
        {
            if (!option || !option.activeSelf || option.transform is not RectTransform rect) continue;
            Place(rect, center, center, new Vector2(0f, y), ModalButtonSize);
            y -= rowSpacing;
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

    internal static TMP_Text NewLabel(string value, Transform parent, TMP_FontAsset font)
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

    internal static void StyleCaslonLabel(TMP_Text label, float size, Color color, TextAlignmentOptions alignment)
    {
        if (!rightHudFont)
        {
            var font = Resources.Load<Font>("Interface/CaslonAntique-Bold");
            if (font) rightHudFont = TMP_FontAsset.CreateFontAsset(font);
        }

        StyleLabel(label, size, color, alignment);
        if (!rightHudFont) return;
        label.font = rightHudFont;
        label.fontStyle &= ~FontStyles.Bold;
    }

    internal static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
