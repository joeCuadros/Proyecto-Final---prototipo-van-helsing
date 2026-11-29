using Image = UnityEngine.UI.Image;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Vuforia;

// Tutorial AR: cada ImageTarget representa un simbolo distinto del papel.
// Al enfocar un simbolo, abre automaticamente su imagen de tutorial.
public class VHSeisSimbolosController : MonoBehaviour
{
    [SerializeField] private ImageTargetBehaviour[] targets;
    [SerializeField] private Sprite[] pages;
    [SerializeField] private GameObject instructionOverlay;
    [SerializeField] private Image pageImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Camera arCamera;
    [SerializeField] private float scanCooldown = 0.65f;

    private static readonly string[] Names = { "EL CASTILLO", "DRACULA", "MURCIELAGOS", "ARMAS", "PALANCAS", "ESCAPA" };
    private int ignoredTarget = -1;
    private float nextScanTime;
    private float noTargetsSince = -1;

    private void Awake()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Close);
            closeButton.onClick.AddListener(Close);
        }
        if (instructionOverlay) instructionOverlay.SetActive(false);
        if (!arCamera) arCamera = Camera.main;
    }

    private void OnDestroy()
    {
        if (closeButton) closeButton.onClick.RemoveListener(Close);
    }

    private void Update()
    {
        // Pruebas sin marcador dentro del Editor: teclas 1-6.
#if UNITY_EDITOR
        for (int i = 0; i < 6; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) { Show(i); return; }
        }
#endif
        if (!arCamera || !instructionOverlay || targets == null || Time.unscaledTime < nextScanTime) return;
        if (instructionOverlay.activeSelf) return;

        int best = -1;
        float bestScore = float.PositiveInfinity;
        bool any = false;
        for (int i = 0; i < targets.Length; i++)
        {
            var target = targets[i];
            if (!target) continue;
            var status = target.TargetStatus.Status;
            bool visible = status == Status.TRACKED || status == Status.EXTENDED_TRACKED;
            if (!visible) continue;
            any = true;
            if (i == ignoredTarget) continue;
            Vector3 p = arCamera.WorldToViewportPoint(target.transform.position);
            if (p.z <= 0) continue;
            float dist = (new Vector2(p.x, p.y) - new Vector2(0.5f, 0.5f)).sqrMagnitude;
            if (dist < bestScore) { bestScore = dist; best = i; }
        }
        if (!any)
        {
            if (noTargetsSince < 0) noTargetsSince = Time.unscaledTime;
            if (Time.unscaledTime - noTargetsSince > 0.8f) ignoredTarget = -1;
        }
        else noTargetsSince = -1;
        // Solo abrir un simbolo que este razonablemente centrado.
        if (best >= 0 && bestScore <= 0.20f) Show(best);
    }

    public void Close()
    {
        if (instructionOverlay) instructionOverlay.SetActive(false);
        nextScanTime = Time.unscaledTime + scanCooldown;
    }

    private void Show(int i)
    {
        if (pages == null || i < 0 || i >= pages.Length || pages[i] == null) return;
        ignoredTarget = i;
        if (pageImage) pageImage.sprite = pages[i];
        if (titleText) titleText.text = (i + 1) + "/6 - " + Names[i] + "   |   Cierra y enfoca otro simbolo";
        if (instructionOverlay) instructionOverlay.SetActive(true);
    }
}
