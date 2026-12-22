using System.Collections.Generic;
using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>Oyuncunun Interact (E) ile kullanabildiği her şey: kapı, terminal, yardımcı...</summary>
    public interface IInteractable
    {
        Vector3 InteractPosition { get; }
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(PlayerController player);
    }

    /// <summary>Sahnedeki etkileşilebilir nesnelerin listesi (Find çağırmamak için).</summary>
    public static class Interactables
    {
        public static readonly List<IInteractable> All = new List<IInteractable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public static void Register(IInteractable i) { if (!All.Contains(i)) All.Add(i); }
        public static void Unregister(IInteractable i) => All.Remove(i);
    }
}
