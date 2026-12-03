using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static VHGothicHUD;

public sealed class VHVictoryScreen : MonoBehaviour
{
    private static readonly Vector2 Center = new Vector2(.5f, .5f);
    private static readonly Vector2 DesignSize = new Vector2(1220f, 510f);
    private static readonly Color Accent = new Color(.69f, .48f, .25f, .75f);

    private RectTransform stage;
    private CanvasGroup content;
    private AudioSource music;
    private TMP_Text timeValue;
    private TMP_Text attemptsValue;
    private TMP_Text objective;

    internal static VHVictoryScreen Create(Transform parent, TMP_FontAsset fallbackFont,
        params (GameObject Source, string Caption)[] actions)
    {
        var host = new GameObject("Pantalla de victoria", typeof(RectTransform), typeof(CanvasGroup),
            typeof(VHVictoryScreen));
        host.SetActive(false);
        var screen = host.GetComponent<VHVictoryScreen>();
        var rect = (RectTransform)host.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        screen.Build(fallbackFont, actions);
        host.SetActive(true);
        return screen;
    }

    private void Build(TMP_FontAsset font, (GameObject Source, string Caption)[] actions)
    {
        content = GetComponent<CanvasGroup>();
        stage = (RectTransform)new GameObject("Composición", typeof(RectTransform)).transform;
        stage.SetParent(transform, false);
        Place(stage, Center, Center, Vector2.zero, DesignSize);

        var title = Label(stage, "¡Nivel completado!", font, 88f, Gold, new Vector2(0f, 181f),
            new Vector2(1150f, 112f));
        title.characterSpacing = 1.1f;
        Rule(stage, "Borde del título", new Vector2(0f, 114f), new Vector2(372f, 2f));

        var stats = Rule(stage, "Estadísticas", new Vector2(-304f, -58f), new Vector2(576f, 308f));
        ApplyFrame(stats);
        var plate = stats.rectTransform;
        Label(plate, "Crónica de la partida", font, 38f, Gold, new Vector2(0f, 98f), new Vector2(490f, 52f));
        Rule(plate, "Línea superior", new Vector2(0f, 64f), new Vector2(455f, 1.5f));
        Label(plate, "Tiempo", font, 29f, Gold, new Vector2(-140f, 33f), new Vector2(220f, 39f));
        Label(plate, "Tentativas", font, 29f, Gold, new Vector2(140f, 33f), new Vector2(220f, 39f));
        timeValue = Label(plate, "—", font, 64f, Ivory, new Vector2(-140f, -25f), new Vector2(235f, 82f));
        attemptsValue = Label(plate, "—", font, 64f, Ivory, new Vector2(140f, -25f), new Vector2(235f, 82f));
        Rule(plate, "Columna central", new Vector2(0f, -4f), new Vector2(1.5f, 95f));
        Rule(plate, "Línea inferior", new Vector2(0f, -76f), new Vector2(455f, 1.5f));
        objective = Label(plate, "", font, 32f, Ivory, new Vector2(0f, -110f), new Vector2(500f, 56f));

        int count = 0;
        foreach (var (source, _) in actions)
            if (source && source.TryGetComponent<Button>(out _)) count++;

        float y = -58f + (count - 1) * 51f;
        foreach (var (source, caption) in actions)
        {
            if (!source || !source.TryGetComponent<Button>(out var original)) continue;
            CreateButton(original, caption, font, y);
            y -= 102f;
        }

        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.clip = Resources.Load<AudioClip>("Cinematics/Audio/Music_End");
        FitStage();
    }

    internal void SetSummary(string time, int attempts, string result)
    {
        timeValue.text = time;
        attemptsValue.text = attempts.ToString();
        objective.text = result;
    }

    private void CreateButton(Button original, string caption, TMP_FontAsset font, float y)
    {
        var obj = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(stage, false);
        Place(rect, Center, Center, new Vector2(314f, y), ModalButtonSize);

        var button = obj.GetComponent<Button>();
        button.targetGraphic = obj.GetComponent<Image>();
        button.interactable = original.interactable;
        StyleModalButton(button);
        button.onClick.AddListener(original.onClick.Invoke);
        Label(rect, caption, font, 39f, Ivory, Vector2.zero, new Vector2(390f, 57f));
    }

    private static TMP_Text Label(RectTransform parent, string text, TMP_FontAsset font, float size, Color color,
        Vector2 position, Vector2 bounds)
    {
        var label = NewLabel(text, parent, font);
        Place(label.rectTransform, Center, Center, position, bounds);
        StyleCaslonLabel(label, size, color, TextAlignmentOptions.Center);
        return label;
    }

    private static Image Rule(RectTransform parent, string label, Vector2 position, Vector2 size)
    {
        var image = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        Place(image.rectTransform, Center, Center, position, size);
        image.color = Accent;
        image.raycastTarget = false;
        return image;
    }

    private void OnRectTransformDimensionsChange() => FitStage();

    private void FitStage()
    {
        if (!stage) return;
        Rect space = ((RectTransform)transform).rect;
        if (space.width <= 0f || space.height <= 0f) return;
        float scale = Mathf.Min(1.12f, Mathf.Min(space.width * .90f / DesignSize.x, space.height * .86f / DesignSize.y));
        stage.localScale = Vector3.one * scale;
    }

    private void OnEnable()
    {
        if (!content) return;
        if (AudioManager.Instance)
        {
            AudioManager.Instance.StopBGM();
            AudioManager.Instance.StopLoopSFX();
        }
        else if (Nivel1Audio.Active)
        {
            Nivel1Audio.Active.StopMusic();
            Nivel1Audio.Active.StopSteps();
        }
        if (music.clip)
        {
            music.volume = 0f;
            music.Play();
        }
        StartCoroutine(Reveal());
    }

    private IEnumerator Reveal()
    {
        const float musicFade = 1.55f;
        for (float time = 0f; time < musicFade; time += Time.unscaledDeltaTime)
        {
            content.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / .32f));
            content.interactable = time >= .32f;
            music.volume = .26f * Mathf.SmoothStep(0f, 1f, time / musicFade);
            yield return null;
        }
        content.alpha = 1f;
        content.interactable = true;
        music.volume = .26f;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (music) music.Stop();
    }
}
