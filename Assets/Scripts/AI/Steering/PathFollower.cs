using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// A* yolunu ister ve takip eder: ara noktalara Seek, son noktaya Arrive (yavaşlayarak durur).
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
        int index; // sıradaki nokta

        public IReadOnlyList<Vector3> Points => points;
        public bool HasPath => points.Count > 0;
        public bool IsFinished { get; private set; } = true;

        /// <summary>Yol iste. Yol yoksa: directIfNone ise düz çizgide gider, değilse yol boş kalır. Dönen değer: yol bulundu mu?</summary>
        public bool FindPath(Vector3 from, Vector3 to, bool directIfNone)
        {
            Clear();
            bool found = GridGraph.Instance != null && GridGraph.Instance.FindPath(from, to, points);
            if (!found && directIfNone) points.Add(to);
            IsFinished = !HasPath;
            return found;
        }

        public void Clear()
        {
            points.Clear();
            index = 0;
            IsFinished = true;
        }

        /// <summary>Bu kare için steering kuvveti. Yol yoksa fren kuvveti döner.</summary>
        public Vector3 Calculate(Vehicle v)
        {
            if (!HasPath) return SteeringBehaviors.Arrive(v, v.Position, slowingRadius);
            int last = points.Count - 1;
            while (index < last && v.Position.FlatDistance(points[index]) <= waypointRadius) index++; // yakın ara noktaları geç
            if (index < last) return SteeringBehaviors.Seek(v, points[index]);
            if (v.Position.FlatDistance(points[last]) <= arriveTolerance) IsFinished = true;
            return SteeringBehaviors.Arrive(v, points[last], slowingRadius);
        }

        /// <summary>Kalan yolu F1 görünümüne çizer.</summary>
        public void DrawDebug(AIDebugDraw draw, Vector3 from, Color color)
        {
            if (!HasPath) return;
            Vector3 lift = Vector3.up * 0.08f;
            for (int i = index; i < points.Count; i++)
            {
                draw.Line(from + lift, points[i] + lift, color);
                from = points[i];
            }
            draw.Cross(from + lift, 0.3f, color);
        }
    }
}
