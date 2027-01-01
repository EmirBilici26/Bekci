using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Kendi araç modelimiz (Reynolds). Kütle, azami hız ve azami kuvvetle hareket eder.
    /// Karar katmanı (FSM, yardımcı, sürü...) her karede AddForce ile steering kuvveti verir;
    /// Vehicle kuvvetleri toplar, ivmeyi hesaplar ve konumu günceller.
    /// Duvarlara çarpınca duvar boyunca kayar (SphereCast ile).
    /// Çalışma sırası 100: beyinlerin Update'inden sonra çalışır, böylece aynı karede verilen kuvvet uygulanır.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public class Vehicle : MonoBehaviour
    {
        [Header("Araç parametreleri")]
        [Min(0.01f)] public float mass = 1f;
        [Min(0f)] public float maxSpeed = 3f;
        [Min(0f)] public float maxForce = 20f;
        [Tooltip("İstenen hıza ne kadar sürede ulaşmaya çalışsın (sn). Küçük değer = daha çevik.")]
        [Min(0.01f)] public float reactionTime = 0.2f;
        [Tooltip("Görsel dönüş hızı (derece/sn)")]
        [Min(0f)] public float turnSpeed = 540f;

        [Header("Çarpışma (duvar boyunca kayma)")]
        public LayerMask obstacleMask;
        [Min(0.05f)] public float radius = 0.35f;

        [Header("Zemin (rampa, platform)")]
        public LayerMask groundMask;
        [Tooltip("Zemin yüksekliğine uyum hızı (birim/sn)")]
        [Min(0f)] public float groundFollowSpeed = 6f;

        const float Skin = 0.02f; // duvarla arada bırakılan pay

        public Vector3 Velocity { get; private set; }
        public float Speed => Velocity.magnitude;
        public Vector3 Position => transform.position;
        public Vector3 Heading => Velocity.sqrMagnitude > 0.0001f ? Velocity.normalized : transform.forward;

        Vector3 accumulatedForce;

        void Awake()
        {
            obstacleMask = obstacleMask.OrLayer("Engel");
            groundMask = groundMask.OrLayer("Yer");
        }

        /// <summary>Bu kare için steering kuvveti ekle (birden fazla davranış toplanabilir).</summary>
        public void AddForce(Vector3 force) => accumulatedForce += force.Flat();

        public void Stop() => Velocity = accumulatedForce = Vector3.zero;

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            Stop();
            transform.SetPositionAndRotation(FollowGround(position, float.PositiveInfinity), rotation);
        }

        /// <summary>Bir noktaya doğru yerinde dön (dururken etrafa bakmak için).</summary>
        public void FaceTowards(Vector3 point, float degreesPerSecond) => Turn((point - transform.position).Flat(), 0.0001f, degreesPerSecond);

        /// <summary>Yöne doğru dön; yön vektörü çok kısaysa (minSqr) dönme.</summary>
        void Turn(Vector3 direction, float minSqr, float degreesPerSecond)
        {
            if (direction.sqrMagnitude > minSqr)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), degreesPerSecond * Time.deltaTime);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 force = Vector3.ClampMagnitude(accumulatedForce, maxForce);
            accumulatedForce = Vector3.zero;
            Vector3 velocity = Vector3.ClampMagnitude((Velocity + force / mass * dt).Flat(), maxSpeed);

            Vector3 move = SlideAlongWalls(velocity * dt);
            Velocity = move / dt;
            transform.position = FollowGround(transform.position + move, groundFollowSpeed * dt);
            Turn(velocity, 0.04f, turnSpeed);
        }

        /// <summary>Steering yatay düzlemde çalışır; yükseklik yalnızca alttaki zeminden gelir.</summary>
        Vector3 FollowGround(Vector3 position, float maxDelta)
        {
            if (Physics.Raycast(position + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 5f, groundMask, QueryTriggerInteraction.Ignore))
                position.y = Mathf.MoveTowards(position.y, hit.point.y, maxDelta);
            return position;
        }

        /// <summary>Hareket yönünde engel varsa hareketin duvara dik bileşenini siler.</summary>
        Vector3 SlideAlongWalls(Vector3 move)
        {
            Vector3 origin = transform.position + Vector3.up * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                float distance = move.magnitude;
                if (distance < 0.0001f) return Vector3.zero;
                if (!Physics.SphereCast(origin, radius, move / distance, out RaycastHit hit, distance + Skin, obstacleMask, QueryTriggerInteraction.Ignore))
                    return move;
                Vector3 normal = hit.normal.Flat();
                if (normal.sqrMagnitude < 0.0001f) return Vector3.zero;
                move = Vector3.ProjectOnPlane(move, normal.normalized);
            }
            return Vector3.zero; // iki kez çarptı (köşe): bu kare dur
        }
    }
}
