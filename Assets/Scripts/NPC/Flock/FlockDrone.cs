using Bekci.AI;
using UnityEngine;

namespace Bekci.NPC
{
    /// <summary>Sürüdeki bir drone (Görev 4). Kararı FlockManager verir; bu bileşen drone'un durumunu tutar.</summary>
    [RequireComponent(typeof(Vehicle))]
    public class FlockDrone : MonoBehaviour
    {
        public Vehicle Vehicle { get; private set; }
        /// <summary>Bu karede oyuncudan / yardımcıdan kaçıyor mu?</summary>
        public bool Threatened { get; set; }
        /// <summary>Şarj istasyonuna girdi mi?</summary>
        public bool Docked { get; set; }
        /// <summary>İstasyondaki park yeri.</summary>
        public Vector3 DockPoint { get; set; }
        [System.NonSerialized] public Vector3 wanderTarget = Vector3.forward;

        Vector3 startPosition;
        Quaternion startRotation;

        void Awake()
        {
            Vehicle = GetComponent<Vehicle>();
            startPosition = transform.position;
            startRotation = transform.rotation;
        }

        public void ResetToStart()
        {
            Threatened = Docked = false;
            Vehicle.Teleport(startPosition, startRotation);
        }
    }
}
