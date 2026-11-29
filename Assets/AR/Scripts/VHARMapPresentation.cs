using UnityEngine;

/// <summary>
/// Mantiene el mapa anclado al ImageTarget pero orientado hacia el visor.
/// No modifica el ImageTarget, el tracking ni los botones del tutorial.
/// </summary>
[DisallowMultipleComponent]
public sealed class VHARMapPresentation : MonoBehaviour
{
    [Header("Camara de Vuforia")]
    [SerializeField] private Camera arCamera;

    [Header("Presentacion")]
    [Tooltip("Ancho del plano en unidades Unity (Vuforia usa metros para el ImageTarget).")]
    [Range(0.15f, 1.0f)]
    [SerializeField] private float mapWidth = 0.46f;

    [Tooltip("Elevacion sobre el ImageTarget, en unidades Unity.")]
    [Range(0.0f, 0.5f)]
    [SerializeField] private float elevation = 0.15f;

    [Tooltip("Si esta activo, el mapa siempre queda paralelo a la pantalla del celular.")]
    [SerializeField] private bool faceCamera = true;

    private Vector2 textureAspect = new Vector2(16f, 9f);

    private void Awake()
    {
        ResolveCamera();
        UpdateAspect();
        ApplySizeAndElevation();
    }

    private void OnEnable()
    {
        ResolveCamera();
        UpdateAspect();
        ApplySizeAndElevation();
    }

    private void LateUpdate()
    {
        if (!arCamera) ResolveCamera();
        if (!arCamera) return;
        ApplySizeAndElevation();
        if (!faceCamera) return;

        // El Quad Unity mira a +Z. Esta orientacion apunta a la camara
        // y usa su vector Up: el mapa se mantiene recto en la pantalla.
        transform.rotation = Quaternion.LookRotation(
            -arCamera.transform.forward,
            arCamera.transform.up
        );
    }

    private void ResolveCamera()
    {
        if (arCamera) return;
        GameObject ar = GameObject.Find("ARCamera");
        if (ar) arCamera = ar.GetComponent<Camera>();
        if (!arCamera) arCamera = Camera.main;
    }

    private void UpdateAspect()
    {
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (!mr || !mr.sharedMaterial) return;
        Texture tex = mr.sharedMaterial.HasProperty("_BaseMap")
            ? mr.sharedMaterial.GetTexture("_BaseMap")
            : mr.sharedMaterial.mainTexture;
        if (tex && tex.width > 0 && tex.height > 0)
            textureAspect = new Vector2(tex.width, tex.height);
    }

    private void ApplySizeAndElevation()
    {
        transform.localPosition = new Vector3(0f, elevation, 0f);
        float h = mapWidth * textureAspect.y / Mathf.Max(1f, textureAspect.x);
        transform.localScale = new Vector3(mapWidth, h, 1f);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            UpdateAspect();
            ApplySizeAndElevation();
        }
    }
#endif
}
