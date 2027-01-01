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
        static readonly float[] FeelerAngles = { 0f, -35f, 35f };

        /// <summary>İstenen hıza yönelt (bütün davranışların temeli).</summary>
        public static Vector3 Towards(Vehicle v, Vector3 desiredVelocity) => (desiredVelocity - v.Velocity) / v.reactionTime;

        /// <summary>Hedefe azami hızla git.</summary>
        public static Vector3 Seek(Vehicle v, Vector3 target)
        {
            Vector3 to = (target - v.Position).Flat();
            return Towards(v, to.sqrMagnitude < 0.0001f ? Vector3.zero : to.normalized * v.maxSpeed);
        }

        /// <summary>Tehditten uzaklaş. panicDistance dışındaysa kuvvet sıfır.</summary>
        public static Vector3 Flee(Vehicle v, Vector3 threat, float panicDistance = float.PositiveInfinity)
        {
            Vector3 away = (v.Position - threat).Flat();
            if (away.sqrMagnitude > panicDistance * panicDistance) return Vector3.zero;
            if (away.sqrMagnitude < 0.0001f) away = -v.Heading;
            return Towards(v, away.normalized * v.maxSpeed);
        }

        /// <summary>Hedefe yaklaştıkça yavaşla, hedefte dur.</summary>
        public static Vector3 Arrive(Vehicle v, Vector3 target, float slowingRadius)
        {
            Vector3 to = (target - v.Position).Flat();
            float distance = to.magnitude;
            if (distance < 0.05f) return Towards(v, Vector3.zero);
            return Towards(v, to / distance * (v.maxSpeed * Mathf.Clamp01(distance / Mathf.Max(0.01f, slowingRadius))));
        }

        /// <summary>Hedefin gelecekteki konumunu tahmin edip oraya Seek.</summary>
        public static Vector3 Pursuit(Vehicle v, Vector3 targetPosition, Vector3 targetVelocity) =>
            Seek(v, Predict(v, targetPosition, targetVelocity));

        /// <summary>Takipçinin gelecekteki konumundan kaç.</summary>
        public static Vector3 Evade(Vehicle v, Vector3 pursuerPosition, Vector3 pursuerVelocity, float panicDistance) =>
            Flee(v, Predict(v, pursuerPosition, pursuerVelocity), panicDistance);

        /// <summary>Karşılaşana kadar geçecek süre sonunda diğerinin olacağı yer.</summary>
        static Vector3 Predict(Vehicle v, Vector3 position, Vector3 velocity) =>
            position + velocity.Flat() * (position.FlatDistance(v.Position) / Mathf.Max(0.01f, v.maxSpeed + velocity.magnitude));

        /// <summary>Rastgele dolaşma. wanderTarget çemberin üzerindeki yerel hedeftir; çağıran tutar (ref).</summary>
        public static Vector3 Wander(Vehicle v, ref Vector3 wanderTarget, float radius, float distance, float jitter)
        {
            float j = jitter * Time.deltaTime;
            wanderTarget += new Vector3(Random.Range(-1f, 1f) * j, 0f, Random.Range(-1f, 1f) * j);
            wanderTarget = wanderTarget.normalized * radius;
            return Seek(v, v.transform.TransformPoint(wanderTarget + Vector3.forward * distance));
        }

        /// <summary>
        /// Engelden kaçınma: öne ve iki yana uzanan üç duyarga (raycast). Engel yaklaştıkça yüzeyin dikine kuvvet büyür.
        /// </summary>
        public static Vector3 ObstacleAvoidance(Vehicle v, float feelerLength)
        {
            Vector3 origin = v.Position + Vector3.up * 0.5f, total = Vector3.zero;
            foreach (float angle in FeelerAngles)
            {
                float length = angle == 0f ? feelerLength : feelerLength * 0.7f;
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * v.Heading;
                if (!Physics.Raycast(origin, dir, out RaycastHit hit, length, v.obstacleMask, QueryTriggerInteraction.Ignore)) continue;
                Vector3 normal = hit.normal.Flat().normalized;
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
            float Push(float p, float min, float max) => Mathf.Clamp01((min + margin - p) / margin) - Mathf.Clamp01((p - (max - margin)) / margin);
            return new Vector3(Push(v.Position.x, area.xMin, area.xMax), 0f, Push(v.Position.z, area.yMin, area.yMax)) * v.maxSpeed / v.reactionTime;
        }
    }
}
