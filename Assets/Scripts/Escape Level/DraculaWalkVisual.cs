using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class DraculaWalkVisual : MonoBehaviour
{
    [SerializeField] private Sprite[] front;
    [SerializeField] private Sprite[] back;
    [SerializeField] private Sprite[] side;

    private SpriteRenderer body;
    private DraculaController dracula;
    private Sprite[] claw;
    private Vector2 lastPosition;
    private Vector2 direction = Vector2.down;
    private float phase;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        dracula = GetComponent<DraculaController>();
        claw = Resources.LoadAll<Sprite>("N1/vampiro_comun/DraculaClaw");
        System.Array.Sort(claw, (a, b) => string.CompareOrdinal(a.name, b.name));
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        Vector2 position = transform.position;
        Vector2 delta = position - lastPosition;
        lastPosition = position;
        if (dracula && dracula.IsAttacking && claw.Length > 0)
        {
            body.sprite = claw[Mathf.Min(dracula.ClawFrame, claw.Length - 1)];
            body.flipX = dracula.ClawFacesLeft;
            phase = 0f;
            return;
        }
        bool moving = delta.sqrMagnitude > .000001f;
        if (moving) direction = delta.normalized;

        bool lateral = Mathf.Abs(direction.x) > Mathf.Abs(direction.y);
        Sprite[] frames = lateral ? side : direction.y > 0f ? back : front;
        if (frames == null || frames.Length == 0) return;

        phase = moving ? Mathf.Repeat(phase + delta.magnitude / 1.25f, 1f) : 0f;
        body.sprite = frames[Mathf.Min(Mathf.FloorToInt(phase * frames.Length), frames.Length - 1)];
        body.flipX = lateral && direction.x < 0f;
    }
}
