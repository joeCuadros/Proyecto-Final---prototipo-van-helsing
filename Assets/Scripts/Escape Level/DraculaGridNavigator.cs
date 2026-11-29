
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Navegacion en cuadricula para Dracula del Nivel 3.
/// Construye celdas transitables sobre el SpriteRenderer
/// del mapa. No modifica el Dijkstra de los civiles.
/// </summary>
public class DraculaGridNavigator : MonoBehaviour
{
    [Header("Escenario")]
    [SerializeField] private SpriteRenderer mapSprite;
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField, Min(0.2f)] private float cellSize = 0.55f;
    [SerializeField, Range(0.05f, 0.6f)]
    private float bodyRadius = 0.22f;
    [SerializeField, Min(0.15f)]
    private float repathInterval = 0.45f;
    [SerializeField] private bool drawGridBounds = true;

    private Vector2 origin;
    private int width;
    private int height;

    private bool[] blocked;
    private int[] previous;
    private bool[] visited;
    private int[] queue;

    private readonly List<int> path = new List<int>();

    private float nextRepathTime;
    private int cachedStart = -1;
    private int cachedGoal = -1;
    private bool ready;

    private static readonly Vector2Int[] Dirs =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    public bool IsReady => ready;

    private void Awake()
    {
        BuildGrid();
    }

    public void BuildGrid()
    {
        ready = false;

        if (mapSprite == null)
        {
            Debug.LogError(
                "DraculaGridNavigator: asigna " +
                "CastleBackground en Map Sprite."
            );
            return;
        }

        Bounds bounds = mapSprite.bounds;

        origin = new Vector2(
            bounds.min.x,
            bounds.min.y
        );

        width = Mathf.CeilToInt(
            bounds.size.x / cellSize
        );

        height = Mathf.CeilToInt(
            bounds.size.y / cellSize
        );

        long count = (long)width * height;

        if (count <= 0 || count > 120000)
        {
            Debug.LogError(
                "DraculaGridNavigator: demasiadas celdas (" +
                count + "). Aumenta Cell Size."
            );
            return;
        }

        blocked = new bool[(int)count];
        previous = new int[(int)count];
        visited = new bool[(int)count];
        queue = new int[(int)count];

        Physics2D.SyncTransforms();

        for (int i = 0; i < blocked.Length; i++)
        {
            Vector2 p = CellCenter(i);

            blocked[i] = Physics2D.OverlapCircle(
                p,
                bodyRadius,
                obstacleLayer
            ) != null;
        }

        path.Clear();

        cachedStart = -1;
        cachedGoal = -1;

        ready = true;

        Debug.Log(
            "DraculaGridNavigator: mapa creado " +
            width + "x" + height
        );
    }

    private Vector2 CellCenter(int i)
    {
        return origin + new Vector2(
            ((i % width) + 0.5f) * cellSize,
            ((i / width) + 0.5f) * cellSize
        );
    }

    private int ToIndex(Vector2 p)
    {
        int x = Mathf.FloorToInt(
            (p.x - origin.x) / cellSize
        );

        int y = Mathf.FloorToInt(
            (p.y - origin.y) / cellSize
        );

        if (x < 0 || y < 0 ||
            x >= width || y >= height)
        {
            return -1;
        }

        return y * width + x;
    }

    private int NearestFreeCell(
        Vector2 position,
        int maxRadius = 4
    )
    {
        int index = ToIndex(position);

        if (index == -1)
            return -1;

        if (!blocked[index])
            return index;

        int cx = index % width;
        int cy = index / width;

        int best = -1;
        float bestDist = float.PositiveInfinity;

        for (int dy = -maxRadius; dy <= maxRadius; dy++)
        {
            for (int dx = -maxRadius; dx <= maxRadius; dx++)
            {
                int x = cx + dx;
                int y = cy + dy;

                if (x < 0 || x >= width ||
                    y < 0 || y >= height)
                {
                    continue;
                }

                int test = y * width + x;

                if (blocked[test])
                    continue;

                float d = (
                    CellCenter(test) - position
                ).sqrMagnitude;

                if (d < bestDist)
                {
                    bestDist = d;
                    best = test;
                }
            }
        }

        return best;
    }

    private bool Recalculate(int start, int goal)
    {
        cachedStart = start;
        cachedGoal = goal;

        nextRepathTime = Time.time + repathInterval;

        path.Clear();

        System.Array.Fill(visited, false);
        System.Array.Fill(previous, -1);

        int head = 0;
        int tail = 0;

        visited[start] = true;
        queue[tail++] = start;

        bool found = false;

        while (head < tail)
        {
            int here = queue[head++];

            if (here == goal)
            {
                found = true;
                break;
            }

            int x = here % width;
            int y = here / width;

            foreach (Vector2Int d in Dirs)
            {
                int nx = x + d.x;
                int ny = y + d.y;

                if (nx < 0 || ny < 0 ||
                    nx >= width || ny >= height)
                {
                    continue;
                }

                int next = ny * width + nx;

                if (blocked[next] || visited[next])
                    continue;

                visited[next] = true;
                previous[next] = here;

                queue[tail++] = next;
            }
        }

        if (!found)
            return false;

        int at = goal;

        while (at != -1)
        {
            path.Add(at);

            if (at == start)
                break;

            at = previous[at];
        }

        path.Reverse();

        return true;
    }

    public bool TryGetWaypoint(
        Vector2 from,
        Vector2 destination,
        out Vector2 waypoint
    )
    {
        waypoint = from;

        if (!ready)
            return false;

        int start = NearestFreeCell(from);
        int goal = NearestFreeCell(destination);

        if (start == -1 || goal == -1)
            return false;

        if (start != cachedStart ||
            goal != cachedGoal ||
            Time.time >= nextRepathTime ||
            path.Count == 0)
        {
            if (!Recalculate(start, goal))
                return false;
        }

        if (path.Count <= 1)
        {
            Vector2 delta = destination - from;

            if (delta.sqrMagnitude < 0.001f)
            {
                waypoint = destination;
                return true;
            }

            if (Physics2D.CircleCast(
                from,
                bodyRadius,
                delta.normalized,
                delta.magnitude,
                obstacleLayer
            ).collider == null)
            {
                waypoint = destination;
                return true;
            }

            waypoint = CellCenter(goal);
            return true;
        }

        waypoint = CellCenter(path[1]);

        return true;
    }

    public bool TryRandomFreePoint(out Vector2 point)
    {
        point = transform.position;

        if (!ready)
            return false;

        for (int attempt = 0; attempt < 40; attempt++)
        {
            int i = Random.Range(0, blocked.Length);

            if (blocked[i])
                continue;

            point = CellCenter(i);
            return true;
        }

        return false;
    }

    public bool IsReachable(
        Vector2 from,
        Vector2 destination
    )
    {
        if (!ready)
            return false;

        int start = NearestFreeCell(from);
        int goal = NearestFreeCell(destination);

        if (start == -1 || goal == -1)
            return false;

        return Recalculate(start, goal);
    }


    private void OnDrawGizmosSelected()
    {
        if (!drawGridBounds || mapSprite == null)
            return;

        // Limites del mapa
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(
            mapSprite.bounds.center,
            mapSprite.bounds.size
        );

        // La cuadricula solo existe durante Play.
        if (!Application.isPlaying || !ready)
            return;

        // Dibujar un maximo de 8000 celdas
        // para no sobrecargar la ventana Scene.
        int total = width * height;
        int stride = Mathf.Max(
            1,
            Mathf.CeilToInt(total / 8000f)
        );

        for (int i = 0; i < total; i += stride)
        {
            Vector2 center = CellCenter(i);

            if (blocked[i])
            {
                // Rojo: obstaculo
                Gizmos.color = new Color(
                    1f, 0.2f, 0.2f, 0.45f
                );
            }
            else
            {
                // Verde: transitable
                Gizmos.color = new Color(
                    0.2f, 1f, 0.3f, 0.18f
                );
            }

            Gizmos.DrawCube(
                new Vector3(center.x, center.y, 0f),
                new Vector3(
                    cellSize * 0.8f,
                    cellSize * 0.8f,
                    0.01f
                )
            );
        }

        // Mostrar la ultima ruta calculada.
        if (path.Count > 1)
        {
            Gizmos.color = Color.yellow;

            for (int i = 0; i < path.Count - 1; i++)
            {
                Gizmos.DrawLine(
                    CellCenter(path[i]),
                    CellCenter(path[i + 1])
                );
            }
        }
    }

}
