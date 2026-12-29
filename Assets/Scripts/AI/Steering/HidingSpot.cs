using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Arkasına saklanılabilen engel (kaya, kütük, heykel, vitrin). Ortak liste (R-06):
    /// çırak hırsızın Hide davranışı ve yardımcının işaretlemesi aynı listeyi kullanır.
    /// </summary>
    public class HidingSpot : MonoBehaviour
    {
        public static readonly List<HidingSpot> All = new List<HidingSpot>();

        public string spotName = "kaya";
        [Tooltip("Engelin yarı boyutları (dünya x, z)")]
        public Vector2 halfSize = Vector2.one;
        [Tooltip("Engelden ne kadar uzakta durulsun")]
        [Min(0f)] public float margin = 0.8f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);

        public Vector3 PointBehind(Vector3 threat) => PointBehind(transform.position, halfSize, margin, threat);

        /// <summary>Engelin, tehdide göre öbür tarafındaki nokta (Buckland, Hide).</summary>
        public static Vector3 PointBehind(Vector3 center, Vector2 halfSize, float margin, Vector3 threat)
        {
            Vector3 d = center - threat;
            d.y = 0f;
            d = d.sqrMagnitude < 0.0001f ? Vector3.forward : d.normalized;
            float tx = Mathf.Abs(d.x) > 0.001f ? halfSize.x / Mathf.Abs(d.x) : float.PositiveInfinity;
            float tz = Mathf.Abs(d.z) > 0.001f ? halfSize.y / Mathf.Abs(d.z) : float.PositiveInfinity;
            return center + d * (Mathf.Min(tx, tz) + margin);
        }

        /// <summary>
        /// Kişiye en yakın, tehdidin göremeyeceği saklanma noktası. Tehdide kişiden daha yakın olanlar elenir.
        /// </summary>
        public static bool TryFindBest(Vector3 self, Vector3 threat, Rect area, float maxDistance, LayerMask occluders,
            out HidingSpot best, out Vector3 point)
        {
            best = null;
            point = self;
            float bestScore = float.MaxValue;
            foreach (HidingSpot s in All)
            {
                Vector3 p = s.PointBehind(threat);
                if (!area.Contains(new Vector2(p.x, p.z))) continue;
                float mine = Flat(p - self), theirs = Flat(p - threat);
                if (mine > maxDistance || mine > theirs) continue;
                GridGraph g = GridGraph.Instance;
                if (g != null)
                {
                    Vector2Int c = g.WorldToCell(p);
                    if (!g.InBounds(c) || !g.TryGetNearestWalkable(c, out _, 1)) continue;
                    p.y = g.GroundHeight(p.x, p.z);
                }
                if (!Physics.Linecast(threat + Vector3.up * 1.5f, p + Vector3.up, occluders, QueryTriggerInteraction.Ignore)) continue;
                if (mine >= bestScore) continue;
                bestScore = mine;
                best = s;
                point = p;
            }
            return best != null;
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
    }
}
