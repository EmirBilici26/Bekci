using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Yol takibi: ara noktalara Seek, son noktaya Arrive (son noktada yavaşlayarak durur).
    /// Inspector'dan ayarlanabilsin diye Serializable düz sınıf; sahibi olan NPC tutar.
    /// </summary>
    [System.Serializable]
    public class PathFollower
    {
        [Tooltip("Bu mesafeye girilen ara nokta geçilmiş sayılır")]
        [Min(0.05f)] public float waypointRadius = 0.6f;
        [Tooltip("Son noktaya yaklaşırken yavaşlamaya başlama yarıçapı")]
        [Min(0.05f)] public float slowingRadius = 2f;
        [Tooltip("Son noktaya bu kadar yaklaşınca yol bitti sayılır")]
        [Min(0.01f)] public float arriveTolerance = 0.3f;

        readonly List<Vector3> points = new List<Vector3>();
        int index;

        public IReadOnlyList<Vector3> Points => points;
        public int CurrentIndex => index;
        public bool HasPath => points.Count > 0;
        public bool IsFinished { get; private set; } = true;
        public Vector3 Destination => points.Count > 0 ? points[points.Count - 1] : Vector3.zero;

        public void SetPath(List<Vector3> newPoints)
        {
            points.Clear();
            if (newPoints != null) points.AddRange(newPoints);
            index = 0;
            IsFinished = points.Count == 0;
        }

        public void Clear()
        {
            points.Clear();
            index = 0;
            IsFinished = true;
        }

        /// <summary>Bu kare için steering kuvveti. Yol bittiyse fren kuvveti döner.</summary>
        public Vector3 Calculate(Vehicle v)
        {
            if (points.Count == 0) return SteeringBehaviors.Arrive(v, v.Position, slowingRadius);

            Vector3 pos = v.Position;
            // Yakın ara noktaları geç (son nokta hariç)
            while (index < points.Count - 1 && FlatDistance(pos, points[index]) <= waypointRadius)
                index++;

            bool last = index == points.Count - 1;
            if (last)
            {
                if (FlatDistance(pos, points[index]) <= arriveTolerance) IsFinished = true;
                return SteeringBehaviors.Arrive(v, points[index], slowingRadius);
            }
            return SteeringBehaviors.Seek(v, points[index]);
        }

        /// <summary>Kalan yolu F1 görünümüne çizer.</summary>
        public void DrawDebug(AIDebugDraw draw, Vector3 from, Color color)
        {
            if (points.Count == 0) return;
            Vector3 lift = Vector3.up * 0.08f;
            Vector3 prev = from;
            for (int i = index; i < points.Count; i++)
            {
                draw.Line(prev + lift, points[i] + lift, color);
                prev = points[i];
            }
            draw.Cross(points[points.Count - 1] + lift, 0.3f, color);
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
