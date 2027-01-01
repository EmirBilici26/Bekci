using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Her yerde gereken küçük yardımcılar. Oyun yatay düzlemde (x, z) geçtiği için uzaklıklar yükseklik yok sayılarak ölçülür.
    /// </summary>
    public static class Ortak
    {
        /// <summary>Vektörün yatay kısmı (y = 0).</summary>
        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>Yatay uzaklık.</summary>
        public static float FlatDistance(this Vector3 a, Vector3 b) => (a - b).Flat().magnitude;

        /// <summary>Nokta (x, z) bölgesinin içinde mi?</summary>
        public static bool ContainsXZ(this Rect area, Vector3 p) => area.Contains(new Vector2(p.x, p.z));

        /// <summary>Noktayı bölgenin içine, kenardan en az margin uzağa çek.</summary>
        public static Vector3 ClampXZ(this Rect area, Vector3 p, float margin) => new Vector3(
            Mathf.Clamp(p.x, area.xMin + margin, area.xMax - margin), p.y,
            Mathf.Clamp(p.z, area.yMin + margin, area.yMax - margin));

        /// <summary>Inspector'da boş bırakılan maske için varsayılan katman.</summary>
        public static LayerMask OrLayer(this LayerMask mask, string layer) => mask.value != 0 ? mask : (LayerMask)LayerMask.GetMask(layer);

        /// <summary>İki nokta arasında mask katmanından bir engel var mı?</summary>
        public static bool Blocked(Vector3 from, Vector3 to, LayerMask mask) =>
            Physics.Linecast(from, to, mask, QueryTriggerInteraction.Ignore);
    }
}
