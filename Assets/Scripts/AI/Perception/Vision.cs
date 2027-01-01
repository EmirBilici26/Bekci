using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Görme bileşeni: sınırlı açı ve mesafeli koni + raycast ile görüş hattı testi.
    /// Engel katmanındaki bir nesne aradaysa hedef görülmez.
    /// Pahalı olduğu için her karede değil checkInterval aralıklarla çalışır.
    /// Robotlar, usta hırsız ve oyuncu (hırsızları görmek için) aynı bileşeni kullanır.
    /// </summary>
    public class Vision : AIBehaviour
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

        Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;
        Vector3 TargetPoint => target.position + Vector3.up * targetHeight;

        float timer, visibleSince;

        void Awake()
        {
            occluderMask = occluderMask.OrLayer("Engel");
            timer = Random.Range(0f, checkInterval); // ajanların kontrolleri aynı kareye yığılmasın
        }

        protected override void OnDisable() { base.OnDisable(); CanSeeTarget = false; }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = checkInterval;
            bool seen = target != null && IsVisible(TargetPoint);
            if (seen && !CanSeeTarget) visibleSince = Time.time;
            CanSeeTarget = seen;
        }

        /// <summary>Görüş durumunu sıfırla (NPC ışınlanınca eski sonuç kullanılmasın), bir sonraki karede yeniden kontrol et.</summary>
        public void ResetSight() { CanSeeTarget = false; timer = 0f; }

        /// <summary>Bir nokta koninin içinde mi ve görüş hattı açık mı?</summary>
        bool IsVisible(Vector3 point)
        {
            Vector3 to = point - EyePosition, flat = to.Flat();
            if (to.magnitude > viewDistance) return false;
            if (flat.sqrMagnitude > 0.0001f && Vector3.Angle(transform.forward.Flat(), flat) > fieldOfView * 0.5f) return false;
            return !Ortak.Blocked(EyePosition, point, occluderMask);
        }

        public override void DrawDebug(AIDebugDraw draw)
        {
            if (!drawInDebugView) return;
            Color c = CanSeeTarget ? new Color(1f, 0.15f, 0.15f) : new Color(1f, 0.9f, 0.2f);
            draw.Cone(transform.position + Vector3.up * 0.1f, transform.forward, fieldOfView, viewDistance, c);
            if (CanSeeTarget && target != null) draw.Line(EyePosition, TargetPoint, c);
        }
    }
}
