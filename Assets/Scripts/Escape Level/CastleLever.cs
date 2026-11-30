
using UnityEngine;

public class CastleLever : MonoBehaviour
{
    [Header("Configuracion")]
    [SerializeField] private CastleLeverManager manager;
    [SerializeField] private SpriteRenderer visual;

    [Header("Colores")]
    [SerializeField]
    private Color activatedColor =
        Color.green;

    private SpriteRenderer activationLight;

    public bool IsActivated { get; private set; }

    public bool Activate()
    {
        if (IsActivated)
            return false;

        IsActivated = true;

        if (visual) visual.color = activatedColor;

        var light = new GameObject("Indicador de palanca activada", typeof(SpriteRenderer));
        light.transform.SetParent(transform, false);
        light.transform.localPosition = Vector3.up * .58f;
        activationLight = light.GetComponent<SpriteRenderer>();
        activationLight.sprite = Resources.Load<Sprite>("N1/UI/LeverHalo");
        activationLight.sortingOrder = 35;
        activationLight.color = new Color(.13f, .89f, 1f);
        if (AudioManager.Instance)
            AudioManager.Instance.PlaySFX(Resources.Load<AudioClip>("Cinematics/Audio/SFX_Twinkle"), .52f);

        Debug.Log(name + ": ACTIVADA");

        if (manager != null)
            manager.RegisterActivation();

        return true;
    }

    private void LateUpdate()
    {
        if (!activationLight) return;
        float pulse = 1.35f + Mathf.Sin(Time.time * 3.5f) * .18f;
        activationLight.transform.localScale = Vector3.one * pulse;
    }
}
