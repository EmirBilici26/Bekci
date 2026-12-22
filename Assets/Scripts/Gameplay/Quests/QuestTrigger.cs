using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>Oyuncu bu tetikleyiciye girince bağlı görevin amacı tamamlanır (ör. Görev 1 çıkışı).</summary>
    [RequireComponent(typeof(Collider))]
    public class QuestTrigger : MonoBehaviour
    {
        public Quest quest;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (quest == null || !quest.IsActive) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;
            quest.OnObjectiveReached(this);
        }
    }
}
