using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

// Exclusivo del grimorio de escritorio. No altera las proyecciones ni el tracking.
public sealed class VHARBotonEscape : MonoBehaviour
{
    private const string ARScene = "Assets/AR/Scenes/Nivel3_GrimorioAR.unity";
    private const string EscapeScene = "Nivel 3";
    private VHSeisSimbolosController controller;
    private Camera arCamera;
    private CanvasGroup buttonGroup;
    private Button button;
    private TMP_Text label;
    private Image curtain;
    private bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != ARScene) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        return;
#else
        VHSeisSimbolosController ar = null;
        Camera cam = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (!ar) ar = root.GetComponentInChildren<VHSeisSimbolosController>(true);
            if (!cam && root.name == "ARCamera") cam = root.GetComponent<Camera>();
        }
        if (!ar || !cam) { Debug.LogWarning("[VH Escape] No se encontro el controlador o ARCamera."); return; }
        var go = new GameObject("VH_AccesoEscape", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(go, scene);
        var access = go.AddComponent<VHARBotonEscape>();
        access.Initialize(ar, cam);
#endif
    }

    private void Initialize(VHSeisSimbolosController ar, Camera cam)
    {
        controller = ar; arCamera = cam;
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 29000; // debajo de la introduccion (30000)
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        RectTransform root = GetComponent<RectTransform>();
        RectTransform border = Rect("MarcoDorado", root, new Vector2(1f, 0f), new Vector2(1f, 0f));
        border.anchorMin = border.anchorMax = border.pivot = new Vector2(1f, 0f);
        border.anchoredPosition = new Vector2(-32f, 32f);
        border.sizeDelta = new Vector2(370f, 82f);
        buttonGroup = border.gameObject.AddComponent<CanvasGroup>();
        buttonGroup.alpha = 0f; buttonGroup.interactable = false; buttonGroup.blocksRaycasts = false;
        var frame = border.gameObject.AddComponent<Image>();
        frame.color = new Color(.70f, .47f, .22f, .95f); frame.raycastTarget = false;
        RectTransform face = Rect("BotonEntrarAlCastillo", border, Vector2.zero, Vector2.one);
        face.offsetMin = new Vector2(3f, 3f); face.offsetMax = new Vector2(-3f, -3f);
        var faceImage = face.gameObject.AddComponent<Image>();
        faceImage.color = new Color(.25f, .035f, .065f, .97f);
        button = face.gameObject.AddComponent<Button>(); button.targetGraphic = faceImage;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, .82f, .65f, 1f);
        colors.pressedColor = new Color(.72f, .60f, .54f, 1f);
        button.colors = colors;
        var caption = Rect("Texto", face, Vector2.zero, Vector2.one);
        caption.offsetMin = new Vector2(14f, 5f); caption.offsetMax = new Vector2(-14f, -5f);
        label = caption.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = "ENTRAR AL CASTILLO  >";
        label.fontSize = 30f; label.enableAutoSizing = true; label.fontSizeMin = 19f; label.fontSizeMax = 30f;
        label.fontStyle = FontStyles.Bold; label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(1f, .87f, .66f, 1f); label.raycastTarget = false;
        button.onClick.AddListener(Enter);

        var fade = Rect("FundidoNegro", root, Vector2.zero, Vector2.one);
        curtain = fade.gameObject.AddComponent<Image>();
        curtain.color = new Color(0f,0f,0f,0f); curtain.raycastTarget = false;
        curtain.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (loading || !buttonGroup) return;
        bool visible = controller && controller.isActiveAndEnabled && arCamera && arCamera.isActiveAndEnabled;
        // El controlador se desactiva durante la intro. Tambien comprobamos el
        // objeto de intro por si su reactivacion ocurre justo antes de destruirlo.
        if (visible && GameObject.Find("VH_IntroGrimorio")) visible = false;
        buttonGroup.alpha = Mathf.MoveTowards(buttonGroup.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / .35f);
        buttonGroup.interactable = visible && buttonGroup.alpha >= .95f;
        buttonGroup.blocksRaycasts = buttonGroup.interactable;
        if (visible && !EventSystem.current)
        {
            var ev = new GameObject("VH_EscapeEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(ev, gameObject.scene);
        }
    }

    private void Enter()
    {
        if (loading || !buttonGroup.interactable) return;
        if (!Application.CanStreamedLevelBeLoaded(EscapeScene))
        {
            Debug.LogError("[VH Escape] Escape no esta habilitada en la Scene List del Build Profile activo.");
            return;
        }
        loading = true;
        buttonGroup.interactable = false; buttonGroup.blocksRaycasts = false;
        StartCoroutine(Transition());
    }

    private IEnumerator Transition()
    {
        curtain.gameObject.SetActive(true); curtain.raycastTarget = true;
        const float duration = .42f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            curtain.color = new Color(0f,0f,0f,Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t / duration)));
            yield return null;
        }
        curtain.color = Color.black;
        // Carga Single: descarga la escena AR y deja que Vuforia limpie su camara.
        if (SystemManager.Instance != null)
            SystemManager.Instance.LoadScene(3);
        else
            SceneManager.LoadSceneAsync(EscapeScene, LoadSceneMode.Single);
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        return rect;
    }
}
