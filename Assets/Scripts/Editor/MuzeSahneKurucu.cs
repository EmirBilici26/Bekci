using System.Collections.Generic;
using Bekci.AI;
using Bekci.NPC;
using Bekci.Oyun;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Bekci.EditorTools
{
    /// <summary>
    /// Müze blokaj sahnesini kodla kurar (menü: Bekci > Sahneyi Kur).
    /// Harita: 84 × 60 birim, 5 bölge (proje önerisindeki harita taslağı), 4 bölge kapısı.
    /// Görev 1 (Bodrum: ıslak zemin, servis kapısı) ve Görev 2 (Heykel galerisi: 2 robot, sunucu odası) oynanabilir;
    /// 3–5. bölgeler şimdilik yalnızca blokaj.
    /// Sahneyi elle düzenlemeye başladıktan sonra bu menüyü tekrar çalıştırmayın: sahne baştan yazılır.
    /// </summary>
    public static class MuzeSahneKurucu
    {
        const string ScenePath = "Assets/Scenes/Muze.unity";
        const string MaterialFolder = "Assets/Materials/Blokaj";
        const string InputPath = "Assets/Input/PlayerControls.inputactions";
        const float WallHeight = 2.5f;
        const float WallThickness = 0.4f;

        static int layerEngel, layerOyuncu, layerNpc, layerZemin;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        [MenuItem("Bekci/Sahneyi Kur (Blokaj + Görev 1-2)", priority = 0)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (System.IO.File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Müze sahnesi",
                    $"{ScenePath} baştan oluşturulacak. Bu sahnede elle yaptığınız değişiklikler silinir. Devam edilsin mi?",
                    "Kur", "Vazgeç"))
                return;
            Build();
        }

        public static void Build()
        {
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (input == null)
            {
                EditorUtility.DisplayDialog("Müze sahnesi", $"{InputPath} bulunamadı.", "Tamam");
                return;
            }

            layerEngel = EnsureLayer("Engel");
            layerOyuncu = EnsureLayer("Oyuncu");
            layerNpc = EnsureLayer("NPC");
            layerZemin = EnsureLayer("Zemin");
            CreateMaterials();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.47f);

            var lightGo = new GameObject("Yönlü Işık");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            Transform map = Group("Müze (blokaj)");
            Transform floors = Group("Zeminler", map);
            Transform walls = Group("Duvarlar", map);
            Transform doors = Group("Bölge kapıları", map);
            Transform r1 = Group("1 · Bodrum", map);
            Transform r2 = Group("2 · Heykel galerisi", map);
            Transform r3 = Group("3 · Doğa tarihi salonu", map);
            Transform r4 = Group("4 · Atrium", map);
            Transform r5 = Group("5 · Elmas kanadı", map);

            BuildFloorsAndWalls(floors, walls);
            Door d12 = MakeDoor("Kapı 1→2", doors, new Vector3(28f, WallHeight / 2, 36f), new Vector3(WallThickness, WallHeight, 4f), true, false, false);
            Door d23 = MakeDoor("Kapı 2→3", doors, new Vector3(56f, WallHeight / 2, 42f), new Vector3(WallThickness, WallHeight, 4f), true, false, false);
            MakeDoor("Kapı 3→4", doors, new Vector3(70f, WallHeight / 2, 30f), new Vector3(4f, WallHeight, WallThickness), true, false, false);
            MakeDoor("Kapı 4→5", doors, new Vector3(56f, WallHeight / 2, 15f), new Vector3(WallThickness, WallHeight, 4f), true, false, false);

            BuildRegion1(r1);
            Transform terminal = BuildRegion2(r2);
            BuildRegion3to5(r3, r4, r5);

            // ---------- Oyuncu, kamera, yardımcı ----------
            var characters = Group("Karakterler");
            PlayerController player = MakePlayer(characters, new Vector3(3f, 0.05f, 37f), 90f, input);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.1f);
            cam.fieldOfView = 50f;
            cam.farClipPlane = 250f;
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.SnapToTarget();
            player.cameraTransform = camGo.transform;

            GameObject companionGo = MakeAgent("Yardımcı Bekçi", characters, new Vector3(3f, 0f, 39.5f), 90f, "Yardimci");
            var companionVehicle = companionGo.AddComponent<Vehicle>();
            companionVehicle.maxSpeed = 4.2f;
            companionVehicle.maxForce = 25f;
            companionVehicle.obstacleMask = 1 << layerEngel;
            var companion = companionGo.AddComponent<CompanionController>();
            companion.player = player;

            // ---------- Robotlar ----------
            GuardAI robotA = MakeGuard("Robot A", characters, player, new[]
            {
                new Vector3(31f, 0f, 57f), new Vector3(38f, 0f, 52f), new Vector3(36f, 0f, 44f), new Vector3(31f, 0f, 50f)
            });
            GuardAI robotB = MakeGuard("Robot B", characters, player, new[]
            {
                new Vector3(53f, 0f, 34f), new Vector3(53f, 0f, 47f), new Vector3(44f, 0f, 53f), new Vector3(49f, 0f, 40f)
            });

            // ---------- Sistemler ----------
            Transform systems = Group("_Sistemler");
            var gridGo = new GameObject("Yol grafı (A*)");
            gridGo.transform.SetParent(systems, false);
            var grid = gridGo.AddComponent<GridGraph>();
            grid.origin = Vector3.zero;
            grid.width = 84;
            grid.height = 60;
            grid.cellSize = 1f;
            grid.obstacleMask = 1 << layerEngel;
            grid.floorCostMask = 1 << layerZemin;

            var gameGo = new GameObject("Oyun");
            gameGo.transform.SetParent(systems, false);
            var qm = gameGo.AddComponent<QuestManager>();
            var hud = gameGo.AddComponent<GameHUD>();
            var debugView = gameGo.AddComponent<AIDebugView>();
            debugView.actions = input;
            hud.quests = qm;
            hud.player = player;
            qm.player = player;
            qm.companion = companionVehicle;

            // ---------- Görevler ----------
            Transform questRoot = Group("Görevler", systems);

            Quest q1 = new GameObject("Görev 1 - Yol").AddComponent<Quest>();
            q1.transform.SetParent(questRoot, false);
            q1.questTitle = "Görev 1/5 – Yol";
            q1.regionName = "Bodrum ve servis koridorları";
            q1.objective = "Elektrikler kesik. Yardımcı bekçiyi izleyerek ana binaya (heykel galerisi kapısına) ulaş. " +
                           "Servis kapısını (E) kapatırsan yardımcı yeni yol bulur.";
            q1.checkpoint = Point("Kayıt noktası", q1.transform, new Vector3(3f, 0.05f, 37f), 90f);
            q1.guideTarget = Point("Rehberlik hedefi", q1.transform, new Vector3(25f, 0f, 36.5f), 90f);
            q1.exitDoor = d12;
            MakeQuestTrigger("Çıkış tetikleyicisi", q1, new Vector3(26f, 1.5f, 36f), new Vector3(3f, 3f, 4f));

            Quest q2 = new GameObject("Görev 2 - Gizlilik").AddComponent<Quest>();
            q2.transform.SetParent(questRoot, false);
            q2.questTitle = "Görev 2/5 – Gizlilik";
            q2.regionName = "Heykel galerisi";
            q2.objective = "Robotlar hacklendi. Yakalanmadan kuzeydoğudaki sunucu odasına git ve terminalden (E) robotları sıfırla. " +
                           "Koşarsan (Shift) robotlar duyar.";
            q2.checkpoint = Point("Kayıt noktası", q2.transform, new Vector3(30.5f, 0.05f, 36f), 90f);
            q2.exitDoor = d23;
            q2.participants.Add(robotA);
            q2.participants.Add(robotB);
            var qi = terminal.gameObject.AddComponent<QuestInteractable>();
            qi.quest = q2;
            qi.prompt = "Sunucu terminali: robotları sıfırla";

            qm.quests = new[] { q1, q2 };

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Sahne kurucu] {ScenePath} oluşturuldu. Play'e basın; F1 ile YZ görünümü.");
        }

        // =====================================================================
        static void BuildFloorsAndWalls(Transform floors, Transform walls)
        {
            Box("Zemin 1 · Bodrum", floors, new Vector3(14f, -0.05f, 45f), new Vector3(28f, 0.1f, 30f), "ZeminBodrum", 0);
            Box("Zemin 2 · Galeri", floors, new Vector3(42f, -0.05f, 45f), new Vector3(28f, 0.1f, 30f), "ZeminGaleri", 0);
            Box("Zemin 3 · Doğa tarihi", floors, new Vector3(70f, -0.05f, 45f), new Vector3(28f, 0.1f, 30f), "ZeminDoga", 0);
            Box("Zemin 4 · Atrium", floors, new Vector3(70f, -0.05f, 15f), new Vector3(28f, 0.1f, 30f), "ZeminAtrium", 0);
            Box("Zemin 5 · Elmas kanadı", floors, new Vector3(28f, -0.05f, 15f), new Vector3(56f, 0.1f, 30f), "ZeminElmas", 0);

            // Dış duvarlar
            WallX(walls, 0f, 0f, 84f);
            WallX(walls, 60f, 0f, 84f);
            WallZ(walls, 0f, 0f, 60f);
            WallZ(walls, 84f, 0f, 60f);
            // Üst sıra / alt sıra ayrımı (3→4 kapısı x 68–72)
            WallX(walls, 30f, 0f, 68f);
            WallX(walls, 30f, 72f, 84f);
            // 1 | 2 (kapı z 34–38)
            WallZ(walls, 28f, 30f, 34f);
            WallZ(walls, 28f, 38f, 60f);
            // 2 | 3 (kapı z 40–44)
            WallZ(walls, 56f, 30f, 40f);
            WallZ(walls, 56f, 44f, 60f);
            // 5 | 4 (kapı z 13–17)
            WallZ(walls, 56f, 0f, 13f);
            WallZ(walls, 56f, 17f, 30f);
        }

        /// <summary>
        /// Bodrum: ortada kapalı depo bloğu. Güneyde kısa ama ıslak koridor (maliyet ×5),
        /// kuzeyde uzun ama kuru koridor + servis kapısı. Kapı açıkken A* kuzeyi, kapalıyken ıslak koridoru seçer.
        /// </summary>
        static void BuildRegion1(Transform r)
        {
            Box("Depo (kapalı oda)", r, new Vector3(14f, WallHeight / 2, 39f), new Vector3(16f, WallHeight, 10f), "Depo", layerEngel);
            WallX(r, 49f, 6f, 28f, "Arşiv duvarı");
            MakeDoor("Servis kapısı", r, new Vector3(14f, WallHeight / 2, 46.5f), new Vector3(WallThickness, WallHeight, 5f), false, true, true);

            // Islak zemin: Zemin katmanında tetikleyici + görsel
            var wet = new GameObject("Islak zemin (maliyet ×5)");
            wet.transform.SetParent(r, false);
            wet.transform.position = new Vector3(14f, 0.5f, 32f);
            wet.layer = layerZemin;
            var wetCol = wet.AddComponent<BoxCollider>();
            wetCol.isTrigger = true;
            wetCol.size = new Vector3(16f, 1f, 4f);
            var fc = wet.AddComponent<FloorCost>();
            fc.floorName = "Islak zemin";
            fc.costMultiplier = 5f;
            Box("Islak zemin (görsel)", wet.transform, new Vector3(14f, 0.01f, 32f), new Vector3(16f, 0.02f, 3.6f), "Islak", 0, false);

            // Arşiv odasında kutular
            Box("Kutu", r, new Vector3(10f, 0.6f, 55f), new Vector3(1.2f, 1.2f, 1.2f), "Kutu", layerEngel);
            Box("Kutu", r, new Vector3(16f, 0.6f, 57.5f), new Vector3(1.2f, 1.2f, 1.2f), "Kutu", layerEngel);
            Box("Kutu", r, new Vector3(22f, 0.6f, 53f), new Vector3(1.2f, 1.2f, 1.2f), "Kutu", layerEngel);
            Box("Raf", r, new Vector3(3f, 0.9f, 57f), new Vector3(1f, 1.8f, 4f), "Kutu", layerEngel);

            FloorLabel(r, "1 · BODRUM", new Vector3(17f, 0f, 55f), 1.4f);
            FloorLabel(r, "ıslak zemin", new Vector3(14f, 0.03f, 32f), 0.8f);
            FloorLabel(r, "BAŞLANGIÇ", new Vector3(3f, 0f, 34f), 0.7f);
        }

        /// <summary>Heykel galerisi: heykeller ve vitrinler görüşü keser; kuzeydoğuda sunucu odası.</summary>
        static Transform BuildRegion2(Transform r)
        {
            // Sunucu odası (x 48–56, z 50–60), giriş z=50 üzerinde x 50–53
            WallZ(r, 48f, 50f, 60f, "Sunucu odası duvarı");
            WallX(r, 50f, 48f, 50f, "Sunucu odası duvarı");
            WallX(r, 50f, 53f, 56f, "Sunucu odası duvarı");
            Transform terminal = Box("Sunucu terminali", r, new Vector3(52f, 0.6f, 58.6f), new Vector3(1.6f, 1.2f, 0.6f), "Terminal", layerEngel).transform;

            Statue(r, new Vector3(33f, 0f, 41f));
            Statue(r, new Vector3(33f, 0f, 54f));
            Statue(r, new Vector3(41f, 0f, 57f));
            Statue(r, new Vector3(45f, 0f, 48f));
            Statue(r, new Vector3(51f, 0f, 45f));
            Box("Vitrin A", r, new Vector3(36f, 0.8f, 47f), new Vector3(6f, 1.6f, 1f), "Vitrin", layerEngel);
            Box("Vitrin B", r, new Vector3(45f, 0.8f, 40f), new Vector3(1f, 1.6f, 6f), "Vitrin", layerEngel);
            Box("Vitrin C", r, new Vector3(40f, 0.8f, 34f), new Vector3(5f, 1.6f, 1f), "Vitrin", layerEngel);
            Box("Vitrin D", r, new Vector3(51f, 0.8f, 36f), new Vector3(1f, 1.6f, 4f), "Vitrin", layerEngel);

            FloorLabel(r, "2 · HEYKEL GALERİSİ", new Vector3(40f, 0f, 31.6f), 1.2f);
            FloorLabel(r, "SUNUCU", new Vector3(52f, 0f, 55f), 0.8f);
            return terminal;
        }

        static void BuildRegion3to5(Transform r3, Transform r4, Transform r5)
        {
            // 3: saklanma engelleri (Görev 3, 12. hafta)
            Box("Saklanma engeli 1", r3, new Vector3(62f, 1f, 51f), new Vector3(3f, 2f, 3f), "Saklanma", layerEngel);
            Box("Saklanma engeli 2", r3, new Vector3(75f, 1f, 54f), new Vector3(4f, 2f, 2f), "Saklanma", layerEngel);
            Box("Saklanma engeli 3", r3, new Vector3(70f, 1f, 41f), new Vector3(2f, 2f, 4f), "Saklanma", layerEngel);
            Box("Saklanma engeli 4", r3, new Vector3(79f, 1f, 37f), new Vector3(3f, 2f, 3f), "Saklanma", layerEngel);
            FloorLabel(r3, "3 · DOĞA TARİHİ (Görev 3)", new Vector3(70f, 0f, 47f), 1.1f);

            // 4: şarj istasyonu (Görev 4)
            Box("Şarj istasyonu (alan)", r4, new Vector3(78f, 0.02f, 6f), new Vector3(8f, 0.04f, 8f), "Sarj", 0, false);
            FloorLabel(r4, "4 · ATRIUM (Görev 4)", new Vector3(68f, 0f, 20f), 1.1f);
            FloorLabel(r4, "şarj istasyonu", new Vector3(78f, 0.05f, 6f), 0.7f);

            // 5: üç salon, her birinde bir elmas (Görev 5)
            WallZ(r5, 18f, 0f, 22f, "Salon duvarı");
            WallZ(r5, 37f, 0f, 22f, "Salon duvarı");
            string[] names = { "Kasa odası · Elmas 1", "Lazerli salon · Elmas 2", "Çatı camı altı · Elmas 3" };
            float[] xs = { 9f, 27.5f, 46.5f };
            for (int i = 0; i < 3; i++)
            {
                Box("Kaide", r5, new Vector3(xs[i], 0.5f, 10f), new Vector3(1.2f, 1f, 1.2f), "Vitrin", layerEngel);
                var gem = Box("Elmas", r5, new Vector3(xs[i], 1.35f, 10f), new Vector3(0.5f, 0.5f, 0.5f), "Elmas", 0, false);
                gem.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
                FloorLabel(r5, names[i], new Vector3(xs[i], 0f, 6f), 0.7f);
            }
            FloorLabel(r5, "5 · ELMAS KANADI (Görev 5)", new Vector3(28f, 0f, 26f), 1.1f);
        }

        // =====================================================================
        static PlayerController MakePlayer(Transform parent, Vector3 pos, float yaw, InputActionAsset input)
        {
            var go = new GameObject("Oyuncu");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.height = 1.8f;
            cc.radius = 0.35f;
            AddBodyVisual(go.transform, "Oyuncu");
            var pc = go.AddComponent<PlayerController>();
            pc.actions = input;
            SetLayerRecursive(go, layerOyuncu);
            return pc;
        }

        static GameObject MakeAgent(string name, Transform parent, Vector3 pos, float yaw, string mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.height = 1.8f;
            col.radius = 0.35f;
            AddBodyVisual(go.transform, mat);
            SetLayerRecursive(go, layerNpc);
            return go;
        }

        static GuardAI MakeGuard(string name, Transform parent, PlayerController player, Vector3[] route)
        {
            var routeRoot = Group(name + " rotası", parent);
            var points = new Transform[route.Length];
            for (int i = 0; i < route.Length; i++) points[i] = Point($"Nokta {i + 1}", routeRoot, route[i], 0f);

            Vector3 dir = route.Length > 1 ? route[1] - route[0] : Vector3.forward;
            GameObject go = MakeAgent(name, parent, route[0], Quaternion.LookRotation(dir).eulerAngles.y, "Robot");
            var v = go.AddComponent<Vehicle>();
            v.maxSpeed = 2.2f;
            v.maxForce = 30f;
            v.obstacleMask = 1 << layerEngel;
            var vision = go.AddComponent<Vision>();
            vision.fieldOfView = 90f;
            vision.viewDistance = 10f;
            vision.occluderMask = 1 << layerEngel;
            vision.target = player.transform;
            var hearing = go.AddComponent<Hearing>();
            hearing.hearingRadius = 9f;
            hearing.onlyFrom = player.gameObject;
            var memory = go.AddComponent<SensoryMemory>();
            memory.memorySpan = 7f;
            var g = go.AddComponent<GuardAI>();
            g.guardName = name;
            g.player = player;
            g.patrolPoints = points;
            g.activeOnStart = false;
            return g;
        }

        static void AddBodyVisual(Transform root, string mat)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Gövde";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            body.GetComponent<Renderer>().sharedMaterial = mats[mat];

            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Yön göstergesi";
            Object.DestroyImmediate(visor.GetComponent<Collider>());
            visor.transform.SetParent(root, false);
            visor.transform.localPosition = new Vector3(0f, 1.45f, 0.3f);
            visor.transform.localScale = new Vector3(0.5f, 0.15f, 0.2f);
            visor.GetComponent<Renderer>().sharedMaterial = mats["Vizor"];
        }

        static Door MakeDoor(string name, Transform parent, Vector3 center, Vector3 size, bool locked, bool open, bool playerToggle)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = center;
            root.layer = layerEngel;
            var col = root.AddComponent<BoxCollider>();
            col.size = size;
            col.enabled = !open;

            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(root.transform, false);
            panel.transform.localPosition = Vector3.zero;
            panel.transform.localScale = size;
            panel.GetComponent<Renderer>().sharedMaterial = mats[locked ? "KapiKilitli" : "Kapi"];

            var door = root.AddComponent<Door>();
            door.doorName = name;
            door.isOpen = open;
            door.locked = locked;
            door.playerCanToggle = playerToggle;
            door.blocker = col;
            door.panel = panel.transform;
            return door;
        }

        static void MakeQuestTrigger(string name, Quest quest, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(quest.transform, false);
            go.transform.position = center;
            go.layer = 2; // Ignore Raycast
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            go.AddComponent<QuestTrigger>().quest = quest;
        }

        static void Statue(Transform parent, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Heykel";
            go.transform.SetParent(parent, false);
            go.transform.position = pos + Vector3.up * 1.1f;
            go.transform.localScale = new Vector3(1.4f, 1.1f, 1.4f);
            go.GetComponent<Renderer>().sharedMaterial = mats["Heykel"];
            go.layer = layerEngel;
        }

        // ---------- Yardımcılar ----------
        static Transform Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Transform Point(string name, Transform parent, Vector3 pos, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            return go.transform;
        }

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, string mat, int layer, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mats[mat];
            go.layer = layer;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void WallX(Transform parent, float z, float x1, float x2, string name = "Duvar")
        {
            Box(name, parent, new Vector3((x1 + x2) * 0.5f, WallHeight / 2, z), new Vector3(x2 - x1, WallHeight, WallThickness), "Duvar", layerEngel);
        }

        static void WallZ(Transform parent, float x, float z1, float z2, string name = "Duvar")
        {
            Box(name, parent, new Vector3(x, WallHeight / 2, (z1 + z2) * 0.5f), new Vector3(WallThickness, WallHeight, z2 - z1), "Duvar", layerEngel);
        }

        static void FloorLabel(Transform parent, string text, Vector3 pos, float scale)
        {
            var go = new GameObject("Yazı: " + text);
            go.transform.SetParent(parent, false);
            go.transform.position = pos + Vector3.up * 0.03f;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.fontSize = 48;
            tm.characterSize = 0.12f * scale;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 1f, 1f, 0.55f);
            if (tm.font != null) go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0) return existing;
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            var tagManager = new SerializedObject(assets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty sp = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(sp.stringValue)) continue;
                sp.stringValue = name;
                tagManager.ApplyModifiedProperties();
                Debug.Log($"[Sahne kurucu] Katman eklendi: {i} = {name}");
                return i;
            }
            throw new System.Exception($"'{name}' katmanı için boş yer yok (Project Settings > Tags and Layers).");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        static void CreateMaterials()
        {
            EnsureFolder(MaterialFolder);
            var colors = new Dictionary<string, Color>
            {
                { "Duvar", new Color(0.62f, 0.62f, 0.66f) },
                { "Depo", new Color(0.45f, 0.42f, 0.4f) },
                { "ZeminBodrum", new Color(0.24f, 0.23f, 0.22f) },
                { "ZeminGaleri", new Color(0.6f, 0.56f, 0.48f) },
                { "ZeminDoga", new Color(0.33f, 0.43f, 0.3f) },
                { "ZeminAtrium", new Color(0.48f, 0.58f, 0.66f) },
                { "ZeminElmas", new Color(0.4f, 0.34f, 0.48f) },
                { "Islak", new Color(0.15f, 0.45f, 0.95f) },
                { "Kapi", new Color(0.85f, 0.55f, 0.2f) },
                { "KapiKilitli", new Color(0.7f, 0.2f, 0.2f) },
                { "Oyuncu", new Color(0.2f, 0.45f, 1f) },
                { "Yardimci", new Color(0.2f, 0.85f, 0.4f) },
                { "Robot", new Color(0.9f, 0.25f, 0.2f) },
                { "Vizor", new Color(0.08f, 0.08f, 0.1f) },
                { "Heykel", new Color(0.88f, 0.87f, 0.82f) },
                { "Vitrin", new Color(0.4f, 0.6f, 0.7f) },
                { "Terminal", new Color(0.1f, 0.9f, 0.9f) },
                { "Kutu", new Color(0.55f, 0.4f, 0.25f) },
                { "Elmas", new Color(0.6f, 0.95f, 1f) },
                { "Sarj", new Color(0.3f, 0.9f, 0.4f) },
                { "Saklanma", new Color(0.3f, 0.36f, 0.3f) },
            };
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            mats.Clear();
            foreach (var kv in colors)
            {
                string path = $"{MaterialFolder}/{kv.Key}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(lit);
                    AssetDatabase.CreateAsset(m, path);
                }
                m.color = kv.Value;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", kv.Value);
                EditorUtility.SetDirty(m);
                mats[kv.Key] = m;
            }
            AssetDatabase.SaveAssets();
        }
    }
}
