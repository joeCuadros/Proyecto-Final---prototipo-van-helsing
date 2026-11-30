using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public sealed class Nivel1Rescate : MonoBehaviour
{
    [SerializeField] private AudioClip vampireAttack;
    [SerializeField] private AudioClip monsterDeath;
    private Camera view;
    private float zoom, zoomVelocity, originalZoom;
    private PlayerCombat player;
    private Civilian[] civilians;
    private DijkstraGrid2D grid;
    private readonly SpriteRenderer[] trail = new SpriteRenderer[7];
    private float nextTrailUpdate;
    private int visibleTrail;

    private void Awake()
    {
        gameObject.AddComponent<Nivel1Audio>();
        foreach (var ai in FindObjectsByType<AIBase>(FindObjectsSortMode.None))
        {
            if (ai.gameObject.scene != gameObject.scene) continue;
            if (ai is EnemyVampire)
            {
                if (ai.playerLayer.value == 0) ai.playerLayer = LayerMask.GetMask("Player");
                if (ai.npcLayer.value == 0) ai.npcLayer = LayerMask.GetMask("NPC");
                if (!ai.attackClip) ai.attackClip = vampireAttack;
                if (!ai.deathClip) ai.deathClip = monsterDeath;
            }
            if (ai is Civilian || ai is EnemyVampire || ai is EnemyWerewolf)
                ai.gameObject.AddComponent<Nivel1Actor>();
        }
    }

    private void Start()
    {
        view = Camera.main;
        originalZoom = zoom = view.orthographicSize;
        player = FindFirstObjectByType<PlayerCombat>();
        civilians = FindObjectsByType<Civilian>(FindObjectsSortMode.None);
        Array.Sort(civilians, (a,b) => string.CompareOrdinal(a.name,b.name));
        grid = GetComponent<DijkstraGrid2D>();
        var arrow = Resources.LoadAll<Sprite>("N1/UI/Arrow")[0];
        for (int i = 0; i < trail.Length; i++)
        {
            var go = new GameObject("Camino al refugio " + (i + 1));
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * .78f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = arrow;
            sr.sortingOrder = 1;
            sr.enabled = false;
            trail[i] = sr;
        }
        var hud = UIManager.Instance.modalHUD;
        hud.AddComponent<Nivel1HUD>().Initialize(view, player, civilians, arrow);
    }

    private void LateUpdate()
    {
        if (!player || Time.timeScale <= 0) return;
        if (Mouse.current != null)
        {
            float wheel = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > .001f)
                zoom = Mathf.Clamp(zoom - .65f * Mathf.Sign(wheel), originalZoom * .60f, originalZoom * 1.8f);
        }
        view.orthographicSize = Mathf.SmoothDamp(view.orthographicSize, zoom, ref zoomVelocity, .11f);
        if (Time.time >= nextTrailUpdate)
        {
            nextTrailUpdate = Time.time + .18f;
            UpdateTrail();
        }
        for (int i = 0; i < visibleTrail; i++)
        {
            float distance = Vector2.Distance(player.transform.position, trail[i].transform.position);
            float pulse = Mathf.SmoothStep(0, 1, .5f + .5f * Mathf.Sin(Time.time * 3.4f - i * .8f));
            float alpha = .75f * pulse * (1 - Mathf.InverseLerp(2.8f, 5, distance));
            trail[i].color = new Color(.48f, .96f, .81f, alpha);
        }
    }

    private void OnDestroy() => Nivel1Actor.ReleaseSheets();

    private void UpdateTrail()
    {
        int count = 0;
        Vector2 origin = player.transform.position;
        Vector2 cell = origin;
        float travelled = 0;
        for (int step = 0; grid.IsReady && step < 24 && count < trail.Length; step++)
        {
            if (!grid.TryGetNextWaypoint(cell, out var next)) break;
            Vector2 delta = next - cell;
            if (delta.sqrMagnitude < .0001f || (cell - origin).sqrMagnitude >= 25f) break;
            if (travelled >= .95f)
            {
                var marker = trail[count++];
                marker.transform.position = cell;
                marker.transform.rotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, delta));
                marker.enabled = true;
                travelled = 0;
            }
            travelled += delta.magnitude;
            cell = next;
        }
        for (int i = count; i < visibleTrail; i++) trail[i].enabled = false;
        visibleTrail = count;
    }
}
