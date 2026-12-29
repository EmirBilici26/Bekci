using System;
using Bekci.AI;
using Bekci.NPC;
using Bekci.Oyun;
using UnityEngine;

namespace Bekci.EditorTools
{
    /// <summary>Oyuncu, yardımcı bekçi ve güvenlik drone'u modelleri (iskeletsiz, eklem noktaları ayrı objeler).</summary>
    public static class KarakterModelleri
    {
        public struct Kiyafet
        {
            public string key, jacket, trousers, shirt, hair, tie;
            public bool flashlight, moustache, longHair;
        }

        public static readonly Kiyafet Oyuncu = new Kiyafet
        { key = "Oyuncu", jacket = "Uniforma", trousers = "UniformaKoyu", shirt = "Gomlek", hair = "Sac", tie = "Siyah", flashlight = true };
        public static readonly Kiyafet Yardimci = new Kiyafet
        { key = "Yardimci", jacket = "UniformaYesil", trousers = "UniformaYesilKoyu", shirt = "Gomlek", hair = "SacKir", tie = "Kadife", moustache = true, flashlight = true };

        public static readonly Kiyafet CirakHirsiz = new Kiyafet
        { key = "Cirak", jacket = "Siyah", trousers = "DuvarUst", shirt = "Beyaz", hair = "Sac", tie = "Kadife" };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Transform Joint(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static void Skin(Transform joint, string key, Action<MeshYapici> build)
        {
            MuzeSahneKurucu.Attach(joint.gameObject, key, build);
        }

        /// <summary>Gece bekçisi. Ayak tabanı y = 0, boy yaklaşık 1,9; yüzü +Z'ye bakar.</summary>
        public static void Bekci(Transform root, Kiyafet k)
        {
            Transform model = Joint("Model", root, Vector3.zero);
            Transform hips = Joint("Kalça", model, V(0, 0.80f, 0));
            Skin(hips, k.key + "Kalca", b =>
            {
                b.Round(k.trousers, V(0, 0.02f, 0), V(0.40f, 0.22f, 0.27f), 0.10f);
                b.Round("Siyah", V(0, 0.12f, 0), V(0.42f, 0.07f, 0.29f), 0.03f, 2);
                b.Box("Pirinc", V(0, 0.12f, 0.145f), V(0.09f, 0.065f, 0.02f), 0.01f);
                // Telsiz ve anahtarlık
                b.Round("Siyah", V(-0.215f, 0.07f, 0.02f), V(0.05f, 0.14f, 0.08f), 0.015f, 2);
                b.Cyl("Siyah", V(-0.215f, 0.13f, 0.0f), V(-0.215f, 0.26f, 0.0f), 0.009f, 0.006f, 6);
                b.Torus("Pirinc", V(0.2f, 0.05f, 0.08f), 0.03f, 0.007f, Quaternion.Euler(0, 0, 90), 12, 360, 5);
                b.Box("Pirinc", V(0.215f, -0.01f, 0.08f), V(0.01f, 0.08f, 0.02f), 0.003f);
            });

            Transform torso = Joint("Gövde", hips, V(0, 0.12f, 0));
            Skin(torso, k.key + "Govde", b =>
            {
                b.Round(k.jacket, V(0, 0.20f, 0), V(0.44f, 0.46f, 0.29f), 0.13f, 5);
                b.Round(k.jacket, V(0, 0.33f, 0), V(0.54f, 0.20f, 0.27f), 0.10f, 5); // omuzlar
                // Gömlek yakası, kravat, düğmeler
                b.Round(k.shirt, V(0, 0.40f, 0.075f), V(0.17f, 0.13f, 0.15f), 0.04f, 3);
                b.Box(k.tie, V(0, 0.31f, 0.148f), V(0.055f, 0.20f, 0.02f), 0.008f);
                b.Box(k.jacket, V(-0.075f, 0.37f, 0.140f), V(0.07f, 0.15f, 0.025f), 0.01f, Quaternion.Euler(0, 0, -20));
                b.Box(k.jacket, V(0.075f, 0.37f, 0.140f), V(0.07f, 0.15f, 0.025f), 0.01f, Quaternion.Euler(0, 0, 20));
                for (int i = 0; i < 2; i++) b.Sphere("Pirinc", V(0, 0.05f + i * 0.08f, 0.148f), Vector3.one * 0.026f, 2);
                // Göğüs cebi + rozet
                b.Box(k.trousers, V(0.125f, 0.22f, 0.142f), V(0.10f, 0.02f, 0.015f), 0.004f);
                b.Lathe("Altin", V(-0.125f, 0.27f, 0.135f), new[] { new Vector2(0, 0), new Vector2(0.038f, 0), new Vector2(0.030f, 0.02f), new Vector2(0, 0.026f) }, 6, false, Quaternion.Euler(90, 0, 0));
                // Apoletler
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box("Pirinc", V(s * 0.215f, 0.435f, 0), V(0.10f, 0.022f, 0.12f), 0.008f, Quaternion.Euler(0, 0, -s * 14));
                    b.Box(k.trousers, V(s * 0.215f, 0.447f, 0), V(0.06f, 0.012f, 0.13f), 0.004f, Quaternion.Euler(0, 0, -s * 14));
                }
                b.Cyl("Ten", V(0, 0.38f, 0.0f), V(0, 0.50f, 0.01f), 0.075f, 0.07f, 12);
                // Sırt yazısı yerine reflektör şerit: yukarıdan kameradan okunur
                b.Box("Beyaz", V(0, 0.27f, -0.142f), V(0.30f, 0.035f, 0.012f), 0.004f);
            });

            Transform head = Joint("Baş", torso, V(0, 0.46f, 0.01f));
            Skin(head, k.key + "Bas", b =>
            {
                b.Round("Ten", V(0, 0.18f, 0.0f), V(0.33f, 0.35f, 0.32f), 0.15f, 6);
                b.Round("Ten", V(0, 0.07f, 0.045f), V(0.22f, 0.14f, 0.22f), 0.07f, 4); // çene
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Sphere("Ten", V(s * 0.165f, 0.16f, -0.01f), V(0.05f, 0.09f, 0.07f), 3);
                    b.Sphere("Beyaz", V(s * 0.070f, 0.185f, 0.145f), V(0.070f, 0.082f, 0.045f), 4);
                    b.Sphere("Siyah", V(s * 0.066f, 0.183f, 0.163f), V(0.036f, 0.048f, 0.022f), 3);
                    b.Sphere("Beyaz", V(s * 0.066f + 0.008f, 0.196f, 0.173f), Vector3.one * 0.011f, 2);
                    b.Box(k.hair, V(s * 0.072f, 0.240f, 0.158f), V(0.082f, 0.020f, 0.024f), 0.008f, Quaternion.Euler(0, 0, s * -7));
                }
                b.Sphere("Ten", V(0, 0.135f, 0.172f), V(0.055f, 0.062f, 0.065f), 3);
                if (k.moustache)
                    for (int s = -1; s <= 1; s += 2)
                        b.Round(k.hair, V(s * 0.040f, 0.090f, 0.165f), V(0.092f, 0.036f, 0.04f), 0.016f, 3, Quaternion.Euler(0, 0, s * -14));
                else
                    // Hafif gülümseme
                    b.Pipe("Kadife", 0.0065f, V(-0.046f, 0.088f, 0.153f), V(-0.022f, 0.074f, 0.157f), V(0.022f, 0.074f, 0.157f), V(0.046f, 0.088f, 0.153f));
                // Saç (şapkanın altından görünen)
                b.Round(k.hair, V(0, 0.185f, -0.045f), V(0.352f, 0.25f, 0.27f), 0.11f, 5);

                // Şapka: siperlik, bant, geniş tepe, arma
                b.Lathe("Siyah", V(0, 0.275f, 0), new[] { new Vector2(0.172f, 0), new Vector2(0.186f, 0.005f), new Vector2(0.188f, 0.062f), new Vector2(0.18f, 0.066f) }, 24);
                b.Lathe("Pirinc", V(0, 0.285f, 0), new[] { new Vector2(0.186f, 0), new Vector2(0.194f, 0.004f), new Vector2(0.194f, 0.014f), new Vector2(0.186f, 0.018f) }, 24);
                b.Lathe(k.jacket, V(0, 0.335f, 0), new[] { new Vector2(0.18f, 0), new Vector2(0.238f, 0.05f), new Vector2(0.244f, 0.075f), new Vector2(0.225f, 0.098f), new Vector2(0.12f, 0.112f), new Vector2(0, 0.114f) }, 24, true, Quaternion.Euler(-5, 0, 0));
                b.Round("Siyah", V(0, 0.278f, 0.178f), V(0.29f, 0.022f, 0.17f), 0.01f, 2, Quaternion.Euler(16, 0, 0));
                b.Lathe("Altin", V(0, 0.36f, 0.205f), new[] { new Vector2(0, 0), new Vector2(0.042f, 0), new Vector2(0.034f, 0.018f), new Vector2(0, 0.024f) }, 5, false, Quaternion.Euler(72, 0, 0));
            });

            Transform[] arm = new Transform[2], fore = new Transform[2], leg = new Transform[2], shin = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1;
                string side = i == 0 ? "Sol" : "Sağ";
                arm[i] = Joint(side + " kol", torso, V(s * 0.275f, 0.36f, 0));
                Skin(arm[i], k.key + "Kol", b => b.Round(k.jacket, V(0, -0.11f, 0), V(0.145f, 0.33f, 0.155f), 0.07f, 4));
                fore[i] = Joint(side + " ön kol", arm[i], V(0, -0.25f, 0));
                bool light = k.flashlight && i == 1;
                Skin(fore[i], k.key + "OnKol" + (light ? "Fener" : ""), b =>
                {
                    b.Round(k.jacket, V(0, -0.09f, 0), V(0.125f, 0.25f, 0.13f), 0.06f, 4);
                    b.Cyl("Pirinc", V(0, -0.206f, 0), V(0, -0.184f, 0), 0.066f, 0.066f, 18);
                    b.Round("Ten", V(0, -0.255f, 0), V(0.095f, 0.12f, 0.11f), 0.045f, 4);
                    b.Round("Ten", V(-s * 0.05f, -0.235f, 0.03f), V(0.035f, 0.08f, 0.04f), 0.017f, 3);
                    if (!light) return;
                    // Fener ön kolun devamında uzanır; ön kol öne kalkınca ileriyi gösterir
                    b.Cyl("Siyah", V(0, -0.22f, 0.045f), V(0, -0.40f, 0.045f), 0.030f, 0.030f, 12);
                    b.Cyl("Metal", V(0, -0.40f, 0.045f), V(0, -0.47f, 0.045f), 0.034f, 0.055f, 12);
                    b.Cyl("IsikSicak", V(0, -0.468f, 0.045f), V(0, -0.476f, 0.045f), 0.047f, 0.047f, 12);
                });

                leg[i] = Joint(side + " bacak", hips, V(s * 0.105f, -0.02f, 0));
                Skin(leg[i], k.key + "Bacak", b => b.Round(k.trousers, V(0, -0.17f, 0), V(0.185f, 0.44f, 0.20f), 0.085f, 4));
                shin[i] = Joint(side + " baldır", leg[i], V(0, -0.37f, 0));
                Skin(shin[i], k.key + "Baldir", b =>
                {
                    b.Round(k.trousers, V(0, -0.14f, 0), V(0.165f, 0.36f, 0.175f), 0.075f, 4);
                    b.Round("Siyah", V(0, -0.345f, 0.045f), V(0.165f, 0.13f, 0.30f), 0.06f, 4);
                    // Taban: ayakkabıyla aynı oval
                    b.matrix = Matrix4x4.TRS(V(0, 0, 0.045f), Quaternion.identity, V(0.086f, 1f, 0.152f));
                    b.Cyl("MetalKoyu", V(0, -0.413f, 0), V(0, -0.385f, 0), 1f, 1f, 22);
                    b.matrix = Matrix4x4.identity;
                });
            }

            var a = root.gameObject.AddComponent<KarakterAnimasyonu>();
            a.model = model; a.torso = torso; a.head = head;
            a.armL = arm[0]; a.armR = arm[1]; a.foreArmL = fore[0]; a.foreArmR = fore[1];
            a.legL = leg[0]; a.legR = leg[1]; a.shinL = shin[0]; a.shinR = shin[1];
            a.holdsFlashlight = k.flashlight;

            if (!k.flashlight) return;
            // Işık gövdeye değil köke bağlı: kol sallanınca zemin titremesin
            var lg = Joint("Fener ışığı", root, V(0.28f, 1.15f, 0.45f)).gameObject;
            lg.transform.localRotation = Quaternion.Euler(14f, -2f, 0f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 62f; l.innerSpotAngle = 22f;
            l.range = 13f;
            l.intensity = k.key == "Oyuncu" ? 46f : 18f;
            l.color = new Color(1f, 0.89f, 0.70f);
            l.shadows = k.key == "Oyuncu" ? LightShadows.Soft : LightShadows.None;
            // Işığın dibindeki el ve fener yere dev, kavisli bir gölge düşürmesin; duvarlar ışığı kesmeye devam eder
            l.shadowNearPlane = 0.7f;
        }

        /// <summary>Dört pervaneli güvenlik drone'u. GuardAI durumuna göre renk değiştirir.</summary>
        /// <param name="lights">Sürü drone'larında ışık yok: 10 drone'un ışığı sahneyi yavaşlatır.</param>
        public static DroneGorunumu Drone(Transform root, bool lights = true)
        {
            Transform body = Joint("Drone gövdesi", root, V(0, 0.3f, 0));
            Skin(body, "DroneGovde", b =>
            {
                b.Sphere("DroneBeyaz", V(0, 0.02f, 0), V(0.62f, 0.34f, 0.70f), 7);
                b.Torus("DroneKoyu", V(0, 0.0f, 0), 0.325f, 0.035f, null, 28);
                b.Sphere("DroneKoyu", V(0, -0.07f, 0), V(0.50f, 0.26f, 0.56f), 6);
                // Ön yüz: koyu vizör
                b.Sphere("Siyah", V(0, 0.01f, 0.16f), V(0.44f, 0.24f, 0.42f), 6);
                // Üst panel, anten
                b.Round("DroneKoyu", V(0, 0.175f, -0.08f), V(0.20f, 0.05f, 0.26f), 0.02f, 3);
                b.Cyl("DroneKoyu", V(0.06f, 0.18f, -0.18f), V(0.10f, 0.44f, -0.24f), 0.010f, 0.006f, 6);
                // Müze güvenlik şeridi
                b.Box("PlastikSari", V(0, 0.19f, 0.09f), V(0.16f, 0.015f, 0.05f), 0.005f, Quaternion.Euler(14, 0, 0));
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? -1 : 1, sz = i < 2 ? 1 : -1;
                    Vector3 hub = V(sx * 0.47f, 0.08f, sz * 0.42f);
                    b.Cyl("DroneKoyu", V(sx * 0.2f, 0.02f, sz * 0.18f), hub, 0.040f, 0.028f, 8);
                    b.Torus("DroneBeyaz", hub, 0.235f, 0.024f, null, 24);
                    b.Cyl("DroneKoyu", hub + V(0, -0.05f, 0), hub + V(0, 0.035f, 0), 0.045f, 0.035f, 10);
                    b.Box("DroneKoyu", hub + V(0, -0.02f, 0), V(0.47f, 0.012f, 0.022f), 0.004f, Quaternion.Euler(0, 45 * sx * sz, 0));
                }
                // İniş takımı
                for (int s = -1; s <= 1; s += 2)
                    b.Pipe("DroneKoyu", 0.014f, V(s * 0.14f, -0.12f, 0.12f), V(s * 0.23f, -0.27f, 0.17f), V(s * 0.23f, -0.27f, -0.17f), V(s * 0.14f, -0.12f, -0.12f));
            });

            Transform eye = Joint("Göz", body, V(0, 0.015f, 0.335f));
            Skin(eye, "DroneGoz", b =>
            {
                b.Sphere("DurumIsigi", V(0, 0, 0.015f), V(0.13f, 0.13f, 0.08f), 5);
                b.Torus("DurumIsigi", V(0, 0, 0.005f), 0.095f, 0.010f, Quaternion.Euler(90, 0, 0), 20, 360, 6);
            });
            Transform strip = Joint("Durum şeridi", body, Vector3.zero);
            Skin(strip, "DroneSerit", b =>
            {
                b.Torus("DurumIsigi", V(0, 0.045f, 0), 0.326f, 0.012f, null, 28, 360, 6);
                b.Sphere("DurumIsigi", V(0.10f, 0.45f, -0.243f), Vector3.one * 0.045f, 3);
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? -1 : 1, sz = i < 2 ? 1 : -1;
                    b.Sphere("DurumIsigi", V(sx * 0.63f, 0.08f, sz * 0.58f), Vector3.one * 0.05f, 3);
                }
            });

            var rotors = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1 : 1, sz = i < 2 ? 1 : -1;
                rotors[i] = Joint($"Pervane {i + 1}", body, V(sx * 0.47f, 0.125f, sz * 0.42f));
                Skin(rotors[i], "DronePervane", b =>
                {
                    b.Box("MetalKoyu", V(0.1f, 0, 0), V(0.2f, 0.008f, 0.04f), 0.003f, Quaternion.Euler(12, 0, 0));
                    b.Box("MetalKoyu", V(-0.1f, 0, 0), V(0.2f, 0.008f, 0.04f), 0.003f, Quaternion.Euler(-12, 0, 0));
                    b.Sphere("PlastikSari", V(0, 0.008f, 0), V(0.05f, 0.03f, 0.05f), 3);
                });
            }

            Light Lamp(string name, Vector3 pos, Quaternion rot, LightType type, float range, float intensity, float angle)
            {
                Transform t = Joint(name, body, pos);
                t.localRotation = rot;
                var l = t.gameObject.AddComponent<Light>();
                l.type = type; l.range = range; l.intensity = intensity; l.spotAngle = angle; l.innerSpotAngle = angle * 0.75f;
                return l;
            }

            var g = root.gameObject.AddComponent<DroneGorunumu>();
            g.guard = root.GetComponent<GuardAI>();
            g.flock = root.GetComponent<FlockDrone>();
            g.vehicle = root.GetComponent<Vehicle>();
            g.body = body;
            g.rotors = rotors;
            g.glow = new[] { eye.GetComponent<Renderer>(), strip.GetComponent<Renderer>() };
            if (!lights) return g;
            // Açı görüş konisiyle (90°) aynı: ışığın düştüğü yer drone'un gördüğü yerdir
            g.scanLight = Lamp("Tarama ışığı", V(0, 0, 0.36f), Quaternion.Euler(12, 0, 0), LightType.Spot, 11f, 30f, 90f);
            g.scanLight.shadows = LightShadows.Hard;
            g.statusLight = Lamp("Durum ışığı", V(0, 0.5f, 0), Quaternion.identity, LightType.Point, 3.5f, 2.5f, 0f);
            return g;
        }
    }
}
