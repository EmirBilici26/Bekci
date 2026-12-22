using System.Collections.Generic;
using Bekci.AI;
using Bekci.Oyun;
using UnityEngine;

namespace Bekci.NPC
{
    /// <summary>
    /// Yardımcı bekçi — davranış ağacı gelmeden önceki sürüm (Y-05).
    /// Görevde bir rehberlik hedefi varsa (Görev 1): kendi A* yolumuzla önden gider; oyuncu geride kalırsa durup bekler,
    /// oyuncu yaklaşınca devam eder. Kapı açılıp kapanırsa (graf değişti) yolu yeniden hesaplar.
    /// Hedef yoksa oyuncuyu Arrive ile izler (oyuncunun biraz arkasındaki noktaya).
    /// 21–23 Aralık'ta (Y-06, Y-07) bu kararlar davranış ağacına taşınacak; hareket kodu aynen kullanılacak.
    /// </summary>
    [RequireComponent(typeof(Vehicle))]
    public class CompanionController : MonoBehaviour, IAIDebugDrawable
    {
        public enum Mode { Izle, Rehberlik, Bekle, Vardi }

        public PlayerController player;

        [Header("İzle (Arrive)")]
        [Tooltip("Oyuncunun ne kadar arkasında dursun")]
        [Min(0f)] public float followDistance = 2f;
        [Min(0.1f)] public float followSlowingRadius = 2.5f;
        [Tooltip("Hedef noktaya bundan yakınsa dur (oyuncuyu itmesin)")]
        [Min(0f)] public float followStopRadius = 0.6f;
        [Tooltip("Bu uzaklıktan sonra düz Arrive yerine A* yolu kullan")]
        [Min(0f)] public float followPathDistance = 7f;

        [Header("Rehberlik (Görev 1)")]
        [Tooltip("Oyuncu bundan fazla geride kalırsa bekle")]
        [Min(0f)] public float waitDistance = 6f;
        [Tooltip("Beklerken oyuncu bu kadar yaklaşınca devam et")]
        [Min(0f)] public float resumeDistance = 3.5f;
        [Tooltip("Oyuncudan en fazla bu kadar uzaklaşabilir (ödev: ~15 birim)")]
        [Min(0f)] public float leashDistance = 15f;
        [Min(0.1f)] public float repathInterval = 1f;

        public PathFollower follower = new PathFollower();

        public Mode CurrentMode { get; private set; } = Mode.Izle;
        public string Reason { get; private set; } = "";

        Vehicle vehicle;
        readonly List<Vector3> path = new List<Vector3>();
        Transform currentGuideTarget;
        bool pathDirty = true;
        float repathTimer;
        float lastPathCost;
        int repathCount;

        void Awake() => vehicle = GetComponent<Vehicle>();

        void OnEnable()
        {
            AIDebugView.Register(this);
            if (GridGraph.Instance != null) GridGraph.Instance.GraphChanged += OnGraphChanged;
        }

        void Start()
        {
            // GridGraph Awake'i OnEnable'dan sonra olmuş olabilir: aboneliği garantiye al
            if (GridGraph.Instance != null)
            {
                GridGraph.Instance.GraphChanged -= OnGraphChanged;
                GridGraph.Instance.GraphChanged += OnGraphChanged;
            }
        }

        void OnDisable()
        {
            AIDebugView.Unregister(this);
            if (GridGraph.Instance != null) GridGraph.Instance.GraphChanged -= OnGraphChanged;
        }

        void OnGraphChanged(Bounds b)
        {
            pathDirty = true;
            Debug.Log("[Yardımcı] Graf değişti, yol yeniden hesaplanacak.");
        }

        void Update()
        {
            if (player == null) return;
            Quest q = QuestManager.Instance != null ? QuestManager.Instance.Current : null;
            Transform guide = (q != null && q.IsActive) ? q.guideTarget : null;

            if (guide != currentGuideTarget)
            {
                currentGuideTarget = guide;
                pathDirty = true;
            }

            if (guide != null) UpdateGuide(guide);
            else UpdateFollow();
        }

        // ---------- Rehberlik ----------
        void UpdateGuide(Transform guide)
        {
            float toPlayer = FlatDistance(transform.position, player.transform.position);

            // Bekleme kararı (histerezisli): geride kalırsa dur, yaklaşınca devam et
            if (CurrentMode == Mode.Bekle)
            {
                if (toPlayer <= resumeDistance) SetMode(Mode.Rehberlik, "oyuncu yetişti");
            }
            else if (toPlayer > waitDistance && CurrentMode != Mode.Vardi)
            {
                SetMode(Mode.Bekle, toPlayer > leashDistance ? "oyuncu çok uzakta" : "oyuncu geride kaldı");
            }
            else if (CurrentMode == Mode.Izle)
            {
                SetMode(Mode.Rehberlik, "görevin hedefi var");
            }

            repathTimer -= Time.deltaTime;
            if (pathDirty || (CurrentMode == Mode.Rehberlik && !follower.HasPath && repathTimer <= 0f))
                Repath(guide.position);

            switch (CurrentMode)
            {
                case Mode.Bekle:
                    vehicle.AddForce(SteeringBehaviors.Arrive(vehicle, transform.position, 1f));
                    vehicle.FaceTowards(player.transform.position, 360f);
                    break;

                case Mode.Rehberlik:
                    vehicle.AddForce(follower.Calculate(vehicle));
                    if (follower.IsFinished) SetMode(Mode.Vardi, "hedefe ulaştı");
                    break;

                case Mode.Vardi:
                    vehicle.AddForce(SteeringBehaviors.Arrive(vehicle, guide.position, followSlowingRadius));
                    if (vehicle.Speed < 0.2f) vehicle.FaceTowards(player.transform.position, 360f);
                    if (FlatDistance(transform.position, guide.position) > 2f) SetMode(Mode.Rehberlik, "hedeften uzaklaştı");
                    break;
            }
        }

        void Repath(Vector3 destination)
        {
            pathDirty = false;
            repathTimer = repathInterval;
            if (GridGraph.Instance == null) return;
            if (GridGraph.Instance.FindPath(transform.position, destination, path))
            {
                follower.SetPath(path);
                lastPathCost = GridGraph.Instance.EstimateCost(transform.position, path);
                repathCount++;
                Debug.Log($"[Yardımcı] Yol bulundu: {path.Count} nokta, maliyet ≈ {lastPathCost:0.0}, " +
                          $"açılan düğüm {GridGraph.Instance.LastStats.expanded}");
            }
            else
            {
                follower.Clear();
                Debug.LogWarning("[Yardımcı] Hedefe yol yok!");
            }
        }

        // ---------- İzle ----------
        void UpdateFollow()
        {
            if (CurrentMode != Mode.Izle) SetMode(Mode.Izle, "görev rolü yok");

            Vector3 behind = player.transform.position - player.transform.forward * followDistance;
            float toTarget = FlatDistance(transform.position, behind);
            float toPlayer = FlatDistance(transform.position, player.transform.position);

            bool blocked = Physics.Linecast(transform.position + Vector3.up * 0.5f, player.transform.position + Vector3.up * 0.5f,
                vehicle.obstacleMask, QueryTriggerInteraction.Ignore);

            if (toPlayer > followPathDistance || blocked)
            {
                // Uzak ya da arada duvar var: A* yolu ile oyuncuya git
                repathTimer -= Time.deltaTime;
                if (pathDirty || repathTimer <= 0f || !follower.HasPath) Repath(player.transform.position);
                vehicle.AddForce(follower.Calculate(vehicle));
                return;
            }

            follower.Clear();
            if (toTarget > followStopRadius && toPlayer > followDistance * 0.75f)
                vehicle.AddForce(SteeringBehaviors.Arrive(vehicle, behind, followSlowingRadius));
            else
            {
                vehicle.AddForce(SteeringBehaviors.Arrive(vehicle, transform.position, 0.5f)); // dur
                if (vehicle.Speed < 0.2f) vehicle.FaceTowards(player.transform.position + player.transform.forward * 3f, 270f);
            }
        }

        void SetMode(Mode m, string reason)
        {
            if (CurrentMode == m) return;
            Debug.Log($"[Yardımcı] {CurrentMode} → {m} ({reason})");
            CurrentMode = m;
            Reason = reason;
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        public void DrawDebug(AIDebugDraw draw)
        {
            Color c = new Color(0.3f, 1f, 0.5f);
            follower.DrawDebug(draw, transform.position, c);
            string extra = follower.HasPath ? $"\nyol maliyeti ≈ {lastPathCost:0.0} · yeniden yol: {repathCount}" : "";
            draw.Label(transform.position + Vector3.up * 2.4f, $"Yardımcı: {ModeName(CurrentMode)}\n({Reason}){extra}", c);
            if (CurrentMode == Mode.Rehberlik || CurrentMode == Mode.Bekle)
                draw.Circle(transform.position + Vector3.up * 0.05f, waitDistance, new Color(0.3f, 1f, 0.5f, 0.35f), 32);
        }

        static string ModeName(Mode m)
        {
            switch (m)
            {
                case Mode.Izle: return "İzle (Arrive)";
                case Mode.Rehberlik: return "Görev rolü: rehberlik";
                case Mode.Bekle: return "Bekle";
                default: return "Hedefte bekliyor";
            }
        }
    }
}
