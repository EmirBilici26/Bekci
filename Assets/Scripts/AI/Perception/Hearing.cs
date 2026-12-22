using System;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// İşitme bileşeni. NoiseSystem'deki ses olaylarını dinler; işitme yarıçapı (x şiddet)
    /// içindeki sesler için Heard olayını tetikler. Sessiz yürüyen oyuncu ses üretmediği için duyulmaz.
    /// </summary>
    public class Hearing : MonoBehaviour, IAIDebugDrawable
    {
        [Min(0f)] public float hearingRadius = 9f;
        [Tooltip("Boşsa her kaynağı duyar; doluysa yalnızca bu nesnenin seslerini")]
        public GameObject onlyFrom;
        public bool drawInDebugView = true;

        public event Action<NoiseEvent> Heard;
        public NoiseEvent LastHeard { get; private set; }
        public bool HasHeardAnything { get; private set; }

        void OnEnable()
        {
            NoiseSystem.NoiseEmitted += OnNoise;
            AIDebugView.Register(this);
        }

        void OnDisable()
        {
            NoiseSystem.NoiseEmitted -= OnNoise;
            AIDebugView.Unregister(this);
        }

        void OnNoise(NoiseEvent e)
        {
            if (!isActiveAndEnabled) return;
            if (onlyFrom != null && e.source != onlyFrom) return;
            Vector3 d = e.position - transform.position;
            d.y = 0f;
            float radius = hearingRadius * Mathf.Max(0f, e.loudness);
            if (d.sqrMagnitude > radius * radius) return;
            LastHeard = e;
            HasHeardAnything = true;
            Heard?.Invoke(e);
        }

        public void DrawDebug(AIDebugDraw draw)
        {
            if (!drawInDebugView) return;
            bool recent = HasHeardAnything && Time.time - LastHeard.time < 0.5f;
            draw.Circle(transform.position + Vector3.up * 0.05f, hearingRadius,
                recent ? new Color(1f, 0.5f, 0f) : new Color(0.3f, 0.6f, 1f, 0.8f), 40);
        }
    }
}
