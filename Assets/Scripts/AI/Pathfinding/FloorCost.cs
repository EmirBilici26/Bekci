using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Zemin maliyeti bölgesi (ıslak zemin, kablo vb.). "Zemin" katmanında, tetikleyici (trigger)
    /// bir BoxCollider üzerinde durur. GridGraph tarama sırasında bu bölgelerin altındaki hücrelere
    /// costMultiplier maliyetini yazar.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class FloorCost : MonoBehaviour
    {
        public string floorName = "Islak zemin";
        [Tooltip("1 = normal zemin. A* bu hücrelerden geçerken adım maliyetini bu kadar artırır.")]
        [Min(1f)] public float costMultiplier = 5f;

        void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }
    }
}
