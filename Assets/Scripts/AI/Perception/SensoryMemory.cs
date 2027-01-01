using UnityEngine;

namespace Bekci.AI
{
    public enum SenseType { None, Sight, Sound }

    /// <summary>
    /// Duyusal bellek: hedefin en son nerede ve ne zaman algılandığını tutar.
    /// memorySpan saniye yeni algı gelmezse bellek unutulur (Ara → Devriye geçişi buna bağlı).
    /// </summary>
    public class SensoryMemory : AIBehaviour
    {
        [Tooltip("Bu kadar saniye yeni algı gelmezse unut")]
        [Min(0f)] public float memorySpan = 7f;

        public Vector3 LastSensedPosition { get; private set; }
        public bool HasMemory => lastSense != SenseType.None && RemainingTime >= 0f;

        float RemainingTime => memorySpan - (Time.time - lastSensedTime);
        float lastSensedTime;
        SenseType lastSense;

        public void Record(Vector3 position, SenseType sense)
        {
            LastSensedPosition = position;
            lastSensedTime = Time.time;
            lastSense = sense;
        }

        public void Clear() => lastSense = SenseType.None;

        public override void DrawDebug(AIDebugDraw draw)
        {
            if (!HasMemory) return;
            var c = new Color(1f, 0.4f, 1f);
            Vector3 p = LastSensedPosition + Vector3.up * 0.1f;
            draw.Cross(p, 0.4f, c);
            draw.Line(transform.position + Vector3.up * 0.1f, p, new Color(1f, 0.4f, 1f, 0.4f));
            draw.Label(p + Vector3.up * 0.5f, $"bellek ({(lastSense == SenseType.Sight ? "görme" : "ses")}) {RemainingTime:0.0} sn", c);
        }
    }
}
