using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Vuforia;
using UIImage = UnityEngine.UI.Image;

// Un simbolo enfocado abre su pantalla. El mismo simbolo NO vuelve a disparar
// el sonido al recuperar tracking; suena al primero y al CAMBIAR de simbolo.
public sealed class VHSeisSimbolosController : MonoBehaviour
{
    [SerializeField] private ImageTargetBehaviour[] targets;
    [SerializeField] private Sprite[] pages;
    [SerializeField] private GameObject instructionOverlay;
    [SerializeField] private UIImage pageImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Camera arCamera;
    [SerializeField] private float scanCooldown = 0.65f;
    [Header("Sonido: primera deteccion o cambio de simbolo")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip symbolChangeClip;
    [SerializeField, Range(0f,1f)] private float soundVolume = 0.9f;

    private static readonly string[] Names = { "EL CASTILLO", "DRACULA", "MURCIELAGOS", "ARMAS", "PALANCAS", "ESCAPA" };
    private int lastDisplayedSymbol = -1;
    private int lastSoundSymbol = -1;
    private float nextScanTime;

    private void Awake()
    {
        if (closeButton) {
            closeButton.onClick.RemoveListener(Close);
            closeButton.onClick.AddListener(Close);
        }
        if (instructionOverlay) instructionOverlay.SetActive(false);
        if (!arCamera) arCamera = Camera.main;
        if (!audioSource) audioSource = GetComponent<AudioSource>();
    }

    private void OnDestroy()
    {
        if (closeButton) closeButton.onClick.RemoveListener(Close);
    }

    private void Update()
    {
#if UNITY_EDITOR
        // Pruebas del tutorial con 1-6 incluso si no hay webcam.
        for (int i=0;i<6;i++) {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) {
                OpenSymbol(i);
                return;
            }
        }
#endif
        if (!arCamera || targets == null || instructionOverlay == null) return;
        if (instructionOverlay.activeSelf || Time.unscaledTime < nextScanTime) return;

        int chosen = -1;
        float bestDistance = float.PositiveInfinity;
        for (int i=0;i<targets.Length;i++) {
            ImageTargetBehaviour t = targets[i];
            if (!t) continue;
            var status = t.TargetStatus.Status;
            if (status != Status.TRACKED && status != Status.EXTENDED_TRACKED) continue;
            Vector3 point = arCamera.WorldToViewportPoint(t.transform.position);
            if (point.z <= 0f) continue;
            float d = (new Vector2(point.x,point.y) - new Vector2(.5f,.5f)).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; chosen = i; }
        }
        // El mismo simbolo que se acaba de cerrar no se abre repetidamente:
        // para reabrirlo basta enfocar otro simbolo primero.
        if (chosen >= 0 && chosen != lastDisplayedSymbol && bestDistance < .15f)
            OpenSymbol(chosen);
    }

    public void Close()
    {
        if (instructionOverlay) instructionOverlay.SetActive(false);
        nextScanTime = Time.unscaledTime + scanCooldown;
    }

    public void OpenSymbol(int i)
    {
        if (pages == null || i < 0 || i >= pages.Length || !pages[i]) return;
        lastDisplayedSymbol = i;
        if (pageImage) pageImage.sprite = pages[i];
        if (titleText) titleText.text = (i+1) + "/6 - " + Names[i];
        if (instructionOverlay) instructionOverlay.SetActive(true);
        if (lastSoundSymbol != i) {
            lastSoundSymbol = i;
            if (symbolChangeClip && audioSource) {
                audioSource.Stop();
                audioSource.PlayOneShot(symbolChangeClip,soundVolume);
            }
        }
    }
}
