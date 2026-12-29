using Bekci.NPC;
using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>Görev 4 – Drone sürüsü: süre bitmeden yeterli sayıda drone'u şarj istasyonuna sür (G-07).</summary>
    public class FlockQuest : TimedQuest
    {
        public FlockManager flock;
        [Tooltip("Başarı için istasyona girmesi gereken drone sayısı")]
        [Min(1)] public int requiredCount = 8;

        protected override void OnAreaEntered() =>
            QuestManager.Instance?.ShowMessage("Drone'lar senden kaçar. Arkalarına geçip şarj istasyonuna sür!", 4f);

        protected override void Update()
        {
            base.Update();
            if (IsActive && flock != null && flock.DockedCount >= requiredCount) OnObjectiveReached(flock);
        }

        public override string StatusLine =>
            base.StatusLine + (flock != null ? $"   İstasyonda: {flock.DockedCount}/{requiredCount}" : "");
    }
}
