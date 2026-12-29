using System.Collections.Generic;
using Bekci.AI;
using Bekci.Oyun;
using UnityEngine;

namespace Bekci.NPC
{
    /// <summary>
    /// Güvenlik robotu (Görev 2). Karar: 4 durumlu FSM (State deseni).
    /// Hareket: Vehicle + yol takibi (devriye, şüphe, arama) / Pursuit (kovalama).
    /// Algı: Vision (koni + raycast), Hearing (koşma sesi), SensoryMemory (son konum, unutma süresi).
    ///
    /// Geçişler (proje önerisindeki diyagram, 7 geçiş):
    ///  1 Devriye → Şüphelen : ses ya da kısa görüntü
    ///  2 Şüphelen → Devriye : bir şey bulamadı (bakınma süresi doldu)
    ///  3 Şüphelen → Kovala  : net görüş (confirmSightTime boyunca görmek ya da çok yakında görmek)
    ///  4 Kovala → Ara       : izini kaybetti (lostSightTime boyunca göremedi)
    ///  5 Ara → Kovala       : yeniden gördü
    ///  6 Ara → Devriye      : bellek unutuldu
    ///  7 Kovala → yakalama  : görev başarısız
    /// </summary>
    [RequireComponent(typeof(Vehicle), typeof(Vision), typeof(Hearing))]
    [RequireComponent(typeof(SensoryMemory))]
    public class GuardAI : MonoBehaviour, IAIDebugDrawable, IQuestParticipant
    {
        public string guardName = "Robot";
        public PlayerController player;
        public Transform[] patrolPoints;
        [Tooltip("Kapalıysa robot kendi görevi başlayana kadar bekler (Görev 2 başlayınca QuestManager açar)")]
        public bool activeOnStart = false;

        [Header("Hızlar")]
        [Min(0f)] public float patrolSpeed = 2.2f;
        [Min(0f)] public float suspiciousSpeed = 3.6f;
        [Tooltip("Oyuncunun koşma hızından (6,5) yüksek: açıkta koşarak kurtulunmaz, görüş hattını kesmek gerekir")]
        [Min(0f)] public float chaseSpeed = 7.0f;
        [Min(0f)] public float searchSpeed = 3.0f;

        [Header("Karar eşikleri")]
        [Tooltip("Oyuncuyu kesintisiz bu kadar görürse net görüş sayılır (sn)")]
        [Min(0f)] public float confirmSightTime = 0.4f;
        [Tooltip("Bu mesafeden yakında görülen oyuncu hemen net görüş sayılır")]
        [Min(0f)] public float closeSightDistance = 3f;
        [Tooltip("Şüphelen: noktaya varınca kaç sn etrafa bakınsın")]
        [Min(0f)] public float suspiciousLookTime = 3f;
        [Tooltip("Kovala: kaç sn göremezse izini kaybetmiş sayılsın")]
        [Min(0f)] public float lostSightTime = 0.6f;
        [Tooltip("Bu mesafeye girince oyuncu yakalanır")]
        [Min(0f)] public float catchDistance = 1.1f;
        [Min(0f)] public float lookAroundSpeed = 120f;
        [Min(0.05f)] public float repathInterval = 0.5f;

        public PathFollower follower = new PathFollower();

        // Durumlar (her robotun kendi örneği; durum sınıfları durumsuz tutuldu, sayaçlar robotta)
        public readonly GuardPatrolState Patrol = new GuardPatrolState();
        public readonly GuardSuspiciousState Suspicious = new GuardSuspiciousState();
        public readonly GuardChaseState Chase = new GuardChaseState();
        public readonly GuardSearchState Search = new GuardSearchState();

        public StateMachine<GuardAI> FSM { get; private set; }
        public Vehicle Vehicle { get; private set; }
        public Vision Vision { get; private set; }
        public Hearing Hearing { get; private set; }
        public SensoryMemory Memory { get; private set; }
        public bool Active { get; private set; }

        // Durumların kullandığı paylaşılan veriler
        [System.NonSerialized] public int patrolIndex;
        [System.NonSerialized] public Vector3 investigatePoint;
        [System.NonSerialized] public float stateTimer;
        [System.NonSerialized] public float repathTimer;

        readonly List<Vector3> pathBuffer = new List<Vector3>();
        Vector3 startPosition;
        Quaternion startRotation;
        bool pendingNoise;
        Vector3 pendingNoisePosition;

        void Awake()
        {
            Vehicle = GetComponent<Vehicle>();
            Vision = GetComponent<Vision>();
            Hearing = GetComponent<Hearing>();
            Memory = GetComponent<SensoryMemory>();
            FSM = new StateMachine<GuardAI>(this) { ownerName = guardName };
            startPosition = transform.position;
            startRotation = transform.rotation;
            Active = activeOnStart;
            if (player != null)
            {
                Vision.target = player.transform;
                Hearing.onlyFrom = player.gameObject; // yardımcıyı ve diğer NPC'leri duymaz
            }
        }

        void OnEnable()
        {
            Hearing.Heard += OnHeard;
            AIDebugView.Register(this);
        }

        void OnDisable()
        {
            Hearing.Heard -= OnHeard;
            AIDebugView.Unregister(this);
        }

        void Start()
        {
            if (Active && FSM.Current == null) FSM.ChangeState(Patrol, "başlangıç");
        }

        void OnHeard(NoiseEvent e)
        {
            if (!Active) return;
            Memory.RecordHeard(e.position);
            pendingNoise = true;
            pendingNoisePosition = e.position;
        }

        void Update()
        {
            if (!Active) return;
            if (SeesPlayer) Memory.RecordSeen(player.transform.position);
            FSM.Update();
        }

        // ---------- Durumların kullandığı sorgular ----------
        public bool SeesPlayer => Vision.CanSeeTarget;

        public float DistanceToPlayer
        {
            get
            {
                Vector3 d = player.transform.position - transform.position;
                d.y = 0f;
                return d.magnitude;
            }
        }

        /// <summary>Net görüş: yeterince uzun süre ya da çok yakından görmek.</summary>
        public bool HasClearSight => SeesPlayer && (Vision.TimeVisible >= confirmSightTime || DistanceToPlayer <= closeSightDistance);

        public bool ConsumeNoise(out Vector3 position)
        {
            position = pendingNoisePosition;
            if (!pendingNoise) return false;
            pendingNoise = false;
            return true;
        }

        // ---------- Durumların kullandığı eylemler ----------
        public void ChangeState(State<GuardAI> next, string reason) => FSM.ChangeState(next, reason);

        public void SetSpeed(float speed) => Vehicle.maxSpeed = speed;

        public bool MoveTo(Vector3 destination)
        {
            repathTimer = repathInterval;
            if (GridGraph.Instance != null && GridGraph.Instance.FindPath(transform.position, destination, pathBuffer))
            {
                follower.SetPath(pathBuffer);
                return true;
            }
            // Graf yoksa / yol yoksa düz git
            pathBuffer.Clear();
            pathBuffer.Add(destination);
            follower.SetPath(pathBuffer);
            return false;
        }

        /// <summary>Yolu takip et. Yol bittiyse true.</summary>
        public bool FollowPath()
        {
            Vehicle.AddForce(follower.Calculate(Vehicle));
            return follower.IsFinished;
        }

        public void Brake() => Vehicle.AddForce(SteeringBehaviors.Arrive(Vehicle, transform.position, 0.5f));

        public void PursuePlayer() => Vehicle.AddForce(SteeringBehaviors.Pursuit(Vehicle, player.transform.position, player.Velocity));

        public void LookAround()
        {
            Brake();
            transform.Rotate(0f, lookAroundSpeed * Time.deltaTime, 0f);
        }

        public void CatchPlayer()
        {
            Debug.Log($"[FSM] {guardName}: Kovala → yakalama (görev başarısız)");
            Vehicle.Stop();
            Active = false; // görev yeniden başlayana kadar dur (ResetToStart tekrar açar)
            QuestManager.Instance?.FailCurrent($"{guardName} seni yakaladı!");
        }

        // ---------- IQuestParticipant ----------
        public void ResetToStart()
        {
            Active = true;
            Vision.enabled = true;
            Hearing.enabled = true;
            Vector3 p = patrolPoints != null && patrolPoints.Length > 0 ? patrolPoints[0].position : startPosition;
            Vehicle.Teleport(p, startRotation);
            Vision.ResetSight();
            Memory.Clear();
            pendingNoise = false;
            patrolIndex = 0;
            follower.Clear();
            FSM.ChangeState(Patrol, "görev başladı / sıfırlandı");
        }

        public void OnQuestEnded()
        {
            Active = false;
            Vehicle.Stop();
            follower.Clear();
            Vision.enabled = false;
            Hearing.enabled = false;
            Debug.Log($"[FSM] {guardName}: sunucu sıfırlandı, robot kapandı");
        }

        // ---------- F1 ----------
        public void DrawDebug(AIDebugDraw draw)
        {
            Color c = StateColor();
            follower.DrawDebug(draw, transform.position, c);
            string state = Active ? (FSM.Current != null ? FSM.Current.Name : "—") : (FSM.Current == null ? "Beklemede" : "Kapalı");
            string last = FSM.History.Count > 0 ? "\n" + FSM.History[FSM.History.Count - 1] : "";
            string sight = SeesPlayer ? $"\ngörüyor {Vision.TimeVisible:0.0}/{confirmSightTime:0.0} sn" : "";
            draw.Label(transform.position + Vector3.up * 2.6f, $"{guardName}: {state}{sight}{last}", c);

            if (patrolPoints != null && Active)
                for (int i = 0; i < patrolPoints.Length; i++)
                    if (patrolPoints[i] != null)
                        draw.Square(patrolPoints[i].position + Vector3.up * 0.06f, 0.5f, new Color(c.r, c.g, c.b, 0.5f));
        }

        Color StateColor()
        {
            if (!Active) return Color.gray;
            if (FSM.Current == Chase) return new Color(1f, 0.2f, 0.2f);
            if (FSM.Current == Search) return new Color(1f, 0.4f, 1f);
            if (FSM.Current == Suspicious) return new Color(1f, 0.75f, 0.1f);
            return new Color(0.6f, 0.85f, 1f);
        }
    }
}
