using UnityEngine;

namespace Bekci.AI
{
    public enum SenseType { None, Sight, Sound }

    /// <summary>
    /// Duyusal bellek: hedefin en son nerede ve ne zaman algılandığını tutar.
    /// memorySpan saniye yeni algı gelmezse bellek unutulur (Ara → Devriye geçişi buna bağlı).
    /// </summary>
    public class SensoryMemory : MonoBehaviour, IAIDebugDrawable
    {
        [Tooltip("Bu kadar saniye yeni algı gelmezse unut")]
        [Min(0f)] public float memorySpan = 7f;

        public Vector3 LastSensedPosition { get; private set; }
        public float LastSensedTime { get; private set; } = float.NegativeInfinity;
        public SenseType LastSense { get; private set; } = SenseType.None;

        public float TimeSinceSensed => Time.time - LastSensedTime;
        public bool HasMemory => LastSense != SenseType.None && TimeSinceSensed <= memorySpan;
        public float RemainingTime => HasMemory ? memorySpan - TimeSinceSensed : 0f;

        void OnEnable() => AIDebugView.Register(this);
        void OnDisable() => AIDebugView.Unregister(this);

        public void RecordSeen(Vector3 position) => Record(position, SenseType.Sight);
        public void RecordHeard(Vector3 position) => Record(position, SenseType.Sound);

        void Record(Vector3 position, SenseType sense)
        {
            LastSensedPosition = position;
            LastSensedTime = Time.time;
            LastSense = sense;
        }

        public void Clear()
        {
            LastSense = SenseType.None;
            LastSensedTime = float.NegativeInfinity;
        }

        public void DrawDebug(AIDebugDraw draw)
        {
            if (!HasMemory) return;
            Color c = new Color(1f, 0.4f, 1f);
            Vector3 p = LastSensedPosition + Vector3.up * 0.1f;
            draw.Cross(p, 0.4f, c);
            draw.Line(transform.position + Vector3.up * 0.1f, p, new Color(1f, 0.4f, 1f, 0.4f));
            draw.Label(p + Vector3.up * 0.5f,
                $"bellek ({(LastSense == SenseType.Sight ? "görme" : "ses")}) {RemainingTime:0.0} sn", c);
        }
    }
}
