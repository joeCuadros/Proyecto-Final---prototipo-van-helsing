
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

    private Color originalColor;

    public bool IsActivated { get; private set; }

    private void Awake()
    {
        if (visual != null)
            originalColor = visual.color;
    }

    public bool Activate()
    {
        if (IsActivated)
            return false;

        IsActivated = true;

        if (visual != null)
            visual.color = activatedColor;

        Debug.Log(name + ": ACTIVADA");

        if (manager != null)
            manager.RegisterActivation();

        return true;
    }
}
