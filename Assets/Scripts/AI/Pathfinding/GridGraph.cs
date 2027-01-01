using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Haritanın yol grafı: düzenli ızgara. Her hücre için yürünebilirlik, zemin maliyeti ve yükseklik tutar.
    /// - Engel katmanındaki (duvar, kapalı kapı, heykel) colliderlar hücreyi kapatır.
    /// - Zemin katmanındaki FloorCost tetikleyicileri hücre maliyetini belirler.
    /// - Kapı açılıp kapanınca UpdateArea ile yalnızca o bölge yeniden taranır ve GraphChanged olayı yayılır;
    ///   yolu olan NPC'ler bu olayla yeniden yol hesaplar (Y-04).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GridGraph : AIBehaviour, IPathGrid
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
        public static event Action<Bounds> GraphChanged;

        // Hücre verileri; sıra: y * width + x
        bool[] walkable;
        float[] cost;
        float[] ground;   // hücre ortasındaki zemin yüksekliği
        byte[] links;     // 8 komşuya geçiş bitleri (AStar.Dx / Dy sırasıyla)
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
            obstacleMask = obstacleMask.OrLayer("Engel");
            floorCostMask = floorCostMask.OrLayer("Zemin");
            groundMask = groundMask.OrLayer("Yer");
        }

        // Start: tüm Awake'ler (kapıların collider ayarı dahil) bittikten sonra tara.
        // Çalışma sırası -50 olduğu için NPC'lerin Start'ından önce çalışır.
        void Start()
        {
            int n = width * height;
            walkable = new bool[n];
            cost = new float[n];
            ground = new float[n];
            links = new byte[n];
            Physics.SyncTransforms();
            ScanRect(0, 0, width - 1, height - 1);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---------- Hücre sorguları ----------
        public bool IsWalkable(int x, int y) => walkable[y * width + x];
        public float GetCost(int x, int y) => cost[y * width + x];
        public bool CanStep(int x, int y, int k) => (links[y * width + x] & (1 << k)) != 0;

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height;
        bool IsFree(Vector2Int c) => InBounds(c) && IsWalkable(c.x, c.y);

        /// <summary>Verilen noktanın altındaki zemin yüksekliği (zemin yoksa ızgaranın tabanı).</summary>
        public float GroundHeight(float x, float z) =>
            Physics.Raycast(new Vector3(x, origin.y + 10f, z), Vector3.down, out RaycastHit hit, 20f, groundMask, QueryTriggerInteraction.Ignore)
                ? hit.point.y : origin.y;

        public Vector2Int WorldToCell(Vector3 p) =>
            new Vector2Int(Mathf.FloorToInt((p.x - origin.x) / cellSize), Mathf.FloorToInt((p.z - origin.z) / cellSize));

        public Vector3 CellToWorld(Vector2Int c) => new Vector3(origin.x + (c.x + 0.5f) * cellSize,
            ground != null && InBounds(c) ? ground[c.y * width + c.x] : origin.y, origin.z + (c.y + 0.5f) * cellSize);

        // ---------- Tarama ----------
        /// <summary>Yalnızca verilen dünya bölgesini yeniden tara ve GraphChanged yay.</summary>
        public void UpdateArea(Bounds worldBounds)
        {
            if (walkable == null) return;
            Physics.SyncTransforms();
            worldBounds.Expand(cellSize * 2f);
            Vector2Int min = WorldToCell(worldBounds.min), max = WorldToCell(worldBounds.max);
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
            for (int x = x0; x <= x1; x++)
            {
                int i = y * width + x;
                Vector3 c = CellToWorld(new Vector2Int(x, y));
                ground[i] = GroundHeight(c.x, c.z);
                c.y = ground[i] + 1f;
                walkable[i] = !Physics.CheckBox(c, halfExtents, Quaternion.identity, obstacleMask, QueryTriggerInteraction.Ignore);

                // Üst üste binen zeminlerden en pahalısı geçerli
                cost[i] = 1f;
                int hits = Physics.OverlapBoxNonAlloc(c, halfExtents, overlapBuffer, Quaternion.identity, floorCostMask, QueryTriggerInteraction.Collide);
                for (int k = 0; k < hits; k++)
                    if (overlapBuffer[k].TryGetComponent(out FloorCost floor)) cost[i] = Mathf.Max(cost[i], floor.costMultiplier);
            }

            // Komşu geçişleri: çevredeki bir sıra hücrenin bağı da değişebilir
            for (int y = Mathf.Max(0, y0 - 1); y <= Mathf.Min(height - 1, y1 + 1); y++)
            for (int x = Mathf.Max(0, x0 - 1); x <= Mathf.Min(width - 1, x1 + 1); x++)
                links[y * width + x] = ScanLinks(new Vector2Int(x, y));
        }

        /// <summary>Hücreden hangi komşulara geçilebilir? Basamak çok yüksekse ya da arada ince engel varsa geçilmez.</summary>
        byte ScanLinks(Vector2Int c)
        {
            byte bits = 0;
            if (!IsFree(c)) return bits;
            Vector3 from = CellToWorld(c), lift = Vector3.up * 0.5f;
            for (int k = 0; k < 8; k++)
            {
                var n = new Vector2Int(c.x + AStar.Dx[k], c.y + AStar.Dy[k]);
                if (!IsFree(n)) continue;
                Vector3 to = CellToWorld(n);
                if (Mathf.Abs(to.y - from.y) <= maxStepHeight && !Ortak.Blocked(from + lift, to + lift, obstacleMask)) bits |= (byte)(1 << k);
            }
            return bits;
        }

        // ---------- Yol ----------
        /// <summary>Hücre engelliyse çevresindeki en yakın yürünebilir hücreyi bul (halka halka genişleyerek).</summary>
        public bool TryGetNearestWalkable(Vector2Int c, out Vector2Int result, int maxRadius = 4)
        {
            result = c;
            if (IsFree(c)) return true;
            for (int r = 1; r <= maxRadius; r++)
            {
                int best = int.MaxValue;
                for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    var p = new Vector2Int(c.x + x, c.y + y);
                    int d = x * x + y * y;
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != r || d >= best || !IsFree(p)) continue;
                    best = d;
                    result = p;
                }
                if (best != int.MaxValue) return true;
            }
            return false;
        }

        /// <summary>
        /// Dünya konumları arasında A* yolu. Sonuç: dünya noktaları (aynı doğrultudaki ara noktalar ayıklanır),
        /// hedef yürünebilir bir hücredeyse son nokta hedefin kendisi.
        /// </summary>
        public bool FindPath(Vector3 from, Vector3 to, List<Vector3> result)
        {
            result.Clear();
            if (walkable == null) return false;
            Vector2Int goalCell = WorldToCell(to);
            if (!TryGetNearestWalkable(WorldToCell(from), out Vector2Int start) || !TryGetNearestWalkable(goalCell, out Vector2Int goal)) return false;
            if (!AStar.FindPath(this, start, goal, cellPath, out AStar.Stats stats)) return false;
            LastStats = stats;

            for (int i = 1; i < cellPath.Count; i++)
                if (i == cellPath.Count - 1 || cellPath[i] - cellPath[i - 1] != cellPath[i + 1] - cellPath[i])
                    result.Add(CellToWorld(cellPath[i]));
            if (result.Count == 0) result.Add(CellToWorld(goal));
            if (goal == goalCell) result[result.Count - 1] = new Vector3(to.x, GroundHeight(to.x, to.z), to.z);
            return true;
        }

        /// <summary>Bir dünya yolunun maliyetini hesapla (F1'de göstermek için).</summary>
        public float EstimateCost(Vector3 from, IReadOnlyList<Vector3> points)
        {
            float total = 0f;
            foreach (Vector3 to in points)
            {
                float length = from.FlatDistance(to);
                int steps = Mathf.Max(1, Mathf.CeilToInt(length / cellSize));
                for (int s = 0; s < steps; s++)
                {
                    Vector2Int c = WorldToCell(Vector3.Lerp(from, to, (s + 0.5f) / steps));
                    total += length / steps * (InBounds(c) ? GetCost(c.x, c.y) : 1f);
                }
                from = to;
            }
            return total;
        }

        // ---------- F1 ----------
        public override void DrawDebug(AIDebugDraw draw)
        {
            if (walkable == null) return;
            for (int i = 0; i < walkable.Length; i++)
            {
                bool costly = drawCostCells && walkable[i] && cost[i] > 1f;
                if (!costly && !(drawBlockedCells && !walkable[i])) continue;
                Vector3 c = CellToWorld(new Vector2Int(i % width, i / width)) + Vector3.up * 0.04f;
                if (costly) draw.Square(c, cellSize * 0.85f, new Color(0.2f, 0.6f, 1f), true);
                else draw.Square(c, cellSize * 0.7f, new Color(1f, 0.2f, 0.2f, 0.5f));
            }

            if (Time.time - lastChangedTime >= changeHighlightTime) return;
            var yellow = new Color(1f, 1f, 0f);
            draw.Rectangle(lastChanged.min, lastChanged.max, 0.2f, yellow);
            draw.Label(lastChanged.center + Vector3.up * 2.5f, "graf değişti → yeniden yol", yellow);
        }
    }
}
