using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Izgara tabanlı komşu araması (G-05). Ajanlar her karede hücrelere dağıtılır; bir ajanın komşuları
    /// yalnızca çevresindeki 3×3 hücrede aranır, herkes herkese bakmaz (O(n²) yerine yaklaşık O(n)).
    /// </summary>
    public class FlockGrid<T>
    {
        readonly Dictionary<Vector2Int, List<(Vector3 position, T item)>> cells = new Dictionary<Vector2Int, List<(Vector3, T)>>();
        readonly float cellSize;

        public FlockGrid(float cellSize) { this.cellSize = Mathf.Max(0.1f, cellSize); }

        Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.z / cellSize));

        public void Clear() { foreach (var list in cells.Values) list.Clear(); }

        public void Add(Vector3 position, T item)
        {
            Vector2Int c = Cell(position);
            if (!cells.TryGetValue(c, out var list)) cells[c] = list = new List<(Vector3, T)>();
            list.Add((position, item));
        }

        /// <summary>radius içindeki ajanlar (kendisi dahil). radius, hücre boyutundan büyük olmamalı.</summary>
        public void Query(Vector3 position, float radius, List<T> result)
        {
            result.Clear();
            Vector2Int c = Cell(position);
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                if (!cells.TryGetValue(new Vector2Int(c.x + x, c.y + y), out var list)) continue;
                foreach (var (p, item) in list)
                    if ((p - position).Flat().sqrMagnitude <= radius * radius) result.Add(item);
            }
        }
    }

    /// <summary>Reynolds'un üç sürü kuralı. Hepsi steering kuvveti döndürür (G-04).</summary>
    public static class FlockingBehaviors
    {
        /// <summary>Ayrılma: çok yakın komşulardan uzaklaş (yakın olan daha çok iter).</summary>
        public static Vector3 Separation(Vehicle v, List<Vehicle> neighbours, float radius)
        {
            Vector3 push = Vector3.zero;
            foreach (Vehicle o in neighbours)
            {
                if (o == v) continue;
                Vector3 away = (v.Position - o.Position).Flat();
                float d = away.magnitude;
                if (d >= radius) continue;
                // Tam üst üstelerse her biri kendine özgü bir yöne ayrılsın
                if (d < 0.01f) { away = Quaternion.Euler(0f, v.GetHashCode() % 360, 0f) * Vector3.forward; d = 0.01f; }
                push += away.normalized * (1f - d / radius);
            }
            return push * v.maxSpeed / v.reactionTime;
        }

        /// <summary>Hizalanma: komşuların ortalama hızına uy.</summary>
        public static Vector3 Alignment(Vehicle v, List<Vehicle> neighbours) =>
            Average(v, neighbours, o => o.Velocity, out Vector3 velocity) ? SteeringBehaviors.Towards(v, velocity) : Vector3.zero;

        /// <summary>Birleşme: komşuların ortasına yönel.</summary>
        public static Vector3 Cohesion(Vehicle v, List<Vehicle> neighbours) =>
            Average(v, neighbours, o => o.Position, out Vector3 centre) ? SteeringBehaviors.Arrive(v, centre, 3f) : Vector3.zero;

        /// <summary>Kendisi dışındaki komşuların ortalaması; komşu yoksa false.</summary>
        static bool Average(Vehicle v, List<Vehicle> neighbours, Func<Vehicle, Vector3> value, out Vector3 average)
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (Vehicle o in neighbours) if (o != v) { sum += value(o); n++; }
            average = n > 0 ? sum / n : sum;
            return n > 0;
        }
    }
}
