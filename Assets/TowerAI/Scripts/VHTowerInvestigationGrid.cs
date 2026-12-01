using System.Collections.Generic;
using UnityEngine;

// Opt-in only: add one instance to Nivel 2. No dependency on civilian Dijkstra.
[DisallowMultipleComponent]
public sealed class VHTowerInvestigationGrid : MonoBehaviour
{
    [SerializeField] private SpriteRenderer mapSprite;
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField, Min(.1f)] private float cellSize = .35f;
    [SerializeField, Min(.05f)] private float bodyRadius = .22f;
    [SerializeField, Min(0f)] private float wallClearance = .035f;
    [SerializeField] private bool fitEnemyColliders = true;
    [SerializeField, Min(.1f)] private float alertRadius = 6f;
    [SerializeField, Min(.1f)] private float investigationSeconds = 2f;
    [SerializeField, Min(1f)] private float travelTimeout = 22f;
    [SerializeField, Min(.1f)] private float investigationSpeed = 2f;
    [SerializeField] private bool showGrid = true;

    [Header("Hunter Assassin - Alerta y espada")]
    [SerializeField, Min(1f)] private float sightRadius = 6.5f;
    [SerializeField, Min(1f)] private float allyAlertRadius = 8f;
    [SerializeField, Min(.25f)] private float sightBroadcastInterval = 1f;
    [SerializeField, Min(.1f)] private float swordRange = 1.8f;
    [SerializeField, Range(10f, 180f)] private float swordAngle = 120f;
    [SerializeField, Min(.1f)] private float swordCooldown = .85f;
    [SerializeField] private bool logRoutes = true;

    private static VHTowerInvestigationGrid active;
    private readonly Dictionary<AIBase, float> nextBroadcast = new Dictionary<AIBase, float>();
    private readonly Dictionary<AIBase, Vector2> lastSeen = new Dictionary<AIBase, Vector2>();
    private Field sightField;
    private Vector2 sightFieldPoint;
    private Vector2 lastSpotter;
    private bool hasSpotter;
    private Vector2 origin, upper;
    private int width, height;
    private float radius;
    private bool ready;
    private bool[] blocked;
    private byte[] edges;
    private static readonly Vector2Int[] Dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
    private sealed class Field { public int goal; public int[] distance; public int[] next; }
    private sealed class Task { public Field field; public Vector2 reportedPoint; public float deadline; public float wait; public int waypoint = -1; }
    private readonly Dictionary<AIBase, Task> tasks = new Dictionary<AIBase, Task>();
    private Vector2 lastDeath;
    private bool hasDeath;
    private Field lastField;

    private void Awake()
    {
        if (gameObject.scene.name != "Nivel 2") { enabled = false; return; }
        if (active && active != this) { Debug.LogError("[Tower Dijkstra] Solo puede haber un grid."); enabled = false; return; }
        active = this;
    }
    private void Start() { BuildGrid(); }
    private void OnDestroy() { if (active == this) active = null; }

    [ContextMenu("Rebuild navigation grid")]
    public void BuildGrid()
    {
        ready = false; tasks.Clear(); nextBroadcast.Clear(); lastSeen.Clear(); lastField = null; sightField = null; hasDeath = false; hasSpotter = false;
        if (!Application.isPlaying || !isActiveAndEnabled || active != this) return;
        if (!mapSprite || cellSize <= 0f) { Debug.LogError("[Tower Dijkstra] Asigna Map Sprite."); return; }
        if (obstacleLayer.value == 0) obstacleLayer = LayerMask.GetMask("StealthObstacle");
        if (obstacleLayer.value == 0) { Debug.LogError("[Tower Dijkstra] Asigna StealthObstacle."); return; }
        Physics2D.SyncTransforms();
        bool foundWall = false;
        foreach (var c in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
            if (c && c.enabled && !c.isTrigger && c.gameObject.scene == gameObject.scene && (obstacleLayer.value & (1 << c.gameObject.layer)) != 0) { foundWall = true; break; }
        if (!foundWall) { Debug.LogError("[Tower Dijkstra] No se encontraron colliders solidos en Obstacle Layer. Revisa Colisiones y StealthObstacle."); return; }
        radius = bodyRadius;
        if (fitEnemyColliders)
        {
            foreach (var e in FindObjectsByType<AIBase>(FindObjectsSortMode.None))
            {
                if (!e || e is Civilian || e.gameObject.scene != gameObject.scene) continue;
                var col = e.GetComponent<Collider2D>();
                if (col && col.enabled && !col.isTrigger)
                    radius = Mathf.Max(radius, ((Vector2)col.bounds.extents).magnitude + Vector2.Distance(col.bounds.center, e.transform.position));
            }
        }
        radius += wallClearance;
        Bounds b = mapSprite.bounds; origin = b.min; upper = b.max;
        width = Mathf.CeilToInt(b.size.x / cellSize); height = Mathf.CeilToInt(b.size.y / cellSize);
        long count = (long)width * height;
        if (count <= 0 || count > 120000) { Debug.LogError("[Tower Dijkstra] Grid invalido o demasiado grande; aumenta Cell Size."); return; }
        blocked = new bool[(int)count]; edges = new byte[(int)count];
        int free = 0;
        for (int i = 0; i < blocked.Length; i++)
        {
            Vector2 p = Center(i);
            blocked[i] = p.x - radius < origin.x || p.y - radius < origin.y || p.x + radius > upper.x || p.y + radius > upper.y || Physics2D.OverlapCircle(p, radius, obstacleLayer) != null;
            if (!blocked[i]) free++;
        }
        if (free == 0) { Debug.LogError("[Tower Dijkstra] No hay celdas libres. Revisa escala y radio."); return; }
        // Test edges, not just cell centers: even thin walls cannot be crossed.
        for (int i = 0; i < blocked.Length; i++)
        {
            if (blocked[i]) continue;
            for (int d = 0; d < 4; d += 2)
            {
                int n = Neighbor(i, d);
                if (n < 0 || blocked[n] || !Clear(Center(i), Center(n))) continue;
                edges[i] |= (byte)(1 << d); edges[n] |= (byte)(1 << (d ^ 1));
            }
        }
        ready = true;
        foreach (var e in FindObjectsByType<AIBase>(FindObjectsSortMode.None))
            ConfigureEnemy(e);
        Debug.Log($"[Tower Dijkstra] {width}x{height}; libres {free}/{count}; radio {radius:F2}.");
    }
    private Vector2 Center(int i) => origin + new Vector2((i % width + .5f) * cellSize, (i / width + .5f) * cellSize);
    private int Index(Vector2 p)
    {
        int x = Mathf.FloorToInt((p.x-origin.x)/cellSize), y = Mathf.FloorToInt((p.y-origin.y)/cellSize);
        return x >= 0 && y >= 0 && x < width && y < height ? y*width+x : -1;
    }
    private int Neighbor(int i, int d)
    {
        int x = i % width + Dirs[d].x, y = i / width + Dirs[d].y;
        return x >= 0 && y >= 0 && x < width && y < height ? y*width+x : -1;
    }
    private bool Clear(Vector2 a, Vector2 b)
    {
        Vector2 delta = b-a;
        if (delta.sqrMagnitude < .000001f) return Physics2D.OverlapCircle(a, radius, obstacleLayer) == null;
        return Physics2D.CircleCast(a, radius, delta.normalized, delta.magnitude, obstacleLayer).collider == null;
    }
    private int Closest(Vector2 p, Field field, bool swept)
    {
        int cell = Index(p); if (cell < 0) return -1;
        int cx = cell % width, cy = cell / width, best = -1;
        float score = float.PositiveInfinity;
        for (int y = Mathf.Max(0,cy-4); y <= Mathf.Min(height-1,cy+4); y++)
        for (int x = Mathf.Max(0,cx-4); x <= Mathf.Min(width-1,cx+4); x++)
        {
            int i = y*width+x;
            if (blocked[i] || (field != null && field.distance[i] < 0)) continue;
            Vector2 q = Center(i); float s = (q-p).sqrMagnitude;
            if (s >= score || s > 16f*cellSize*cellSize) continue;
            if (swept ? !Clear(p,q) : Physics2D.Linecast(p,q,obstacleLayer).collider != null) continue;
            best=i; score=s;
        }
        return best;
    }
    private Field Calculate(Vector2 point)
    {
        int goal = Closest(point,null,false); if (goal < 0) return null;
        int count = blocked.Length;
        var f = new Field { goal=goal, distance=new int[count], next=new int[count] };
        System.Array.Fill(f.distance,-1); System.Array.Fill(f.next,-1);
        // Reverse Dijkstra: one distance field shared by all alerted enemies.
        var queue = new SortedSet<(int cost, int index)>();
        f.distance[goal]=0; queue.Add((0,goal));
        while (queue.Count>0)
        {
            var current=queue.Min; queue.Remove(current);
            int i=current.index;
            if(current.cost != f.distance[i]) continue;
            for (int d=0;d<4;d++)
            {
                if ((edges[i] & (1<<d))==0) continue;
                int n=Neighbor(i,d); if(n<0) continue;
                int candidate=current.cost+1;
                if(f.distance[n]>=0 && candidate>=f.distance[n]) continue;
                f.distance[n]=candidate; f.next[n]=i; queue.Add((candidate,n));
            }
        }
        return f;
    }
    public static void NotifyDeath(AIBase dead)
    {
        if (!active || !active.isActiveAndEnabled || !active.ready || !dead || dead is Civilian || dead.gameObject.scene != active.gameObject.scene) return;
        active.Alert(dead);
    }
    private void Alert(AIBase dead)
    {
        Vector2 point=dead.transform.position; lastDeath=point; hasDeath=true;
        Field field=Calculate(point); lastField=field;
        if(field==null) { Debug.LogWarning("[Tower Dijkstra] No hay punto transitable cerca de la muerte."); return; }
        int alerted=0, unreachable=0;
        foreach(var e in FindObjectsByType<AIBase>(FindObjectsSortMode.None))
        {
            if(!e || e==dead || e is Civilian || e.gameObject.scene!=gameObject.scene || e.CurrentHealth<=0) continue;
            var state=e.currentState;
            if(state!=AIBase.EnemyState.Idle && state!=AIBase.EnemyState.Wander && state!=AIBase.EnemyState.Patrol && state!=AIBase.EnemyState.Investigate) continue;
            if(Vector2.Distance(e.transform.position,point)>alertRadius) continue;
            if(Closest(e.transform.position,field,true)<0) { unreachable++; continue; }
            tasks[e]=new Task {field=field,reportedPoint=point,deadline=Time.time+travelTimeout,wait=-1f};
            e.investigatePoint=point; e.currentState=AIBase.EnemyState.Investigate; alerted++;
        }
        Debug.Log($"[Tower Dijkstra] Muerte detectada. Enemigos alertados: {alerted}; cercanos sin ruta: {unreachable}.");
    }
    public static void Cancel(AIBase e) { if(active && e) active.tasks.Remove(e); }
    public static bool TryDrive(AIBase e, out Vector2 desired, out bool finished)
    {
        desired=Vector2.zero; finished=false;
        if(!active || !active.isActiveAndEnabled || !active.ready || !e || e.gameObject.scene != active.gameObject.scene || !active.tasks.TryGetValue(e,out Task task)) return false;
        if ((task.reportedPoint-e.investigatePoint).sqrMagnitude > .0001f) { active.tasks.Remove(e); return false; }
        active.Drive(e,task,out desired,out finished);
        if(finished) active.tasks.Remove(e);
        return true;
    }
    private void Drive(AIBase e, Task task, out Vector2 desired, out bool finished)
    {
        desired=Vector2.zero; finished=false;
        if(Time.time>=task.deadline) { finished=true; return; }
        Vector2 from=e.transform.position, goal=Center(task.field.goal);
        if(task.wait>=0f)
        { task.wait+=Time.fixedDeltaTime; finished=task.wait>=investigationSeconds; return; }
        if(Vector2.Distance(from,goal)<=Mathf.Max(.45f,radius*1.7f) && Clear(from,goal))
        { task.wait=0f; task.deadline=Time.time+investigationSeconds+1f; return; }
        int next = task.waypoint;
        if (next >= 0 && Vector2.Distance(from, Center(next)) <= .035f)
        {
            next = task.field.next[next];
            task.waypoint = -1;
        }
        if (next < 0 || !Clear(from, Center(next)))
        {
            int anchor = Closest(from, task.field, true);
            if (anchor < 0) { finished = true; return; }
            next = anchor;
            if (Vector2.Distance(from, Center(anchor)) <= .035f)
                next = task.field.next[anchor];
            if (next < 0 || !Clear(from, Center(next))) { finished = true; return; }
        }
        task.waypoint = next;
        Vector2 delta=Center(next)-from;
        float speed=Mathf.Min(investigationSpeed,e.maxSpeed,delta.magnitude/Mathf.Max(.001f,Time.fixedDeltaTime));
        desired=delta.normalized*speed;
    }

    // Only the installed tower scene opts in. Other gameplay keeps its existing logic.
    public static bool IsTower(Component c) => active && active.isActiveAndEnabled && c && c.gameObject.scene == active.gameObject.scene;
    public static void ConfigureEnemy(AIBase e)
    {
        if (!IsTower(e) || e is Civilian) return;
        e.detectionRadius = active.sightRadius;
        int playerMask = LayerMask.GetMask("Player");
        if (playerMask != 0) e.playerLayer = playerMask;
        e.targetPriority = AIBase.TargetPriority.Player;
        e.npcLayer = 0;
    }
    public static bool HasLine(Vector2 from, Vector2 to)
    {
        int mask = active && active.obstacleLayer.value != 0 ? active.obstacleLayer.value : LayerMask.GetMask("StealthObstacle");
        return mask != 0 && Physics2D.Linecast(from, to, mask).collider == null;
    }
    private static bool CanAlert(AIBase e)
    {
        var state = e.currentState;
        return state == AIBase.EnemyState.Idle || state == AIBase.EnemyState.Wander || state == AIBase.EnemyState.Patrol || state == AIBase.EnemyState.Investigate;
    }
    public static void NotifySight(AIBase source, EntityBase player)
    {
        if (!IsTower(source) || source is Civilian || !active.ready || !(player is PlayerStats) || player.CurrentHealth <= 0) return;
        Vector2 from = source.transform.position, point = player.transform.position;
        if (Vector2.Distance(from, point) > source.detectionRadius || !HasLine(from, point)) return;
        active.lastSeen[source] = point;
        if (active.nextBroadcast.TryGetValue(source, out float until) && Time.time < until) return;
        active.nextBroadcast[source] = Time.time + active.sightBroadcastInterval;
        active.Broadcast(source, point);
    }
    private Field SightField(Vector2 point)
    {
        if (sightField == null || Index(point) != Index(sightFieldPoint))
        { sightField = Calculate(point); sightFieldPoint = point; }
        return sightField;
    }
    private void Broadcast(AIBase source, Vector2 point)
    {
        Field field = null;
        int assigned = 0, newTasks = 0;
        foreach (var e in FindObjectsByType<AIBase>(FindObjectsSortMode.None))
        {
            if (!e || e == source || e is Civilian || !IsTower(e) || e.CurrentHealth <= 0 || !CanAlert(e)) continue;
            if (Vector2.Distance(e.transform.position, source.transform.position) > allyAlertRadius) continue;
            if (field == null) field = SightField(point);
            if (field == null) break;
            if (Closest(e.transform.position, field, true) < 0) continue;
            bool hasTask = tasks.TryGetValue(e, out Task old);
            // Do not reset a route or its investigation timer if the reported cell has not changed.
            if (hasTask && old.field.goal == field.goal) continue;
            tasks[e] = new Task {field=field, reportedPoint=point, deadline=Time.time+travelTimeout, wait=-1f};
            e.investigatePoint = point;
            e.currentState = AIBase.EnemyState.Investigate;
            assigned++;
            if (!hasTask) newTasks++;
        }
        if (assigned > 0)
        {
            lastField = field; lastSpotter = source.transform.position; hasSpotter = true;
            if (logRoutes && newTasks > 0) Debug.Log($"[Tower Dijkstra] {source.name} vio al jugador: {newTasks} aliados alertados por Dijkstra.");
        }
    }
    // If direct pursuit loses sight, search the last known location instead of tracking through a wall.
    public static bool RedirectIfLost(AIBase e, EntityBase player)
    {
        if (!IsTower(e) || e is Civilian || !active.ready || !(player is PlayerStats)) return false;
        if (player.CurrentHealth > 0 && Vector2.Distance(e.transform.position, player.transform.position) <= e.detectionRadius && HasLine(e.transform.position, player.transform.position))
        { NotifySight(e, player); return false; }
        if (active.lastSeen.TryGetValue(e, out Vector2 point))
        {
            var f = active.SightField(point);
            if (f != null && active.Closest(e.transform.position, f, true) >= 0)
            {
                active.tasks[e] = new Task {field=f, reportedPoint=point, deadline=Time.time+active.travelTimeout, wait=-1f};
                active.lastField = f;
                e.investigatePoint = point;
                e.currentState = AIBase.EnemyState.Investigate;
                active.lastSeen.Remove(e);
                if (active.logRoutes) Debug.Log($"[Tower Dijkstra] {e.name} perdio vision: ruta a ultima posicion conocida.");
                return true;
            }
        }
        active.lastSeen.Remove(e);
        e.currentState = AIBase.EnemyState.Patrol;
        return true;
    }
    public static float SwordCooldown => active ? active.swordCooldown : .85f;
    public static float SwordRange => active ? active.swordRange : 1.8f;
    public static float SwordAngle => active ? active.swordAngle : 120f;
    public static void ConfigureSword(PlayerCombat player)
    {
        if (!IsTower(player)) return;
        // Temporary weapon for this scene only; keep the existing dagger input/HUD/animation.
        player.currentWeapon = WeaponType.Dagger;
        player.hasDagger = true;
        player.woodenStakes = 0; player.silverBullets = 0; player.holyWaterFlasks = 0;
        player.daggerRange = SwordRange;
        player.daggerAngle = SwordAngle;
    }
    public static void SwordStrike(PlayerCombat player, Vector2 facing)
    {
        if (!IsTower(player)) return;
        Vector2 origin = player.transform.position;
        AIBase best = null;
        float bestDistance = float.PositiveInfinity;
        // One actor, not one collider. Nearest visible valid target wins.
        int mask = player.enemyLayer.value | LayerMask.GetMask("Enemy");
        foreach (var hit in Physics2D.OverlapCircleAll(origin, SwordRange, mask))
        {
            var e = hit.GetComponentInParent<AIBase>();
            if (!e || e is Civilian || !IsTower(e) || e.CurrentHealth <= 0 || e.currentState == AIBase.EnemyState.Die) continue;
            Vector2 delta = (Vector2)e.transform.position - origin;
            float distance = delta.magnitude;
            if (distance > SwordRange || distance >= bestDistance || (distance > .001f && Vector2.Angle(facing, delta) > SwordAngle * .5f)) continue;
            if (!HasLine(origin, e.transform.position)) continue;
            best = e; bestDistance = distance;
        }
        if (best != null)
        {
            Debug.Log($"[Tower Sword] Un solo objetivo: {best.name}.");
            best.TakeDamage(best.CurrentHealth);
        }
        else if (active.logRoutes) Debug.Log("[Tower Sword] Ataque sin objetivo valido.");
    }

    private void LateUpdate()
    {
        if(tasks.Count==0) return;
        // Remove stale assignments when combat or another state takes precedence.
        var remove=new List<AIBase>();
        foreach(var pair in tasks) if(!pair.Key || pair.Key.currentState!=AIBase.EnemyState.Investigate) remove.Add(pair.Key);
        foreach(var e in remove) tasks.Remove(e);
    }
    private void OnDrawGizmosSelected()
    {
        if(!showGrid || !mapSprite) return;
        Gizmos.color=Color.cyan; Gizmos.DrawWireCube(mapSprite.bounds.center,mapSprite.bounds.size);
        if(!Application.isPlaying || !ready || blocked==null) return;
        int stride=Mathf.Max(1,Mathf.CeilToInt(blocked.Length/15000f));
        for(int i=0;i<blocked.Length;i+=stride)
        {
            Gizmos.color=blocked[i]?new Color(1f,.15f,.15f,.32f):lastField!=null && lastField.distance[i]<0?new Color(1f,.6f,0f,.28f):new Color(.15f,1f,.3f,.16f);
            Gizmos.DrawCube(Center(i),new Vector3(cellSize*.86f,cellSize*.86f,.01f));
        }
        if(hasSpotter) { Gizmos.color=new Color(1f,.35f,.15f); Gizmos.DrawWireSphere(lastSpotter,allyAlertRadius); }
        if(hasDeath) { Gizmos.color=Color.yellow; Gizmos.DrawWireSphere(lastDeath,alertRadius); Gizmos.DrawSphere(lastDeath,.12f); }
        foreach(var pair in tasks)
        {
            if(!pair.Key) continue;
            int i=pair.Value.waypoint >= 0 ? pair.Value.waypoint : Index(pair.Key.transform.position); if(i<0 || pair.Value.field.distance[i]<0) continue;
            Gizmos.color=Color.yellow; Gizmos.DrawLine(pair.Key.transform.position,Center(i));
            for(int k=0;k<300 && pair.Value.field.next[i]>=0;k++) { int n=pair.Value.field.next[i]; Gizmos.DrawLine(Center(i),Center(n)); i=n; }
        }
    }
}