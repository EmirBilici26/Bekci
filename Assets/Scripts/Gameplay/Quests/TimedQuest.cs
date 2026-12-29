using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// Süreli görev. Süre, oyuncu görev bölgesine girince işlemeye başlar; bitince görev başarısız olur.
    /// </summary>
    public class TimedQuest : Quest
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
            PlayerController player = PlayerController.Instance;
            if (!TimerRunning)
            {
                if (player == null || !area.Contains(new Vector2(player.transform.position.x, player.transform.position.z))) return;
                TimerRunning = true;
                OnAreaEntered();
            }
            Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
            if (Remaining <= 0f) QuestManager.Instance?.FailCurrent(timeoutReason, false);
        }

        protected virtual void OnAreaEntered() { }

        public override string StatusLine =>
            TimerRunning ? $"Kalan süre: {Mathf.CeilToInt(Remaining)} sn" : "Görev bölgesine git (süre orada başlar)";
    }
}
