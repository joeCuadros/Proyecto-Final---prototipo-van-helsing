using System.Collections.Generic;
using UnityEngine;

public sealed class Nivel1AmmoPickup : MonoBehaviour
{
    private static readonly (WeaponType Type, Vector2 Offset)[] Supplies =
    {
        (WeaponType.WoodenStake, new Vector2(-3.4f, 3.8f)),
        (WeaponType.SilverBullet, new Vector2(3.7f, 5.2f)),
        (WeaponType.SilverBullet, new Vector2(-6.7f, 9.4f)),
        (WeaponType.WoodenStake, new Vector2(6.2f, 11.5f))
    };

    private PlayerCombat player;
    private PlayerStats stats;
    private WeaponType type;
    private SpriteRenderer icon;
    private SpriteRenderer halo;
    private AudioClip chime;
    private Vector3 restPosition;
    private float phase;
    private bool collected;
    private int obstacleLayer;

    public static void PlaceSupplies(Transform parent, PlayerCombat player, DijkstraGrid2D grid, UIManager ui)
    {
        if (!player || !ui || !grid) return;
        Vector2 origin = player.transform.position;
        var occupied = new List<Vector2> { origin };
        Sprite glow = Resources.Load<Sprite>("N1/UI/LeverHalo");
        AudioClip chime = Resources.Load<AudioClip>("Cinematics/Audio/SFX_Twinkle");

        foreach (var supply in Supplies)
        {
            Sprite sprite = ui.AmmoIcon(supply.Type);
            if (!sprite || !grid.TryFindReachableCell(origin + supply.Offset, occupied, 2.35f, out Vector2 point))
                continue;

            occupied.Add(point);
            var obj = new GameObject(supply.Type == WeaponType.WoodenStake ? "Estaca de madera" : "Bala de plata");
            obj.transform.SetParent(parent, false);
            obj.transform.position = point;
            var pickup = obj.AddComponent<Nivel1AmmoPickup>();
            pickup.Initialize(player, supply.Type, sprite, glow, chime);
        }
    }

    private void Initialize(PlayerCombat combat, WeaponType ammoType, Sprite sprite, Sprite glow, AudioClip sound)
    {
        player = combat;
        stats = combat.GetComponent<PlayerStats>();
        type = ammoType;
        chime = sound;
        obstacleLayer = LayerMask.GetMask("StealthObstacle");
        phase = Mathf.Abs(transform.position.x + transform.position.y) * .8f;
        icon = Layer("Munición", sprite, .70f, 31);
        icon.transform.localPosition = restPosition = Vector3.up * .18f;
        halo = Layer("Brillo", glow, 1.13f, 30);
    }

    private SpriteRenderer Layer(string label, Sprite art, float size, int order)
    {
        var obj = new GameObject(label, typeof(SpriteRenderer));
        obj.transform.SetParent(transform, false);
        var layer = obj.GetComponent<SpriteRenderer>();
        layer.sprite = art;
        layer.sortingOrder = order;
        if (art)
            obj.transform.localScale = Vector3.one * (size / Mathf.Max(art.bounds.size.x, art.bounds.size.y));
        return layer;
    }

    private void Update()
    {
        if (collected || !player || !stats || stats.CurrentHealth <= 0 || Time.timeScale <= 0f) return;

        float pulse = Mathf.Sin(Time.time * 3.8f + phase);
        icon.transform.localPosition = restPosition + Vector3.up * (.095f * pulse);
        halo.color = type == WeaponType.WoodenStake
            ? new Color(1f, .61f, .18f, .64f + .14f * pulse)
            : new Color(.52f, .83f, 1f, .66f + .14f * pulse);

        Vector2 origin = player.transform.position;
        Vector2 destination = transform.position;
        if ((origin - destination).sqrMagnitude > .68f * .68f ||
            Physics2D.Linecast(origin, destination, obstacleLayer).collider) return;

        collected = true;
        player.AddAmmo(type, 1);
        if (AudioManager.Instance) AudioManager.Instance.PlaySFX(chime, .58f);
        Destroy(gameObject);
    }
}
