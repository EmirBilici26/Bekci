using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// Basit arayüz (blokaj aşaması, IMGUI): etkin görev ve amacı (her zaman ekranda),
    /// etkileşim ipucu, görev mesajları ve üç elmaslı can göstergesi (Y-08).
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public QuestManager quests;
        public PlayerController player;

        const float DiamondSize = 52f, FlashTime = 0.5f;
        static readonly Color Full = new Color(0.45f, 0.9f, 1f), Low = new Color(1f, 0.35f, 0.3f), Empty = new Color(0.1f, 0.12f, 0.18f, 0.75f);

        GUIStyle panel, title, body, center, prompt;
        Texture2D diamond;

        void OnDestroy() => Destroy(diamond);

        /// <summary>GUI.skin yalnızca OnGUI içinde okunabilir; stiller ilk çizimde kurulur.</summary>
        void EnsureStyles()
        {
            if (panel != null) return;
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 8, 8), alignment = TextAnchor.UpperLeft };
            title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, richText = true };
            body = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, richText = true };
            center = new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            prompt = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            diamond = MakeDiamond(64);
        }

        /// <summary>Elmas simgesi: üstte düz tabla, altta sivri uç, dikey yüzeyler farklı parlaklıkta. Rengi GUI.color verir.</summary>
        static Texture2D MakeDiamond(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = (y + 0.5f) / n, u = Mathf.Abs((x + 0.5f) / n * 2f - 1f);
                const float girdle = 0.64f; // en geniş yer
                float half = v < girdle ? v / girdle : Mathf.Lerp(1f, 0.6f, (v - girdle) / (1f - girdle));
                float shade = (u < half * 0.4f ? 1f : x < n / 2 ? 0.86f : 0.68f) * (v < girdle ? 0.9f : 1f);
                tex.SetPixel(x, y, new Color(shade, shade, shade, Mathf.Clamp01((half - u) * n * 0.5f)));
            }
            tex.Apply();
            return tex;
        }

        /// <summary>Sol altta üç elmas; her biri canın üçte biri kadar alttan dolar. Hasar alınca ekran kısaca kızarır.</summary>
        void DrawHealth(PlayerHealth health)
        {
            float flash = 1f - (Time.time - health.LastHitTime) / FlashTime;
            if (flash > 0f) Draw(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture, new Color(1f, 0.1f, 0.05f, flash * 0.1f));

            float top = Screen.height - DiamondSize - 16f;
            Color color = health.Value > PlayerHealth.Max / PlayerHealth.Diamonds ? Full : Low;
            for (int i = 0; i < PlayerHealth.Diamonds; i++)
            {
                var r = new Rect(16f + i * (DiamondSize + 8f), top, DiamondSize, DiamondSize);
                float fill = PlayerHealth.DiamondFill(health.Value, i);
                Draw(r, diamond, Empty);
                GUI.color = color;
                GUI.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - r.height * fill, r.width, r.height * fill), diamond, new Rect(0, 0, 1, fill));
                GUI.color = Color.white;
            }
            GUI.Label(new Rect(24f + PlayerHealth.Diamonds * (DiamondSize + 8f), top + 14f, 90, 26), $"Can {Mathf.CeilToInt(health.Value)}", title);
        }

        static void Draw(Rect r, Texture2D texture, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r, texture);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            EnsureStyles();
            if (player != null) DrawHealth(player.Health);
            if (quests != null)
            {
                Quest q = quests.Current;
                GUILayout.BeginArea(new Rect(10, 10, 480, 185), panel);
                if (q != null)
                {
                    GUILayout.Label($"{q.questTitle}  <size=13>· {q.regionName}</size>", title);
                    GUILayout.Label(q.objective, body);
                    GUILayout.Label(q.StatusLine ?? $"Süre: {Time.time - q.StartTime:0} sn", body);
                }
                else GUILayout.Label("Tüm hazır görevler tamamlandı", title);
                GUILayout.Label($"Yakalanma: {quests.CaptureCount}", body);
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
