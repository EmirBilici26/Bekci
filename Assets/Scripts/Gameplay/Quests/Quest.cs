using System.Collections.Generic;
using System.Linq;
using Bekci.AI;
using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// Görev sırasında başlangıç durumuna dönmesi gereken her şey (robotlar, hırsızlar...).
    /// </summary>
    public interface IQuestParticipant
    {
        /// <summary>Görev başlarken ya da başarısızlıktan sonra: başlangıç durumuna dön.</summary>
        void ResetToStart();
        /// <summary>Görev bitti (başarıyla): devre dışı kal.</summary>
        void OnQuestEnded();
    }

    /// <summary>
    /// Bir görevin verisi ve yaşam döngüsü. QuestManager sırayla Begin / Complete / Fail çağırır.
    /// Göreve özgü akış gerekirse (süre sayacı vb.) bu sınıftan türetilir.
    /// </summary>
    public class Quest : MonoBehaviour
    {
        [Header("Tanım")]
        public string questTitle = "Görev";
        public string regionName = "Bölge";
        [TextArea(2, 4)] public string objective = "Amaç";

        [Header("Akış")]
        [Tooltip("Kayıt noktası: başarısızlıkta oyuncu buraya döner")]
        public Transform checkpoint;
        [Tooltip("Görev bitince kilidi açılıp açılacak kapı")]
        public Door exitDoor;
        [Tooltip("Yardımcının oyuncuyu götüreceği hedef (yoksa boş: yardımcı yalnızca izler)")]
        public Transform guideTarget;
        [Tooltip("IQuestParticipant uygulayan bileşenler (robotlar vb.)")]
        public List<MonoBehaviour> participants = new List<MonoBehaviour>();

        public bool IsActive { get; private set; }
        public float StartTime { get; private set; }

        /// <summary>HUD'da gösterilecek ek durum (kalan süre vb.). Boşsa geçen süre gösterilir.</summary>
        public virtual string StatusLine => null;

        public virtual void Begin()
        {
            IsActive = true;
            StartTime = Time.time;
            foreach (var p in participants.OfType<IQuestParticipant>()) p.ResetToStart();
        }

        public virtual void End()
        {
            IsActive = false;
            foreach (var p in participants.OfType<IQuestParticipant>()) p.OnQuestEnded();
        }

        public void OnFailed() => IsActive = false;

        /// <summary>Görev amacına ulaşıldı (tetikleyici, terminal, yakalama...): görevi tamamla.</summary>
        public void OnObjectiveReached(Object source)
        {
            if (!IsActive) return;
            Debug.Log($"[Görev] {questTitle}: amaç tamamlandı ({source.name})");
            QuestManager.Instance?.CompleteCurrent();
        }
    }

    /// <summary>
    /// Süreli görev. Süre, oyuncu görev bölgesine girince işlemeye başlar; bitince görev başarısız olur.
    /// </summary>
    public abstract class TimedQuest : Quest
    {
        [Header("Süre")]
        [Tooltip("Görev bölgesi (x, z). Süre oyuncu buraya girince başlar.")]
        public Rect area;
        [Min(1f)] public float timeLimit = 90f;
        public string timeoutReason = "Süre doldu!";

        public bool TimerRunning { get; private set; }
        public float Remaining { get; private set; }

        public override void Begin()
        {
            base.Begin();
            Remaining = timeLimit;
            TimerRunning = false;
        }

        protected virtual void Update()
        {
            if (!IsActive) return;
            if (!TimerRunning)
            {
                PlayerController player = PlayerController.Instance;
                if (player == null || !area.ContainsXZ(player.transform.position)) return;
                TimerRunning = true;
                OnAreaEntered();
            }
            Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
            if (Remaining <= 0f) QuestManager.Instance?.FailCurrent(timeoutReason, false);
        }

        /// <summary>Oyuncu bölgeye ilk girdiğinde (ör. ipucu mesajı göstermek için).</summary>
        protected abstract void OnAreaEntered();

        public override string StatusLine =>
            TimerRunning ? $"Kalan süre: {Mathf.CeilToInt(Remaining)} sn" : "Görev bölgesine git (süre orada başlar)";
    }
}
