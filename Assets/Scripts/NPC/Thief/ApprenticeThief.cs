using System.Collections.Generic;
using Bekci.AI;
using Bekci.Oyun;
using UnityEngine;

namespace Bekci.NPC
{
    /// <summary>
    /// Çırak hırsız (Görev 3). Plan yapmaz; üç durumlu FSM:
    ///  Dolaş (Wander) → Kaç (Evade) : oyuncu panik mesafesinde ve görüyor
    ///  Kaç → Saklan (Hide)          : bir süre kaçtı ve uygun saklanma noktası var
    ///  Saklan → Kaç                 : yeri belli oldu
    ///  Saklan → Dolaş               : uzun süre rahatsız edilmedi
    /// Hareket: ağırlıklı steering toplamı (Wander / Evade + engelden kaçınma + bölge sınırı), saklanırken A* yolu.
    /// </summary>
    [RequireComponent(typeof(Vehicle))]
    public class ApprenticeThief : MonoBehaviour, IAIDebugDrawable, IQuestParticipant
    {
        public PlayerController player;
        public Vehicle companion;
        [Tooltip("Oyuncunun görüş konisi: hırsız yalnızca bunun içindeyse çizilir")]
        public Vision playerVision;
        [Tooltip("Hırsızın çıkmayacağı bölge (x, z)")]
        public Rect area;
        public Transform[] spawnPoints;

        [Header("Hızlar")]
        [Min(0f)] public float wanderSpeed = 2.2f;
        [Min(0f)] public float evadeSpeed = 5.5f;
        [Min(0f)] public float hideSpeed = 5.5f;

        [Header("Karar eşikleri")]
        [Tooltip("Oyuncu bu mesafeye girince (ve arada engel yoksa) kaçar")]
        [Min(0f)] public float panicDistance = 9f;
        [Tooltip("Saklanırken oyuncu bu kadar yaklaşır ve görürse yeniden kaçar")]
        [Min(0f)] public float hiddenPanicDistance = 4f;
        [Tooltip("Saklanmayı düşünmeden önce en az bu kadar kaçsın (sn)")]
        [Min(0f)] public float minEvadeTime = 1.5f;
        [Tooltip("Saklandığı yerde bu kadar rahatsız edilmezse dolaşmaya döner (sn)")]
        [Min(0f)] public float calmTime = 5f;
        [Min(0f)] public float maxHideDistance = 16f;

        [Header("Steering ağırlıkları")]
        [Min(0f)] public float evadeWeight = 1f;
        [Min(0f)] public float companionWeight = 0.6f;
        [Min(0f)] public float avoidWeight = 1.8f;
        [Min(0f)] public float containWeight = 1.8f;
        [Min(0f)] public float feelerLength = 2.4f;
        [Tooltip("Yardımcı bu mesafedeyse ondan da kaçar (yol kesme işe yarasın)")]
        [Min(0f)] public float companionPanicDistance = 2.5f;

        [Header("Görünürlük")]
        [Tooltip("Koniden çıkınca kaç sn daha görünsün (titremesin)")]
        [Min(0f)] public float visibleLinger = 0.35f;
        [Tooltip("Bu kadar yakındaysa koni dışında da görünür")]
        [Min(0f)] public float alwaysVisibleDistance = 2f;

        public PathFollower follower = new PathFollower();

        public readonly ThiefWanderState Wander = new ThiefWanderState();
        public readonly ThiefEvadeState Evade = new ThiefEvadeState();
        public readonly ThiefHideState Hide = new ThiefHideState();

        public StateMachine<ApprenticeThief> FSM { get; private set; }
        public Vehicle Vehicle { get; private set; }
        public bool Active { get; private set; }
        public bool IsVisible { get; private set; }
        public HidingSpot CurrentSpot { get; private set; }
        /// <summary>Bir engelin arkasında ve oyuncunun görüş hattı dışında mı?</summary>
        public bool IsHidden => Active && FSM.Current == Hide && !PlayerHasLine;

        [System.NonSerialized] public float stateTimer;
        [System.NonSerialized] public float repathTimer;
        [System.NonSerialized] public Vector3 hidePoint;
        [System.NonSerialized] public Vector3 wanderTarget = Vector3.forward;

        readonly List<Vector3> pathBuffer = new List<Vector3>();
        Renderer[] renderers;
        float visibleUntil;
        int nextSpawn;

        void Awake()
        {
            Vehicle = GetComponent<Vehicle>();
            FSM = new StateMachine<ApprenticeThief>(this) { ownerName = "Çırak hırsız" };
            renderers = GetComponentsInChildren<Renderer>(true);
            Show(false);
        }

        void OnEnable() => AIDebugView.Register(this);
        void OnDisable() => AIDebugView.Unregister(this);

        void Update()
        {
            if (!Active || player == null) return;
            FSM.Update();
        }

        void LateUpdate()
        {
            if (!Active || player == null) return;
            if ((playerVision != null && playerVision.CanSeeTarget) || (DistanceToPlayer <= alwaysVisibleDistance && PlayerHasLine))
                visibleUntil = Time.time + visibleLinger;
            bool visible = Time.time < visibleUntil;
            if (visible != IsVisible) Show(visible);
        }

        void Show(bool visible)
        {
            IsVisible = visible;
            foreach (Renderer r in renderers) r.enabled = visible;
        }

        // ---------- Sorgular ----------
        public float DistanceToPlayer
        {
            get
            {
                Vector3 d = player.transform.position - transform.position;
                d.y = 0f;
                return d.magnitude;
            }
        }

        /// <summary>Oyuncu ile arada engel yok mu?</summary>
        public bool PlayerHasLine => !Physics.Linecast(player.transform.position + Vector3.up * 1.5f,
            transform.position + Vector3.up, Vehicle.obstacleMask, QueryTriggerInteraction.Ignore);

        // ---------- Eylemler ----------
        public void AddAvoidance()
        {
            Vehicle.AddForce(SteeringBehaviors.ObstacleAvoidance(Vehicle, feelerLength) * avoidWeight);
            Vehicle.AddForce(SteeringBehaviors.Containment(Vehicle, area, 2f) * containWeight);
        }

        public void AddEvade()
        {
            Vehicle.AddForce(SteeringBehaviors.Evade(Vehicle, player.transform.position, player.Velocity, float.PositiveInfinity) * evadeWeight);
            if (companion != null)
                Vehicle.AddForce(SteeringBehaviors.Flee(Vehicle, companion.Position, companionPanicDistance) * companionWeight);
        }

        /// <summary>Saklanma noktasını seç / güncelle (oyuncu dolandıkça engelin öbür yanına kayar).</summary>
        public bool PickHidingSpot()
        {
            if (!HidingSpot.TryFindBest(transform.position, player.transform.position, area, maxHideDistance,
                    Vehicle.obstacleMask, out HidingSpot spot, out Vector3 point)) return false;
            CurrentSpot = spot;
            hidePoint = point;
            return true;
        }

        public void PathTo(Vector3 destination)
        {
            if (GridGraph.Instance == null || !GridGraph.Instance.FindPath(transform.position, destination, pathBuffer))
            {
                pathBuffer.Clear();
                pathBuffer.Add(destination);
            }
            follower.SetPath(pathBuffer);
        }

        // ---------- IQuestParticipant ----------
        public void ResetToStart()
        {
            Active = true;
            follower.Clear();
            CurrentSpot = null;
            visibleUntil = 0f;
            Show(false);
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                Transform p = spawnPoints[nextSpawn++ % spawnPoints.Length]; // her denemede başka yerden
                Vehicle.Teleport(p.position, p.rotation);
            }
            FSM.ChangeState(Wander, "görev başladı / sıfırlandı");
        }

        public void OnQuestEnded()
        {
            Active = false;
            follower.Clear();
            Vehicle.Stop();
            Show(true);
        }

        // ---------- F1 ----------
        public void DrawDebug(AIDebugDraw draw)
        {
            if (!Active) return;
            Color c = FSM.Current == Evade ? new Color(1f, 0.35f, 0.25f) : FSM.Current == Hide ? new Color(0.8f, 0.5f, 1f) : new Color(1f, 0.85f, 0.4f);
            Vector3 p = transform.position + Vector3.up * 0.1f;
            string last = FSM.History.Count > 0 ? "\n" + FSM.History[FSM.History.Count - 1] : "";
            draw.Label(transform.position + Vector3.up * 2.4f, $"Çırak hırsız: {FSM.Current.Name}{(IsVisible ? "" : " (görünmüyor)")}{last}", c);
            draw.Circle(p, FSM.Current == Hide ? hiddenPanicDistance : panicDistance, new Color(c.r, c.g, c.b, 0.5f), 32);
            draw.Cross(p, 0.5f, c);
            draw.Arrow(p, p + Vehicle.Velocity * 0.5f, c);
            if (FSM.Current == Hide) follower.DrawDebug(draw, transform.position, c);
            foreach (HidingSpot s in HidingSpot.All)
            {
                Vector3 h = s.PointBehind(player.transform.position);
                if (area.Contains(new Vector2(h.x, h.z))) draw.Square(h + Vector3.up * 0.1f, 0.6f, s == CurrentSpot && FSM.Current == Hide ? c : new Color(0.8f, 0.5f, 1f, 0.4f));
            }
        }
    }

    public class ThiefWanderState : State<ApprenticeThief>
    {
        public override string Name => "Dolaş (Wander)";

        public override void Enter(ApprenticeThief t)
        {
            t.Vehicle.maxSpeed = t.wanderSpeed;
            t.follower.Clear();
        }

        public override void Execute(ApprenticeThief t)
        {
            if (t.DistanceToPlayer < t.panicDistance && t.PlayerHasLine)
            {
                t.FSM.ChangeState(t.Evade, "oyuncu yaklaştı");
                return;
            }
            t.Vehicle.AddForce(SteeringBehaviors.Wander(t.Vehicle, ref t.wanderTarget, 1.5f, 2.5f, 25f));
            t.AddAvoidance();
        }
    }

    public class ThiefEvadeState : State<ApprenticeThief>
    {
        public override string Name => "Kaç (Evade)";

        public override void Enter(ApprenticeThief t)
        {
            t.Vehicle.maxSpeed = t.evadeSpeed;
            t.follower.Clear();
            t.stateTimer = 0f;
            t.repathTimer = 0f;
        }

        public override void Execute(ApprenticeThief t)
        {
            t.stateTimer += Time.deltaTime;
            t.repathTimer -= Time.deltaTime;
            if (t.stateTimer >= t.minEvadeTime && t.repathTimer <= 0f)
            {
                t.repathTimer = 0.3f;
                if (t.DistanceToPlayer > t.hiddenPanicDistance && t.PickHidingSpot())
                {
                    t.FSM.ChangeState(t.Hide, "saklanacak yer: " + t.CurrentSpot.spotName);
                    return;
                }
                if (t.DistanceToPlayer > t.panicDistance * 1.6f)
                {
                    t.FSM.ChangeState(t.Wander, "tehlike geçti");
                    return;
                }
            }
            t.AddEvade();
            t.AddAvoidance();
        }
    }

    public class ThiefHideState : State<ApprenticeThief>
    {
        public override string Name => "Saklan (Hide)";

        public override void Enter(ApprenticeThief t)
        {
            t.Vehicle.maxSpeed = t.hideSpeed;
            t.stateTimer = 0f;
            t.repathTimer = 0.4f;
            t.PathTo(t.hidePoint);
        }

        public override void Execute(ApprenticeThief t)
        {
            bool line = t.PlayerHasLine;
            if (line && t.DistanceToPlayer < t.hiddenPanicDistance)
            {
                t.FSM.ChangeState(t.Evade, "yeri belli oldu");
                return;
            }

            t.repathTimer -= Time.deltaTime;
            if (t.repathTimer <= 0f)
            {
                t.repathTimer = 0.4f;
                Vector3 old = t.hidePoint;
                if (!t.PickHidingSpot())
                {
                    if (line) { t.FSM.ChangeState(t.Evade, "saklanacak yer kalmadı"); return; }
                }
                else if ((t.hidePoint - old).sqrMagnitude > 0.25f) t.PathTo(t.hidePoint);
            }

            t.Vehicle.AddForce(t.follower.Calculate(t.Vehicle));

            // Rahatsız edilmediyse yeniden dolaş
            t.stateTimer = !line && t.follower.IsFinished ? t.stateTimer + Time.deltaTime : 0f;
            if (t.stateTimer >= t.calmTime) t.FSM.ChangeState(t.Wander, "kimse gelmedi");
        }
    }
}
