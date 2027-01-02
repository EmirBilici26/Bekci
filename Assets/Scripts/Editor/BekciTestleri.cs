using System.Collections.Generic;
using System.Text;
using Bekci.AI;
using Bekci.AI.BT;
using Bekci.AI.Goap;
using Bekci.Oyun;
using UnityEditor;
using UnityEngine;

namespace Bekci.EditorTools
{
    /// <summary>
    /// Birim testleri (menü: Bekci > Testler). Test Framework paketi gerektirmez; sonucu Console'a ve pencereye yazar.
    /// Y-03: A* bilinen ızgarada en kısa ve en ucuz yolu buluyor mu?
    /// G-03: GOAP 3 eylemlik basit planı ve öneri tablosundaki planları buluyor mu?
    /// </summary>
    public static class BekciTestleri
    {
        /// <summary>Testler için dizi tabanlı ızgara.</summary>
        class ArrayGrid : IPathGrid
        {
            public readonly bool[,] walk;
            public readonly float[,] cost;
            public int Width { get; }
            public int Height { get; }

            public ArrayGrid(int w, int h)
            {
                Width = w; Height = h;
                walk = new bool[w, h];
                cost = new float[w, h];
                for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++) { walk[x, y] = true; cost[x, y] = 1f; }
            }

            public bool IsWalkable(int x, int y) => walk[x, y];
            public float GetCost(int x, int y) => cost[x, y];

            public float[,] ground; // boşsa düz harita
            public bool CanStep(int x, int y, int k) =>
                ground == null || Mathf.Abs(ground[x + AStar.Dx[k], y + AStar.Dy[k]] - ground[x, y]) <= 0.5f;
        }

        static Vector2Int C(int x, int y) => new Vector2Int(x, y); // hücre

        static int passed, failed;
        static StringBuilder log;

        static void Check(bool condition, string name, string detail = "")
        {
            if (condition) passed++; else failed++;
            log.AppendLine($"{(condition ? '✔' : '✘')} {name} {detail}");
        }

        [MenuItem("Bekci/Testler/Tüm testleri çalıştır")]
        public static void RunAll()
        {
            passed = failed = 0;
            log = new StringBuilder();
            AStarTests();
            HeightTests();
            GoapTests();
            BehaviorTreeTests();
            FlockAndHideTests();
            HealthTests();
            string summary = $"Testler: {passed} geçti, {failed} kaldı";
            Debug.Log($"[Test] {summary}\n{log}");
            if (failed > 0) Debug.LogError($"[Test] {failed} test KALDI — ayrıntı yukarıda.");
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Bekci testleri", summary + "\n\n" + log, "Tamam");
        }

        // ---------------- A* ----------------
        static void AStarTests()
        {
            var path = new List<Vector2Int>();
            const float sqrt2 = 1.41421356f;

            // 1) Açık 5x5 ızgara: köşeden köşeye 4 çapraz adım
            var open = new ArrayGrid(5, 5);
            bool ok = AStar.FindPath(open, C(0, 0), C(4, 4), path, out var s1);
            Check(ok && Mathf.Abs(s1.cost - 4 * sqrt2) < 0.001f && path.Count == 5,
                "A* açık ızgara en kısa yol", $"(maliyet {s1.cost:0.000}, beklenen {4 * sqrt2:0.000})");

            // 2) Duvar: x=2 sütunu y=0..3 kapalı, tek geçit y=4
            var wall = new ArrayGrid(5, 5);
            for (int y = 0; y <= 3; y++) wall.walk[2, y] = false;
            ok = AStar.FindPath(wall, C(0, 0), C(4, 0), path, out var s2);
            Check(ok && path.Contains(C(2, 4)), "A* duvarın etrafından dolaşıyor", $"(maliyet {s2.cost:0.000})");
            Check(ok && Mathf.Abs(s2.cost - Dijkstra(wall, C(0, 0), C(4, 0))) < 0.001f,
                "A* maliyeti = Dijkstra maliyeti (duvarlı)");

            // 3) Kısa ama pahalı yol yerine uzun ama ucuz yol: orta sıra ıslak (maliyet 5)
            var wet = new ArrayGrid(7, 3);
            for (int x = 1; x <= 5; x++) wet.cost[x, 1] = 5f;
            ok = AStar.FindPath(wet, C(0, 1), C(6, 1), path, out var s3);
            Check(ok && !path.Exists(p => p.y == 1 && p.x >= 1 && p.x <= 5), "A* ıslak zeminden kaçınıyor (uzun ama ucuz)", $"(maliyet {s3.cost:0.000}, düz yol 26.0)");

            // 4) Islak zemin dışında yol yoksa ıslak zeminden geçer
            var forced = new ArrayGrid(7, 3);
            for (int x = 1; x <= 5; x++) { forced.cost[x, 1] = 5f; forced.walk[x, 0] = false; forced.walk[x, 2] = false; }
            ok = AStar.FindPath(forced, C(0, 1), C(6, 1), path, out var s4);
            Check(ok && Mathf.Abs(s4.cost - 26f) < 0.001f, "A* tek yol ıslaksa oradan geçiyor", $"(maliyet {s4.cost:0.000}, beklenen 26)");

            // 5) Ulaşılamaz hedef
            var closed = new ArrayGrid(5, 5);
            for (int y = 0; y < 5; y++) closed.walk[2, y] = false;
            Check(!AStar.FindPath(closed, C(0, 0), C(4, 4), path, out _), "A* ulaşılamaz hedefte false");

            // 6) Köşe kesme yok
            var corner = new ArrayGrid(2, 2);
            corner.walk[1, 0] = false;
            ok = AStar.FindPath(corner, C(0, 0), C(1, 1), path, out var s6);
            Check(ok && path.Count == 3, "A* köşe kesmiyor", $"(adım {path.Count - 1})");

            // 7) Rastgele ızgaralar: A* = Dijkstra (sezgisel kabul edilebilir mi?)
            var rng = new System.Random(42);
            const int total = 30;
            int agree = 0;
            for (int t = 0; t < total; t++)
            {
                var g = new ArrayGrid(20, 20);
                for (int x = 0; x < 20; x++)
                for (int y = 0; y < 20; y++)
                {
                    if (rng.NextDouble() < 0.25) g.walk[x, y] = false;
                    else if (rng.NextDouble() < 0.2) g.cost[x, y] = 1 + rng.Next(1, 6);
                }
                g.walk[0, 0] = g.walk[19, 19] = true;
                float d = Dijkstra(g, C(0, 0), C(19, 19));
                bool found = AStar.FindPath(g, C(0, 0), C(19, 19), path, out var st);
                if ((!found && float.IsPositiveInfinity(d)) ||
                    (found && Mathf.Abs(st.cost - d) < 0.01f && Mathf.Abs(AStar.PathCost(g, path) - st.cost) < 0.01f))
                    agree++;
            }
            Check(agree == total, "A* 30 rastgele ızgarada en ucuz yolu buluyor", $"({agree}/{total})");
        }

        /// <summary>Referans: yığınsız, sezgiselsiz Dijkstra (O(n²)), A* ile aynı kenar maliyetleri.</summary>
        static float Dijkstra(IPathGrid g, Vector2Int s, Vector2Int t)
        {
            int w = g.Width, h = g.Height, n = w * h;
            var dist = new float[n];
            var done = new bool[n];
            for (int i = 0; i < n; i++) dist[i] = float.PositiveInfinity;
            dist[s.y * w + s.x] = 0f;
            for (int iter = 0; iter < n; iter++)
            {
                int u = -1;
                float best = float.PositiveInfinity;
                for (int i = 0; i < n; i++) if (!done[i] && dist[i] < best) { best = dist[i]; u = i; }
                if (u < 0) break;
                done[u] = true;
                int ux = u % w, uy = u / w;
                for (int k = 0; k < 8; k++)
                {
                    int vx = ux + AStar.Dx[k], vy = uy + AStar.Dy[k];
                    if (vx < 0 || vy < 0 || vx >= w || vy >= h || !g.IsWalkable(vx, vy)) continue;
                    bool diag = k >= 4;
                    if (diag && (!g.IsWalkable(vx, uy) || !g.IsWalkable(ux, vy))) continue;
                    float c = (diag ? 1.41421356f : 1f) * 0.5f * (g.GetCost(ux, uy) + g.GetCost(vx, vy));
                    int v = vy * w + vx;
                    if (dist[u] + c < dist[v]) dist[v] = dist[u] + c;
                }
            }
            return dist[t.y * w + t.x];
        }

        /// <summary>Yükseklik: 1 birimlik platforma yalnızca rampadan çıkılabilmeli.</summary>
        static void HeightTests()
        {
            var g = new ArrayGrid(7, 5) { ground = new float[7, 5] };
            for (int x = 4; x < 7; x++) for (int y = 0; y < 5; y++) g.ground[x, y] = 1f;
            g.ground[2, 4] = 0.35f; g.ground[3, 4] = 0.7f; // tek rampa: y=4 sırası
            var path = new List<Vector2Int>();
            bool ok = AStar.FindPath(g, C(0, 0), C(6, 0), path, out _);
            Check(ok && path.Contains(C(2, 4)) && path.Contains(C(3, 4)),
                "A* platforma rampadan çıkıyor", $"({path.Count} hücre)");
            g.ground[3, 4] = 0f;
            ok = AStar.FindPath(g, C(0, 0), C(6, 0), path, out _);
            Check(!ok, "A* rampasız platforma tırmanmıyor");
        }

        // ---------------- GOAP ----------------
        static void GoapTests()
        {
            // G-03: 3 eylemlik basit plan; pahalı kısa yol (pencere) yerine ucuz uzun yol
            var simple = new List<GoapAction>
            {
                new GoapAction("Anahtarı al", 1).Gives("anahtarVar"),
                new GoapAction("Kapıyı aç", 1).Requires("anahtarVar").Gives("kapıAçık"),
                new GoapAction("İçeri gir", 1).Requires("kapıAçık").Gives("içeride"),
                new GoapAction("Pencereden gir", 5).Gives("içeride"),
            };
            var r = GoapPlanner.Plan(new WorldState(), new WorldState().Set("içeride", true), simple);
            Check(r.found && r.plan.Count == 3 && r.plan[0].name == "Anahtarı al" && Mathf.Approximately(r.cost, 3f),
                "GOAP 3 eylemlik basit plan", $"[{r}]");

            // Anahtar zaten varsa 2 eylem yeter
            r = GoapPlanner.Plan(new WorldState().Set("anahtarVar", true), new WorldState().Set("içeride", true), simple);
            Check(r.found && r.plan.Count == 2 && r.plan[0].name == "Kapıyı aç", "GOAP mevcut durumu kullanıyor", $"[{r}]");

            // Öneri tablosu: 3 başlangıç durumu (plan tablosu G-12'nin ilk hali)
            var actions = ThiefActionLibrary.Create();
            var goal = ThiefActionLibrary.Goal();

            r = GoapPlanner.Plan(new WorldState(), goal, actions);
            Check(r.found && Mathf.Approximately(r.cost, 6f) && r.plan[r.plan.Count - 1].name == "Kaç",
                "GOAP hırsız: hepsi açık → maliyet 6", $"[{r}]  (kart ve sigorta planları eşit maliyetli)");

            ThiefActionLibrary.Find(actions, "Kartı al").Blocked = true;
            r = GoapPlanner.Plan(new WorldState(), goal, actions);
            Check(r.found && Mathf.Approximately(r.cost, 6f) && r.plan[0].name == "Sigortadan lazerleri kapat",
                "GOAP hırsız: kart korunuyor → sigorta planı", $"[{r}]");

            ThiefActionLibrary.Find(actions, "Sigortadan lazerleri kapat").Blocked = true;
            r = GoapPlanner.Plan(new WorldState(), goal, actions);
            Check(r.found && Mathf.Approximately(r.cost, 7f) && r.plan[0].name == "Çatı camını kır",
                "GOAP hırsız: ikisi de korunuyor → çatı planı", $"[{r}]");

            ThiefActionLibrary.Find(actions, "Çatı camını kır").Blocked = true;
            r = GoapPlanner.Plan(new WorldState(), goal, actions);
            Check(!r.found, "GOAP hırsız: hiçbir yol yoksa plan yok", $"[{r}]");

            // Kart zaten elindeyse kasa planı daha ucuz (4)
            actions = ThiefActionLibrary.Create();
            r = GoapPlanner.Plan(new WorldState().Set(ThiefActionLibrary.KartVar, true), goal, actions);
            Check(r.found && Mathf.Approximately(r.cost, 4f) && r.plan[0].name == "Kasa kapısını aç",
                "GOAP hırsız: kart elinde → kasa planı (4)", $"[{r}]");
        }

        // ---------------- Davranış ağacı ----------------
        static void BehaviorTreeTests()
        {
            bool first = false;
            float now = 0f;
            int warned = 0;
            var trace = new List<string>();
            Node tree = new Selector("Kök",
                new Sequence("Önce", new Condition("Koşul", () => first), new ActionNode("A", () => NodeStatus.Success)),
                new ActionNode("B", () => NodeStatus.Running));
            Check(tree.Tick(trace) == NodeStatus.Running && string.Join(">", trace) == "Kök>B", "BT Selector sıradaki dala geçiyor", $"[{string.Join(" > ", trace)}]");
            first = true;
            trace.Clear();
            Check(tree.Tick(trace) == NodeStatus.Success && trace.Contains("A") && !trace.Contains("B"), "BT üst dal öncelikli", $"[{string.Join(" > ", trace)}]");
            Check(new Inverter(new Condition("K", () => true)).Tick(null) == NodeStatus.Failure, "BT Inverter sonucu çeviriyor");

            Node cd = new Cooldown(5f, () => now, new ActionNode("Uyar", () => { warned++; return NodeStatus.Success; }));
            cd.Tick(null); now = 3f; cd.Tick(null); now = 5.1f; cd.Tick(null);
            Check(warned == 2, "BT Cooldown süre dolmadan yeniden çalıştırmıyor", $"({warned} kez)");
        }

        // ---------------- Sürü komşu ızgarası ve saklanma ----------------
        static void FlockAndHideTests()
        {
            var rnd = new System.Random(7);
            var points = new List<Vector3>();
            var grid = new FlockGrid<int>(5f);
            for (int i = 0; i < 200; i++)
            {
                var p = new Vector3((float)rnd.NextDouble() * 60f - 30f, 0f, (float)rnd.NextDouble() * 60f - 30f);
                points.Add(p);
                grid.Add(p, i);
            }
            bool same = true;
            var found = new List<int>();
            for (int i = 0; i < points.Count; i++)
            {
                grid.Query(points[i], 5f, found);
                same &= points.FindAll(q => (q - points[i]).sqrMagnitude <= 25f).Count == found.Count;
            }
            Check(same, "Sürü ızgarası kaba kuvvetle aynı komşuları buluyor", "(200 ajan)");

            Vector3 behind = HidingSpot.PointBehind(Vector3.zero, new Vector2(1f, 2f), 0.5f, new Vector3(-10f, 0f, 0f));
            Check((behind - new Vector3(1.5f, 0f, 0f)).magnitude < 0.001f, "Hide noktası engelin öbür yanında", $"{behind}");
        }

        // ---------------- Can ----------------
        static void HealthTests()
        {
            var go = new GameObject("Can testi") { hideFlags = HideFlags.HideAndDontSave };
            var h = go.AddComponent<PlayerHealth>();
            h.hitCooldown = 1000f;
            bool first = h.Hit(8f, "test"), second = h.Hit(8f, "test");
            Check(first && !second && h.Value == 92f, "Can: bekleme süresinde ikinci hasar yok sayılıyor", $"({h.Value})");
            h.hitCooldown = 0f;
            h.Hit(500f, "test", false);
            Check(h.Value == 1f, "Can: öldürmeyen hasar en az 1 bırakıyor", $"({h.Value})");
            h.Hit(500f, "test");
            Check(h.Value == 0f, "Can: sıfırın altına inmiyor", $"({h.Value})");
            h.Refill();
            Check(h.Value == PlayerHealth.Max, "Can: yeniden doluyor", $"({h.Value})");
            Object.DestroyImmediate(go);

            string Fill(float health) => $"{PlayerHealth.DiamondFill(health, 0):0.00} {PlayerHealth.DiamondFill(health, 1):0.00} {PlayerHealth.DiamondFill(health, 2):0.00}";
            Check(Fill(100f) == Fill(1000f) && PlayerHealth.DiamondFill(50f, 0) == 1f && Mathf.Approximately(PlayerHealth.DiamondFill(50f, 1), 0.5f) &&
                  PlayerHealth.DiamondFill(50f, 2) == 0f && PlayerHealth.DiamondFill(0f, 0) == 0f, "Can: elmaslar sağdan boşalıyor", $"(50 can: {Fill(50f)})");
        }

        [MenuItem("Bekci/Testler/GOAP plan tablosunu yazdır")]
        public static void PrintPlanTable()
        {
            var sb = new StringBuilder("[GOAP] Usta hırsız plan tablosu\n");
            string[][] cases =
            {
                new string[0],
                new[] { "Kartı al" },
                new[] { "Kartı al", "Sigortadan lazerleri kapat" },
            };
            string[] labels = { "Hepsi açık", "Kart korunuyor", "Kart + sigorta korunuyor" };
            for (int i = 0; i < cases.Length; i++)
            {
                var actions = ThiefActionLibrary.Create();
                foreach (var name in cases[i]) ThiefActionLibrary.Find(actions, name).Blocked = true;
                var r = GoapPlanner.Plan(new WorldState(), ThiefActionLibrary.Goal(), actions);
                sb.AppendLine($"{labels[i],-26} | {r} | açılan düğüm: {r.expanded}");
            }
            Debug.Log(sb.ToString());
        }
    }
}
