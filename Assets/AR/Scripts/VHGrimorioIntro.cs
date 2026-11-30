using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

/// <summary>Introduccion narrativa exclusiva de Nivel3_GrimorioAR.
/// No modifica ni recrea los seis ImageTarget ni su controlador.</summary>
[DisallowMultipleComponent]
public sealed class VHGrimorioIntro : MonoBehaviour
{
    private const string ScenePath = "Assets/AR/Scenes/Nivel3_GrimorioAR.unity";
    private const string ResourceRoot = "VHGrimorioIntro/";
    private const string Dialogue = "Este papel tiene tinta mágica...\nQuizá sus símbolos me ayuden a encontrar una salida.";
    private const string PhotoHint = "Tómale una foto al pergamino con tu celular. Luego muestra esa foto a la cámara.";
    private VHSeisSimbolosController arController;
    private bool previousControllerState;
    private CanvasGroup paperGroup, textGroup, photoGroup, buttonGroup, overallGroup;
    private TMP_Text dialogueText;
    private Button continueButton;
    private GameObject ownEventSystem;
    private bool leaving;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != ScenePath) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        // La futura app movil tendra su propio flujo de desbloqueo.
        return;
#else
        VHSeisSimbolosController controller = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            controller = root.GetComponentInChildren<VHSeisSimbolosController>(true);
            if (controller) break;
        }
        if (!controller || !controller.isActiveAndEnabled) return;
        var go = new GameObject("VH_IntroGrimorio", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        SceneManager.MoveGameObjectToScene(go, scene);
        var intro = go.AddComponent<VHGrimorioIntro>();
        intro.Initialize(controller);
#endif
    }

    private void Initialize(VHSeisSimbolosController controller)
    {
        Texture2D background = Resources.Load<Texture2D>(ResourceRoot + "FondoCastillo");
        Texture2D paper = Resources.Load<Texture2D>(ResourceRoot + "PapelSeisSimbolos");
        if (!background || !paper)
        {
            Debug.LogError("[VH Intro] Faltan las texturas de la introduccion. Se mantiene AR original.");
            Destroy(gameObject);
            return;
        }
        arController = controller;
        previousControllerState = controller.enabled;
        controller.enabled = false; // Awake ya preparo las proyecciones; no selecciona mientras dure la intro.

        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        overallGroup = GetComponent<CanvasGroup>();
        overallGroup.alpha = 1f;

        RectTransform root = GetComponent<RectTransform>();
        var black = NewRect("FondoNegro", root, Vector2.zero, Vector2.one);
        black.gameObject.AddComponent<Image>().color = Color.black;
        var frame = NewRect("Composicion16x9", root, Vector2.zero, Vector2.one);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;
        var bg = NewRect("CastilloNocturno", frame, Vector2.zero, Vector2.one);
        var bgImage = bg.gameObject.AddComponent<RawImage>();
        bgImage.texture = background; bgImage.raycastTarget = false;

        // El papel y el dialogo son capas reales e independientes, no texto rasterizado.
        var paperHolder = NewRect("PapelMagico", frame, new Vector2(.14f,.30f), new Vector2(.86f,.985f));
        paperGroup = paperHolder.gameObject.AddComponent<CanvasGroup>();
        paperGroup.alpha = 0; paperGroup.blocksRaycasts = false;
        var paperRect = NewRect("HojaOriginal", paperHolder, Vector2.zero, Vector2.one);
        var paperImage = paperRect.gameObject.AddComponent<RawImage>();
        paperImage.texture = paper; paperImage.raycastTarget = false;
        var paperFit = paperRect.gameObject.AddComponent<AspectRatioFitter>();
        paperFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        paperFit.aspectRatio = (float)paper.width / paper.height;

        var dialogueRect = NewRect("DialogoVanHelsing", frame, new Vector2(.14f,.17f), new Vector2(.86f,.28f));
        textGroup = dialogueRect.gameObject.AddComponent<CanvasGroup>();
        textGroup.alpha = 0; textGroup.blocksRaycasts = false;
        dialogueText = MakeText(dialogueRect, Dialogue, 43, true);
        dialogueText.maxVisibleCharacters = 0;

        var photoRect = NewRect("InstruccionDeFoto", frame, new Vector2(.10f,.083f), new Vector2(.90f,.152f));
        photoGroup = photoRect.gameObject.AddComponent<CanvasGroup>();
        photoGroup.alpha = 0f;
        photoGroup.blocksRaycasts = false;
        var hint = MakeText(photoRect, PhotoHint, 33, false);
        hint.fontStyle = FontStyles.Bold;

        var buttonRect = NewRect("ContinuarAlEscaneo", frame, new Vector2(.76f,.015f), new Vector2(.975f,.075f));
        buttonGroup = buttonRect.gameObject.AddComponent<CanvasGroup>();
        buttonGroup.alpha = 0; buttonGroup.interactable = false; buttonGroup.blocksRaycasts = false;
        var buttonBg = buttonRect.gameObject.AddComponent<Image>();
        buttonBg.color = new Color(.27f,.055f,.08f,.96f);
        continueButton = buttonRect.gameObject.AddComponent<Button>();
        continueButton.targetGraphic = buttonBg;
        var label = NewRect("Texto", buttonRect, Vector2.zero, Vector2.one);
        MakeText(label, "IR AL ESCÁNER  >", 30, false);
        continueButton.onClick.AddListener(Continue);
        if (!EventSystem.current)
        {
            ownEventSystem = new GameObject("VH_IntroEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(ownEventSystem, gameObject.scene);
        }
        StartCoroutine(Reveal());
    }

    private IEnumerator Reveal()
    {
        yield return new WaitForSecondsRealtime(.35f);
        yield return Fade(paperGroup, 0f, 1f, 1.35f);
        yield return new WaitForSecondsRealtime(.25f);
        dialogueText.ForceMeshUpdate();
        int count = dialogueText.textInfo.characterCount;
        float duration = 2.5f;
        float t = 0;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            textGroup.alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .6f));
            dialogueText.maxVisibleCharacters = Mathf.CeilToInt(count * Mathf.Clamp01(t / duration));
            yield return null;
        }
        textGroup.alpha = 1f; dialogueText.maxVisibleCharacters = int.MaxValue;
        yield return Fade(photoGroup, 0f, 1f, .3f);
        yield return Fade(buttonGroup, 0f, 1f, .4f);
        buttonGroup.interactable = true; buttonGroup.blocksRaycasts = true;
        // El papel permanece visible mientras el jugador toma la foto.
    }

    private void Continue()
    {
        if (leaving) return;
        leaving = true;
        continueButton.interactable = false;
        StartCoroutine(ExitIntro());
    }

    private IEnumerator ExitIntro()
    {
        yield return Fade(overallGroup, 1f, 0f, .45f);
        overallGroup.blocksRaycasts = false;
        if (arController) arController.enabled = previousControllerState;
        Destroy(gameObject);
    }

    private static IEnumerator Fade(CanvasGroup group, float from, float to, float seconds)
    {
        group.alpha = from;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t / seconds)));
            yield return null;
        }
        group.alpha = to;
    }

    private static RectTransform NewRect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static TMP_Text MakeText(RectTransform rect, string value, int size, bool italic)
    {
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value; text.fontSize = size;
        text.enableAutoSizing = true; text.fontSizeMin = size * .65f; text.fontSizeMax = size;
        text.fontStyle = italic ? FontStyles.Italic : FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f,.88f,.70f,1f); text.raycastTarget = false;
        return text;
    }

    private void OnDestroy()
    {
        if (arController && arController.gameObject.scene.isLoaded) arController.enabled = previousControllerState;
        // Si se creo un EventSystem de respaldo, conservarlo para el AR posterior.
        if (continueButton) continueButton.onClick.RemoveListener(Continue);
    }
}
