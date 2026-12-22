using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// Interact ile görev amacını tamamlayan nesne (ör. Görev 2: sunucu odasındaki terminal).
    /// Yalnızca bağlı görev etkinken kullanılabilir.
    /// </summary>
    public class QuestInteractable : MonoBehaviour, IInteractable
    {
        public Quest quest;
        public string prompt = "Kullan";

        public Vector3 InteractPosition => transform.position;
        public string Prompt => prompt;
        public bool CanInteract => quest != null && quest.IsActive;

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);

        public void Interact(PlayerController player) => quest.OnObjectiveReached(this);
    }
}
