using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
public sealed class Nivel1HUD : MonoBehaviour
{
    private RectTransform hud;
    private Camera view;
    private PlayerCombat player;
    private PlayerCarryCivilian carry;
    private Civilian[] civilians;
    private Image[] arrows;
    private Vector2[] used;
    private Image attackIcon;
    private TextMeshProUGUI attackLabel;
    private Sprite[] weaponIcons;
    private static readonly string[] names = { "Usar daga", "Lanzar estaca", "Disparar bala", "Lanzar frasco" };
    private int lastWeapon = -1;
    private bool wasCarrying;

    public void Initialize(Camera camera, PlayerCombat combat, Civilian[] targets, Sprite arrow)
    {
        view = camera;
        player = combat;
        carry = combat.GetComponent<PlayerCarryCivilian>();
        civilians = targets;
        hud = (RectTransform)transform;
        used = new Vector2[targets.Length];
        arrows = new Image[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            var image = Picture("Guía " + targets[i].name, hud, arrow);
            image.rectTransform.sizeDelta = new Vector2(34, 34);
            image.rectTransform.SetAsFirstSibling();
            arrows[i] = image;
        }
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
        panel.color = new Color(.075f,.063f,.08f,.88f);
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

        Vector2 center = OnHUD(player.transform.position);
        int count = 0;
        for (int i = 0; i < civilians.Length; i++)
        {
            var civil = civilians[i];
            var image = arrows[i];
            bool needsHelp = civil && civil.isActiveAndEnabled && civil.currentState != AIBase.EnemyState.Die &&
                (!civil.HasReceivedHelp || civil.IsSaltProtected || civil.isUnconscious);
            image.enabled = needsHelp;
            if (!needsHelp) continue;
            Vector2 target = OnHUD(civil.transform.position);
            Vector2 dir = (target - center).normalized;
            if (dir.sqrMagnitude < .01f) dir = Vector2.up;
            Vector2 position = FreePosition(center, dir, count);
            used[count++] = position;
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, target - position));
            image.color = civil.isUnconscious ? new Color(1,.59f,.45f) : new Color(1,.90f,.68f,.96f);
        }
    }

    // Spread crowded bearings around the player. Every arrow still looks at its own civilian.
    private Vector2 FreePosition(Vector2 center, Vector2 dir, int count)
    {
        for (int i = 0; i < 36; i++)
        {
            float offset = ((i + 1) / 2) * 15f * (i % 2 == 0 ? -1 : 1);
            Vector2 ray = Quaternion.Euler(0,0,offset) * (Vector3)dir;
            Vector2 point = center + ray * (i < 13 ? 92 : 132);
            bool free = true;
            for (int j = 0; j < count; j++)
                if ((point - used[j]).sqrMagnitude < 34 * 34) { free = false; break; }
            if (free) return point;
        }
        return center + dir * 166;
    }
}
