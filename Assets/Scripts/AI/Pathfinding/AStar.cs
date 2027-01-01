using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>A*'ın üzerinde çalıştığı ızgara. GridGraph (sahne) ve testlerdeki dizi ızgarası uygular.</summary>
    public interface IPathGrid
    {
        int Width { get; }
        int Height { get; }
        bool IsWalkable(int x, int y);
        /// <summary>Hücreye girme maliyet çarpanı (1 = normal zemin, ıslak zemin daha yüksek). En az 1 olmalı.</summary>
        float GetCost(int x, int y);
        /// <summary>
        /// Yürünebilir iki komşu arasında geçilebilir mi? (yüksek basamak ya da korkuluk varsa hayır)
        /// k: AStar.Dx / AStar.Dy tablosundaki yön numarası.
        /// </summary>
        bool CanStep(int x, int y, int k) => true;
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

        /// <summary>8 komşunun yönleri; ilk 4'ü düz, son 4'ü çapraz.</summary>
        public static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, Dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        // Arama belleği aramalar arasında paylaşılır: her yol hesabında yeniden dizi ayrılmaz, çöp toplayıcı çalışmaz
        static float[] gScore = new float[0];
        static int[] parent;
        static bool[] closed;
        static readonly MinHeap<int> open = new MinHeap<int>();

        public struct Stats
        {
            public float cost;
            public int expanded; // açılan düğüm sayısı
        }

        static float Octile(int ax, int ay, Vector2Int b)
        {
            int dx = Mathf.Abs(ax - b.x), dy = Mathf.Abs(ay - b.y);
            return dx + dy + (Sqrt2 - 2f) * Mathf.Min(dx, dy);
        }

        static float StepCost(IPathGrid g, int ax, int ay, int bx, int by) =>
            (ax != bx && ay != by ? Sqrt2 : 1f) * 0.5f * (g.GetCost(ax, ay) + g.GetCost(bx, by));

        static bool IsFree(IPathGrid g, int x, int y) => x >= 0 && y >= 0 && x < g.Width && y < g.Height && g.IsWalkable(x, y);

        /// <summary>start'tan goal'e en ucuz yol. Bulunursa result başlangıç ve hedef dahil hücreleri içerir.</summary>
        public static bool FindPath(IPathGrid grid, Vector2Int start, Vector2Int goal, List<Vector2Int> result, out Stats stats)
        {
            stats = default;
            result.Clear();
            if (!IsFree(grid, start.x, start.y) || !IsFree(grid, goal.x, goal.y)) return false;

            int w = grid.Width, n = w * grid.Height;
            if (gScore.Length != n) { gScore = new float[n]; parent = new int[n]; closed = new bool[n]; }
            Array.Fill(gScore, float.PositiveInfinity);
            Array.Clear(closed, 0, n);
            open.Clear();

            int startIdx = start.y * w + start.x, goalIdx = goal.y * w + goal.x;
            gScore[startIdx] = 0f;
            parent[startIdx] = -1;
            open.Push(startIdx, Octile(start.x, start.y, goal));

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
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + Dx[k], ny = cy + Dy[k];
                    if (!IsFree(grid, nx, ny)) continue;
                    if (k >= 4 && (!grid.IsWalkable(nx, cy) || !grid.IsWalkable(cx, ny))) continue; // köşe kesme
                    if (!grid.CanStep(cx, cy, k)) continue; // yükseklik farkı / korkuluk

                    int next = ny * w + nx;
                    if (closed[next]) continue;
                    float g = gScore[current] + StepCost(grid, cx, cy, nx, ny);
                    if (g >= gScore[next]) continue;
                    gScore[next] = g;
                    parent[next] = current;
                    open.Push(next, g + Octile(nx, ny, goal));
                }
            }
            return false;
        }

        /// <summary>Bir yolun toplam maliyetini A* ile aynı formülle hesaplar (testler için).</summary>
        public static float PathCost(IPathGrid grid, List<Vector2Int> path)
        {
            float total = 0f;
            for (int i = 1; i < path.Count; i++) total += StepCost(grid, path[i - 1].x, path[i - 1].y, path[i].x, path[i].y);
            return total;
        }
    }

    /// <summary>
    /// İkili yığın tabanlı öncelik kuyruğu (A* ve GOAP açık listesi). Push ve Pop O(log n).
    /// Eşit öncelikte önce eklenen önce çıkar, böylece sonuçlar belirlenimci olur.
    /// </summary>
    public class MinHeap<T>
    {
        readonly List<(T item, float priority, long order)> heap = new List<(T, float, long)>();
        long counter; // ekleme sırası

        public int Count => heap.Count;

        public void Clear() { heap.Clear(); counter = 0; }

        public void Push(T item, float priority)
        {
            heap.Add((item, priority, counter++));
            // Yukarı taşı: ebeveyninden küçük olduğu sürece yer değiştir
            for (int i = heap.Count - 1; i > 0 && Less(i, (i - 1) / 2); i = (i - 1) / 2) Swap(i, (i - 1) / 2);
        }

        public T Pop()
        {
            T top = heap[0].item;
            int n = heap.Count - 1;
            heap[0] = heap[n];
            heap.RemoveAt(n);
            // Aşağı taşı: küçük olan çocukla yer değiştir
            for (int i = 0; ;)
            {
                int child = i * 2 + 1;
                if (child + 1 < n && Less(child + 1, child)) child++;
                if (child >= n || !Less(child, i)) return top;
                Swap(i, child);
                i = child;
            }
        }

        bool Less(int a, int b) =>
            heap[a].priority != heap[b].priority ? heap[a].priority < heap[b].priority : heap[a].order < heap[b].order;

        void Swap(int a, int b) => (heap[a], heap[b]) = (heap[b], heap[a]);
    }
}
