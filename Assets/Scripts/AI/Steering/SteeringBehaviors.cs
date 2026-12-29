using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Reynolds steering davranışları. Her metot bir kuvvet döndürür; Vehicle.AddForce ile uygulanır.
    /// Kuvvet = (istenen hız - mevcut hız) / tepki süresi. Vehicle.maxForce ile kırpılır.
    /// Kaynak: Reynolds (1999) "Steering Behaviors For Autonomous Characters"; Buckland (2005) 3. bölüm.
    /// </summary>
    public static class SteeringBehaviors
    {
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        static Vector3 SteerTowards(Vehicle v, Vector3 desiredVelocity)
        {
            return (desiredVelocity - v.Velocity) / v.reactionTime;
        }

        /// <summary>Hedefe azami hızla git.</summary>
        public static Vector3 Seek(Vehicle v, Vector3 target)
        {
            Vector3 to = Flat(target - v.Position);
            if (to.sqrMagnitude < 0.0001f) return SteerTowards(v, Vector3.zero);
            return SteerTowards(v, to.normalized * v.maxSpeed);
        }

        /// <summary>Tehditten uzaklaş. panicDistance dışındaysa kuvvet sıfır.</summary>
        public static Vector3 Flee(Vehicle v, Vector3 threat, float panicDistance = float.PositiveInfinity)
        {
            Vector3 away = Flat(v.Position - threat);
            if (away.sqrMagnitude > panicDistance * panicDistance) return Vector3.zero;
            if (away.sqrMagnitude < 0.0001f) away = -v.Heading;
            return SteerTowards(v, away.normalized * v.maxSpeed);
        }

        /// <summary>Hedefe yaklaştıkça yavaşla, hedefte dur.</summary>
        public static Vector3 Arrive(Vehicle v, Vector3 target, float slowingRadius)
        {
            Vector3 to = Flat(target - v.Position);
            float distance = to.magnitude;
            if (distance < 0.05f) return SteerTowards(v, Vector3.zero);
            float speed = v.maxSpeed * Mathf.Clamp01(distance / Mathf.Max(0.01f, slowingRadius));
            return SteerTowards(v, to / distance * speed);
        }

        /// <summary>Hedefin gelecekteki konumunu tahmin edip oraya Seek.</summary>
        public static Vector3 Pursuit(Vehicle v, Vector3 targetPosition, Vector3 targetVelocity)
        {
            Vector3 to = Flat(targetPosition - v.Position);
            float lookAhead = to.magnitude / Mathf.Max(0.01f, v.maxSpeed + targetVelocity.magnitude);
            return Seek(v, targetPosition + Flat(targetVelocity) * lookAhead);
        }

        /// <summary>Takipçinin gelecekteki konumundan kaç.</summary>
        public static Vector3 Evade(Vehicle v, Vector3 pursuerPosition, Vector3 pursuerVelocity, float panicDistance)
        {
            Vector3 to = Flat(pursuerPosition - v.Position);
            float lookAhead = to.magnitude / Mathf.Max(0.01f, v.maxSpeed + pursuerVelocity.magnitude);
            return Flee(v, pursuerPosition + Flat(pursuerVelocity) * lookAhead, panicDistance);
        }

        /// <summary>
        /// Rastgele dolaşma. wanderTarget çemberin üzerindeki yerel hedeftir; çağıran tutar (ref).
        /// </summary>
        public static Vector3 Wander(Vehicle v, ref Vector3 wanderTarget, float radius, float distance, float jitter)
        {
            float j = jitter * Time.deltaTime;
            wanderTarget += new Vector3(Random.Range(-1f, 1f) * j, 0f, Random.Range(-1f, 1f) * j);
            wanderTarget = wanderTarget.normalized * radius;
            Vector3 local = wanderTarget + Vector3.forward * distance;
            Vector3 world = v.transform.TransformPoint(local);
            return Seek(v, world);
        }

        static readonly float[] FeelerAngles = { 0f, -35f, 35f };

        /// <summary>
        /// Engelden kaçınma: öne ve iki yana uzanan üç duyarga (raycast). Engel yaklaştıkça yüzeyin dikine kuvvet büyür.
        /// </summary>
        public static Vector3 ObstacleAvoidance(Vehicle v, float feelerLength)
        {
            Vector3 origin = v.Position + Vector3.up * 0.5f;
            Vector3 total = Vector3.zero;
            foreach (float angle in FeelerAngles)
            {
                float length = angle == 0f ? feelerLength : feelerLength * 0.7f;
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * v.Heading;
                if (!Physics.Raycast(origin, dir, out RaycastHit hit, length, v.obstacleMask, QueryTriggerInteraction.Ignore)) continue;
                Vector3 normal = Flat(hit.normal).normalized;
                // Duvara dik gidiyorsa bir yana kır: tam karşıdan gelen itme aracı olduğu yerde durdurur
                Vector3 side = Vector3.Cross(Vector3.up, normal);
                if (Vector3.Dot(side, v.Heading) < 0f) side = -side;
                total += (normal + side * 0.6f) * (1f - hit.distance / length);
            }
            return total * v.maxSpeed / v.reactionTime;
        }

        /// <summary>Dikdörtgen bölgenin (x, z) dışına çıkmayı önler: kenara margin'den yakınsa içeri iter.</summary>
        public static Vector3 Containment(Vehicle v, Rect area, float margin)
        {
            Vector3 p = v.Position, push = Vector3.zero;
            float m = Mathf.Max(0.01f, margin);
            push.x = Mathf.Clamp01((area.xMin + m - p.x) / m) - Mathf.Clamp01((p.x - (area.xMax - m)) / m);
            push.z = Mathf.Clamp01((area.yMin + m - p.z) / m) - Mathf.Clamp01((p.z - (area.yMax - m)) / m);
            return push * v.maxSpeed / v.reactionTime;
        }

        /// <summary>İstenen hıza yönelt (sürü davranışlarının ortak yardımcısı).</summary>
        public static Vector3 Towards(Vehicle v, Vector3 desiredVelocity) => SteerTowards(v, Flat(desiredVelocity));
    }
}
