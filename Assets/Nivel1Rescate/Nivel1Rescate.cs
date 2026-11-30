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
    [SerializeField] private RuntimeAnimatorController playerController;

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
        player.gameObject.AddComponent<Nivel1PlayerVisual>().Initialize(playerController);
        var arrow = Resources.LoadAll<Sprite>("N1/UI/Arrow")[0];
        var hud = UIManager.Instance.modalHUD;
        hud.AddComponent<Nivel1HUD>().Initialize(view, player, civilians, FindObjectsByType<AIBase>(FindObjectsSortMode.None), arrow);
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
    }

    private void OnDestroy() => Nivel1Actor.ReleaseSheets();
}
