using UnityEngine;

public sealed class PlayerAimGuide : MonoBehaviour
{
    private const float FirstDash = .55f;
    private const float Spacing = .34f;
    private readonly SpriteRenderer[] dashes = new SpriteRenderer[24];
    private SpriteRenderer upperArrow, lowerArrow;
    private Sprite pixel;
    private readonly RaycastHit2D[] wallHit = new RaycastHit2D[1];

    private void Awake()
    {
        var texture = Texture2D.whiteTexture;
        pixel = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(.5f, .5f), texture.width);
        for (int i = 0; i < dashes.Length; i++)
            dashes[i] = CreateMark("Trazo de mira");
        upperArrow = CreateMark("Punta superior");
        lowerArrow = CreateMark("Punta inferior");
        Hide();
    }

    private SpriteRenderer CreateMark(string markName)
    {
        var mark = new GameObject(markName, typeof(SpriteRenderer));
        mark.transform.SetParent(transform);
        var renderer = mark.GetComponent<SpriteRenderer>();
        renderer.sprite = pixel;
        renderer.color = new Color(.03f, 1f, .97f);
        renderer.sortingOrder = 80;
        return renderer;
    }

    public void Show(Vector2 direction, float range, LayerMask obstacles, Color color)
    {
        Vector3 origin = transform.position;
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(obstacles);
        if (Physics2D.Raycast(origin, direction, filter, wallHit, range) > 0)
            range = wallHit[0].distance;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float dashEnd = range - .32f;
        for (int i = 0; i < dashes.Length; i++)
        {
            float distance = FirstDash + i * Spacing;
            dashes[i].enabled = distance < dashEnd;
            if (dashes[i].enabled)
            {
                dashes[i].color = color;
                Place(dashes[i], origin + (Vector3)(direction * distance), angle, .18f, .045f);
            }
        }

        upperArrow.enabled = lowerArrow.enabled = range > FirstDash;
        if (!upperArrow.enabled) return;
        upperArrow.color = lowerArrow.color = color;
        Vector3 tip = origin + (Vector3)(direction * range);
        PlaceArrowArm(upperArrow, tip, angle + 35f);
        PlaceArrowArm(lowerArrow, tip, angle - 35f);
    }

    private void PlaceArrowArm(SpriteRenderer arm, Vector3 tip, float angle)
    {
        var orientation = Quaternion.Euler(0f, 0f, angle);
        Place(arm, tip - orientation * Vector3.right * .14f, angle, .28f, .06f);
    }

    private void Place(SpriteRenderer mark, Vector3 position, float angle, float length, float width)
    {
        var markTransform = mark.transform;
        markTransform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        Vector3 parentScale = transform.lossyScale;
        markTransform.localScale = new Vector3(length / parentScale.x, width / parentScale.y, 1f);
    }

    public void Hide()
    {
        foreach (var dash in dashes) dash.enabled = false;
        upperArrow.enabled = lowerArrow.enabled = false;
    }

    private void OnDestroy() => Destroy(pixel);
}
