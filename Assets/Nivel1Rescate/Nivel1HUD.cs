using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[DefaultExecutionOrder(200)]
public sealed class Nivel1HUD : MonoBehaviour
{
    private RectTransform hud;
    private Camera view;
    private PlayerCombat player;
    private PlayerCarryCivilian carry;
    private PlayerInteract interaction;
    private CastleLever[] levers;
    private Level2EscapeObjective towerObjective;
    private CastleLeverManager escapeObjective;
    private int chapter = 1;
    private Civilian[] civilians;
    private AIBase[] actors;
    private Nivel1Actor[] civilVisuals;
    private Image arrow;
    private readonly HashSet<Civilian> attacked = new();
    private readonly Image[] panels = new Image[5];
    private readonly Outline[] borders = new Outline[5];
    private readonly InputAction[] actions = new InputAction[5];
    private Nivel1SprintButton sprintButton;
    private InputAction pointerAttack;
    private static readonly Color pressedColor = new(.68f, .56f, .55f, 1f);
    private Image attackIcon;
    private TextMeshProUGUI attackLabel;
    private Sprite[] weaponIcons;
    private static readonly string[] names = { "Usar daga", "Lanzar estaca", "Disparar bala", "Lanzar frasco" };
    private int lastWeapon = -1;
    private bool wasCarrying;

    public void Initialize(Camera camera, PlayerCombat combat, Civilian[] targets, AIBase[] sceneActors, Sprite arrowSprite, int level = 1)
    {
        view = camera;
        player = combat;
        chapter = level;
        interaction = combat.GetComponent<PlayerInteract>();
        if (chapter == 2) towerObjective = FindFirstObjectByType<Level2EscapeObjective>();
        if (chapter == 3)
        {
            levers = FindObjectsByType<CastleLever>(FindObjectsSortMode.None);
            escapeObjective = FindFirstObjectByType<CastleLeverManager>();
        }
        carry = combat.GetComponent<PlayerCarryCivilian>();
        civilians = targets;
        hud = (RectTransform)transform;
        actors = sceneActors;
        civilVisuals = System.Array.ConvertAll(targets, c => c.GetComponent<Nivel1Actor>());
        string arrowName = chapter switch
        {
            2 => "Objetivo de la torre",
            3 => "Salida del castillo",
            _ => "Civil prioritario"
        };
        arrow = Picture(arrowName, hud, arrowSprite);
        arrow.rectTransform.sizeDelta = Vector2.one * (chapter == 3 ? 42f : 34f);
        if (chapter == 3)
        {
            var outline = arrow.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.02f, .10f, .035f, .9f);
            outline.effectDistance = new Vector2(2f, -2f);
        }
        arrow.enabled = false;
        var input = combat.GetComponent<PlayerInput>().actions;
        actions[0] = input.FindAction("Player/Attack", true);
        pointerAttack = input.FindAction("Player/PointerAttack", true);
        actions[1] = input.FindAction("Player/Interact", true);
        actions[2] = input.FindAction("Player/Sprint", true);
        var ui = UIManager.Instance;
        attackLabel = Card(0, chapter == 3 ? "HolyWater" : "Attack", chapter == 3 ? "MANTÉN CLIC" : "CLIC / ESPACIO",
            chapter == 2 ? "Espada de plata" : chapter == 3 ? "Espacio · rápido" : "Atacar", out attackIcon);
        if (chapter != 2)
            Card(1, chapter == 3 ? "Lever" : "Rescue", "E",
                chapter == 3 ? "Mover palanca" : "Reclutar / cargar", out _);
        Card(2, "Sprint", "SHIFT", "Correr", out _, chapter == 2 ? 1 : 2);
        if (chapter != 1)
        {
            actions[3] = input.FindAction("Player/Move", true);
            actions[4] = input.FindAction("Player/Pause", true);
            Card(3, "Move", "WASD / ↑↓←→", "Moverse", out _, chapter == 2 ? 2 : 3);
            Card(4, "Pause", "P / ESC", "Pausa", out _, chapter == 2 ? 3 : 4);
        }
        if (chapter == 1)
            weaponIcons = new[] { attackIcon.sprite, SlotIcon(ui.armor2), SlotIcon(ui.armor3), SlotIcon(ui.armor4) };
    }

    private static Sprite SlotIcon(Transform slot) => slot.Find("image").GetComponent<Image>().sprite;

    private TextMeshProUGUI Card(int index, string art, string key, string action, out Image icon, int column = -1)
    {
        var panel = Picture(key, hud, null);
        VHGothicHUD.ApplyFrame(panel);
        var border = panel.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(.36f, 1f, .87f, 1f);
        border.effectDistance = new Vector2(2, -2);
        border.enabled = false;
        panels[index] = panel;
        borders[index] = border;
        if (art == "Sprint")
        {
            panel.raycastTarget = true;
            sprintButton = panel.gameObject.AddComponent<Nivel1SprintButton>();
            sprintButton.Initialize(player.GetComponent<PlayerMovement>(), panel.rectTransform);
        }
        var rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(24 + (column < 0 ? index : column) * 207, 22);
        rect.sizeDelta = new Vector2(200, 72);
        Sprite artSprite = art == "HolyWater" ? SlotIcon(UIManager.Instance.armor4) : Resources.Load<Sprite>("N1/UI/" + art);
        if (!artSprite && art != "HolyWater")
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>("N1/UI/" + art);
            if (sprites.Length > 0) artSprite = sprites[0];
        }
        icon = Picture(art, rect, artSprite);
        icon.preserveAspect = true;
        Place(icon.rectTransform, 8, 8, 56, 56);
        var keyText = Label(rect, key, 19, VHGothicHUD.Gold, 37);
        keyText.fontStyle = FontStyles.Bold;
        return Label(rect, action, 18, VHGothicHUD.Ivory, 10);
    }

    private static Image Picture(string name, Transform parent, Sprite sprite)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        var image = obj.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI Label(RectTransform parent, string value, int size, Color color, float y)
    {
        var obj = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        Place(text.rectTransform, 71, y, 127, 25);
        return text;
    }

    private static void Place(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(x,y);
        rect.sizeDelta = new Vector2(w,h);
    }

    private Vector2 OnHUD(Vector3 world)
    {
        Vector3 vp = view.WorldToViewportPoint(world);
        return Vector2.Scale(new Vector2(vp.x-.5f, vp.y-.5f), hud.rect.size);
    }

    private void LateUpdate()
    {
        if (!player) return;
        bool carrying = carry && carry.IsCarrying;
        int weapon = (int)player.currentWeapon;
        if (chapter == 1 && (lastWeapon != weapon || wasCarrying != carrying))
        {
            attackIcon.sprite = weaponIcons[weapon];
            attackIcon.color = carrying ? Color.gray : Color.white;
            attackLabel.text = carrying ? "Manos ocupadas" : names[weapon];
            wasCarrying = carrying;
            lastWeapon = weapon;
        }

        bool leverNearby = chapter == 3 && interaction && interaction.FindAvailableLever(levers);
        for (int i = 0; i < borders.Length; i++)
        {
            if (!borders[i]) continue;
            bool pressed = i == 3 ? actions[i].ReadValue<Vector2>().sqrMagnitude > .001f : actions[i].IsPressed();
            if (i == 0) pressed |= pointerAttack.IsPressed() && !sprintButton.ContainsMouse();
            if (i == 2) pressed |= sprintButton.Held;
            var border = borders[i];
            float pulse = i == 1 && leverNearby ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;
            border.enabled = pressed || pulse > 0f;
            border.effectColor = new Color(.36f, 1f, .87f, pressed ? 1f : .24f + pulse * .68f);
            panels[i].color = pressed ? pressedColor :
                Color.Lerp(VHGothicHUD.FrameNormal, new Color(.75f, 1f, .88f), pulse * .78f);
        }
        if (chapter == 1) UpdateArrow();
        if (chapter == 2) UpdateTowerArrow();
        if (chapter == 3)
            PointArrow(escapeObjective ? escapeObjective.OpenExit : null, new Color(.38f, 1f, .48f));
    }

    private void UpdateArrow()
    {
        attacked.Clear();
        foreach (var enemy in actors)
        {
            if (!enemy || !enemy.isActiveAndEnabled || enemy is Civilian ||
                enemy.CurrentTarget is not Civilian target || target.IsSaltProtected) continue;
            if (enemy.currentState != AIBase.EnemyState.Arrive && enemy.currentState != AIBase.EnemyState.Attack) continue;
            float range = enemy.attackRange + .5f;
            if (((Vector2)(enemy.transform.position - target.transform.position)).sqrMagnitude <= range * range)
                attacked.Add(target);
        }

        Civilian nearest = null;
        bool urgent = false;
        float bestDistance = float.PositiveInfinity;
        for (int i = 0; i < civilians.Length; i++)
        {
            var civil = civilians[i];
            if (!civil || !civil.isActiveAndEnabled || civil.CurrentHealth <= 0 ||
                civil.currentState == AIBase.EnemyState.Die || civil.EscapeMode == Civilian.CivilEscapeMode.Rescued) continue;
            bool underAttack = attacked.Contains(civil) || (civilVisuals[i] && civilVisuals[i].ShowingCivilHit && !civil.IsSaltProtected);
            if (!underAttack && civil.EscapeMode == Civilian.CivilEscapeMode.Independent && !civil.isUnconscious) continue;
            float distance = ((Vector2)(civil.transform.position - player.transform.position)).sqrMagnitude;
            if (urgent && !underAttack || urgent == underAttack && distance >= bestDistance) continue;
            nearest = civil;
            urgent = underAttack;
            bestDistance = distance;
        }

        PointArrow(nearest ? nearest.transform : null,
            urgent ? new Color(1f, .12f, .12f) : new Color(1f, .90f, .68f));
    }

    private void UpdateTowerArrow()
    {
        var paper = towerObjective ? towerObjective.Paper : null;
        if (paper && paper.isActiveAndEnabled && !paper.Collected)
        {
            PointArrow(paper.transform, new Color(1f, .82f, .27f));
            return;
        }

        AIBase nearest = null;
        float best = float.PositiveInfinity;
        foreach (var actor in actors)
        {
            if (!actor || actor is not EnemyWerewolf || !actor.isActiveAndEnabled || actor.CurrentHealth <= 0) continue;
            float distance = ((Vector2)(actor.transform.position - player.transform.position)).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            nearest = actor;
        }
        PointArrow(nearest ? nearest.transform : null, new Color(1f, .90f, .68f));
    }

    private void PointArrow(Transform target, Color tint)
    {
        arrow.enabled = target && view;
        if (!arrow.enabled) return;
        Vector2 center = OnHUD(player.transform.position);
        Vector2 offset = OnHUD(target.position) - center;
        Vector2 dir = offset.sqrMagnitude > .001f ? offset.normalized : Vector2.up;
        arrow.rectTransform.anchoredPosition = center + dir * Mathf.Min(65f, offset.magnitude * .65f);
        arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, dir));
        arrow.color = tint;
    }
}
