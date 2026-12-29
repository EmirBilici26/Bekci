using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// Basit arayüz (blokaj aşaması, IMGUI): etkin görev ve amacı (her zaman ekranda),
    /// etkileşim ipucu ve görev mesajları. Can göstergesi Y-08'de (24 Ara) eklenecek.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public QuestManager quests;
        public PlayerController player;

        GUIStyle panel, title, body, center, prompt;

        void EnsureStyles()
        {
            if (panel != null) return;
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 8, 8), alignment = TextAnchor.UpperLeft };
            title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, richText = true };
            body = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, richText = true };
            center = new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            prompt = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        }

        void OnGUI()
        {
            EnsureStyles();
            if (quests != null)
            {
                Quest q = quests.Current;
                GUILayout.BeginArea(new Rect(10, 10, 480, 185), panel);
                if (q != null)
                {
                    GUILayout.Label($"{q.questTitle}  <size=13>· {q.regionName}</size>", title);
                    GUILayout.Label(q.objective, body);
                    string status = q.StatusLine ?? $"Süre: {Time.time - q.StartTime:0} sn";
                    GUILayout.Label(status, body);
                    GUILayout.Label($"Yakalanma: {quests.CaptureCount}", body);
                }
                else
                {
                    GUILayout.Label("Tüm hazır görevler tamamlandı", title);
                    GUILayout.Label($"Yakalanma: {quests.CaptureCount}", body);
                }
                GUILayout.EndArea();

                if (quests.HasMessage)
                    GUI.Box(new Rect(Screen.width * 0.5f - 260, Screen.height * 0.3f, 520, 80), quests.Message, center);
            }

            GUI.Label(new Rect(Screen.width - 330, 10, 320, 24), "WASD hareket · Shift koş · E etkileşim · F1 YZ", body);

            if (player != null && player.Focused != null)
                GUI.Box(new Rect(Screen.width * 0.5f - 200, Screen.height - 90, 400, 34), $"[E] {player.Focused.Prompt}", prompt);
        }
    }
}
