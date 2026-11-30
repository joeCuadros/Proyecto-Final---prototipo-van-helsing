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
    private Civilian[] civilians;
    private AIBase[] actors;
    private Nivel1Actor[] civilVisuals;
    private Image arrow;
    private readonly HashSet<Civilian> attacked = new();
    private readonly Image[] panels = new Image[3];
    private readonly Outline[] borders = new Outline[3];
    private readonly InputAction[] actions = new InputAction[3];
    private Nivel1SprintButton sprintButton;
    private InputAction pointerAttack;
    private static readonly Color panelColor = new(.09f, .075f, .10f, .92f);
    private static readonly Color pressedColor = new(.025f, .02f, .035f, 1f);
    private Image attackIcon;
    private TextMeshProUGUI attackLabel;
    private Sprite[] weaponIcons;
    private static readonly string[] names = { "Usar daga", "Lanzar estaca", "Disparar bala", "Lanzar frasco" };
    private int lastWeapon = -1;
    private bool wasCarrying;

    public void Initialize(Camera camera, PlayerCombat combat, Civilian[] targets, AIBase[] sceneActors, Sprite arrowSprite)
    {
        view = camera;
        player = combat;
        carry = combat.GetComponent<PlayerCarryCivilian>();
        civilians = targets;
        hud = (RectTransform)transform;
        actors = sceneActors;
        civilVisuals = System.Array.ConvertAll(targets, c => c.GetComponent<Nivel1Actor>());
        arrow = Picture("Civil prioritario", hud, arrowSprite);
        arrow.rectTransform.sizeDelta = new Vector2(34, 34);
        arrow.enabled = false;
        var input = combat.GetComponent<PlayerInput>().actions;
        actions[0] = input.FindAction("Player/Attack", true);
        pointerAttack = input.FindAction("Player/PointerAttack", true);
        actions[1] = input.FindAction("Player/Interact", true);
        actions[2] = input.FindAction("Player/Sprint", true);
        attackLabel = Card(0, "Attack", "CLIC IZQ.", "Atacar", out attackIcon);
        Card(1, "Rescue", "E", "Reclutar / cargar", out _);
        Card(2, "Sprint", "SHIFT", "Correr", out _);
        var ui = UIManager.Instance;
        weaponIcons = new[] { attackIcon.sprite, SlotIcon(ui.armor2), SlotIcon(ui.armor3), SlotIcon(ui.armor4) };
    }

    private static Sprite SlotIcon(Transform slot) => slot.Find("image").GetComponent<Image>().sprite;

    private TextMeshProUGUI Card(int index, string art, string key, string action, out Image icon)
    {
        var panel = Picture(key, hud, null);
        panel.color = panelColor;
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
        rect.anchoredPosition = new Vector2(24 + index * 207, 22);
        rect.sizeDelta = new Vector2(200, 72);
        icon = Picture(art, rect, Resources.LoadAll<Sprite>("N1/UI/" + art)[0]);
        icon.preserveAspect = true;
        Place(icon.rectTransform, 8, 8, 56, 56);
        var keyText = Label(rect, key, 18, new Color(1,.79f,.48f), 37);
        keyText.fontStyle = FontStyles.Bold;
        return Label(rect, action, 17, Color.white, 10);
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
        if (lastWeapon != weapon || wasCarrying != carrying)
        {
            attackIcon.sprite = weaponIcons[weapon];
            attackIcon.color = carrying ? Color.gray : Color.white;
            attackLabel.text = carrying ? "Manos ocupadas" : names[weapon];
            wasCarrying = carrying;
            lastWeapon = weapon;
        }

        for (int i = 0; i < borders.Length; i++)
        {
            bool pressed = actions[i].IsPressed();
            if (i == 0) pressed |= pointerAttack.IsPressed() && !sprintButton.ContainsMouse();
            if (i == 2) pressed |= sprintButton.Held;
            var border = borders[i];
            if (pressed == border.enabled) continue;
            border.enabled = pressed;
            panels[i].color = pressed ? pressedColor : panelColor;
        }
        UpdateArrow();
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

        arrow.enabled = nearest != null;
        if (!nearest) return;
        Vector2 center = OnHUD(player.transform.position);
        Vector2 offset = OnHUD(nearest.transform.position) - center;
        Vector2 dir = offset.sqrMagnitude > .001f ? offset.normalized : Vector2.up;
        arrow.rectTransform.anchoredPosition = center + dir * Mathf.Min(65f, offset.magnitude * .65f);
        arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, dir));
        arrow.color = urgent ? new Color(1f, .12f, .12f) : new Color(1f, .90f, .68f);
    }
}
