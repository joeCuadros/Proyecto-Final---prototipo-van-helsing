using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public sealed class Nivel1Rescate : MonoBehaviour
{
    [SerializeField] private AudioClip vampireAttack;
    [SerializeField] private AudioClip monsterDeath;
    private VHVampireConversionSettings conversion;
    private Camera view;
    private float zoom, zoomVelocity, originalZoom;
    private PlayerCombat player;
    private Civilian[] civilians;

    private void Awake()
    {
        gameObject.AddComponent<Nivel1Audio>();
        conversion = Resources.Load<VHVampireConversionSettings>("N1/VampireConversion");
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
            if (ai is Civilian civil)
            {
                if (conversion && conversion.Vampire) civil.SetConversionScene(this);
                ai.gameObject.AddComponent<Nivel1Actor>();
            }
        }
    }

    private void Start()
    {
        view = Camera.main;
        originalZoom = zoom = view.orthographicSize;
        player = FindFirstObjectByType<PlayerCombat>();
        civilians = FindObjectsByType<Civilian>(FindObjectsSortMode.None);
        Array.Sort(civilians, (a,b) => string.CompareOrdinal(a.name,b.name));
        GetComponent<Nivel1Audio>().SetCivilians(civilians, player ? player.transform : null);
        var arrow = Resources.LoadAll<Sprite>("N1/UI/Arrow")[0];
        var hud = UIManager.Instance.modalHUD;
        hud.AddComponent<Nivel1HUD>().Initialize(view, player, civilians, FindObjectsByType<AIBase>(FindObjectsSortMode.None), arrow);
        Nivel1AmmoPickup.PlaceSupplies(transform, player, GetComponent<DijkstraGrid2D>(), UIManager.Instance);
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

    public bool TryConvert(Civilian civil)
    {
        if (!conversion || !conversion.Vampire || !isActiveAndEnabled) return false;
        StartCoroutine(ConvertCivil(civil));
        return true;
    }

    private IEnumerator ConvertCivil(Civilian civil)
    {
        var source = civil.GetComponent<SpriteRenderer>();
        var effects = new GameObject("Transformación vampírica");
        effects.transform.SetParent(transform, false);
        Vector3 position = civil.transform.position;
        effects.transform.position = position;
        var aura = effects.AddComponent<VHVampireAura>();
        aura.Prepare(source);

        AudioClip conversionSound = conversion.Sound;
        if (conversionSound)
        {
            var audio = effects.AddComponent<AudioSource>();
            audio.PlayOneShot(conversionSound, .32f);
        }

        yield return aura.Charge();
        if (!civil)
        {
            Destroy(effects);
            yield break;
        }
        civil.gameObject.SetActive(false);
        var vampire = Instantiate(conversion.Vampire, position, Quaternion.identity);
        vampire.playerLayer = LayerMask.GetMask("Player");
        vampire.npcLayer = LayerMask.GetMask("NPC");
        vampire.targetPriority = AIBase.TargetPriority.Player;
        vampire.attackClip = vampireAttack;
        vampire.deathClip = monsterDeath;
        Destroy(civil.gameObject);

        // Give the vampire's existing animator its initial frame before copying the silhouette.
        yield return null;
        if (vampire)
        {
            var body = vampire.transform.Find("Cuerpo");
            yield return aura.Reveal(body ? body.GetComponent<SpriteRenderer>() : vampire.GetComponent<SpriteRenderer>());
        }
        Destroy(effects, conversionSound ? conversionSound.length : 0f);
    }

    private void OnDestroy() => Nivel1Actor.ReleaseSheets();
}
