using Bekci.AI;
using UnityEngine;

namespace Bekci.NPC
{
    /// <summary>Devriye: rota noktaları arasında A* yolu + yol takibi.</summary>
    public class GuardPatrolState : State<GuardAI>
    {
        public override string Name => "Devriye";

        public override void Enter(GuardAI g)
        {
            g.SetSpeed(g.patrolSpeed);
            if (g.patrolPoints != null && g.patrolPoints.Length > 0)
                g.MoveTo(g.patrolPoints[g.patrolIndex % g.patrolPoints.Length].position);
        }

        public override void Execute(GuardAI g)
        {
            // 1: ses ya da kısa görüntü → Şüphelen
            if (g.SeesPlayer)
            {
                g.investigatePoint = g.player.transform.position;
                g.ChangeState(g.Suspicious, "kısa görüntü");
                return;
            }
            if (g.ConsumeNoise(out Vector3 noise))
            {
                g.investigatePoint = noise;
                g.ChangeState(g.Suspicious, "ses");
                return;
            }

            if (g.patrolPoints == null || g.patrolPoints.Length == 0) { g.Brake(); return; }
            if (g.FollowPath())
            {
                g.patrolIndex = (g.patrolIndex + 1) % g.patrolPoints.Length;
                g.MoveTo(g.patrolPoints[g.patrolIndex].position);
            }
        }
    }

    /// <summary>Şüphelen: sesin geldiği / oyuncunun kısa görüldüğü noktaya git ve bakın.</summary>
    public class GuardSuspiciousState : State<GuardAI>
    {
        public override string Name => "Şüphelen";

        public override void Enter(GuardAI g)
        {
            g.SetSpeed(g.suspiciousSpeed);
            g.stateTimer = 0f;
            g.MoveTo(g.investigatePoint);
        }

        public override void Execute(GuardAI g)
        {
            // 3: net görüş → Kovala
            if (g.HasClearSight)
            {
                g.ChangeState(g.Chase, "net görüş");
                return;
            }

            // Görmeye devam ediyorsa ya da yeni ses geldiyse hedef noktayı güncelle
            g.repathTimer -= Time.deltaTime;
            bool newNoise = g.ConsumeNoise(out Vector3 noise);
            if (newNoise) g.investigatePoint = noise;
            if (g.SeesPlayer) g.investigatePoint = g.player.transform.position;
            if ((newNoise || g.SeesPlayer) && g.repathTimer <= 0f)
            {
                g.stateTimer = 0f;
                g.MoveTo(g.investigatePoint);
            }

            if (!g.FollowPath()) return;

            // Noktaya vardı: etrafa bakın
            g.LookAround();
            g.stateTimer += Time.deltaTime;
            // 2: bir şey bulamadı → Devriye
            if (g.stateTimer >= g.suspiciousLookTime) g.ChangeState(g.Patrol, "bir şey bulamadı");
        }
    }

    /// <summary>Kovala: oyuncuyu görürken Pursuit; göremezse bellekteki son konuma Seek.</summary>
    public class GuardChaseState : State<GuardAI>
    {
        public override string Name => "Kovala";

        public override void Enter(GuardAI g)
        {
            g.SetSpeed(g.chaseSpeed);
            g.follower.Clear();
            g.stateTimer = 0f;
        }

        public override void Execute(GuardAI g)
        {
            // 7: yakalama → görev başarısız
            if (g.DistanceToPlayer <= g.catchDistance)
            {
                g.CatchPlayer();
                return;
            }

            if (g.SeesPlayer)
            {
                g.stateTimer = 0f;
                g.PursuePlayer();
                return;
            }

            g.stateTimer += Time.deltaTime;
            g.Vehicle.AddForce(SteeringBehaviors.Seek(g.Vehicle, g.Memory.LastSensedPosition));
            // 4: izini kaybetti → Ara
            if (g.stateTimer >= g.lostSightTime) g.ChangeState(g.Search, "izini kaybetti");
        }
    }

    /// <summary>Ara: duyusal bellekteki son konuma git, bakın; bellek unutulunca devriyeye dön.</summary>
    public class GuardSearchState : State<GuardAI>
    {
        public override string Name => "Ara";

        public override void Enter(GuardAI g)
        {
            g.SetSpeed(g.searchSpeed);
            g.MoveTo(g.Memory.LastSensedPosition);
        }

        public override void Execute(GuardAI g)
        {
            // 5: yeniden gördü → Kovala
            if (g.SeesPlayer)
            {
                g.ChangeState(g.Chase, "yeniden gördü");
                return;
            }
            // Yeni ses bellek konumunu güncelledi: oraya git
            if (g.ConsumeNoise(out _)) g.MoveTo(g.Memory.LastSensedPosition);

            // 6: bellek unutuldu → Devriye
            if (!g.Memory.HasMemory)
            {
                g.ChangeState(g.Patrol, "bellek unutuldu");
                return;
            }

            if (g.FollowPath()) g.LookAround();
        }
    }
}
