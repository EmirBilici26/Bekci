using System;
using System.Collections;
using System.Collections.Generic;
using Bekci.AI;
using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// Görev akışı: görevler 1'den 5'e sırayla. Tamamlanan görev sonraki bölgenin kapısını açar.
    /// Başarısızlıkta oyuncu görevin kayıt noktasına döner, katılımcılar (robotlar) sıfırlanır.
    /// Bitiş ekranı için görev süreleri ve yakalanma sayısı tutulur.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        public static QuestManager Instance { get; private set; }

        public Quest[] quests;
        public PlayerController player;
        [Tooltip("Başarısızlıkta yardımcı da kayıt noktasının yanına taşınır")]
        public Vehicle companion;
        [Min(0f)] public float restartDelay = 1.5f;

        public Quest Current { get; private set; }
        public int CurrentIndex { get; private set; } = -1;
        public int CaptureCount { get; private set; }
        public readonly List<float> questDurations = new List<float>();
        public string Message { get; private set; }
        public bool AllDone => CurrentIndex >= quests.Length;

        public event Action<Quest> QuestStarted;
        public event Action<Quest> QuestCompleted;
        public event Action<Quest> QuestFailed;

        float messageUntil;
        bool restarting;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start() => StartQuest(0);

        public bool HasMessage => Time.time < messageUntil;

        public void ShowMessage(string text, float seconds = 3f)
        {
            Message = text;
            messageUntil = Time.time + seconds;
        }

        void StartQuest(int index)
        {
            CurrentIndex = index;
            if (quests == null || index >= quests.Length)
            {
                Current = null;
                ShowMessage("Şimdilik bu kadar: Görev 5 sonraki haftada eklenecek.", 6f);
                return;
            }
            Current = quests[index];
            Current.Begin();
            ShowMessage($"{Current.questTitle} başladı", 3f);
            Debug.Log($"[Görev] Başladı: {Current.questTitle}");
            QuestStarted?.Invoke(Current);
        }

        public void CompleteCurrent()
        {
            if (Current == null || restarting) return;
            Quest done = Current;
            questDurations.Add(Time.time - done.StartTime);
            done.End();
            if (done.exitDoor != null) done.exitDoor.Unlock(true);
            Debug.Log($"[Görev] Tamamlandı: {done.questTitle} ({Time.time - done.StartTime:0.0} sn)");
            QuestCompleted?.Invoke(done);
            StartQuest(CurrentIndex + 1);
            ShowMessage($"{done.questTitle} tamamlandı! Kapı açıldı.", 3f);
        }

        /// <param name="captured">Yakalanma sayacına eklensin mi? (süre dolunca hayır)</param>
        public void FailCurrent(string reason, bool captured = true)
        {
            if (Current == null || restarting) return;
            if (captured) CaptureCount++;
            Current.OnFailed();
            Debug.Log($"[Görev] Başarısız: {Current.questTitle} — {reason}");
            ShowMessage($"{reason}\nKayıt noktasından tekrar...", restartDelay + 0.5f);
            QuestFailed?.Invoke(Current);
            StartCoroutine(RestartRoutine());
        }

        IEnumerator RestartRoutine()
        {
            restarting = true;
            if (player != null) player.InputLocked = true;
            yield return new WaitForSeconds(restartDelay);

            Transform cp = Current.checkpoint;
            if (cp != null && player != null) player.Teleport(cp.position, cp.rotation);
            if (cp != null && companion != null)
                companion.Teleport(cp.position - cp.forward * 1.5f + cp.right * 1f, cp.rotation);
            if (player != null) player.InputLocked = false;
            restarting = false;
            Current.Begin();
        }
    }
}
