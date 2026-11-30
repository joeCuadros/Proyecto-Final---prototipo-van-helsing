
using UnityEngine;

public class CastleLever : MonoBehaviour
{
    [Header("Configuracion")]
    [SerializeField] private CastleLeverManager manager;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private SpriteRenderer mapArtwork;
    [SerializeField, Tooltip("Recorte en píxeles desde la esquina superior izquierda del mapa.")]
    private Rect mapLeverCrop;

    [Header("Colores")]
    [SerializeField]
    private Color activatedColor =
        Color.green;

    private SpriteRenderer activationLight;
    private SpriteRenderer turnedLever;
    private Sprite turnedLeverSprite;

    public bool IsActivated { get; private set; }

    public bool Activate()
    {
        if (IsActivated)
            return false;

        IsActivated = true;

        TurnLever();

        var light = new GameObject("Indicador de palanca activada", typeof(SpriteRenderer));
        light.transform.SetParent(transform, false);
        light.transform.localPosition = Vector3.up * .58f;
        activationLight = light.GetComponent<SpriteRenderer>();
        activationLight.sprite = Resources.Load<Sprite>("N1/UI/LeverHalo");
        activationLight.sortingOrder = 35;
        activationLight.color = new Color(.13f, .89f, 1f);
        if (AudioManager.Instance)
        {
            AudioManager.Instance.PlaySFX(Resources.Load<AudioClip>("Cinematics/Audio/SFX_LeverMove"), .8f);
            AudioManager.Instance.PlaySFX(Resources.Load<AudioClip>("Cinematics/Audio/SFX_Twinkle"), .40f);
        }

        Debug.Log(name + ": ACTIVADA");

        if (manager != null)
            manager.RegisterActivation();

        return true;
    }

    private void TurnLever()
    {
        if (visual)
        {
            visual.flipX = !visual.flipX;
            visual.color = activatedColor;
            return;
        }

        // Las palancas del castillo están dibujadas dentro del fondo.
        if (!mapArtwork || !mapArtwork.sprite || mapLeverCrop.width <= 0 || mapLeverCrop.height <= 0) return;
        Sprite map = mapArtwork.sprite;
        Rect mapRect = map.rect;
        if (mapLeverCrop.xMin < 0 || mapLeverCrop.yMin < 0 ||
            mapLeverCrop.xMax > mapRect.width || mapLeverCrop.yMax > mapRect.height) return;

        var crop = new Rect(mapRect.xMin + mapLeverCrop.xMin, mapRect.yMax - mapLeverCrop.yMax,
            mapLeverCrop.width, mapLeverCrop.height);
        turnedLeverSprite = Sprite.Create(map.texture, crop, new Vector2(.5f, .5f), map.pixelsPerUnit, 0,
            SpriteMeshType.FullRect, Vector4.zero, false);
        var overlay = new GameObject(name + " activada", typeof(SpriteRenderer));
        overlay.transform.SetParent(mapArtwork.transform, false);
        Vector2 localCenter = (crop.center - mapRect.min - map.pivot) / map.pixelsPerUnit;
        overlay.transform.localPosition = localCenter;

        turnedLever = overlay.GetComponent<SpriteRenderer>();
        turnedLever.sprite = turnedLeverSprite;
        turnedLever.flipX = true;
        turnedLever.color = mapArtwork.color;
        turnedLever.sharedMaterial = mapArtwork.sharedMaterial;
        turnedLever.sortingLayerID = mapArtwork.sortingLayerID;
        turnedLever.sortingOrder = mapArtwork.sortingOrder + 1;
    }

    private void LateUpdate()
    {
        if (!activationLight) return;
        float pulse = 1.35f + Mathf.Sin(Time.time * 3.5f) * .18f;
        activationLight.transform.localScale = Vector3.one * pulse;
    }

    private void OnDestroy()
    {
        if (turnedLeverSprite) Destroy(turnedLeverSprite);
        if (turnedLever) Destroy(turnedLever.gameObject);
    }
}
