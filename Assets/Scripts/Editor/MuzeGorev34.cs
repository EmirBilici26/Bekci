using System.Collections.Generic;
using System.Linq;
using Bekci.AI;
using Bekci.NPC;
using Bekci.Oyun;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Bekci.EditorTools
{
    /// <summary>
    /// Görev 3 (çırak hırsız) ve Görev 4 (drone sürüsü) kurulumu.
    /// Sahneyi baştan yazmaz: açık Müze sahnesine ekler, elle yapılan değişiklikler korunur.
    /// Yeniden çalıştırılırsa yalnızca kendi eklediği objeleri siler ve yeniden kurar.
    /// </summary>
    public static partial class MuzeSahneKurucu
    {
        const string Quests34Root = "Görev 3-4 (hırsız, sürü)";
        // Görev 2 kayıt noktası koridorda: galerinin içindeyken devriye gezen drone bekleyen oyuncuyu yakalıyordu
        static readonly Vector3 Q2Checkpoint = new Vector3(25.5f, 0.05f, 36f);
        static readonly Rect ThiefArea = R(57, 31, 83, 59);
        static readonly Rect FlockArea = R(57.2f, 0.9f, 83, 29);

        [MenuItem("Bekci/Görev 3-4'ü sahneye ekle", priority = 1)]
        public static void AddQuests34Menu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Sahne kurucu] Önce Play modundan çıkın.");
                return;
            }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath);
            }
            layerEngel = EnsureLayer("Engel");
            layerOyuncu = EnsureLayer("Oyuncu");
            layerNpc = EnsureLayer("NPC");
            layerZemin = EnsureLayer("Zemin");
            layerYer = EnsureLayer("Yer");
            UseSavedModels();
            AddQuests34();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Sahne kurucu] Görev 3 ve 4 sahneye eklendi.");
        }

        /// <summary>Play sırasında etkin görevi tamamlar ve oyuncuyu sonraki görevin kayıt noktasına taşır (test ve sunum için).</summary>
        [MenuItem("Bekci/Testler/Görevi atla (Play sırasında)")]
        public static void SkipQuest()
        {
            QuestManager qm = QuestManager.Instance;
            if (!Application.isPlaying || qm == null || qm.Current == null) return;
            qm.CompleteCurrent();
            if (qm.Current == null || qm.Current.checkpoint == null) return;
            Transform cp = qm.Current.checkpoint;
            qm.player.Teleport(cp.position, cp.rotation);
            qm.companion.Teleport(cp.position - cp.forward * 1.5f + cp.right, cp.rotation);
        }

        static void AddQuests34()
        {
            GameObject old = GameObject.Find(Quests34Root);
            if (old != null) Object.DestroyImmediate(old);
            Transform root = Group(Quests34Root);

            var qm = InScene<QuestManager>().First();
            var player = InScene<PlayerController>().First();
            var companion = InScene<CompanionController>().First();
            Vehicle companionVehicle = companion.GetComponent<Vehicle>();
            Door d34 = GameObject.Find("Kapı 3→4").GetComponent<Door>();
            Door d45 = GameObject.Find("Kapı 4→5").GetComponent<Door>();

            // ---------- Görev 2 ayarları ----------
            Quest q2 = qm.quests[1];
            q2.checkpoint.position = Q2Checkpoint;
            foreach (GuardAI g in InScene<GuardAI>())
            {
                g.chaseSpeed = 7f;
                g.suspiciousSpeed = 3.6f;
                EditorUtility.SetDirty(g);
            }

            // ---------- Saklanma noktaları (ortak liste) ----------
            Transform spots = Group("Saklanma noktaları", root);
            var names = new Dictionary<string, string>
            {
                { "Kaya (saklanma)", "kaya" }, { "Devrik kütük", "devrik kütük" }, { "Dinozor iskeleti", "dinozor iskeleti" },
                { "Heykel", "heykel" }, { "Vitrin", "vitrin" }
            };
            foreach (BoxCollider c in InScene<BoxCollider>())
            {
                if (!names.TryGetValue(c.name, out string label)) continue;
                Bounds b = c.bounds;
                if (label == "kaya") label = b.center.x < 66 ? "batıdaki büyük kaya" : b.center.x < 74 ? "kapının yanındaki kaya" : "doğudaki kaya";
                var s = new GameObject("Saklanma: " + label).AddComponent<HidingSpot>();
                s.transform.SetParent(spots, false);
                s.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
                s.spotName = label;
                s.halfSize = new Vector2(b.extents.x, b.extents.z);
            }

            // Yardımcının işareti
            GameObject marker = Obj("Saklanma işareti", root, V(30, 0.06f, 36), 0, "SaklanmaIsareti", b =>
            {
                b.Torus("IsikTurkuaz", V(0, 0.03f, 0), 0.6f, 0.035f, null, 32, 360, 6);
                b.Torus("IsikTurkuaz", V(0, 0.03f, 0), 0.3f, 0.025f, null, 24, 360, 6);
                b.Lathe("IsikTurkuaz", V(0, 1.9f, 0), new[] { new Vector2(0, 0), new Vector2(0.16f, 0.3f), new Vector2(0, 0.3f) }, 4);
            }, false);
            companion.hideMarker = marker.transform;
            companion.cutOffDistance = 6f;
            companion.herdDistance = 5f;
            EditorUtility.SetDirty(companion);

            // ---------- Görev 3 ----------
            var vision = player.GetComponent<Vision>();
            if (vision == null) vision = player.gameObject.AddComponent<Vision>();
            vision.fieldOfView = 100f;
            vision.viewDistance = 13f;
            vision.occluderMask = 1 << layerEngel;
            vision.checkInterval = 0.05f;
            vision.enabled = false; // Görev 3 başlayınca açılır

            GameObject thiefGo = MakeAgent("Çırak hırsız", root, OnGround(79, 51), 200f);
            var tv = thiefGo.AddComponent<Vehicle>();
            tv.maxSpeed = 2.2f;
            tv.maxForce = 30f;
            tv.obstacleMask = 1 << layerEngel;
            var thief = thiefGo.AddComponent<ApprenticeThief>();
            thief.player = player;
            thief.companion = companionVehicle;
            thief.playerVision = vision;
            thief.area = ThiefArea;
            thief.spawnPoints = new[]
            {
                Point("Hırsız başlangıcı 1", root, V(79, 0, 51), 200f),
                Point("Hırsız başlangıcı 2", root, V(66, 0, 55), 140f),
                Point("Hırsız başlangıcı 3", root, V(80, 0, 34), 0f)
            };
            KarakterModelleri.Bekci(thiefGo.transform, KarakterModelleri.CirakHirsiz);
            SetLayerRecursive(thiefGo, layerNpc);

            var q3 = NewQuest<ThiefQuest>(root, "Görev 3 - Çırak hırsız", V(58.5f, 0, 42.3f), 90f);
            q3.questTitle = "Görev 3/5 – Çırak hırsız";
            q3.regionName = "Doğa tarihi salonu";
            q3.objective = "Salona saklanan çırak hırsızı süre bitmeden yakala. Onu yalnızca baktığın yöndeyse görürsün. Yardımcın kaçış yolunu keser.";
            q3.exitDoor = d34;
            q3.area = R(57, 30, 84, 60);
            q3.timeLimit = 90f;
            q3.timeoutReason = "Süre doldu, hırsız kaçtı!";
            q3.thief = thief;
            q3.playerVision = vision;
            q3.participants.Add(thief);

            // ---------- Görev 4 ----------
            Transform station = Point("Şarj istasyonu merkezi", root, V(78, 0, 6), 0f);
            var flock = new GameObject("Drone sürüsü").AddComponent<FlockManager>();
            flock.transform.SetParent(root, false);
            var drones = new FlockDrone[10];
            for (int i = 0; i < drones.Length; i++)
            {
                float a = i * 2.4f, dist = 0.6f + 0.75f * Mathf.Sqrt(i);
                GameObject go = MakeAgent($"Sürü drone {i + 1}", flock.transform, OnGround(62.5f + Mathf.Cos(a) * dist, 11 + Mathf.Sin(a) * dist), i * 36f);
                go.transform.localScale = Vector3.one * 0.75f;
                var v = go.AddComponent<Vehicle>();
                v.maxSpeed = 1.2f;
                v.maxForce = 22f;
                v.reactionTime = 0.3f;
                v.obstacleMask = 1 << layerEngel;
                drones[i] = go.AddComponent<FlockDrone>();
                KarakterModelleri.Drone(go.transform, false);
                SetLayerRecursive(go, layerNpc);
            }
            flock.drones = drones;
            flock.player = player;
            flock.companion = companionVehicle;
            flock.area = FlockArea;
            flock.station = station;

            var q4 = NewQuest<FlockQuest>(root, "Görev 4 - Drone sürüsü", V(70, 0, 28), 180f);
            q4.questTitle = "Görev 4/5 – Drone sürüsü";
            q4.regionName = "Atrium";
            q4.objective = "Temizlik drone'ları kontrolden çıktı ve senden kaçıyor. Arkalarına geç, güneydoğudaki yeşil şarj istasyonuna sür.";
            q4.exitDoor = d45;
            q4.area = R(56.5f, 0, 84, 29.5f);
            q4.timeLimit = 150f;
            q4.timeoutReason = "Süre doldu, drone'ların şarjı bitti!";
            q4.flock = flock;
            q4.participants.Add(flock);

            qm.quests = new[] { qm.quests[0], q2, q3, q4 };
            EditorUtility.SetDirty(qm);
        }

        /// <summary>Açık sahnedeki tüm T bileşenleri (hiyerarşi sırasıyla).</summary>
        static List<T> InScene<T>() where T : Component =>
            EditorSceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToList();

        static T NewQuest<T>(Transform root, string name, Vector3 checkpoint, float yaw) where T : Quest
        {
            T q = new GameObject(name).AddComponent<T>();
            q.transform.SetParent(root, false);
            q.checkpoint = Point("Kayıt noktası", q.transform, checkpoint, yaw);
            return q;
        }
    }
}
