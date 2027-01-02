using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// Oyuncunun canı (Y-08): 0–100 arası, ekranda üç elmas olarak gösterilir (elmas başına yaklaşık 33).
    /// Can görevler arasında taşınır. Sıfırlanınca görev başarısız olur ve kayıt noktasından tam canla başlar.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        public const float Max = 100f;
        public const int Diamonds = 3;

        [Tooltip("Küçük hasarlardan (kablo, drone) sonra bu süre yeni küçük hasar alınmaz")]
        [Min(0f)] public float hitCooldown = 1f;

        public float Value { get; private set; } = Max;
        /// <summary>Son hasarın zamanı (ekrandaki kırmızı parlama için).</summary>
        public float LastHitTime { get; private set; } = float.NegativeInfinity;

        PlayerController player;

        void Awake() => player = GetComponent<PlayerController>();

        /// <summary>Küçük hasar: bekleme süresi dolmadıysa ya da görev yeniden başlıyorsa yok sayılır.</summary>
        /// <param name="lethal">Hayırsa can en az 1 kalır (Görev 1 öğretici, başarısızlığı yok).</param>
        /// <returns>Hasar alındı mı?</returns>
        public bool Hit(float amount, string source, bool lethal = true)
        {
            if (Time.time - LastHitTime < hitCooldown || (player != null && player.InputLocked)) return false;
            float floor = lethal ? 0f : Mathf.Min(1f, Value);
            Value = Mathf.Clamp(Value - amount, floor, Max);
            LastHitTime = Time.time;
            Debug.Log($"[Can] {source}: -{amount:0} → {Value:0}");
            if (Value <= 0f) QuestManager.Instance?.FailCurrent("Canın bitti!", false);
            return true;
        }

        public void Refill() => Value = Max;

        /// <summary>Soldan i. elmasın doluluğu (0–1). Can azaldıkça önce sağdaki elmas boşalır.</summary>
        public static float DiamondFill(float health, int i) => Mathf.Clamp01(health / Max * Diamonds - i);
    }
}
