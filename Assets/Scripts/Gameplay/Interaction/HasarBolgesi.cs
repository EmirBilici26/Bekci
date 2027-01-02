using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>Oyuncu içindeyken belirli aralıklarla hasar veren daire (ıslak zemindeki elektrikli kablo).</summary>
    public class HasarBolgesi : MonoBehaviour
    {
        public string sourceName = "Elektrikli kablo";
        [Min(0f)] public float radius = 1.1f;
        [Min(0f)] public float damage = 5f;
        [Tooltip("Kapalıysa canı sıfırlayamaz")]
        public bool lethal;
        [Tooltip("Kıvılcım gibi titreyen ışık (isteğe bağlı)")]
        public Light spark;
        [Min(0f)] public float sparkIntensity = 7f;

        void Update()
        {
            if (spark != null) spark.intensity = Mathf.PerlinNoise(Time.time * 14f, 0f) > 0.45f ? sparkIntensity : 0.5f;

            PlayerController player = PlayerController.Instance;
            if (player != null && Vector3.Distance(player.transform.position, transform.position) <= radius &&
                player.Health.Hit(damage, sourceName, lethal))
                QuestManager.Instance?.ShowMessage("Sudaki kablo elektrikli, uzak dur!", 2f);
        }
    }
}
