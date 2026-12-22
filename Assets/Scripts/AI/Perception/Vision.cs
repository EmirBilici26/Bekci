using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Görme bileşeni: sınırlı açı ve mesafeli koni + raycast ile görüş hattı testi.
    /// Engel katmanındaki bir nesne aradaysa hedef görülmez.
    /// Pahalı olduğu için her karede değil checkInterval aralıklarla çalışır.
    /// Robotlar, usta hırsız ve oyuncu (hırsızları görmek için) aynı bileşeni kullanır.
    /// </summary>
    public class Vision : MonoBehaviour, IAIDebugDrawable
    {
        [Header("Koni")]
        [Range(1f, 360f)] public float fieldOfView = 90f;
        [Min(0f)] public float viewDistance = 10f;
        [Min(0f)] public float eyeHeight = 1.5f;

        [Header("Hedef")]
        public Transform target;
        [Tooltip("Hedefin hangi yüksekliğine bakılacak (kapsül ortası)")]
        public float targetHeight = 1.0f;

        [Header("Performans / katmanlar")]
        [Min(0.01f)] public float checkInterval = 0.1f;
        [Tooltip("Görüşü kesen katmanlar (Engel)")]
        public LayerMask occluderMask;
        public bool drawInDebugView = true;

        /// <summary>Son kontrolde hedef görüldü mü?</summary>
        public bool CanSeeTarget { get; private set; }
        /// <summary>Hedef kesintisiz kaç saniyedir görülüyor (görülmüyorsa 0).</summary>
        public float TimeVisible => CanSeeTarget ? Time.time - visibleSince : 0f;
        public Vector3 LastSeenPosition { get; private set; }
        public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;

        float timer;
        float visibleSince;

        void Awake()
        {
            if (occluderMask.value == 0) occluderMask = LayerMask.GetMask("Engel");
            timer = Random.Range(0f, checkInterval); // ajanların kontrolleri aynı kareye yığılmasın
        }

        void OnEnable() => AIDebugView.Register(this);
        void OnDisable() { AIDebugView.Unregister(this); CanSeeTarget = false; }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = checkInterval;

            bool seen = target != null && IsVisible(target.position + Vector3.up * targetHeight);
            if (seen && !CanSeeTarget) visibleSince = Time.time;
            CanSeeTarget = seen;
            if (seen) LastSeenPosition = target.position;
        }

        /// <summary>Görüş durumunu sıfırla (NPC ışınlanınca eski sonuç kullanılmasın), bir sonraki karede yeniden kontrol et.</summary>
        public void ResetSight()
        {
            CanSeeTarget = false;
            timer = 0f;
        }

        /// <summary>Bir nokta koninin içinde mi ve görüş hattı açık mı?</summary>
        public bool IsVisible(Vector3 point)
        {
            Vector3 eye = EyePosition;
            Vector3 to = point - eye;
            float distance = to.magnitude;
            if (distance > viewDistance) return false;

            Vector3 flat = new Vector3(to.x, 0f, to.z);
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (flat.sqrMagnitude > 0.0001f && Vector3.Angle(forward, flat) > fieldOfView * 0.5f) return false;

            return !Physics.Raycast(eye, to / Mathf.Max(distance, 0.0001f), distance, occluderMask,
                QueryTriggerInteraction.Ignore);
        }

        public void DrawDebug(AIDebugDraw draw)
        {
            if (!drawInDebugView) return;
            Color c = CanSeeTarget ? new Color(1f, 0.15f, 0.15f) : new Color(1f, 0.9f, 0.2f);
            draw.Cone(transform.position + Vector3.up * 0.1f, transform.forward, fieldOfView, viewDistance, c);
            if (CanSeeTarget && target != null)
                draw.Line(EyePosition, target.position + Vector3.up * targetHeight, c);
        }
    }
}
