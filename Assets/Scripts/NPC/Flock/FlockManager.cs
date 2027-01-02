using System.Collections.Generic;
using Bekci.AI;
using Bekci.Oyun;
using UnityEngine;

namespace Bekci.NPC
{
    /// <summary>
    /// Drone sürüsü (Görev 4, G-04…G-07). Her drone için: ayrılma + hizalanma + birleşme,
    /// oyuncudan ve yardımcıdan kaçma (Flee), engelden kaçınma, bölge sınırı.
    /// İstasyonun yakınına gelen drone şarj sinyaline yönelir ve park eder.
    /// Komşular FlockGrid ile bulunur.
    /// </summary>
    public class FlockManager : AIBehaviour, IQuestParticipant
    {
        public FlockDrone[] drones;
        public PlayerController player;
        public Vehicle companion;
        [Tooltip("Sürünün çıkmayacağı bölge (x, z)")]
        public Rect area;

        [Header("Şarj istasyonu")]
        public Transform station;
        [Tooltip("Bu mesafeye giren drone park eder")]
        [Min(0f)] public float dockRadius = 2.6f;
        [Tooltip("Bu mesafede drone istasyona kendiliğinden yönelir")]
        [Min(0f)] public float attractRadius = 5.5f;

        [Header("Hızlar")]
        [Min(0f)] public float calmSpeed = 1.2f;
        [Min(0f)] public float fleeSpeed = 4f;

        [Header("Komşuluk")]
        [Min(0.1f)] public float neighbourRadius = 5f;
        [Min(0.1f)] public float separationRadius = 1.5f;

        [Header("Tehdit")]
        [Min(0f)] public float playerFleeRadius = 5f;
        [Min(0f)] public float companionFleeRadius = 2.5f;

        [Header("Çarpma")]
        [Tooltip("Oyuncuya bu kadar yaklaşan drone çarpmış sayılır")]
        [Min(0f)] public float hitDistance = 0.7f;
        [Min(0f)] public float hitDamage = 8f;

        [Header("Ağırlıklar")]
        [Min(0f)] public float separationWeight = 1.6f;
        [Min(0f)] public float alignmentWeight = 0.6f;
        [Min(0f)] public float cohesionWeight = 0.7f;
        [Min(0f)] public float fleeWeight = 1.3f;
        [Min(0f)] public float wanderWeight = 0.4f;
        [Min(0f)] public float stationWeight = 1.2f;
        [Min(0f)] public float avoidWeight = 1.6f;
        [Min(0f)] public float containWeight = 1.8f;

        public bool Active { get; private set; }
        public int DockedCount { get; private set; }
        /// <summary>Park etmemiş drone'ların ortası.</summary>
        public Vector3 Centre { get; private set; }
        /// <summary>Son karede bakılan komşu sayısı (ölçüm ve F1 için).</summary>
        public int NeighbourChecks { get; private set; }

        FlockGrid<Vehicle> grid;
        readonly List<Vehicle> neighbours = new List<Vehicle>();
        readonly HashSet<Vehicle> alarmed = new HashSet<Vehicle>();

        void Awake() => grid = new FlockGrid<Vehicle>(neighbourRadius);

        void Update()
        {
            if (drones == null) return;
            if (!Active)
            {
                foreach (FlockDrone d in drones) if (d.Docked) Park(d); // görev bitince de park yerine otursun
                return;
            }

            // 1) Izgarayı ve tehdit durumunu güncelle
            grid.Clear();
            alarmed.Clear();
            Vector3 sum = Vector3.zero;
            int free = 0;
            foreach (FlockDrone d in drones)
            {
                if (d.Docked) continue;
                d.Threatened = IsNear(d, player.transform.position, playerFleeRadius) ||
                               (companion != null && IsNear(d, companion.Position, companionFleeRadius));
                if (d.Threatened) alarmed.Add(d.Vehicle);
                if (Vector3.Distance(d.Vehicle.Position, player.transform.position) <= hitDistance) player.Health.Hit(hitDamage, d.name);
                grid.Add(d.Vehicle.Position, d.Vehicle);
                sum += d.Vehicle.Position;
                free++;
            }
            if (free > 0) Centre = sum / free;

            // 2) Her drone için kuvvetleri topla
            NeighbourChecks = 0;
            foreach (FlockDrone d in drones)
                if (d.Docked) Park(d); else Steer(d);
        }

        void Steer(FlockDrone d)
        {
            Vehicle v = d.Vehicle;
            float toStation = v.Position.FlatDistance(station.position);
            if (toStation <= dockRadius) { Dock(d); return; }

            grid.Query(v.Position, neighbourRadius, neighbours);
            NeighbourChecks += neighbours.Count;

            // Telaş bulaşır: yakınında kaçan varsa o da hızlanır, sürü kopmaz
            bool hurry = d.Threatened || neighbours.Exists(alarmed.Contains);
            v.maxSpeed = Mathf.MoveTowards(v.maxSpeed, hurry ? fleeSpeed : calmSpeed, 6f * Time.deltaTime);

            v.AddForce(FlockingBehaviors.Separation(v, neighbours, separationRadius) * separationWeight);
            v.AddForce(FlockingBehaviors.Alignment(v, neighbours) * alignmentWeight);
            v.AddForce(FlockingBehaviors.Cohesion(v, neighbours) * cohesionWeight);

            v.AddForce(SteeringBehaviors.Flee(v, player.transform.position, playerFleeRadius) * fleeWeight);
            if (companion != null) v.AddForce(SteeringBehaviors.Flee(v, companion.Position, companionFleeRadius) * fleeWeight);

            if (toStation <= attractRadius) v.AddForce(SteeringBehaviors.Seek(v, station.position) * stationWeight);
            else if (!hurry) v.AddForce(SteeringBehaviors.Wander(v, ref d.wanderTarget, 1.5f, 2.5f, 12f) * wanderWeight);

            v.AddForce(SteeringBehaviors.ObstacleAvoidance(v, 1.8f) * avoidWeight);
            v.AddForce(SteeringBehaviors.Containment(v, area, 2f) * containWeight);
        }

        void Dock(FlockDrone d)
        {
            // Park yerleri: ortada 3, dış halkada 7
            int i = DockedCount++;
            bool inner = i < 3;
            float angle = inner ? i * Mathf.PI * 2f / 3f : (i - 3) * Mathf.PI * 2f / Mathf.Max(1, drones.Length - 3);
            float r = inner ? 0.75f : 2.1f;
            d.DockPoint = station.position + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
            d.Docked = true;
            d.Threatened = false;
            d.Vehicle.maxSpeed = 2f;
            Debug.Log($"[Sürü] {d.name} istasyona girdi ({DockedCount}/{drones.Length})");
        }

        void Park(FlockDrone d) => d.Vehicle.AddForce(SteeringBehaviors.Arrive(d.Vehicle, d.DockPoint, 1f));

        /// <summary>Sürünün ortasından en uzaktaki, park etmemiş drone (yardımcı bunu geri sürer).</summary>
        public FlockDrone FindStray(float minDistance)
        {
            FlockDrone best = null;
            float bestD = minDistance;
            foreach (FlockDrone d in drones)
            {
                if (d.Docked) continue;
                float dist = d.Vehicle.Position.FlatDistance(Centre);
                if (dist > bestD) { bestD = dist; best = d; }
            }
            return best;
        }

        static bool IsNear(FlockDrone d, Vector3 p, float r) => d.Vehicle.Position.FlatDistance(p) <= r;

        // ---------- IQuestParticipant ----------
        public void ResetToStart()
        {
            Active = true;
            DockedCount = 0;
            foreach (FlockDrone d in drones)
            {
                d.ResetToStart();
                d.Vehicle.maxSpeed = calmSpeed;
            }
        }

        public void OnQuestEnded()
        {
            Active = false;
            foreach (FlockDrone d in drones) d.Vehicle.Stop();
        }

        // ---------- F1 ----------
        public override void DrawDebug(AIDebugDraw draw)
        {
            if (!Active) return;
            Vector3 lift = Vector3.up * 0.1f;
            draw.Circle(station.position + lift, dockRadius, new Color(0.3f, 1f, 0.5f), 32);
            draw.Circle(station.position + lift, attractRadius, new Color(0.3f, 1f, 0.5f, 0.4f), 32);
            draw.Circle(player.transform.position + lift, playerFleeRadius, new Color(1f, 0.4f, 0.3f, 0.6f), 32);
            if (companion != null) draw.Circle(companion.Position + lift, companionFleeRadius, new Color(1f, 0.4f, 0.3f, 0.4f), 24);
            foreach (FlockDrone d in drones)
            {
                if (d.Docked) continue;
                Vector3 p = d.Vehicle.Position + lift;
                draw.Arrow(p, p + d.Vehicle.Velocity * 0.6f, d.Threatened ? new Color(1f, 0.4f, 0.2f) : new Color(0.5f, 0.9f, 1f));
                draw.Line(p, Centre + lift, new Color(0.5f, 0.9f, 1f, 0.15f));
            }
            if (DockedCount < drones.Length)
            {
                draw.Cross(Centre + lift, 0.4f, new Color(0.5f, 0.9f, 1f));
                draw.Label(Centre + Vector3.up * 3f, $"Sürü: ayrılma + hizalanma + birleşme\nkomşu kontrolü {NeighbourChecks} (ızgarasız {drones.Length * drones.Length})", new Color(0.6f, 0.9f, 1f));
            }
        }
    }
}
