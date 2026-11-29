using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Vuforia;
using UIImage = UnityEngine.UI.Image;

// A single controller selects one real ImageTarget at a time. Each page is
// rendered on a World Space canvas attached to that target, not on the HUD.
public sealed class VHSeisSimbolosController : MonoBehaviour
{
    // Keep the serialized names from the existing scene (commit 0b87cbc).
    [SerializeField] private ImageTargetBehaviour[] targets;
    [SerializeField] private Sprite[] pages;
    [SerializeField] private GameObject instructionOverlay;
    [SerializeField] private UIImage pageImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Camera arCamera;
    [SerializeField] private float scanCooldown = 0.65f;
    [Header("Sonido")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip symbolChangeClip;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.9f;
    [Header("Proyecciones AR - metros")]
    [SerializeField, Range(0.10f, 0.80f)] private float castleWidth = 0.46f;
    [SerializeField, Range(0.10f, 0.80f)] private float pageWidth = 0.40f;
    [SerializeField, Range(0f, 0.12f)] private float elevation = 0.025f;
    [SerializeField, Range(0.3f, 0.98f)] private float viewportWidthLimit = 0.90f;
    [SerializeField, Range(0.3f, 0.98f)] private float viewportHeightLimit = 0.82f;
    [Header("Aparicion magica y seleccion")]
    [SerializeField, Range(0.1f, 3f)] private float fadeDuration = 0.85f;
    [SerializeField, Range(0.05f, 1f)] private float fadeOutDuration = 0.20f;
    [SerializeField, Range(0.5f, 1f)] private float initialZoom = 0.88f;
    [SerializeField, Range(0.05f, 1f)] private float selectionDwell = 0.22f;
    [SerializeField, Range(0f, 0.5f)] private float lostGrace = 0.18f;
    [SerializeField, Range(0f, 0.2f)] private float switchMargin = 0.025f;

    private sealed class Projection
    {
        public RectTransform rect;
        public Canvas canvas;
        public CanvasGroup group;
        public float aspect;
        public float progress;
    }
    private Projection[] projections;
    private GameObject scanPrompt;
    private int selected = -1;
    private int candidate = -1;
    private int lastSoundSymbol = -1;
    private float candidateSince;
    private float lastSeen;
    private float nextScanTime;
    private const float ReferenceWidth = 1000f;

    private void Awake()
    {
        if (!arCamera) arCamera = Camera.main;
        if (!audioSource) audioSource = GetComponent<AudioSource>();
        if (audioSource) { audioSource.playOnAwake = false; audioSource.loop = false; audioSource.spatialBlend = 0f; }
        // The old full-screen overlay remains serialized for compatibility,
        // but is not used for rendering. Never disable this controller itself.
        if (instructionOverlay && instructionOverlay != gameObject) instructionOverlay.SetActive(false);
        if (closeButton) { closeButton.onClick.RemoveListener(Close); closeButton.onClick.AddListener(Close); }
        Transform prompt = transform.Find("Escanea_un_simbolo");
        if (prompt) {
            scanPrompt = prompt.gameObject;
            TMP_Text label = prompt.GetComponentInChildren<TMP_Text>(true);
            if (label) label.text = "ENFOCA UN SIMBOLO DEL GRIMORIO";
        }
        BuildProjections();
    }

    private void BuildProjections()
    {
        if (targets == null || pages == null) return;
        projections = new Projection[Mathf.Min(targets.Length, pages.Length)];
        for (int i = 0; i < projections.Length; i++) {
            if (!targets[i] || !pages[i]) { Debug.LogWarning("[VH AR] Falta referencia de marcador o pagina " + (i + 1)); continue; }
            Sprite sprite = pages[i];
            float aspect = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
            GameObject root = new GameObject("VH_Proyeccion_" + (i + 1).ToString("00"), typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.SetParent(targets[i].transform, false);
            rect.sizeDelta = new Vector2(ReferenceWidth, ReferenceWidth / aspect);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localPosition = new Vector3(0f, elevation, 0f);
            rect.localScale = Vector3.one * 0.0001f;
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = arCamera;
            canvas.sortingOrder = 25;
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;
            GameObject art = new GameObject("PantallaOriginal", typeof(RectTransform), typeof(CanvasRenderer), typeof(UIImage));
            RectTransform imageRect = art.GetComponent<RectTransform>();
            imageRect.SetParent(rect, false);
            imageRect.anchorMin = Vector2.zero; imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = Vector2.zero; imageRect.offsetMax = Vector2.zero;
            UIImage image = art.GetComponent<UIImage>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            // Keep the scripts and CanvasGroup alive; hidden by alpha and Canvas.enabled.
            canvas.enabled = false;
            projections[i] = new Projection { rect = rect, canvas = canvas, group = group, aspect = aspect, progress = 0f };
        }
        Debug.Log("[VH AR] Proyecciones World Space preparadas: " + projections.Length);
    }

    private bool TryScore(int i, out float score)
    {
        score = float.PositiveInfinity;
        if (projections == null || i < 0 || i >= projections.Length || projections[i] == null || !targets[i] || !arCamera) return false;
        // Extended tracking can persist after the paper leaves the camera.
        // Only real TRACKED observations can select a new symbol.
        if (targets[i].TargetStatus.Status != Status.TRACKED) return false;
        Vector3 p = arCamera.WorldToViewportPoint(targets[i].transform.position);
        if (p.z <= arCamera.nearClipPlane || p.x < 0f || p.x > 1f || p.y < 0f || p.y > 1f) return false;
        score = (new Vector2(p.x, p.y) - new Vector2(0.5f, 0.5f)).sqrMagnitude;
        return true;
    }

    private void Update()
    {
        if (!arCamera) arCamera = Camera.main;
        if (!arCamera || projections == null) return;
        float now = Time.unscaledTime;
        float currentScore;
        bool currentVisible = TryScore(selected, out currentScore);
        if (currentVisible) lastSeen = now;
        else if (selected >= 0 && now - lastSeen >= lostGrace) selected = -1;
        if (now < nextScanTime) { candidate = -1; return; }

        int best = -1;
        float bestScore = float.PositiveInfinity;
        for (int i = 0; i < projections.Length; i++) {
            float score;
            if (TryScore(i, out score) && score < bestScore) { best = i; bestScore = score; }
        }
        // Select near the center; retain a still-visible selection unless another
        // symbol is clearly nearer. Dwell avoids rapid toggling and audio spam.
        if (best < 0 || bestScore > 0.16f || best == selected || (currentVisible && bestScore + switchMargin >= currentScore)) {
            candidate = -1;
            return;
        }
        if (candidate != best) { candidate = best; candidateSince = now; return; }
        if (now - candidateSince >= selectionDwell) OpenSymbol(best);
    }

    public void OpenSymbol(int i)
    {
        float score;
        if (!TryScore(i, out score)) return; // never display untracked content as AR
        if (selected == i) return;
        selected = i; lastSeen = Time.unscaledTime; candidate = -1;
        // Hide previous page immediately when switching, so two large pages do
        // not overlap. The new one fades in; lost tracking fades out below.
        for (int j = 0; j < projections.Length; j++) if (j != i && projections[j] != null) {
            projections[j].progress = 0f; projections[j].group.alpha = 0f; projections[j].canvas.enabled = false;
        }
        if (lastSoundSymbol != i) {
            lastSoundSymbol = i;
            if (symbolChangeClip && audioSource) { audioSource.Stop(); audioSource.PlayOneShot(symbolChangeClip, soundVolume); }
        }
    }

    public void Close()
    {
        selected = -1; candidate = -1;
        nextScanTime = Time.unscaledTime + Mathf.Max(0.1f, scanCooldown);
    }

    private void LateUpdate()
    {
        if (projections == null || !arCamera) return;
        bool anyVisible = false;
        for (int i = 0; i < projections.Length; i++) {
            Projection p = projections[i];
            if (p == null || !p.rect) continue;
            bool wanted = i == selected;
            float duration = Mathf.Max(0.01f, wanted ? fadeDuration : fadeOutDuration);
            p.progress = Mathf.MoveTowards(p.progress, wanted ? 1f : 0f, Time.unscaledDeltaTime / duration);
            float alpha = Mathf.SmoothStep(0f, 1f, p.progress);
            p.group.alpha = alpha;
            if (alpha <= 0f) { p.canvas.enabled = false; continue; }
            p.rect.localPosition = new Vector3(0f, elevation, 0f);
            // A Canvas faces the camera with the same rotation as its camera:
            // the readable face is toward -Z. Position still follows its target.
            p.rect.rotation = arCamera.transform.rotation;
            Vector3 view = arCamera.WorldToViewportPoint(p.rect.position);
            if (view.z <= arCamera.nearClipPlane + 0.005f) { p.canvas.enabled = false; continue; }
            float viewWidth = Vector3.Distance(arCamera.ViewportToWorldPoint(new Vector3(0f, 0.5f, view.z)), arCamera.ViewportToWorldPoint(new Vector3(1f, 0.5f, view.z)));
            float viewHeight = Vector3.Distance(arCamera.ViewportToWorldPoint(new Vector3(0.5f, 0f, view.z)), arCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, view.z)));
            float width = Mathf.Min(i == 0 ? castleWidth : pageWidth, viewWidth * viewportWidthLimit, viewHeight * viewportHeightLimit * p.aspect);
            float zoom = Mathf.Lerp(initialZoom, 1f, alpha);
            // Compensate for the parent scale along the billboard's local axes.
            Transform parent = p.rect.parent;
            Quaternion localRotation = p.rect.localRotation;
            float sx = parent.TransformVector(localRotation * Vector3.right).magnitude;
            float sy = parent.TransformVector(localRotation * Vector3.up).magnitude;
            float scale = width * zoom / ReferenceWidth;
            p.rect.localScale = new Vector3(scale / Mathf.Max(0.0001f, sx), scale / Mathf.Max(0.0001f, sy), scale / Mathf.Max(0.0001f, sx));
            p.canvas.worldCamera = arCamera;
            p.canvas.enabled = true;
            anyVisible = true;
        }
        if (scanPrompt && scanPrompt.activeSelf == anyVisible) scanPrompt.SetActive(!anyVisible);
    }

    private void OnDestroy()
    {
        if (closeButton) closeButton.onClick.RemoveListener(Close);
        if (projections == null) return;
        foreach (Projection p in projections) if (p != null && p.rect) Destroy(p.rect.gameObject);
    }
}
