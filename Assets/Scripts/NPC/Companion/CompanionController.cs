using System.Collections.Generic;
using Bekci.AI;
using Bekci.AI.BT;
using Bekci.Oyun;
using UnityEngine;

namespace Bekci.NPC
{
    /// <summary>
    /// Yardımcı bekçi. Karar: davranış ağacı (Y-06, Y-07); hareket: Vehicle + steering + kendi A* yolumuz.
    /// Kök Selector: 1) Uyarı (telsiz)  2) Görev rolü (Görev 1-4)  3) İzle.
    /// Bulanık mantığa bağlı "Müdahale" dalı can sistemiyle birlikte eklenecek (Y-08, Y-15, Y-16).
    /// Görev 1: hedefe önden gider; oyuncu geride kalırsa durup bekler. Kapı açılıp kapanırsa yolu yeniden hesaplar.
    /// Görev 2: robot yaklaşınca en yakın saklanma yerini işaretler.
    /// Görev 3: hırsızın öbür yanına geçip kaçış yolunu kapatır, saklanırsa yerini telsizden söyler.
    /// Görev 4: ikinci çoban; sürüden kopan drone'u geri sürer.
    /// Rolü yoksa oyuncuyu Arrive ile izler (biraz arkasındaki noktaya).
    /// </summary>
    [RequireComponent(typeof(Vehicle))]
    public class CompanionController : AIBehaviour
    {
        public enum Mode { Izle, Rehberlik, Bekle, Vardi, Isaretle, YolKes, Coban }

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

        [Header("Görev 2-4 rolleri")]
        [Tooltip("Robot oyuncuya bu kadar yaklaşınca saklanma yeri işaretlenir")]
        [Min(0f)] public float robotWarnDistance = 10f;
        [Tooltip("Görev 2'de işaretin aranacağı bölge (x, z)")]
        public Rect galleryArea = new Rect(28f, 30f, 28f, 30f);
        [Tooltip("Saklanma yeri işareti (sahnedeki parlak halka)")]
        public Transform hideMarker;
        [Tooltip("Görev 3: hırsızın ne kadar ötesinde dursun")]
        [Min(0f)] public float cutOffDistance = 6f;
        [Tooltip("Görev 4: sürünün ne kadar arkasında dursun")]
        [Min(0f)] public float herdDistance = 5f;
        [Min(0f)] public float radioCooldown = 7f;

        public PathFollower follower = new PathFollower();

        public Mode CurrentMode { get; private set; } = Mode.Izle;

        Vehicle vehicle;
        Node tree;
        readonly Blackboard board = new Blackboard();
        readonly List<string> trace = new List<string>(); // bu karede çalışan BT düğümleri (F1)
        Transform currentGuideTarget;
        Vector3 goPoint;
        bool pathDirty = true;
        float repathTimer, lastPathCost;
        int repathCount;
        string reason = "";

        // Kısaltmalar
        Vector3 Pos => transform.position;
        Vector3 PlayerPos => player.transform.position;
        float PlayerDistance => Pos.FlatDistance(PlayerPos);
        ApprenticeThief Thief => board.Get<ApprenticeThief>("hırsız");
        FlockManager Flock => board.Get<FlockManager>("sürü");
        Transform Guide => board.Get<Transform>("hedef");

        void Awake()
        {
            vehicle = GetComponent<Vehicle>();
            tree = BuildTree();
        }

        protected override void OnEnable() { base.OnEnable(); GridGraph.GraphChanged += OnGraphChanged; }
        protected override void OnDisable() { base.OnDisable(); GridGraph.GraphChanged -= OnGraphChanged; }

        void OnGraphChanged(Bounds b)
        {
            pathDirty = true;
            Debug.Log("[Yardımcı] Graf değişti, yol yeniden hesaplanacak.");
        }

        // ---------- Davranış ağacı ----------
        Node BuildTree() => new Selector("Kök",
            new Sequence("Uyarı",
                new Condition("Hırsız saklandı mı?", () => Thief != null && Thief.IsHidden && Thief.CurrentSpot != null),
                new Cooldown(radioCooldown, () => Time.time, new ActionNode("Telsizle yerini söyle", ReportThief))),
            new Selector("Görev rolü",
                new Sequence("G1 Rehberlik",
                    new Condition("Rehberlik hedefi var mı?", () => Guide != null),
                    new ActionNode("Önden git / bekle", GuidePlayer)),
                new Sequence("G2 Gizlilik",
                    new Condition("Robot yakın mı?", RobotNear),
                    new ActionNode("Saklanma yerini işaretle", MarkHidingSpot)),
                new Sequence("G3 Yol kesme",
                    new Condition("Hırsız kovalanıyor mu?", () => Thief != null),
                    new ActionNode("Öbür yanına geç", CutOff)),
                new Sequence("G4 Çobanlık",
                    new Condition("Sürü dışarıda mı?", () => Flock != null),
                    new ActionNode("Kopanı getir / kanadı tut", Herd))),
            new ActionNode("İzle", () => { SetMode(Mode.Izle, "görev rolü yok"); Follow(); return NodeStatus.Running; }));

        void Update()
        {
            if (player == null) return;
            UpdateBlackboard();
            trace.Clear();
            tree.Tick(trace);
            if (hideMarker != null) hideMarker.gameObject.SetActive(CurrentMode == Mode.Isaretle);
        }

        /// <summary>Etkin görevden ağacın okuyacağı verileri yaz.</summary>
        void UpdateBlackboard()
        {
            Quest q = QuestManager.Instance != null ? QuestManager.Instance.Current : null;
            if (q != null && !q.IsActive) q = null;
            Transform guide = q != null ? q.guideTarget : null;
            if (guide != currentGuideTarget)
            {
                currentGuideTarget = guide;
                pathDirty = true;
            }
            board.Set("görev", q);
            board.Set("hedef", guide);
            board.Set("hırsız", q is ThiefQuest tq && tq.TimerRunning ? tq.thief : null);
            board.Set("sürü", q is FlockQuest fq && fq.TimerRunning ? fq.flock : null);
        }

        // ---------- Görev 1: rehberlik ----------
        NodeStatus GuidePlayer()
        {
            // Bekleme kararı (histerezisli): geride kalırsa dur, yaklaşınca devam et
            float toPlayer = PlayerDistance;
            if (CurrentMode == Mode.Bekle)
            {
                if (toPlayer <= resumeDistance) SetMode(Mode.Rehberlik, "oyuncu yetişti");
            }
            else if (toPlayer > waitDistance && CurrentMode != Mode.Vardi)
                SetMode(Mode.Bekle, toPlayer > leashDistance ? "oyuncu çok uzakta" : "oyuncu geride kaldı");
            else if (CurrentMode == Mode.Izle) SetMode(Mode.Rehberlik, "görevin hedefi var");

            Vector3 goal = Guide.position;
            repathTimer -= Time.deltaTime;
            if (pathDirty || (CurrentMode == Mode.Rehberlik && !follower.HasPath && repathTimer <= 0f)) Repath(goal);

            switch (CurrentMode)
            {
                case Mode.Bekle:
                    vehicle.AddForce(SteeringBehaviors.Arrive(vehicle, Pos, 1f));
                    vehicle.FaceTowards(PlayerPos, 360f);
                    break;
                case Mode.Rehberlik:
                    vehicle.AddForce(follower.Calculate(vehicle));
                    if (follower.IsFinished) SetMode(Mode.Vardi, "hedefe ulaştı");
                    break;
                case Mode.Vardi:
                    vehicle.AddForce(SteeringBehaviors.Arrive(vehicle, goal, followSlowingRadius));
                    if (vehicle.Speed < 0.2f) vehicle.FaceTowards(PlayerPos, 360f);
                    if (Pos.FlatDistance(goal) > 2f) SetMode(Mode.Rehberlik, "hedeften uzaklaştı");
                    break;
            }
            return NodeStatus.Running;
        }

        // ---------- Görev 2: saklanma yeri işareti ----------
        bool RobotNear()
        {
            Quest q = board.Get<Quest>("görev");
            GuardAI nearest = null;
            float best = robotWarnDistance;
            if (q != null)
                foreach (MonoBehaviour p in q.participants)
                {
                    if (!(p is GuardAI g) || !g.Active) continue;
                    float d = g.DistanceToPlayer;
                    if (d < best) { best = d; nearest = g; }
                }
            board.Set("robot", nearest);
            return nearest != null;
        }

        NodeStatus MarkHidingSpot()
        {
            GuardAI robot = board.Get<GuardAI>("robot");
            if (!HidingSpot.TryFindBest(PlayerPos, robot.transform.position, galleryArea, 10f, vehicle.obstacleMask, out _, out Vector3 point))
                return NodeStatus.Failure;
            Follow();
            SetMode(Mode.Isaretle, $"{robot.guardName} yakında");
            if (hideMarker != null)
            {
                // Küçük oynamalarda kaysın, başka engele geçince atlasın
                Vector3 to = point + Vector3.up * 0.06f;
                hideMarker.position = (hideMarker.position - to).sqrMagnitude > 4f ? to : Vector3.Lerp(hideMarker.position, to, 10f * Time.deltaTime);
            }
            return NodeStatus.Running;
        }

        // ---------- Görev 3: telsiz ve yol kesme ----------
        NodeStatus ReportThief()
        {
            QuestManager.Instance?.ShowMessage($"Telsiz: Hırsız saklandı! Yeri: {Thief.CurrentSpot.spotName}.", 3f);
            return NodeStatus.Success;
        }

        NodeStatus CutOff()
        {
            Vector3 thief = Thief.transform.position;
            SetMode(Mode.YolKes, "hırsızın öbür yanına");
            return GoTo(Thief.area.ClampXZ(thief + (thief - PlayerPos).Flat().normalized * cutOffDistance, 1f));
        }

        // ---------- Görev 4: ikinci çoban ----------
        NodeStatus Herd()
        {
            // Kopan varsa: onu sürünün ortasına iten taraf. Yoksa: yan kanadı tut (itmez, dağılmayı önler; sürmek oyuncunun işi).
            FlockDrone stray = Flock.FindStray(6f);
            bool chasing = stray != null;
            Vector3 subject = chasing ? stray.transform.position : Flock.Centre;
            Vector3 back = (subject - (chasing ? Flock.Centre : Flock.station.position)).Flat().normalized;
            if (!chasing)
            {
                Vector3 side = Vector3.Cross(Vector3.up, back);
                if (Vector3.Dot(side, PlayerPos - subject) > 0f) side = -side; // oyuncunun olmadığı kanat
                back = (back + side * 0.8f).normalized;
            }
            SetMode(Mode.Coban, chasing ? "kopan drone'u geri sürüyor" : "yan kanadı tutuyor");
            return GoTo(Flock.area.ClampXZ(subject + back * (chasing ? 2f : herdDistance + 1.5f), 0.7f));
        }

        // ---------- Yol ----------
        /// <summary>Hareketli hedefe git: yolu belirli aralıkla yenile, sessizce (Console'u doldurma).</summary>
        NodeStatus GoTo(Vector3 point)
        {
            repathTimer -= Time.deltaTime;
            if (pathDirty || !follower.HasPath || (repathTimer <= 0f && (point - goPoint).sqrMagnitude > 0.25f))
            {
                pathDirty = false;
                repathTimer = 0.4f;
                goPoint = point;
                follower.FindPath(Pos, point, false);
            }
            vehicle.AddForce(follower.Calculate(vehicle));
            return NodeStatus.Running;
        }

        /// <summary>Yolu hemen yeniden hesapla ve maliyetini Console'a yaz.</summary>
        void Repath(Vector3 destination)
        {
            pathDirty = false;
            repathTimer = repathInterval;
            if (!follower.FindPath(Pos, destination, false))
            {
                Debug.LogWarning("[Yardımcı] Hedefe yol yok!");
                return;
            }
            lastPathCost = GridGraph.Instance.EstimateCost(Pos, follower.Points);
            repathCount++;
            Debug.Log($"[Yardımcı] Yol bulundu: {follower.Points.Count} nokta, maliyet ≈ {lastPathCost:0.0}, " +
                      $"açılan düğüm {GridGraph.Instance.LastStats.expanded}");
        }

        // ---------- İzle ----------
        void Follow()
        {
            float toPlayer = PlayerDistance;
            if (toPlayer > followPathDistance || Ortak.Blocked(Pos + Vector3.up * 0.5f, PlayerPos + Vector3.up * 0.5f, vehicle.obstacleMask))
            {
                // Uzak ya da arada duvar var: A* yolu ile oyuncuya git
                repathTimer -= Time.deltaTime;
                if (pathDirty || repathTimer <= 0f || !follower.HasPath) Repath(PlayerPos);
                vehicle.AddForce(follower.Calculate(vehicle));
                return;
            }

            follower.Clear();
            Vector3 behind = PlayerPos - player.transform.forward * followDistance;
            if (Pos.FlatDistance(behind) > followStopRadius && toPlayer > followDistance * 0.75f)
            {
                vehicle.AddForce(SteeringBehaviors.Arrive(vehicle, behind, followSlowingRadius));
                return;
            }
            vehicle.AddForce(SteeringBehaviors.Arrive(vehicle, Pos, 0.5f)); // dur
            if (vehicle.Speed < 0.2f) vehicle.FaceTowards(PlayerPos + player.transform.forward * 3f, 270f);
        }

        void SetMode(Mode m, string why)
        {
            if (CurrentMode == m) return;
            Debug.Log($"[Yardımcı] {CurrentMode} → {m} ({why})");
            CurrentMode = m;
            reason = why;
            pathDirty = true; // eski rolün yolu kullanılmasın
        }

        // ---------- F1 ----------
        public override void DrawDebug(AIDebugDraw draw)
        {
            var c = new Color(0.3f, 1f, 0.5f);
            follower.DrawDebug(draw, Pos, c);
            string extra = follower.HasPath ? $"\nyol maliyeti ≈ {lastPathCost:0.0} · yeniden yol: {repathCount}" : "";
            draw.Label(Pos + Vector3.up * 2.4f, $"Yardımcı: {ModeName}\n({reason}){extra}\nBT: {string.Join(" > ", trace)}", c);
            if (CurrentMode == Mode.Rehberlik || CurrentMode == Mode.Bekle)
                draw.Circle(Pos + Vector3.up * 0.05f, waitDistance, new Color(0.3f, 1f, 0.5f, 0.35f));
        }

        string ModeName => CurrentMode switch
        {
            Mode.Izle => "İzle (Arrive)",
            Mode.Rehberlik => "Görev rolü: rehberlik",
            Mode.Bekle => "Bekle",
            Mode.Isaretle => "Görev rolü: saklanma yeri işaretliyor",
            Mode.YolKes => "Görev rolü: yol kesme",
            Mode.Coban => "Görev rolü: ikinci çoban",
            _ => "Hedefte bekliyor"
        };
    }
}
