using UnityEngine;

public sealed class HolyWaterThrowVisual : MonoBehaviour
{
    private readonly SpriteRenderer[] marks = new SpriteRenderer[11];
    private SpriteRenderer reticle;
    private SpriteRenderer bottle;
    private SpriteRenderer splash;
    private Transform effects;
    private float splashStart;
    private float splashSize;
    private float plane;

    internal void Initialize(SpriteRenderer bottlePrefab)
    {
        Material material = bottlePrefab ? bottlePrefab.sharedMaterial : null;
        effects = new GameObject("Trayectoria de agua bendita").transform;
        effects.SetParent(transform, false);
        Vector3 parentScale = transform.lossyScale;
        effects.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f);
        plane = transform.position.z;
        Sprite star = Resources.Load<Sprite>("Level3/StunSpark");
        Sprite circle = Resources.Load<Sprite>("Level3/HolyWaterRing");
        for (int i = 0; i < marks.Length; i++)
            marks[i] = CreateSprite("Destello de trayectoria", star, material, 80);
        reticle = CreateSprite("Punto de impacto", circle, material, 79);
        bottle = CreateSprite("Frasco en vuelo", bottlePrefab ? bottlePrefab.sprite : null, material, 81);
        splash = CreateSprite("Salpicadura", circle, material, 79);
    }

    internal void ShowAim(Vector2 origin, Vector2 landing, float radius)
    {
        if (!reticle) return;
        for (int i = 0; i < marks.Length; i++)
        {
            float phase = (i + 1f) / (marks.Length + 1f);
            float pulse = .73f + .27f * Mathf.Sin(Time.time * 10f - phase * 10f);
            SpriteRenderer mark = marks[i];
            mark.transform.position = AtPlane(Arc(origin, landing, phase));
            mark.transform.localScale = Vector3.one * Mathf.Lerp(.41f, .85f, phase);
            mark.color = new Color(.61f, .89f, 1f, pulse);
            mark.enabled = (landing - origin).sqrMagnitude > .1f;
        }

        reticle.transform.position = AtPlane(landing);
        SetDiameter(reticle, radius * 2f);
        reticle.color = new Color(.69f, .94f, .97f, .74f);
        reticle.enabled = true;
    }

    internal void HideAim()
    {
        if (!reticle) return;
        foreach (SpriteRenderer mark in marks) mark.enabled = false;
        reticle.enabled = false;
    }

    internal void ShowBottle(Vector2 origin, Vector2 landing, float phase)
    {
        if (!bottle || !bottle.sprite) return;
        bottle.transform.SetPositionAndRotation(AtPlane(Arc(origin, landing, phase)),
            Quaternion.Euler(0f, 0f, -phase * 280f));
        SetDiameter(bottle, .38f);
        bottle.enabled = true;
    }

    internal void Splash(Vector2 landing, float radius)
    {
        if (!splash) return;
        bottle.enabled = false;
        splash.transform.position = AtPlane(landing);
        splashStart = Time.time;
        splashSize = radius * 2f;
        splash.enabled = true;
        AnimateSplash(0f);
    }

    private void LateUpdate()
    {
        if (!splash || !splash.enabled) return;
        float phase = (Time.time - splashStart) / .35f;
        if (phase >= 1f) splash.enabled = false;
        else AnimateSplash(phase);
    }

    private void AnimateSplash(float phase)
    {
        SetDiameter(splash, splashSize * Mathf.Lerp(.22f, 1.14f, Mathf.Sin(phase * Mathf.PI / 2f)));
        splash.color = new Color(.72f, .95f, 1f, 1f - phase);
    }

    private static Vector2 Arc(Vector2 origin, Vector2 landing, float phase)
    {
        float apex = Mathf.Min(.83f, (landing - origin).magnitude * .42f);
        return Vector2.Lerp(origin, landing, phase) + Vector2.up * (4f * apex * phase * (1f - phase));
    }

    private Vector3 AtPlane(Vector2 point) => new Vector3(point.x, point.y, plane);

    private static void SetDiameter(SpriteRenderer renderer, float diameter)
    {
        if (!renderer.sprite) return;
        Vector3 size = renderer.sprite.bounds.size;
        renderer.transform.localScale = Vector3.one * (diameter / Mathf.Max(size.x, size.y));
    }

    private SpriteRenderer CreateSprite(string label, Sprite symbol, Material material, int order)
    {
        var mark = new GameObject(label, typeof(SpriteRenderer));
        mark.transform.SetParent(effects, false);
        var renderer = mark.GetComponent<SpriteRenderer>();
        renderer.sprite = symbol;
        if (material) renderer.sharedMaterial = material;
        renderer.sortingOrder = order;
        renderer.enabled = false;
        return renderer;
    }

    internal void Clear()
    {
        HideAim();
        if (bottle) bottle.enabled = false;
        if (splash) splash.enabled = false;
    }
}
