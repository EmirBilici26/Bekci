using System.Collections.Generic;
using Bekci.AI;
using Bekci.NPC;
using Bekci.Oyun;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Bekci.EditorTools
{
    /// <summary>
    /// Müze sahnesini kodla kurar (menü: Bekci > Sahneyi Kur). Yapı taşları MuzeYapi.cs, odalar MuzeOdalari.cs,
    /// renk ve dokular MuzeMalzemeleri.cs, karakterler KarakterModelleri.cs dosyasında.
    /// Harita: 84 × 60 birim, 5 bölge (proje önerisindeki harita taslağı), 4 bölge kapısı.
    /// Görev 1 (Bodrum: ıslak zemin, servis kapısı) ve Görev 2 (Heykel galerisi: 2 robot, sunucu odası) oynanabilir;
    /// Görev 3-4 MuzeGorev34.cs dosyasında eklenir; 5. bölgenin görünüşü hazır, görevi sonraki haftada.
    /// Sahneyi elle düzenlemeye başladıktan sonra bu menüyü tekrar çalıştırmayın: sahne baştan yazılır.
    /// </summary>
    public static partial class MuzeSahneKurucu
    {
        const string ScenePath = "Assets/Scenes/Muze.unity";
        const string InputPath = "Assets/Input/PlayerControls.inputactions";
        const float WallHeight = 2.5f;
        const float WallThickness = 0.4f;

        static int layerEngel, layerOyuncu, layerNpc, layerZemin, layerYer;

        [MenuItem("Bekci/Sahneyi Kur (Müze + Görev 1-4)", priority = 0)]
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
            // Play modunda sahne yazılamaz; model dosyası yarıda silinip zemin kaybolmasın
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Sahne kurucu] Önce Play modundan çıkın.");
                return;
            }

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
            layerYer = EnsureLayer("Yer");
            MuzeMalzemeleri.CreateAll();
            ResetModels();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildAtmosphere();

            Transform map = Group("Müze");
            Transform floors = Group("Zeminler", map);
            Transform walls = Group("Duvarlar", map);
            Transform doors = Group("Bölge kapıları", map);
            Transform r1 = Group("1 · Bodrum", map);
            Transform r2 = Group("2 · Heykel galerisi", map);
            Transform r3 = Group("3 · Doğa tarihi salonu", map);
            Transform r4 = Group("4 · Atrium", map);
            Transform r5 = Group("5 · Elmas kanadı", map);

            BuildShell(floors, walls);
            Door d12 = MakeDoor("Kapı 1→2", doors, V(28, 0, 36), 4f, false, true, false, false, "ahsap");
            Door d23 = MakeDoor("Kapı 2→3", doors, V(56, 0, 42), 4f, false, true, false, false, "ahsap");
            MakeDoor("Kapı 3→4", doors, V(70, 0, 30), 4f, true, true, false, false, "ahsap");
            MakeDoor("Kapı 4→5", doors, V(56, 0, 15), 4f, false, true, false, false, "ahsap");

            BuildRegion1(r1);
            Transform terminal = BuildRegion2(r2);
            BuildRegion3(r3);
            BuildRegion4(r4);
            BuildRegion5(r5);

            // ---------- Oyuncu, kamera, yardımcı ----------
            var characters = Group("Karakterler");
            PlayerController player = MakePlayer(characters, new Vector3(3f, 0.05f, 37f), 90f, input);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.04f, 0.075f);
            cam.fieldOfView = 50f;
            cam.farClipPlane = 250f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true; // kodla kurulan kamerada varsayılan kapalı
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.SnapToTarget();
            player.cameraTransform = camGo.transform;

            GameObject companionGo = MakeAgent("Yardımcı Bekçi", characters, new Vector3(3f, 0f, 39.5f), 90f);
            KarakterModelleri.Bekci(companionGo.transform, KarakterModelleri.Yardimci);
            SetLayerRecursive(companionGo, layerNpc);
            var companionVehicle = companionGo.AddComponent<Vehicle>();
            companionVehicle.maxSpeed = 4.2f;
            companionVehicle.maxForce = 25f;
            companionVehicle.obstacleMask = 1 << layerEngel;
            var companion = companionGo.AddComponent<CompanionController>();
            companion.player = player;

            // ---------- Robotlar ----------
            GuardAI robotA = MakeGuard("Robot A", characters, player, new[]
            {
                new Vector3(31f, 0f, 57f), new Vector3(38.5f, 0f, 55.5f), new Vector3(41.5f, 0f, 47.5f), new Vector3(36f, 0f, 41.5f), new Vector3(31f, 0f, 50f)
            });
            GuardAI robotB = MakeGuard("Robot B", characters, player, new[]
            {
                new Vector3(53f, 0f, 34f), new Vector3(53f, 0f, 47.5f), new Vector3(45.5f, 0f, 55f), new Vector3(49f, 0f, 40f)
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
            grid.groundMask = 1 << layerYer;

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
            q2.objective = "Güvenlik drone'ları hacklendi. Yakalanmadan kuzeydoğudaki sunucu odasına git ve terminalden (E) drone'ları sıfırla. " +
                           "Koşarsan (Shift) drone'lar duyar.";
            q2.checkpoint = Point("Kayıt noktası", q2.transform, Q2Checkpoint, 90f);
            q2.exitDoor = d23;
            q2.participants.Add(robotA);
            q2.participants.Add(robotB);
            var qi = terminal.gameObject.AddComponent<QuestInteractable>();
            qi.quest = q2;
            qi.prompt = "Sunucu terminali: drone'ları sıfırla";

            qm.quests = new[] { q1, q2 };
            AddQuests34();

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Sahne kurucu] {ScenePath} oluşturuldu. Play'e basın; F1 ile YZ görünümü.");
        }

        // =====================================================================
        /// <summary>Gece müzesi: soğuk ay ışığı, renkli ortam ışığı, hafif sis ve genel post-process hacmi.</summary>
        static void BuildAtmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.34f, 0.50f);
            RenderSettings.ambientEquatorColor = new Color(0.25f, 0.24f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.17f, 0.13f, 0.12f);
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.05f, 0.055f, 0.10f);
            RenderSettings.fogStartDistance = 24f;
            RenderSettings.fogEndDistance = 70f;

            var moon = new GameObject("Ay ışığı").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.66f, 0.76f, 1f);
            moon.intensity = 0.75f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;
            moon.transform.rotation = Quaternion.Euler(52f, -38f, 0f);
            RenderSettings.sun = moon;

            const string path = "Assets/Art/MuzeAtmosfer.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            T Add<T>() where T : VolumeComponent
            {
                T c = profile.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            Add<Tonemapping>().mode.value = TonemappingMode.Neutral;
            var bloom = Add<Bloom>();
            bloom.intensity.value = 0.55f;
            bloom.threshold.value = 1.05f;
            bloom.scatter.value = 0.6f;
            var vig = Add<Vignette>();
            vig.intensity.value = 0.24f;
            vig.color.value = new Color(0.02f, 0.02f, 0.06f);
            var ca = Add<ColorAdjustments>();
            ca.postExposure.value = 0.25f;
            ca.contrast.value = 12f;
            ca.saturation.value = 6f;
            EditorUtility.SetDirty(profile);

            var vol = new GameObject("Atmosfer (post-process)").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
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
            KarakterModelleri.Bekci(go.transform, KarakterModelleri.Oyuncu);
            var pc = go.AddComponent<PlayerController>();
            pc.actions = input;
            SetLayerRecursive(go, layerOyuncu);
            return pc;
        }

        static GameObject MakeAgent(string name, Transform parent, Vector3 pos, float yaw)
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
            go.layer = layerNpc;
            return go;
        }

        static GuardAI MakeGuard(string name, Transform parent, PlayerController player, Vector3[] route)
        {
            var routeRoot = Group(name + " rotası", parent);
            var points = new Transform[route.Length];
            for (int i = 0; i < route.Length; i++) points[i] = Point($"Nokta {i + 1}", routeRoot, route[i], 0f);

            Vector3 dir = route.Length > 1 ? route[1] - route[0] : Vector3.forward;
            GameObject go = MakeAgent(name, parent, route[0], Quaternion.LookRotation(dir).eulerAngles.y);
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
            KarakterModelleri.Drone(go.transform);
            SetLayerRecursive(go, layerNpc);
            return g;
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
            go.transform.SetPositionAndRotation(OnGround(pos.x, pos.z), Quaternion.Euler(0f, yaw, 0f));
            return go.transform;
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
    }
}
