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
    }
}
