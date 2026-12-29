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
    /// Görevde bir rehberlik hedefi varsa (Görev 1): kendi A* yolumuzla önden gider; oyuncu geride kalırsa durup bekler,
    /// oyuncu yaklaşınca devam eder. Kapı açılıp kapanırsa (graf değişti) yolu yeniden hesaplar.
    /// Hedef yoksa oyuncuyu Arrive ile izler (oyuncunun biraz arkasındaki noktaya).
    /// Görev 2: robot yaklaşınca en yakın saklanma yerini işaretler. Görev 3: hırsızın öbür yanına geçip kaçış yolunu
    /// kapatır, saklanırsa yerini telsizden söyler. Görev 4: ikinci çoban; sürüden kopan drone'u geri sürer.
    /// </summary>
    [RequireComponent(typeof(Vehicle))]
    public class CompanionController : MonoBehaviour, IAIDebugDrawable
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
        public string Reason { get; private set; } = "";

        Vehicle vehicle;
        readonly List<Vector3> path = new List<Vector3>();
        Transform currentGuideTarget;
        bool pathDirty = true;
        float repathTimer;
        float lastPathCost;
        int repathCount;
        Node tree;
        readonly Blackboard board = new Blackboard();
        readonly List<string> trace = new List<string>();
        Vector3 goPoint;

        void Awake()
        {
            vehicle = GetComponent<Vehicle>();
            tree = BuildTree();
            if (hideMarker != null) hideMarker.gameObject.SetActive(false);
        }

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

        // ---------- Davranış ağacı ----------
        Node BuildTree()
        {
            return new Selector("Kök",
                new Sequence("Uyarı",
                    new Condition("Hırsız saklandı mı?", () => Thief != null && Thief.IsHidden && Thief.CurrentSpot != null),
                    new Cooldown(radioCooldown, () => Time.time, new ActionNode("Telsizle yerini söyle", ReportThief))),
                new Selector("Görev rolü",
                    new Sequence("G1 Rehberlik",
                        new Condition("Rehberlik hedefi var mı?", () => board.Get<Transform>("hedef") != null),
                        new ActionNode("Önden git / bekle", () => { UpdateGuide(board.Get<Transform>("hedef")); return NodeStatus.Running; })),
                    new Sequence("G2 Gizlilik",
                        new Condition("Robot yakın mı?", RobotNear),
                        new ActionNode("Saklanma yerini işaretle", MarkHidingSpot)),
                    new Sequence("G3 Yol kesme",
                        new Condition("Hırsız kovalanıyor mu?", () => Thief != null),
                        new ActionNode("Öbür yanına geç", CutOff)),
                    new Sequence("G4 Çobanlık",
                        new Condition("Sürü dışarıda mı?", () => Flock != null),
                        new ActionNode("Kopanı getir / kanadı tut", Herd))),
                new ActionNode("İzle", () => { UpdateFollow(); return NodeStatus.Running; }));
        }

        ApprenticeThief Thief => board.Get<ApprenticeThief>("hırsız");
        FlockManager Flock => board.Get<FlockManager>("sürü");

        void Update()
        {
            if (player == null) return;
            UpdateBlackboard();
            trace.Clear();
            tree.Tick(trace);
            if (hideMarker != null && CurrentMode != Mode.Isaretle && hideMarker.gameObject.activeSelf) hideMarker.gameObject.SetActive(false);
        }

        /// <summary>Etkin görevden ağacın okuyacağı verileri yaz.</summary>
        void UpdateBlackboard()
        {
            Quest q = QuestManager.Instance != null ? QuestManager.Instance.Current : null;
            bool active = q != null && q.IsActive;
            Transform guide = active ? q.guideTarget : null;
            if (guide != currentGuideTarget)
            {
                currentGuideTarget = guide;
                pathDirty = true;
            }
            board.Set("görev", active ? q : null);
            board.Set("hedef", guide);
            ThiefQuest tq = active ? q as ThiefQuest : null;
            FlockQuest fq = active ? q as FlockQuest : null;
            board.Set("hırsız", tq != null && tq.TimerRunning ? tq.thief : null);
            board.Set("sürü", fq != null && fq.TimerRunning ? fq.flock : null);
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
                    float d = FlatDistance(g.transform.position, player.transform.position);
                    if (d < best) { best = d; nearest = g; }
                }
            board.Set("robot", nearest);
            return nearest != null;
        }

        NodeStatus MarkHidingSpot()
        {
            GuardAI robot = board.Get<GuardAI>("robot");
            if (!HidingSpot.TryFindBest(player.transform.position, robot.transform.position, galleryArea, 10f,
                    vehicle.obstacleMask, out _, out Vector3 point)) return NodeStatus.Failure;
            Follow();
            SetMode(Mode.Isaretle, $"{robot.guardName} yakında");
            if (hideMarker != null)
            {
                hideMarker.gameObject.SetActive(true);
                Vector3 to = point + Vector3.up * 0.06f;
                // Küçük oynamalarda kaysın, başka engele geçince atlasın
                hideMarker.position = (hideMarker.position - to).sqrMagnitude > 4f ? to : Vector3.Lerp(hideMarker.position, to, 10f * Time.deltaTime);
            }
            return NodeStatus.Running;
        }

        // ---------- Görev 3: yol kesme ve telsiz ----------
        NodeStatus ReportThief()
        {
            QuestManager.Instance?.ShowMessage($"Telsiz: Hırsız saklandı! Yeri: {Thief.CurrentSpot.spotName}.", 3f);
            return NodeStatus.Success;
        }

        NodeStatus CutOff()
        {
            Vector3 thief = Thief.transform.position;
            Vector3 away = thief - player.transform.position;
            away.y = 0f;
            Rect r = Thief.area;
            Vector3 goal = thief + away.normalized * cutOffDistance;
            goal.x = Mathf.Clamp(goal.x, r.xMin + 1f, r.xMax - 1f);
            goal.z = Mathf.Clamp(goal.z, r.yMin + 1f, r.yMax - 1f);
            SetMode(Mode.YolKes, "hırsızın öbür yanına");
            GoTo(goal);
            return NodeStatus.Running;
        }

        // ---------- Görev 4: ikinci çoban ----------
        NodeStatus Herd()
        {
            FlockDrone stray = Flock.FindStray(6f);
            // Kopan varsa: onu sürünün ortasına iten taraf. Yoksa: yan kanadı tut (itmez, dağılmayı önler; sürmek oyuncunun işi).
            Vector3 subject = stray != null ? stray.transform.position : Flock.Centre;
            Vector3 pushTo = stray != null ? Flock.Centre : Flock.station.position;
            Vector3 back = subject - pushTo;
            back.y = 0f;
            back = back.normalized;
            if (stray == null)
            {
                Vector3 side = Vector3.Cross(Vector3.up, back);
                if (Vector3.Dot(side, player.transform.position - subject) > 0f) side = -side;
                back = (back + side * 0.8f).normalized;
            }
            Vector3 goal = subject + back * (stray != null ? 2f : herdDistance + 1.5f);
            Rect r = Flock.area;
            goal.x = Mathf.Clamp(goal.x, r.xMin + 0.7f, r.xMax - 0.7f);
            goal.z = Mathf.Clamp(goal.z, r.yMin + 0.7f, r.yMax - 0.7f);
            SetMode(Mode.Coban, stray != null ? "kopan drone'u geri sürüyor" : "yan kanadı tutuyor");
            GoTo(goal);
            return NodeStatus.Running;
        }

        /// <summary>Hareketli hedefe git: yolu belirli aralıkla yenile, sessizce (Console'u doldurma).</summary>
        void GoTo(Vector3 point)
        {
            repathTimer -= Time.deltaTime;
            if (pathDirty || !follower.HasPath || (repathTimer <= 0f && (point - goPoint).sqrMagnitude > 0.25f))
            {
                pathDirty = false;
                repathTimer = 0.4f;
                goPoint = point;
                if (GridGraph.Instance != null && GridGraph.Instance.FindPath(transform.position, point, path)) follower.SetPath(path);
                else follower.Clear();
            }
            vehicle.AddForce(follower.Calculate(vehicle));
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
            Follow();
        }

        void Follow()
        {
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
            pathDirty = true; // eski rolün yolu kullanılmasın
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
            draw.Label(transform.position + Vector3.up * 2.4f, $"Yardımcı: {ModeName(CurrentMode)}\n({Reason}){extra}\nBT: {string.Join(" > ", trace)}", c);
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
                case Mode.Isaretle: return "Görev rolü: saklanma yeri işaretliyor";
                case Mode.YolKes: return "Görev rolü: yol kesme";
                case Mode.Coban: return "Görev rolü: ikinci çoban";
                default: return "Hedefte bekliyor";
            }
        }
    }
}
