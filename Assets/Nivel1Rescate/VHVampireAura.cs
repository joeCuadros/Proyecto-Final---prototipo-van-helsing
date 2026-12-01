using System.Collections;
using UnityEngine;

public sealed class VHVampireAura : MonoBehaviour
{
    private const int RimSamples = 8;
    private const float ChargeDuration = .74f;
    private const float RevealDuration = .54f;

    private readonly SpriteRenderer[] silhouette = new SpriteRenderer[RimSamples];
    private SpriteRenderer halo;
    private SpriteRenderer core;
    private SpriteRenderer actor;
    private Vector3 anchor;
    private float extent;

    public void Prepare(SpriteRenderer source)
    {
        halo = Layer("Aura carmesí");
        core = Layer("Destello");
        Sprite glow = Resources.Load<Sprite>("N1/UI/LeverHalo");
        halo.sprite = glow;
        core.sprite = glow;
        for (int i = 0; i < silhouette.Length; i++) silhouette[i] = Layer("Contorno");
        Follow(source);
    }

    public IEnumerator Charge()
    {
        for (float elapsed = 0f; elapsed < ChargeDuration; elapsed += Time.deltaTime)
        {
            float t = elapsed / ChargeDuration;
            float pulse = Mathf.SmoothStep(0f, 1f, t);
            Halo(Mathf.Lerp(1.1f, 3.5f, pulse), new Color(1f, .015f, .07f, .55f + .32f * pulse));
            Core(Mathf.Lerp(.65f, 1.8f, pulse), new Color(1f, .18f, .29f, pulse * .90f));
            Rim(.05f + pulse * .18f, new Color(1f, .075f, .14f, .19f + pulse * .32f));
            yield return null;
        }
        Core(2.0f, new Color(1f, .76f, .79f, .96f));
    }

    public IEnumerator Reveal(SpriteRenderer source)
    {
        Follow(source);
        for (float elapsed = 0f; elapsed < RevealDuration; elapsed += Time.deltaTime)
        {
            if (actor) anchor = actor.bounds.center;
            float t = elapsed / RevealDuration;
            float fade = (1f - t) * (1f - t);
            Halo(3.5f + .7f * t, new Color(1f, .035f, .12f, .88f * fade));
            Core(2.0f + .28f * t, new Color(1f, .76f, .79f, .96f * fade));
            Rim(.19f + .14f * t, new Color(1f, .21f, .34f, .67f * fade));
            yield return null;
        }
        halo.enabled = core.enabled = false;
        foreach (var outline in silhouette) outline.enabled = false;
    }

    private void Follow(SpriteRenderer source)
    {
        actor = source;
        if (source)
        {
            extent = Mathf.Max(.65f, source.bounds.size.y);
            halo.sortingLayerID = core.sortingLayerID = source.sortingLayerID;
            halo.sortingOrder = source.sortingOrder + 1;
            core.sortingOrder = source.sortingOrder + 3;
            foreach (var outline in silhouette)
            {
                outline.sortingLayerID = source.sortingLayerID;
                outline.sortingOrder = source.sortingOrder - 1;
                outline.sharedMaterial = source.sharedMaterial;
            }
        }
        else
        {
            extent = .9f;
        }
        anchor = source ? source.bounds.center : transform.position + Vector3.up * .45f;
    }

    private SpriteRenderer Layer(string label)
    {
        var layer = new GameObject(label, typeof(SpriteRenderer));
        layer.transform.SetParent(transform, false);
        return layer.GetComponent<SpriteRenderer>();
    }

    private void Rim(float spread, Color color)
    {
        if (!actor) return;
        for (int i = 0; i < silhouette.Length; i++)
        {
            float angle = i * Mathf.PI * 2f / RimSamples;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (extent * spread);
            SpriteRenderer outline = silhouette[i];
            outline.sprite = actor.sprite;
            outline.flipX = actor.flipX;
            outline.flipY = actor.flipY;
            outline.color = color;
            outline.transform.SetPositionAndRotation(actor.transform.position + offset, actor.transform.rotation);
            outline.transform.localScale = actor.transform.lossyScale;
        }
    }

    private void Halo(float scale, Color color) => PlaceGlow(halo, scale, color);
    private void Core(float scale, Color color) => PlaceGlow(core, scale, color);

    private void PlaceGlow(SpriteRenderer layer, float scale, Color color)
    {
        if (!layer.sprite) return;
        layer.transform.position = anchor;
        layer.transform.localScale = Vector3.one * (extent * scale / layer.sprite.bounds.size.x);
        layer.color = color;
    }
}
