using UnityEngine;

[RequireComponent(typeof(DraculaController), typeof(SpriteRenderer))]
public sealed class DraculaVisionCone : MonoBehaviour
{
    private const int Slices = 48;
    private static readonly float[] Bands = { .03f, .16f, .40f, .68f, .88f, 1f };
    private static readonly float[] Opacity = { 0f, .28f, .32f, .21f, .08f, 0f };
    private static readonly int Tint = Shader.PropertyToID("_Tint");

    private readonly Vector3[] vertices = new Vector3[Slices * Bands.Length * 2];
    private readonly Color32[] colors = new Color32[Slices * Bands.Length * 2];
    private readonly Vector2[] directions = new Vector2[Slices + 1];
    private readonly float[] distances = new float[Slices + 1];
    private MaterialPropertyBlock properties;
    private DraculaController dracula;
    private MeshRenderer floorRenderer;
    private Material material;
    private Mesh mesh;
    private Vector2 previousOrigin;
    private Vector2 previousFacing;
    private float previousRange;
    private float nextRefresh;
    private Color tint;

    private void Awake()
    {
        dracula = GetComponent<DraculaController>();
        Shader shader = Resources.Load<Shader>("Level3/VisionCone");
        if (!shader) return;

        var floor = new GameObject("Campo de visión", typeof(MeshFilter), typeof(MeshRenderer));
        floor.transform.SetParent(transform, false);
        mesh = new Mesh { name = "Campo de visión de Drácula" };
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        mesh.triangles = BuildTriangles();
        floor.GetComponent<MeshFilter>().sharedMesh = mesh;

        material = new Material(shader);
        properties = new MaterialPropertyBlock();
        floorRenderer = floor.GetComponent<MeshRenderer>();
        floorRenderer.enabled = false;
        floorRenderer.sharedMaterial = material;
        SpriteRenderer body = GetComponent<SpriteRenderer>();
        floorRenderer.sortingLayerID = body.sortingLayerID;
        floorRenderer.sortingOrder = body.sortingOrder - 1;
    }

    private void LateUpdate()
    {
        if (!floorRenderer) return;
        if (!dracula.isActiveAndEnabled)
        {
            floorRenderer.enabled = false;
            return;
        }

        Vector2 origin = transform.position;
        Vector2 facing = dracula.Facing;
        float range = dracula.VisionDistance;
        if (!floorRenderer.enabled || Vector2.Dot(previousFacing, facing) < .99999f || previousRange != range ||
            (origin - previousOrigin).sqrMagnitude > .03f * .03f || Time.time >= nextRefresh)
        {
            Rebuild(origin, facing, range);
        }

        Color current = dracula.CurrentState switch
        {
            DraculaController.DraculaState.Chasing => new Color(.94f, .25f, .3f, .65f),
            DraculaController.DraculaState.Investigating => new Color(.93f, .47f, .30f, .63f),
            DraculaController.DraculaState.Searching => new Color(.79f, .50f, .69f, .62f),
            _ => new Color(.91f, .68f, .38f, .60f)
        };
        if (dracula.IsStunned) current.a = 0f;
        if (!floorRenderer.enabled && current.a == 0f) return;
        tint = Color.Lerp(tint, current, 1f - Mathf.Exp(-13f * Time.deltaTime));
        properties.SetColor(Tint, tint);
        floorRenderer.SetPropertyBlock(properties);

        floorRenderer.enabled = current.a > 0f || tint.a > .008f;
    }

    private void Rebuild(Vector2 origin, Vector2 facing, float range)
    {
        previousOrigin = origin;
        previousFacing = facing;
        previousRange = range;
        nextRefresh = Time.time + .10f;

        for (int i = 0; i <= Slices; i++)
        {
            float degrees = Mathf.Lerp(-.5f, .5f, i / (float)Slices) * dracula.VisionAngle;
            directions[i] = Quaternion.Euler(0f, 0f, degrees) * facing;
            dracula.TryVisionWall(origin, directions[i], range, out distances[i]);
        }

        for (int slice = 0; slice < Slices; slice++)
        {
            // Use the shorter ray for both sides so a corner cannot stretch a wedge through a wall.
            float extent = Mathf.Max(0f, Mathf.Min(distances[slice], distances[slice + 1]) - .025f);
            for (int side = 0; side < 2; side++)
            {
                int ray = slice + side;
                Vector3 direction = transform.InverseTransformVector(directions[ray]);
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min(ray, Slices - ray) / (Slices * .23f));
                for (int band = 0; band < Bands.Length; band++)
                {
                    int index = (slice * 2 + side) * Bands.Length + band;
                    vertices[index] = direction * (extent * Bands[band]);
                    float alpha = Opacity[band] * fade;
                    colors[index] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
        }

        mesh.vertices = vertices;
        mesh.colors32 = colors;
        mesh.RecalculateBounds();
    }

    private static int[] BuildTriangles()
    {
        int[] indices = new int[Slices * (Bands.Length - 1) * 6];
        int index = 0;
        for (int slice = 0; slice < Slices; slice++)
        {
            for (int band = 0; band < Bands.Length - 1; band++)
            {
                int a = slice * 2 * Bands.Length + band;
                int b = a + Bands.Length;
                indices[index++] = a;
                indices[index++] = a + 1;
                indices[index++] = b;
                indices[index++] = b;
                indices[index++] = a + 1;
                indices[index++] = b + 1;
            }
        }
        return indices;
    }

    private void OnDisable()
    {
        if (floorRenderer) floorRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        if (floorRenderer) Destroy(floorRenderer.gameObject);
        if (mesh) Destroy(mesh);
        if (material) Destroy(material);
    }
}
