using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Ses olayı (ilk gün anlaşılan arayüz): konum, şiddet, kaynak, zaman.
    /// loudness 1 = normal koşma sesi; Hearing yarıçapı bununla çarpılır.
    /// </summary>
    public struct NoiseEvent
    {
        public Vector3 position;
        public float loudness;
        public GameObject source;
        public float time;
    }

    /// <summary>Ses olaylarının dağıtıcısı. Oyuncu koşunca Emit çağırır; tüm Hearing bileşenleri dinler.</summary>
    public static class NoiseSystem
    {
        public static event Action<NoiseEvent> NoiseEmitted;

        /// <summary>F1 görünümü için son sesler (kısa süre ekranda halka olarak çizilir).</summary>
        public static readonly List<NoiseEvent> Recent = new List<NoiseEvent>();
        public const float RecentLifetime = 0.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { NoiseEmitted = null; Recent.Clear(); }

        public static void Emit(Vector3 position, float loudness, GameObject source)
        {
            var e = new NoiseEvent { position = position, loudness = loudness, source = source, time = Time.time };
            Recent.Add(e);
            if (Recent.Count > 32) Recent.RemoveAt(0);
            NoiseEmitted?.Invoke(e);
        }
    }

    /// <summary>
    /// İşitme bileşeni. İşitme yarıçapı (x şiddet) içindeki sesler için Heard olayını tetikler.
    /// Sessiz yürüyen oyuncu ses üretmediği için duyulmaz.
    /// </summary>
    public class Hearing : AIBehaviour
    {
        [Min(0f)] public float hearingRadius = 9f;
        [Tooltip("Boşsa her kaynağı duyar; doluysa yalnızca bu nesnenin seslerini")]
        public GameObject onlyFrom;
        public bool drawInDebugView = true;

        public event Action<NoiseEvent> Heard;
        float lastHeardTime = float.NegativeInfinity;

        protected override void OnEnable() { base.OnEnable(); NoiseSystem.NoiseEmitted += OnNoise; }
        protected override void OnDisable() { base.OnDisable(); NoiseSystem.NoiseEmitted -= OnNoise; }

        void OnNoise(NoiseEvent e)
        {
            if (onlyFrom != null && e.source != onlyFrom) return;
            if (e.position.FlatDistance(transform.position) > hearingRadius * Mathf.Max(0f, e.loudness)) return;
            lastHeardTime = e.time;
            Heard?.Invoke(e);
        }

        public override void DrawDebug(AIDebugDraw draw)
        {
            if (!drawInDebugView) return;
            bool recent = Time.time - lastHeardTime < 0.5f;
            draw.Circle(transform.position + Vector3.up * 0.05f, hearingRadius,
                recent ? new Color(1f, 0.5f, 0f) : new Color(0.3f, 0.6f, 1f, 0.8f), 40);
        }
    }
}
