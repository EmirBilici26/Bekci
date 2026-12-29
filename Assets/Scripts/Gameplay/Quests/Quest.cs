using System.Collections.Generic;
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
        public int FailCount { get; private set; }

        /// <summary>HUD'da gösterilecek ek durum (kalan süre vb.). Boşsa geçen süre gösterilir.</summary>
        public virtual string StatusLine => null;

        public virtual void Begin()
        {
            IsActive = true;
            StartTime = Time.time;
            foreach (var p in participants)
                if (p is IQuestParticipant qp) qp.ResetToStart();
        }

        public virtual void End()
        {
            IsActive = false;
            foreach (var p in participants)
                if (p is IQuestParticipant qp) qp.OnQuestEnded();
        }

        public virtual void OnFailed()
        {
            FailCount++;
            IsActive = false;
        }

        /// <summary>Görev amacına ulaşıldı (tetikleyici, terminal...). Varsayılan: görevi tamamla.</summary>
        public virtual void OnObjectiveReached(Object source)
        {
            if (!IsActive) return;
            Debug.Log($"[Görev] {questTitle}: amaç tamamlandı ({source.name})");
            QuestManager.Instance?.CompleteCurrent();
        }
    }
}
