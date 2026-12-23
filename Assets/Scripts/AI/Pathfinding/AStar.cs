using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// A*'ın üzerinde çalıştığı ızgara. GridGraph (sahnedeki ızgara) ve testlerdeki dizi ızgarası uygular.
    /// </summary>
    public interface IPathGrid
    {
        int Width { get; }
        int Height { get; }
        bool IsWalkable(int x, int y);
        /// <summary>Hücreye girme maliyet çarpanı (1 = normal zemin, ıslak zemin daha yüksek). En az 1 olmalı.</summary>
        float GetCost(int x, int y);
        /// <summary>
        /// Yürünebilir iki komşu hücre arasında geçilebilir mi? Yüksek basamak ya da korkuluk varsa hayır.
        /// Düz haritalarda her zaman evet.
        /// </summary>
        bool CanStep(int x, int y, int dx, int dy) => true;
    }

    /// <summary>
    /// Kendi A* uygulamamız (NavMeshAgent kullanılmıyor).
    /// - Açık liste: ikili yığın (MinHeap)
    /// - Sezgisel: oktil uzaklık (8 yönlü harekette kabul edilebilir, maliyet çarpanları ≥ 1)
    /// - Kenar maliyeti: adım uzunluğu × iki hücrenin maliyet ortalaması
    /// - Köşe kesme yok: çapraz adım için iki dik komşu da yürünebilir olmalı
    /// Kaynak: Hart, Nilsson ve Raphael (1968); Millington (2019) 4. bölüm.
    /// </summary>
    public static class AStar
    {
        const float Sqrt2 = 1.41421356f;

        static readonly int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        public struct Stats
        {
            public float cost;
            public int expanded;
        }

        public static float Octile(Vector2Int a, Vector2Int b)
        {
            int ax = Mathf.Abs(a.x - b.x), ay = Mathf.Abs(a.y - b.y);
            return (ax + ay) + (Sqrt2 - 2f) * Mathf.Min(ax, ay);
        }

        /// <summary>
        /// start'tan goal'e en ucuz yolu bulur. Yol bulunursa result başlangıç ve hedef dahil hücreleri içerir.
        /// </summary>
        public static bool FindPath(IPathGrid grid, Vector2Int start, Vector2Int goal, List<Vector2Int> result, out Stats stats)
        {
            stats = default;
            result.Clear();
            int w = grid.Width, h = grid.Height;
            if (!InBounds(grid, start) || !InBounds(grid, goal)) return false;
            if (!grid.IsWalkable(start.x, start.y) || !grid.IsWalkable(goal.x, goal.y)) return false;

            int n = w * h;
            var gScore = new float[n];
            var parent = new int[n];
            var closed = new bool[n];
            for (int i = 0; i < n; i++) { gScore[i] = float.PositiveInfinity; parent[i] = -1; }

            int startIdx = start.y * w + start.x;
            int goalIdx = goal.y * w + goal.x;
            var open = new MinHeap<int>();
            gScore[startIdx] = 0f;
            open.Push(startIdx, Octile(start, goal));

            while (open.Count > 0)
            {
                int current = open.Pop();
                if (closed[current]) continue; // yığında eski kopya (tembel silme)
                closed[current] = true;
                stats.expanded++;

                if (current == goalIdx)
                {
                    stats.cost = gScore[goalIdx];
                    for (int c = goalIdx; c != -1; c = parent[c]) result.Add(new Vector2Int(c % w, c / w));
                    result.Reverse();
                    return true;
                }

                int cx = current % w, cy = current / w;
                float currentCost = grid.GetCost(cx, cy);
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + dx[k], ny = cy + dy[k];
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    if (!grid.IsWalkable(nx, ny)) continue;
                    bool diagonal = k >= 4;
                    if (diagonal && (!grid.IsWalkable(cx + dx[k], cy) || !grid.IsWalkable(cx, cy + dy[k])))
                        continue; // köşe kesme
                    if (!grid.CanStep(cx, cy, dx[k], dy[k])) continue; // yükseklik farkı / korkuluk

                    int ni = ny * w + nx;
                    if (closed[ni]) continue;
                    float step = (diagonal ? Sqrt2 : 1f) * 0.5f * (currentCost + grid.GetCost(nx, ny));
                    float tentative = gScore[current] + step;
                    if (tentative >= gScore[ni]) continue;
                    gScore[ni] = tentative;
                    parent[ni] = current;
                    open.Push(ni, tentative + Octile(new Vector2Int(nx, ny), goal));
                }
            }
            return false;
        }

        /// <summary>Bir yolun toplam maliyetini A* ile aynı formülle hesaplar (testler için).</summary>
        public static float PathCost(IPathGrid grid, List<Vector2Int> path)
        {
            float total = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                Vector2Int a = path[i - 1], b = path[i];
                bool diagonal = a.x != b.x && a.y != b.y;
                total += (diagonal ? Sqrt2 : 1f) * 0.5f * (grid.GetCost(a.x, a.y) + grid.GetCost(b.x, b.y));
            }
            return total;
        }

        static bool InBounds(IPathGrid g, Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < g.Width && p.y < g.Height;
    }
}
