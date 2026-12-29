using Bekci.AI;
using Bekci.NPC;
using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// Görev 3 – Çırak hırsız: süre bitmeden hırsızı yakala. Hırsız yalnızca oyuncunun görüş konisinde görünür (R-07, R-08).
    /// </summary>
    public class ThiefQuest : TimedQuest
    {
        public ApprenticeThief thief;
        [Tooltip("Oyuncunun görüş konisi (robotlarla aynı Vision bileşeni)")]
        public Vision playerVision;
        [Min(0.1f)] public float catchDistance = 1.3f;

        public override void Begin()
        {
            base.Begin();
            if (playerVision == null || thief == null) return;
            playerVision.target = thief.transform;
            playerVision.enabled = true;
            playerVision.ResetSight();
        }

        public override void End()
        {
            base.End();
            if (playerVision != null) playerVision.enabled = false;
        }

        protected override void OnAreaEntered() =>
            QuestManager.Instance?.ShowMessage("Çırak hırsız bu salonda! Fenerini üzerine tut ve yakala.", 4f);

        protected override void Update()
        {
            base.Update();
            if (!IsActive || !TimerRunning || thief == null || PlayerController.Instance == null) return;
            Vector3 d = thief.transform.position - PlayerController.Instance.transform.position;
            d.y = 0f;
            if (d.magnitude <= catchDistance) OnObjectiveReached(thief);
        }

        public override string StatusLine
        {
            get
            {
                if (!TimerRunning || thief == null) return base.StatusLine;
                return base.StatusLine + (thief.IsVisible ? "   Hırsız: görünüyor!" : "   Hırsız: gözden kayboldu");
            }
        }
    }
}
