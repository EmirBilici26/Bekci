using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Haritanın yol grafı: düzenli ızgara. Her hücre için yürünebilirlik ve zemin maliyeti tutar.
    /// - Engel katmanındaki (duvar, kapalı kapı, heykel) colliderlar hücreyi kapatır.
    /// - Zemin katmanındaki FloorCost tetikleyicileri hücre maliyetini belirler.
    /// - Kapı açılıp kapanınca UpdateArea ile yalnızca o bölge yeniden taranır ve GraphChanged olayı yayılır;
    ///   yolu olan NPC'ler bu olayla yeniden yol hesaplar (Y-04).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GridGraph : MonoBehaviour, IPathGrid, IAIDebugDrawable
    {
        public static GridGraph Instance { get; private set; }

        [Header("Izgara")]
        public Vector3 origin = Vector3.zero;
        [Min(1)] public int width = 84;
        [Min(1)] public int height = 60;
        [Min(0.1f)] public float cellSize = 1f;
        [Tooltip("Hücre kutusunu kenarlardan bu kadar küçült (duvara bitişik hücreler)")]
        [Min(0f)] public float clearance = 0.1f;

        [Header("Katmanlar")]
        public LayerMask obstacleMask;
        public LayerMask floorCostMask;
        [Tooltip("Üzerinde yürünen zemin (rampa, platform, tepe). Hücre yüksekliği buradan okunur.")]
        public LayerMask groundMask;
        [Tooltip("Komşu iki hücre arasında yürünebilen en büyük yükseklik farkı")]
        [Min(0f)] public float maxStepHeight = 0.5f;

        [Header("F1 görünümü")]
        public bool drawCostCells = true;
        public bool drawBlockedCells = false;
        [Tooltip("Değişen bölge kaç saniye vurgulansın")]
        public float changeHighlightTime = 1.5f;

        /// <summary>Graf değişti (kapı açıldı/kapandı). Bounds değişen dünya bölgesidir.</summary>
        public event Action<Bounds> GraphChanged;

        bool[] walkable;
        float[] cost;
        float[] ground;   // hücre ortasındaki zemin yüksekliği
        byte[] links;     // 8 komşuya geçiş bitleri (LinkDx/LinkDy sırasıyla)
        static readonly int[] LinkDx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] LinkDy = { 0, 0, 1, -1, 1, -1, 1, -1 };
        readonly Collider[] overlapBuffer = new Collider[8];
        readonly List<Vector2Int> cellPath = new List<Vector2Int>();
        Bounds lastChanged;
        float lastChangedTime = -100f;

        public int Width => width;
        public int Height => height;
        public AStar.Stats LastStats { get; private set; }

        void Awake()
        {
            Instance = this;
            if (obstacleMask.value == 0) obstacleMask = LayerMask.GetMask("Engel");
            if (floorCostMask.value == 0) floorCostMask = LayerMask.GetMask("Zemin");
            if (groundMask.value == 0) groundMask = LayerMask.GetMask("Yer");
        }

        // Start: tüm Awake'ler (kapıların collider ayarı dahil) bittikten sonra tara.
        // Çalışma sırası -50 olduğu için NPC'lerin Start'ından önce çalışır.
        void Start() => Scan();

        void OnEnable() => AIDebugView.Register(this);
        void OnDisable() => AIDebugView.Unregister(this);
        void OnDestroy() { if (Instance == this) Instance = null; }

        public bool IsWalkable(int x, int y) => walkable[y * width + x];
        public float GetCost(int x, int y) => cost[y * width + x];

        public bool CanStep(int x, int y, int dx, int dy)
        {
            for (int k = 0; k < 8; k++)
                if (LinkDx[k] == dx && LinkDy[k] == dy) return (links[y * width + x] & (1 << k)) != 0;
            return false;
        }

        /// <summary>Verilen noktanın altındaki zemin yüksekliği (zemin yoksa ızgaranın tabanı).</summary>
        public float GroundHeight(float x, float z)
        {
            var from = new Vector3(x, origin.y + 10f, z);
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, 20f, groundMask, QueryTriggerInteraction.Ignore)
                ? hit.point.y : origin.y;
        }

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height;

        public Vector2Int WorldToCell(Vector3 p)
        {
            return new Vector2Int(Mathf.FloorToInt((p.x - origin.x) / cellSize),
                                  Mathf.FloorToInt((p.z - origin.z) / cellSize));
        }

        public Vector3 CellToWorld(Vector2Int c)
        {
            float y = ground != null && InBounds(c) ? ground[c.y * width + c.x] : origin.y;
            return new Vector3(origin.x + (c.x + 0.5f) * cellSize, y, origin.z + (c.y + 0.5f) * cellSize);
        }

        /// <summary>Tüm ızgarayı tara.</summary>
        public void Scan()
        {
            int n = width * height;
            if (walkable == null || walkable.Length != n)
            {
                walkable = new bool[n];
                cost = new float[n];
                ground = new float[n];
                links = new byte[n];
            }
            Physics.SyncTransforms();
            ScanRect(0, 0, width - 1, height - 1);
        }

        /// <summary>Yalnızca verilen dünya bölgesini yeniden tara ve GraphChanged yay.</summary>
        public void UpdateArea(Bounds worldBounds)
        {
            if (walkable == null) return;
            Physics.SyncTransforms();
            worldBounds.Expand(cellSize * 2f);
            Vector2Int min = WorldToCell(worldBounds.min);
            Vector2Int max = WorldToCell(worldBounds.max);
            ScanRect(Mathf.Max(0, min.x), Mathf.Max(0, min.y), Mathf.Min(width - 1, max.x), Mathf.Min(height - 1, max.y));
            lastChanged = worldBounds;
            lastChangedTime = Time.time;
            GraphChanged?.Invoke(worldBounds);
        }

        void ScanRect(int x0, int y0, int x1, int y1)
        {
            float half = cellSize * 0.5f - clearance;
            var halfExtents = new Vector3(half, 0.9f, half);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * width + x;
                    Vector3 c = CellToWorld(new Vector2Int(x, y));
                    c.y = ground[i] = GroundHeight(c.x, c.z);
                    c.y += 1f;
                    walkable[i] = !Physics.CheckBox(c, halfExtents, Quaternion.identity, obstacleMask,
                        QueryTriggerInteraction.Ignore);

                    float best = 1f;
                    int hits = Physics.OverlapBoxNonAlloc(c, halfExtents, overlapBuffer, Quaternion.identity,
                        floorCostMask, QueryTriggerInteraction.Collide);
                    for (int k = 0; k < hits; k++)
                    {
                        var fc = overlapBuffer[k].GetComponent<FloorCost>();
                        if (fc != null && fc.costMultiplier > best) best = fc.costMultiplier;
                    }
                    cost[i] = best;
                }
            }

            // Komşu geçişleri: çevredeki bir sıra hücrenin bağı da değişebilir
            for (int y = Mathf.Max(0, y0 - 1); y <= Mathf.Min(height - 1, y1 + 1); y++)
            for (int x = Mathf.Max(0, x0 - 1); x <= Mathf.Min(width - 1, x1 + 1); x++)
                links[y * width + x] = ScanLinks(x, y);
        }

        byte ScanLinks(int x, int y)
        {
            int i = y * width + x;
            if (!walkable[i]) return 0;
            byte bits = 0;
            Vector3 from = CellToWorld(new Vector2Int(x, y)) + Vector3.up * 0.5f;
            for (int k = 0; k < 8; k++)
            {
                var n = new Vector2Int(x + LinkDx[k], y + LinkDy[k]);
                if (!InBounds(n) || !IsWalkable(n.x, n.y)) continue;
                if (Mathf.Abs(ground[n.y * width + n.x] - ground[i]) > maxStepHeight) continue;
                if (Physics.Linecast(from, CellToWorld(n) + Vector3.up * 0.5f, obstacleMask, QueryTriggerInteraction.Ignore)) continue;
                bits |= (byte)(1 << k);
            }
            return bits;
        }

        /// <summary>Hücre engelliyse çevresindeki en yakın yürünebilir hücreyi bul.</summary>
        public bool TryGetNearestWalkable(Vector2Int c, out Vector2Int result, int maxRadius = 4)
        {
            result = c;
            if (InBounds(c) && IsWalkable(c.x, c.y)) return true;
            for (int r = 1; r <= maxRadius; r++)
            {
                float bestD = float.MaxValue;
                bool found = false;
                for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    if (Mathf.Abs(x) != r && Mathf.Abs(y) != r) continue; // yalnızca halka
                    var p = new Vector2Int(c.x + x, c.y + y);
                    if (!InBounds(p) || !IsWalkable(p.x, p.y)) continue;
                    float d = x * x + y * y;
                    if (d < bestD) { bestD = d; result = p; found = true; }
                }
                if (found) return true;
            }
            return false;
        }

        /// <summary>
        /// Dünya konumları arasında A* yolu. Sonuç: dünya noktaları (aynı doğrultudaki ara noktalar ayıklanır),
        /// son nokta hedefin kendisi.
        /// </summary>
        public bool FindPath(Vector3 from, Vector3 to, List<Vector3> result)
        {
            result.Clear();
            if (walkable == null) return false;
            if (!TryGetNearestWalkable(WorldToCell(from), out Vector2Int start)) return false;
            Vector2Int goalCell = WorldToCell(to);
            bool goalExact = InBounds(goalCell) && IsWalkable(goalCell.x, goalCell.y);
            if (!TryGetNearestWalkable(goalCell, out Vector2Int goal)) return false;

            if (!AStar.FindPath(this, start, goal, cellPath, out AStar.Stats stats)) return false;
            LastStats = stats;

            // Doğrultu değişmeyen ara hücreleri at
            for (int i = 1; i < cellPath.Count; i++)
            {
                bool last = i == cellPath.Count - 1;
                if (!last)
                {
                    Vector2Int d1 = cellPath[i] - cellPath[i - 1];
                    Vector2Int d2 = cellPath[i + 1] - cellPath[i];
                    if (d1 == d2) continue;
                }
                result.Add(CellToWorld(cellPath[i]));
            }
            if (result.Count == 0) result.Add(CellToWorld(goal));
            if (goalExact)
            {
                Vector3 exact = to;
                exact.y = GroundHeight(to.x, to.z);
                result[result.Count - 1] = exact;
            }
            return true;
        }

        /// <summary>Bir dünya yolunun maliyetini hesapla (F1'de göstermek için).</summary>
        public float EstimateCost(Vector3 from, IReadOnlyList<Vector3> points, int startIndex = 0)
        {
            float total = 0f;
            Vector3 prev = from;
            for (int i = startIndex; i < points.Count; i++)
            {
                Vector3 a = prev, b = points[i];
                float length = Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
                int steps = Mathf.Max(1, Mathf.CeilToInt(length / cellSize));
                for (int s = 0; s < steps; s++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (s + 0.5f) / steps);
                    Vector2Int c = WorldToCell(p);
                    float m = InBounds(c) ? GetCost(c.x, c.y) : 1f;
                    total += length / steps * m;
                }
                prev = b;
            }
            return total;
        }

        public void DrawDebug(AIDebugDraw draw)
        {
            if (walkable == null) return;
            float lift = 0.04f;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                Vector3 c = CellToWorld(new Vector2Int(x, y)) + Vector3.up * lift;
                if (drawCostCells && walkable[i] && cost[i] > 1f)
                    draw.Square(c, cellSize * 0.85f, new Color(0.2f, 0.6f, 1f), true);
                else if (drawBlockedCells && !walkable[i])
                    draw.Square(c, cellSize * 0.7f, new Color(1f, 0.2f, 0.2f, 0.5f));
            }

            if (Time.time - lastChangedTime < changeHighlightTime)
            {
                Vector3 mn = lastChanged.min, mx = lastChanged.max;
                Color k = new Color(1f, 1f, 0f);
                Vector3 a = new Vector3(mn.x, 0.2f, mn.z), b = new Vector3(mx.x, 0.2f, mn.z);
                Vector3 c2 = new Vector3(mx.x, 0.2f, mx.z), d = new Vector3(mn.x, 0.2f, mx.z);
                draw.Line(a, b, k); draw.Line(b, c2, k); draw.Line(c2, d, k); draw.Line(d, a, k);
                draw.Label(lastChanged.center + Vector3.up * 2.5f, "graf değişti → yeniden yol", k);
            }
        }
    }
}
