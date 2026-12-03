using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class DraculaWalkVisual : MonoBehaviour
{
    private const float SharedStunFrameRate = 10.716f;
    private const float SharedRecoveryDuration = .56f;
    private const int SharedHoldFrame = 18;

    [SerializeField] private Sprite[] front;
    [SerializeField] private Sprite[] back;
    [SerializeField] private Sprite[] side;

    [Header("Fotogramas de aturdimiento (opcional)")]
    [SerializeField] private Sprite[] stunFront;
    [SerializeField] private Sprite[] stunBack;
    [SerializeField] private Sprite[] stunSide;

    private SpriteRenderer body;
    private DraculaController dracula;
    private Sprite[] claw;
    private Sprite[] sharedStun;
    private SpriteRenderer stunnedBody;
    private readonly SpriteRenderer[] sparks = new SpriteRenderer[3];
    private Vector2 lastPosition;
    private Vector2 direction = Vector2.down;
    private float phase;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        dracula = GetComponent<DraculaController>();
        claw = Resources.LoadAll<Sprite>("N1/vampiro_comun/DraculaClaw");
        System.Array.Sort(claw, (a, b) => string.CompareOrdinal(a.name, b.name));
        sharedStun = Resources.LoadAll<Sprite>("Level3/DraculaStunDown");
        System.Array.Sort(sharedStun, (a, b) => string.CompareOrdinal(a.name, b.name));
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        Vector2 position = transform.position;
        Vector2 delta = position - lastPosition;
        lastPosition = position;
        if (dracula) direction = dracula.Facing;
        if (dracula && dracula.IsStunned)
        {
            ShowStun();
            phase = 0f;
            return;
        }

        RestoreWalkRenderer();
        if (dracula && dracula.IsAttacking && claw.Length > 0)
        {
            body.sprite = claw[Mathf.Min(dracula.ClawFrame, claw.Length - 1)];
            body.flipX = dracula.ClawFacesLeft;
            phase = 0f;
            return;
        }
        bool moving = delta.sqrMagnitude > .000001f;
        if (!dracula && moving) direction = delta.normalized;

        bool lateral = Mathf.Abs(direction.x) > Mathf.Abs(direction.y);
        Sprite[] frames = lateral ? side : direction.y > 0f ? back : front;
        if (frames == null || frames.Length == 0) return;

        phase = moving ? Mathf.Repeat(phase + delta.magnitude / 1.25f, 1f) : 0f;
        body.sprite = frames[Mathf.Min(Mathf.FloorToInt(phase * frames.Length), frames.Length - 1)];
        body.flipX = lateral && direction.x < 0f;
    }

    private void ShowStun()
    {
        if (!stunnedBody) CreateStunVisual();
        bool lateral = Mathf.Abs(direction.x) > Mathf.Abs(direction.y);
        Sprite[] walk = lateral ? side : direction.y > 0f ? back : front;
        Sprite[] stun = lateral ? stunSide : direction.y > 0f ? stunBack : stunFront;
        float elapsed = Time.time - dracula.StunStartedAt;
        float remaining = dracula.StunRemaining;
        float recovery = 1f - Mathf.Clamp01(remaining / .25f);
        Sprite sprite = walk != null && walk.Length > 0 ? walk[0] : body.sprite;
        bool custom = false;
        bool useSharedStun = (stun == null || stun.Length == 0) && sharedStun.Length > 0;
        if (stun != null && stun.Length > 0)
        {
            int heldFrame = Mathf.Max(0, stun.Length - 2);
            int frame = recovery > .5f ? stun.Length - 1 : Mathf.Min(Mathf.FloorToInt(elapsed * 10f), heldFrame);
            if (stun[frame])
            {
                sprite = stun[frame];
                custom = true;
            }
        }
        else if (useSharedStun)
        {
            int frame = Mathf.Min(Mathf.FloorToInt(elapsed * SharedStunFrameRate), SharedHoldFrame);
            if (remaining <= SharedRecoveryDuration)
                frame = SharedHoldFrame + 1 + Mathf.FloorToInt((SharedRecoveryDuration - remaining) * SharedStunFrameRate);
            sprite = sharedStun[Mathf.Min(frame, sharedStun.Length - 1)];
            custom = true;
        }
        if (!sprite) sprite = body.sprite;
        if (!sprite) return;

        stunnedBody.sprite = sprite;
        stunnedBody.flipX = !useSharedStun && lateral && direction.x < 0f;
        Color flash = new Color(.62f, .86f, 1f, body.color.a);
        stunnedBody.color = Color.Lerp(body.color, flash, Mathf.Exp(-elapsed * 5f) * .76f);
        stunnedBody.enabled = true;
        body.enabled = false;

        float impact = Mathf.Sin(elapsed * 20f) * Mathf.Exp(-elapsed * 6f) * 9f;
        float sway = (3f + 3.5f * Mathf.Sin(elapsed * 6f)) * (1f - recovery);
        float tilt = custom ? 0f : (impact + sway) * (stunnedBody.flipX ? -1f : 1f);
        Quaternion rotation = Quaternion.Euler(0f, 0f, tilt);
        Bounds bounds = sprite.bounds;
        Vector3 feet = new Vector3(0f, bounds.min.y, 0f);
        stunnedBody.transform.SetLocalPositionAndRotation(feet - rotation * feet, rotation);

        for (int i = 0; i < sparks.Length; i++)
        {
            SpriteRenderer spark = sparks[i];
            float angle = elapsed * 4.5f + i * Mathf.PI * 2f / sparks.Length;
            float pulse = .64f + .36f * Mathf.Sin(angle + 1.1f);
            spark.transform.localPosition = new Vector3(
                Mathf.Cos(angle) * bounds.extents.x * .8f,
                bounds.max.y + .09f + Mathf.Sin(angle) * .075f, 0f);
            spark.transform.localScale = Vector3.one * Mathf.Lerp(.68f, 1.15f, pulse);
            spark.color = new Color(.78f, .93f, 1f, pulse * (1f - recovery));
            spark.enabled = true;
        }
    }

    private void CreateStunVisual()
    {
        stunnedBody = CreateRenderer("Pose de aturdimiento", body.sortingOrder);
        stunnedBody.sharedMaterial = body.sharedMaterial;
        Sprite star = Resources.Load<Sprite>("Level3/StunSpark");
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = CreateRenderer("Destello de aturdimiento", body.sortingOrder + 1);
            sparks[i].sprite = star;
        }
    }

    private SpriteRenderer CreateRenderer(string label, int sortingOrder)
    {
        var visual = new GameObject(label, typeof(SpriteRenderer));
        visual.layer = gameObject.layer;
        visual.transform.SetParent(transform, false);
        var renderer = visual.GetComponent<SpriteRenderer>();
        renderer.sortingLayerID = body.sortingLayerID;
        renderer.sortingOrder = sortingOrder;
        renderer.enabled = false;
        return renderer;
    }

    private void RestoreWalkRenderer()
    {
        if (!stunnedBody || !stunnedBody.enabled) return;
        body.enabled = true;
        stunnedBody.enabled = false;
        foreach (SpriteRenderer spark in sparks) spark.enabled = false;
    }

    private void OnDisable() => RestoreWalkRenderer();
}
