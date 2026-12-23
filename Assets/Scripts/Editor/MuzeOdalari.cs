using System;
using Bekci.AI;
using Bekci.Oyun;
using UnityEngine;
using Random = System.Random;

namespace Bekci.EditorTools
{
    /// <summary>Beş temalı oda. Yerleşim (duvarlar, kapılar, görev noktaları) blokajdaki 84 × 60 planla aynıdır.</summary>
    public static partial class MuzeSahneKurucu
    {
        const string TuglaD = "Tugla", GaleriD = "DuvarKagidi", DogaD = "DuvarYosun", AtriumD = "DuvarTurkuaz", ElmasD = "DuvarGece";

        static Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(x0, z0, x1, z1);

        static void BuildShell(Transform floors, Transform walls)
        {
            Floor("Zemin 1 · Bodrum", floors, R(0, 30, 28, 60), "Beton", R(6, 30, 22, 34));
            Floor("Zemin 2 · Galeri", floors, R(28, 30, 56, 60), "DamaMermer");
            NatureTerrain(floors);
            Floor("Zemin 4 · Atrium", floors, R(56, 0, 84, 30), "KumTasi", R(60, 8, 73, 24));
            Floor("Zemin 5 · Elmas kanadı", floors, R(0, 0, 56, 30), "KoyuMermer");

            // Dış duvarlar
            WX(walls, 0, 0, 56, ElmasD, ElmasD); WX(walls, 0, 56, 84, AtriumD, AtriumD);
            WX(walls, 60, 0, 28, TuglaD, TuglaD); WX(walls, 60, 28, 56, GaleriD, GaleriD); WX(walls, 60, 56, 84, DogaD, DogaD);
            WZ(walls, 0, 0, 30, ElmasD, ElmasD); WZ(walls, 0, 30, 60, TuglaD, TuglaD);
            WZ(walls, 84, 0, 30, AtriumD, AtriumD); WZ(walls, 84, 30, 60, DogaD, DogaD);
            // Üst / alt sıra (3→4 kapısı x 68–72)
            // Su çukurunun önündeki duvar alçak görünür: kamera oyuncuyu görebilsin
            WX(walls, 30, 0, 5.5f, ElmasD, TuglaD); WX(walls, 30, 5.5f, 21.4f, ElmasD, TuglaD, 1.25f); WX(walls, 30, 21.4f, 28, ElmasD, TuglaD);
            WX(walls, 30, 28, 56, ElmasD, GaleriD);
            WX(walls, 30, 56, 68, AtriumD, DogaD); WX(walls, 30, 72, 84, AtriumD, DogaD);
            // 1 | 2, 2 | 3, 5 | 4
            WZ(walls, 28, 30, 34, TuglaD, GaleriD); WZ(walls, 28, 38, 60, TuglaD, GaleriD);
            WZ(walls, 56, 30, 40, GaleriD, DogaD); WZ(walls, 56, 44, 60, GaleriD, DogaD);
            WZ(walls, 56, 0, 13, ElmasD, AtriumD); WZ(walls, 56, 17, 30, ElmasD, AtriumD);
        }

        // =====================================================================
        //  1 · BODRUM
        //  Güneyde kısa ama su basmış çukur koridor (maliyet ×5), kuzeyde uzun ama kuru koridor + servis kapısı.
        // =====================================================================
        static void BuildRegion1(Transform r)
        {
            // Depo bloğu: tuğla gövde, çatısında havalandırma
            var depot = Obj("Depo (kapalı oda)", r, V(14, 0, 39), 0, null, b =>
            {
                b.Box("Tugla", V(0, 0.8f, 0), V(16, 3.4f, 10), 0.02f);
                b.Box("BetonKoyu", V(0, 2.54f, 0), V(16.2f, 0.12f, 10.2f), 0.03f);
                for (int s = -1; s <= 1; s += 2) b.Box("Beton", V(0, 2.66f, s * 4.95f), V(16.2f, 0.18f, 0.3f), 0.03f);
                for (int s = -1; s <= 1; s += 2) b.Box("Beton", V(s * 7.95f, 2.66f, 0), V(0.3f, 0.18f, 10.2f), 0.03f);
                for (int i = 0; i < 2; i++)
                {
                    float x = -4.5f + i * 6f;
                    b.Round("Metal", V(x, 2.95f, 1.2f), V(2.2f, 0.75f, 2.2f), 0.08f, 2);
                    b.Torus("MetalKoyu", V(x, 3.34f, 1.2f), 0.8f, 0.06f, null, 20);
                    b.Cyl("Siyah", V(x, 3.30f, 1.2f), V(x, 3.335f, 1.2f), 0.78f);
                    for (int k = 0; k < 4; k++) b.Box("Metal", V(x, 3.36f, 1.2f), V(1.5f, 0.02f, 0.16f), 0.005f, Rot(10, k * 45, 0));
                }
                b.Pipe("Pas", 0.13f, V(-7.4f, 2.8f, -3.2f), V(6.4f, 2.8f, -3.2f), V(6.4f, 2.8f, 3.6f), V(6.4f, 2.0f, 5.15f));
                b.Pipe("BoruYesil", 0.09f, V(-7.4f, 2.76f, -2.6f), V(5.4f, 2.76f, -2.6f), V(5.4f, 2.76f, 4.2f), V(2.2f, 2.76f, 4.2f));
                b.Box("PlastikSari", V(5.2f, 2.64f, -0.5f), V(1.3f, 0.08f, 1.3f), 0.03f);
            });
            Solid(depot, V(0, WallHeight / 2, 0), V(16, WallHeight, 10));
            WX(r, 49, 6, 28, TuglaD, TuglaD);

            MakeDoor("Servis kapısı", r, V(14, 0, 46.5f), 5f, false, false, true, true, "metal");

            // Su basmış koridor: rampa, çukur, rampa
            Ramp("Islak koridor rampası", r, R(6, 30, 9, 34), Vector2Int.left, -0.7f, 0f, "BetonIslak", false, "PlastikSari");
            Ramp("Islak koridor rampası", r, R(19, 30, 22, 34), Vector2Int.right, -0.7f, 0f, "BetonIslak", false, "PlastikSari");
            Platform("Islak koridor tabanı", r, R(9, 30, 19, 34), -0.9f, -0.7f, "BetonIslak", "BetonKoyu", null);
            Obj("Islak koridor kenarı", r, V(14, 0, 32), 0, null, b =>
            {
                for (int s = -1; s <= 1; s += 2) b.Box("BetonKoyu", V(0, -0.42f, s * 1.85f), V(16, 0.86f, 0.1f), 0.01f);
                b.Pipe("Pas", 0.11f, V(-8, 0.35f, -1.62f), V(-4.6f, 0.35f, -1.62f), V(-4.6f, -0.1f, -1.62f), V(4.6f, -0.1f, -1.62f), V(4.6f, 0.35f, -1.62f), V(8, 0.35f, -1.62f));
            });
            Obj("Su", r, V(14, -0.42f, 32), 0, null, b => b.Quad("Su", V(-6.4f, 0, -1.8f), V(6.4f, 0, -1.8f), V(6.4f, 0, 1.8f), V(-6.4f, 0, 1.8f), Vector3.up));
            Obj("Yüzen döküntüler", r, V(14, -0.42f, 32), 0, null, b =>
            {
                b.Box("Ahsap", V(-2.4f, 0.02f, 0.7f), V(1.5f, 0.06f, 0.2f), 0.015f, Rot(2, 24, 0));
                b.Box("Ahsap", V(2.2f, 0.02f, -0.6f), V(0.9f, 0.06f, 0.2f), 0.015f, Rot(-2, -40, 3));
                b.Round("Plastik", V(0.6f, 0.05f, 0.9f), V(0.3f, 0.3f, 0.3f), 0.12f, 3);
            });

            var wet = new GameObject("Islak zemin (maliyet ×5)");
            wet.transform.SetParent(r, false);
            wet.transform.position = V(14, 0, 32);
            wet.layer = layerZemin;
            var wetCol = wet.AddComponent<BoxCollider>();
            wetCol.isTrigger = true;
            wetCol.size = V(16, 2.4f, 4);
            var fc = wet.AddComponent<FloorCost>();
            fc.floorName = "Islak zemin";
            fc.costMultiplier = 5f;

            // Arşiv: ahşap yükseltilmiş kat, batıdan rampayla çıkılır
            Platform("Arşiv katı", r, R(9, 49.1f, 27.9f, 59.9f), 0f, 0.8f, "Parke", "BetonKoyu", "MetalKoyu");
            Ramp("Arşiv rampası", r, R(6, 53, 9, 57), Vector2Int.right, 0f, 0.8f, "Beton", false, "PlastikSari");
            Rail(r, new Vector2(9, 49.2f), new Vector2(9, 53), 0, 0.8f, 0.8f, "metal");
            Rail(r, new Vector2(9, 57), new Vector2(9, 59.8f), 0, 0.8f, 0.8f, "metal");
            Rail(r, new Vector2(6.1f, 53), new Vector2(8.9f, 53), 0, 0.03f, 0.78f, "metal");
            Rail(r, new Vector2(6.1f, 57), new Vector2(8.9f, 57), 0, 0.03f, 0.78f, "metal");

            Crate(r, 11, 58, 1.2f, 8); Crate(r, 16, 57.5f, 1.2f, -12); Crate(r, 17.6f, 58.2f, 0.9f, 20); Crate(r, 22, 53, 1.2f, 15);
            Crate(r, 27, 42.6f, 1.1f, 6); Crate(r, 26.9f, 44, 0.9f, -20);
            Shelf(r, V(3, 0, 58.9f), 0, 4f); Shelf(r, V(13.5f, 0.8f, 50.2f), 180, 5f); Shelf(r, V(25.6f, 0.8f, 59.1f), 0, 3.4f);
            Barrel(r, 1.2f, 47.6f, "Plastik"); Barrel(r, 2.1f, 48.2f, "BoruYesil"); Barrel(r, 1.1f, 48.6f, "Pas"); Barrel(r, 26.6f, 47.6f, "Plastik");

            // Kazan: turuncu ışıklı, başlangıç odasının kuzeybatısı
            var boiler = Obj("Kazan", r, V(1.7f, 0, 43.5f), 90, "Kazan", b =>
            {
                b.Lathe("Pas", V(0, 0.15f, 0), new[] { new Vector2(0, 0), new Vector2(0.85f, 0.02f), new Vector2(0.95f, 0.15f), new Vector2(0.95f, 1.6f), new Vector2(0.8f, 1.95f), new Vector2(0.25f, 2.15f), new Vector2(0, 2.16f) }, 20, true);
                for (int i = 0; i < 3; i++) b.Torus("MetalKoyu", V(0, 0.45f + i * 0.6f, 0), 0.955f, 0.04f, null, 24);
                b.Round("MetalKoyu", V(0, 0.8f, 0.92f), V(0.62f, 0.5f, 0.14f), 0.06f, 2);
                for (int i = 0; i < 4; i++) b.Box("IsikSari", V(-0.18f + i * 0.12f, 0.8f, 0.99f), V(0.05f, 0.3f, 0.02f), 0.008f);
                b.Lathe("Beyaz", V(0, 1.45f, 0.93f), new[] { new Vector2(0, 0), new Vector2(0.13f, 0), new Vector2(0.13f, 0.05f), new Vector2(0, 0.05f) }, 16, false, Rot(90, 0, 0));
                b.Pipe("BoruYesil", 0.1f, V(0.4f, 1.8f, -0.4f), V(0.4f, 2.4f, -0.4f), V(0.4f, 2.4f, -1.4f));
            });
            Solid(boiler, V(0, 1, 0), V(1.8f, 2, 1.8f));
            PointLight("Kazan ışığı", r, V(3.0f, 0.9f, 43.5f), "FF7A2A", 6.5f, 9f);

            // Kuzey duvarları boyunca borular
            Obj("Borular", r, V(17, 0, 48.6f), 0, null, b =>
            {
                b.Pipe("Pas", 0.10f, V(-10.6f, 2.1f, 0), V(-3.6f, 2.1f, 0)); b.Pipe("Pas", 0.10f, V(-2.4f, 2.1f, 0), V(10.6f, 2.1f, 0));
                b.Pipe("BoruYesil", 0.07f, V(-2.4f, 1.8f, 0.05f), V(3.5f, 1.8f, 0.05f), V(3.5f, 1.25f, 0.05f), V(10.6f, 1.25f, 0.05f));
                for (int i = 0; i < 6; i++) b.Torus("MetalKoyu", V(-1.8f + i * 2.4f, 2.1f, 0), 0.11f, 0.03f, Rot(0, 0, 90), 14);
                b.Torus("Plastik", V(3.5f, 1.52f, -0.16f), 0.17f, 0.025f, Rot(90, 0, 0), 18);
                b.Box("Plastik", V(3.5f, 1.52f, -0.16f), V(0.32f, 0.03f, 0.03f), 0.01f);
            });
            // Elektrik panosu
            Obj("Elektrik panosu", r, V(24.5f, 1.35f, 48.72f), 180, "Pano", b =>
            {
                b.Round("Metal", V(0, 0, 0), V(1.1f, 1.3f, 0.2f), 0.04f, 2);
                b.Box("PlastikSari", V(-0.2f, 0.25f, 0.11f), V(0.34f, 0.34f, 0.02f), 0.01f, Rot(0, 0, 45));
                for (int i = 0; i < 3; i++) b.Sphere(i == 1 ? "IsikYesil" : "Plastik", V(0.3f, 0.35f - i * 0.18f, 0.11f), Vector3.one * 0.08f, 3);
            });

            Sconce(r, V(3, 1.9f, 59.75f), 180, "FFB45A", 7f, true).gameObject.AddComponent<TitrekIsik>();
            Sconce(r, V(0.25f, 1.9f, 37), 90, "FFB45A", 9f, true);
            Sconce(r, V(9.5f, 1.55f, 48.75f), 180, "FFB45A", 7f, true);
            Sconce(r, V(19, 1.55f, 48.75f), 180, "FFB45A", 7f, true).gameObject.AddComponent<TitrekIsik>();
            Sconce(r, V(14, 1.9f, 59.75f), 180, "FFB45A", 8f, true);
            Sconce(r, V(22.3f, 1.9f, 59.75f), 180, "FFB45A", 8f, true);
            Sconce(r, V(27.75f, 1.9f, 40.5f), 270, "FFB45A", 9f, true);
            Sconce(r, V(10.5f, 1.7f, 33.95f), 180, "8FC7FF", 6f, true);
            Sconce(r, V(17.5f, 1.7f, 33.95f), 180, "8FC7FF", 6f, true).gameObject.AddComponent<TitrekIsik>();

            FloorLabel(r, "BODRUM", V(3, 0, 34.2f), 1.1f);
            FloorLabel(r, "ARŞİV", V(18.8f, 0.8f, 54.5f), 1.2f);
        }

        static void Crate(Transform p, float x, float z, float s, float yaw)
        {
            var go = Obj("Sandık", p, OnGround(x, z), yaw, "Sandik" + s, b =>
            {
                b.Box("Ahsap", V(0, s / 2, 0), V(s * 0.93f, s * 0.93f, s * 0.93f), 0.01f);
                float e = s * 0.46f, w = s * 0.12f;
                for (int a = -1; a <= 1; a += 2)
                for (int c = -1; c <= 1; c += 2)
                {
                    b.Box("AhsapKoyu", V(a * e, s / 2, c * e), V(w, s, w), 0.015f);
                    b.Box("AhsapKoyu", V(0, s / 2 + a * e, c * e), V(s, w, w), 0.015f);
                    b.Box("AhsapKoyu", V(c * e, s / 2 + a * e, 0), V(w, w, s), 0.015f);
                }
                b.Box("AhsapKoyu", V(0, s / 2, -s * 0.475f), V(w, s * 1.15f, 0.03f), 0.008f, Rot(0, 0, 45));
            });
            Solid(go, V(0, s / 2, 0), V(s, s, s));
        }

        static void Barrel(Transform p, float x, float z, string mat)
        {
            var go = Obj("Varil", p, OnGround(x, z), 0, "Varil" + mat, b =>
            {
                b.Lathe(mat, Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.33f, 0), new Vector2(0.36f, 0.05f), new Vector2(0.36f, 0.95f), new Vector2(0.33f, 1), new Vector2(0.31f, 0.96f), new Vector2(0, 0.96f) }, 18);
                b.Torus("MetalKoyu", V(0, 0.33f, 0), 0.36f, 0.02f); b.Torus("MetalKoyu", V(0, 0.66f, 0), 0.36f, 0.02f);
                b.Cyl("MetalKoyu", V(0.15f, 0.96f, 0), V(0.15f, 0.99f, 0), 0.05f);
            });
            Solid(go, V(0, 0.5f, 0), V(0.65f, 1, 0.65f));
        }

        static void Shelf(Transform p, Vector3 pos, float yaw, float len)
        {
            var go = Obj("Arşiv rafı", p, pos, yaw, "Raf" + len, b =>
            {
                for (int s = -1; s <= 1; s += 2)
                for (int d = -1; d <= 1; d += 2) b.Box("MetalKoyu", V(s * (len / 2 - 0.04f), 0.95f, d * 0.36f), V(0.06f, 1.9f, 0.06f), 0.01f);
                var rnd = new Random(7);
                string[] colors = { "Ahsap", "Terakota", "BoruYesil", "Kemik", "Uniforma" };
                for (int k = 0; k < 4; k++)
                {
                    float y = 0.12f + k * 0.58f;
                    b.Box("Metal", V(0, y, 0), V(len, 0.05f, 0.8f), 0.01f);
                    for (float x = -len / 2 + 0.3f; x < len / 2 - 0.25f;)
                    {
                        float w = 0.28f + (float)rnd.NextDouble() * 0.3f, h = 0.22f + (float)rnd.NextDouble() * 0.2f;
                        if (rnd.NextDouble() > 0.18) b.Box(colors[rnd.Next(colors.Length)], V(x + w / 2 - 0.1f, y + 0.025f + h / 2, (float)rnd.NextDouble() * 0.1f - 0.05f), V(w, h, 0.55f), 0.02f);
                        x += w + 0.06f;
                    }
                }
            });
            Solid(go, V(0, 0.95f, 0), V(len, 1.9f, 0.85f));
        }

        // =====================================================================
        //  2 · HEYKEL GALERİSİ
        // =====================================================================
        static Transform BuildRegion2(Transform r)
        {
            // Sunucu odası (x 48–56, z 50–60), girişi z = 50 üzerinde x 50–53; içerisi basamaklı
            WZ(r, 48, 50, 60, GaleriD, AtriumD);
            WX(r, 50, 48, 50, GaleriD, AtriumD);
            WX(r, 50, 53, 56, GaleriD, AtriumD);
            Ramp("Sunucu odası basamakları", r, R(48.2f, 50.2f, 55.8f, 52.2f), Vector2Int.up, 0f, 0.6f, "Metal", true, "PlastikSari");
            Platform("Sunucu odası katı", r, R(48.2f, 52.2f, 55.8f, 59.8f), 0f, 0.6f, "MetalKoyu", "MetalKoyu", null);
            Obj("Sunucu odası zemin çizgileri", r, V(52, 0.605f, 56), 0, null, b =>
            {
                for (int i = 0; i < 4; i++) b.Box("IsikTurkuaz", V(-2.7f + i * 1.8f, 0, 0), V(0.035f, 0.01f, 7.2f), 0.002f);
            });

            var term = Obj("Sunucu terminali", r, V(52, 0.6f, 58.7f), 180, "Terminal", b =>
            {
                b.Round("MetalKoyu", V(0, 0.45f, 0), V(1.8f, 0.9f, 0.7f), 0.05f, 2);
                b.Box("Metal", V(0, 0.93f, 0.12f), V(1.9f, 0.06f, 0.85f), 0.02f, Rot(8, 0, 0));
                b.Box("Ekran", V(0, 0.985f, 0.2f), V(0.9f, 0.02f, 0.32f), 0.006f, Rot(8, 0, 0));
                for (int i = -1; i <= 1; i++)
                {
                    b.Round("Siyah", V(i * 0.66f, 1.42f, -0.15f + Mathf.Abs(i) * 0.1f), V(0.64f, 0.48f, 0.06f), 0.02f, 2, Rot(-6, -i * 20, 0));
                    b.Box("Ekran", V(i * 0.655f - i * 0.012f, 1.42f, -0.112f + Mathf.Abs(i) * 0.1f), V(0.56f, 0.40f, 0.01f), 0.004f, Rot(-6, -i * 20, 0));
                }
                b.Cyl("MetalKoyu", V(0, 0.9f, -0.15f), V(0, 1.25f, -0.15f), 0.05f);
            });
            Solid(term, V(0, 0.6f, 0), V(1.8f, 1.2f, 0.7f));
            foreach (float z in new[] { 53.6f, 55.2f, 56.8f })
            {
                Rack(r, V(48.75f, 0.6f, z), 90); Rack(r, V(55.25f, 0.6f, z), 270);
            }
            PointLight("Sunucu ışığı", r, V(52, 2.3f, 57.4f), "35D8E8", 7.5f, 11f);
            PointLight("Sunucu ışığı", r, V(52, 2.0f, 53.2f), "35D8E8", 6f, 6f);

            // Orta platform: iki yandan mermer merdiven
            var plat = R(38, 44, 46, 51);
            Platform("Orta platform", r, plat, 0f, 0.9f, "AcikMermer", "AcikMermer", "Pirinc");
            Ramp("Güney merdiveni", r, R(40, 41.5f, 43, 44), Vector2Int.up, 0f, 0.9f, "AcikMermer", true, "Pirinc");
            Ramp("Kuzey merdiveni", r, R(40, 51, 43, 53.5f), Vector2Int.down, 0f, 0.9f, "AcikMermer", true, "Pirinc");
            foreach (float z in new[] { 44f, 51f })
            {
                float end = z == 44f ? 41.5f : 53.5f;
                Rail(r, new Vector2(38, z), new Vector2(40, z), 0, 0.9f, 0.9f, "tas");
                Rail(r, new Vector2(43, z), new Vector2(46, z), 0, 0.9f, 0.9f, "tas");
                Rail(r, new Vector2(40, end), new Vector2(40, z), 0, 0f, 0.9f, "tas");
                Rail(r, new Vector2(43, end), new Vector2(43, z), 0, 0f, 0.9f, "tas");
            }
            Rail(r, new Vector2(38, 44), new Vector2(38, 51), 0, 0.9f, 0.9f, "tas");
            Rail(r, new Vector2(46, 44), new Vector2(46, 51), 0, 0.9f, 0.9f, "tas");

            // Kırmızı halı: kapıdan merdivene ve platform üstü
            Carpet(r, R(28.4f, 35, 41.0f, 37), 0f, "Hali"); Carpet(r, R(40.5f, 35, 42.5f, 41.4f), 0.002f, "Hali");
            Carpet(r, R(40.5f, 44.1f, 42.5f, 50.9f), 0.9f, "Hali");
            Carpet(r, R(46.6f, 41, 55.6f, 43), 0f, "Hali"); 

            Statue(r, 33, 41, 0, 30); Statue(r, 33, 54, 1, 120); Statue(r, 41, 57.2f, 2, 180); Statue(r, 51, 45.6f, 3, -30);
            Statue(r, 44.5f, 47.5f, 0, 200, 1.25f); Statue(r, 39.2f, 47.5f, 1, 180, 0.9f);
            Vitrine(r, V(35, 0, 47), V(4, 1.6f, 1), 0); Vitrine(r, V(46.6f, 0, 38.6f), V(1, 1.6f, 4), 1);
            Vitrine(r, V(36, 0, 32.6f), V(5, 1.6f, 1), 2); Vitrine(r, V(51, 0, 36), V(1, 1.6f, 4), 3);

            foreach (float z in new[] { 32f, 40f, 45f, 50f, 58f }) Column(r, 28.75f, z, "AcikMermer", "Pirinc");
            foreach (float z in new[] { 32f, 38.6f, 48.6f }) Column(r, 55.25f, z, "AcikMermer", "Pirinc");
            foreach (float x in new[] { 34f, 41f, 47f }) Column(r, x, 59.2f, "AcikMermer", "Pirinc");

            Painting(r, V(31.3f, 1.55f, 59.74f), 180, 1.7f, 1.1f, 0); Painting(r, V(37.5f, 1.55f, 59.74f), 180, 2.2f, 1.2f, 1); Painting(r, V(44, 1.55f, 59.74f), 180, 1.7f, 1.1f, 2);
            Painting(r, V(28.26f, 1.55f, 42.5f), 90, 1.6f, 1.0f, 3); Painting(r, V(28.26f, 1.55f, 47.5f), 90, 1.6f, 1.0f, 4); Painting(r, V(28.26f, 1.55f, 54), 90, 2f, 1.1f, 5);
            Bench(r, 36, 50, 0, "Kadife"); Bench(r, 50, 39.6f, 90, "Kadife"); Bench(r, 45, 33, 0, "Kadife");

            Sconce(r, V(34.5f, 1.8f, 59.7f), 180, "FFCF8F", 8f); Sconce(r, V(40.5f, 1.8f, 59.7f), 180, "FFCF8F", 8f);
            Sconce(r, V(28.3f, 1.8f, 38.8f), 90, "FFCF8F", 9f); Sconce(r, V(28.3f, 1.8f, 51.5f), 90, "FFCF8F", 9f);
            Sconce(r, V(55.7f, 1.8f, 33.5f), 270, "FFCF8F", 9f); Sconce(r, V(55.7f, 1.8f, 46.6f), 270, "FFCF8F", 9f);
            Spot("Heykel spotu", r, V(43, 7, 45), V(44.5f, 1.5f, 47.5f), "FFE7BF", 11, 90, 34, true);
            Spot("Heykel spotu", r, V(34.5f, 6.5f, 39), V(33, 1.2f, 41), "FFE7BF", 10, 70, 36);
            Spot("Heykel spotu", r, V(34.5f, 6.5f, 52), V(33, 1.2f, 54), "FFE7BF", 10, 70, 36);
            Spot("Heykel spotu", r, V(49.5f, 6.5f, 43.6f), V(51, 1.2f, 45.6f), "FFE7BF", 10, 70, 36);
            PointLight("Galeri dolgu", r, V(41.5f, 3.2f, 38), "FFC987", 9, 7);

            FloorLabel(r, "HEYKEL GALERİSİ", V(34.5f, 0, 38.6f), 0.9f);
            return term.transform;
        }

        static void Rack(Transform p, Vector3 pos, float yaw)
        {
            var go = Obj("Sunucu dolabı", p, pos, yaw, "Sunucu", b =>
            {
                b.Round("Siyah", V(0, 0.95f, 0), V(1.3f, 1.9f, 0.8f), 0.04f, 2);
                for (int i = 0; i < 7; i++)
                {
                    b.Box("MetalKoyu", V(0, 0.25f + i * 0.24f, 0.4f), V(1.14f, 0.19f, 0.03f), 0.01f);
                    for (int k = 0; k < 4; k++) b.Box((i * 3 + k * 5) % 7 == 0 ? "Plastik" : (i + k) % 3 == 0 ? "IsikYesil" : "IsikTurkuaz", V(-0.45f + k * 0.12f, 0.25f + i * 0.24f, 0.42f), V(0.06f, 0.035f, 0.015f), 0.004f);
                }
                for (int k = 0; k < 3; k++) b.Box("IsikTurkuaz", V(0, 1.905f, -0.2f + k * 0.2f), V(0.9f, 0.012f, 0.035f), 0.003f);
            });
            Solid(go, V(0, 0.95f, 0), V(1.3f, 1.9f, 0.8f));
        }

        static void Carpet(Transform p, Rect r, float y, string mat)
        {
            Obj("Halı", p, V(r.center.x, y, r.center.y), 0, null, b =>
            {
                b.Box(mat, V(0, 0.012f, 0), V(r.width, 0.024f, r.height), 0.006f);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box("Pirinc", V(0, 0.016f, s * (r.height / 2 - 0.12f)), V(r.width - 0.2f, 0.022f, 0.05f), 0.003f);
                    b.Box("Pirinc", V(s * (r.width / 2 - 0.12f), 0.016f, 0), V(0.05f, 0.022f, r.height - 0.2f), 0.003f);
                }
            });
        }

        static void Column(Transform p, float x, float z, string mat, string trim)
        {
            var go = Obj("Sütun", p, OnGround(x, z), 0, "Sutun" + mat, b =>
            {
                b.Box(mat, V(0, 0.1f, 0), V(0.8f, 0.2f, 0.8f), 0.02f);
                b.Lathe(mat, V(0, 0.2f, 0), new[] { new Vector2(0.38f, 0), new Vector2(0.40f, 0.06f), new Vector2(0.36f, 0.12f), new Vector2(0.30f, 0.16f), new Vector2(0.29f, 1.2f), new Vector2(0.26f, 2.35f), new Vector2(0.34f, 2.5f), new Vector2(0.38f, 2.55f) }, 20, true);
                for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; b.Cyl(mat, V(Mathf.Cos(a) * 0.275f, 0.4f, Mathf.Sin(a) * 0.275f), V(Mathf.Cos(a) * 0.25f, 2.5f, Mathf.Sin(a) * 0.25f), 0.035f, 0.03f, 6); }
                b.Torus(trim, V(0, 0.36f, 0), 0.31f, 0.025f); b.Torus(trim, V(0, 2.55f, 0), 0.29f, 0.025f);
                b.Box(mat, V(0, 2.84f, 0), V(0.86f, 0.16f, 0.86f), 0.03f);
            });
            Solid(go, V(0, 1.4f, 0), V(0.75f, 2.8f, 0.75f));
        }

        static void Statue(Transform p, float x, float z, int type, float yaw, float scale = 1f)
        {
            var go = Obj("Heykel", p, OnGround(x, z), yaw, "Heykel" + type, b =>
            {
                b.Box("KoyuMermer", V(0, 0.08f, 0), V(1.4f, 0.16f, 1.4f), 0.02f);
                b.Box("AcikMermer", V(0, 0.45f, 0), V(1.1f, 0.6f, 1.1f), 0.03f);
                b.Box("AcikMermer", V(0, 0.79f, 0), V(1.24f, 0.09f, 1.24f), 0.025f);
                b.Box("Pirinc", V(0, 0.46f, 0.56f), V(0.5f, 0.2f, 0.02f), 0.006f);
                b.matrix = Matrix4x4.Translate(V(0, 0.83f, 0));
                const string m = "Heykel";
                if (type == 0) // Meşaleli figür
                {
                    b.Lathe(m, Vector3.zero, new[] { new Vector2(0.42f, 0), new Vector2(0.38f, 0.1f), new Vector2(0.26f, 0.7f), new Vector2(0.2f, 0.95f), new Vector2(0.25f, 1.2f), new Vector2(0.24f, 1.35f), new Vector2(0.08f, 1.45f) }, 14, true);
                    for (int i = 0; i < 9; i++) { float a = i * 0.7f; b.Cyl(m, V(Mathf.Cos(a) * 0.39f, 0, Mathf.Sin(a) * 0.39f), V(Mathf.Cos(a) * 0.2f, 0.95f, Mathf.Sin(a) * 0.2f), 0.05f, 0.03f, 6); }
                    b.Sphere(m, V(0, 1.6f, 0.02f), V(0.26f, 0.32f, 0.28f), 5); b.Sphere(m, V(0, 1.68f, -0.05f), V(0.3f, 0.24f, 0.28f), 4);
                    b.Pipe(m, 0.06f, V(0.22f, 1.3f, 0), V(0.42f, 1.5f, 0.12f), V(0.40f, 1.9f, 0.16f));
                    b.Pipe(m, 0.06f, V(-0.22f, 1.3f, 0), V(-0.36f, 1.0f, 0.12f), V(-0.12f, 0.9f, 0.3f));
                    b.Cyl("Pirinc", V(0.40f, 1.85f, 0.16f), V(0.40f, 2.15f, 0.16f), 0.03f, 0.08f, 10);
                    b.Rock("IsikSicak", V(0.40f, 2.24f, 0.16f), V(0.15f, 0.26f, 0.15f), 4, 0.3f);
                }
                else if (type == 1) // Büst
                {
                    b.Lathe(m, Vector3.zero, new[] { new Vector2(0.3f, 0), new Vector2(0.3f, 0.08f), new Vector2(0.18f, 0.16f), new Vector2(0.16f, 0.5f), new Vector2(0.26f, 0.6f) }, 16, true);
                    b.Round(m, V(0, 0.78f, 0), V(0.9f, 0.46f, 0.46f), 0.2f, 5); b.Cyl(m, V(0, 0.9f, 0), V(0, 1.2f, 0.03f), 0.15f, 0.12f);
                    b.Round(m, V(0, 1.38f, 0.04f), V(0.42f, 0.54f, 0.48f), 0.2f, 6); b.Sphere(m, V(0, 1.36f, 0.3f), V(0.09f, 0.16f, 0.12f), 3);
                    b.Rock(m, V(0, 1.18f, 0.2f), V(0.36f, 0.34f, 0.24f), 3, 0.2f); b.Rock(m, V(0, 1.56f, -0.03f), V(0.5f, 0.36f, 0.54f), 5, 0.16f);
                    b.Torus("Altin", V(0, 1.56f, 0.03f), 0.25f, 0.025f, Rot(-12, 0, 0));
                }
                else if (type == 2) // At başı
                {
                    b.Lathe(m, Vector3.zero, new[] { new Vector2(0.42f, 0), new Vector2(0.4f, 0.1f), new Vector2(0.3f, 0.2f) }, 14);
                    b.Round(m, V(0, 0.6f, -0.08f), V(0.36f, 1.1f, 0.6f), 0.17f, 4, Rot(18, 0, 0)); b.Round(m, V(0, 1.2f, 0.22f), V(0.3f, 0.34f, 0.74f), 0.14f, 4, Rot(28, 0, 0));
                    b.Round(m, V(0, 1.02f, 0.52f), V(0.22f, 0.24f, 0.26f), 0.1f, 4, Rot(28, 0, 0));
                    for (int s = -1; s <= 1; s += 2) { b.Cyl(m, V(s * 0.1f, 1.36f, 0), V(s * 0.13f, 1.6f, -0.02f), 0.06f, 0.01f, 6); b.Sphere("Siyah", V(s * 0.145f, 1.26f, 0.25f), Vector3.one * 0.06f, 3); }
                    for (int i = 0; i < 6; i++) b.Rock(m, V(0, 1.4f - i * 0.18f, -0.18f - i * 0.055f), V(0.13f, 0.28f, 0.26f), i, 0.2f);
                }
                else // Soyut: iç içe halkalar
                {
                    b.Cyl(m, Vector3.zero, V(0, 0.35f, 0), 0.16f, 0.07f);
                    b.Torus(m, V(0, 0.95f, 0), 0.58f, 0.085f, Rot(90, 0, 0), 32); b.Torus("Altin", V(0, 0.95f, 0), 0.42f, 0.06f, Rot(60, 40, 0), 28);
                    b.Torus(m, V(0, 0.95f, 0), 0.28f, 0.05f, Rot(20, 80, 0), 24); b.Sphere("Altin", V(0, 0.95f, 0), Vector3.one * 0.24f, 5);
                }
                b.matrix = Matrix4x4.identity;
            });
            go.transform.localScale = Vector3.one * scale;
            Solid(go, V(0, 1.1f, 0), V(1.25f, 2.2f, 1.25f));
        }

        static void Vitrine(Transform p, Vector3 pos, Vector3 size, int kind)
        {
            bool alongX = size.x > size.z;
            float len = alongX ? size.x : size.z, w = alongX ? size.z : size.x;
            var go = Obj("Vitrin", p, pos, alongX ? 0 : 90, "Vitrin" + kind, b =>
            {
                b.Box("AhsapKoyu", V(0, 0.4f, 0), V(len, 0.8f, w), 0.02f); b.Box("Pirinc", V(0, 0.06f, 0), V(len + 0.06f, 0.12f, w + 0.06f), 0.02f);
                b.Box("Kadife", V(0, 0.81f, 0), V(len - 0.12f, 0.04f, w - 0.12f), 0.01f);
                for (int a = -1; a <= 1; a += 2) for (int c = -1; c <= 1; c += 2) b.Box("Pirinc", V(a * (len / 2 - 0.03f), 1.2f, c * (w / 2 - 0.03f)), V(0.05f, 0.8f, 0.05f), 0.01f);
                for (int a = -1; a <= 1; a += 2)
                {
                    b.Box("Pirinc", V(0, 1.6f, a * (w / 2 - 0.03f)), V(len, 0.05f, 0.05f), 0.01f); b.Box("Pirinc", V(a * (len / 2 - 0.03f), 1.6f, 0), V(0.05f, 0.05f, w), 0.01f);
                }
                int n = Mathf.RoundToInt(len / 1.0f);
                for (int i = 0; i < n; i++)
                {
                    Vector3 o = V(-len / 2 + len * (i + 0.5f) / n, 0.83f, 0);
                    switch ((kind + i) % 4)
                    {
                        case 0: // Amfora
                            b.Lathe("Terakota", o, new[] { new Vector2(0.08f, 0), new Vector2(0.1f, 0.03f), new Vector2(0.21f, 0.24f), new Vector2(0.17f, 0.38f), new Vector2(0.07f, 0.46f), new Vector2(0.11f, 0.54f) }, 16, true);
                            b.Torus("Siyah", o + V(0, 0.25f, 0), 0.207f, 0.012f); break;
                        case 1: // Taç
                            b.Lathe("Altin", o, new[] { new Vector2(0.17f, 0.12f), new Vector2(0.19f, 0.14f), new Vector2(0.19f, 0.26f) }, 20);
                            for (int k = 0; k < 7; k++) { float a = k * Mathf.PI * 2 / 7; Vector3 d = V(Mathf.Cos(a) * 0.19f, 0.26f, Mathf.Sin(a) * 0.19f); b.Cyl("Altin", o + d, o + d + V(0, 0.13f, 0), 0.04f, 0.005f, 5); b.Sphere("Plastik", o + d + V(0, 0.14f, 0), Vector3.one * 0.045f, 2); }
                            b.Sphere("Kadife", o + V(0, 0.07f, 0), V(0.46f, 0.16f, 0.46f), 4); break;
                        case 2: // Maske
                            b.Sphere("Altin", o + V(0, 0.28f, 0), V(0.3f, 0.44f, 0.16f), 5); b.Box("UniformaKoyu", o + V(0, 0.32f, -0.03f), V(0.46f, 0.46f, 0.06f), 0.03f);
                            for (int s = -1; s <= 1; s += 2) b.Sphere("Siyah", o + V(s * 0.065f, 0.32f, 0.072f), V(0.07f, 0.03f, 0.02f), 3); break;
                        default: // Küre
                            b.Cyl("Pirinc", o, o + V(0, 0.1f, 0), 0.12f, 0.04f); b.Sphere("DuvarTurkuaz", o + V(0, 0.29f, 0), Vector3.one * 0.32f, 6);
                            b.Torus("Pirinc", o + V(0, 0.29f, 0), 0.19f, 0.012f, Rot(66, 0, 0)); break;
                    }
                }
                b.Box("Cam", V(0, 1.2f, 0), V(len - 0.05f, 0.78f, w - 0.05f), 0.005f);
            });
            Solid(go, V(0, 0.8f, 0), V(len, 1.6f, w));
            PointLight("Vitrin ışığı", p, pos + Vector3.up * 1.75f, "FFE2B0", 3f, 2.2f);
        }

        static void Painting(Transform p, Vector3 pos, float yaw, float w, float h, int seed)
        {
            Obj("Tablo", p, pos, yaw, "Tablo" + seed, b =>
            {
                for (int s = -1; s <= 1; s += 2) { b.Box("Altin", V(0, s * h / 2, 0.03f), V(w + 0.16f, 0.1f, 0.09f), 0.03f); b.Box("Altin", V(s * w / 2, 0, 0.03f), V(0.1f, h + 0.1f, 0.09f), 0.03f); }
                string[][] c = { new[] { "Uniforma", "PlastikSari", "YaprakKoyu" }, new[] { "Terakota", "IsikSicak", "AhsapKoyu" }, new[] { "DuvarTurkuaz", "Beyaz", "UniformaKoyu" }, new[] { "HaliMor", "Mantar", "Siyah" }, new[] { "YaprakAcik", "Beyaz", "Yaprak" }, new[] { "UniformaKoyu", "Kemik", "Kadife" } };
                string[] k = c[seed % c.Length];
                b.Box(k[0], V(0, 0, 0.01f), V(w, h, 0.02f), 0.002f);
                b.Lathe(k[1], V(w * 0.2f, h * 0.18f, 0.02f), new[] { new Vector2(h * 0.17f, 0), new Vector2(h * 0.17f, 0.012f), new Vector2(0, 0.012f) }, 18, false, Rot(90, 0, 0));
                b.Tri(k[2], V(-w / 2, -h / 2, 0.034f), V(-w * 0.1f, h * 0.22f, 0.034f), V(w * 0.3f, -h / 2, 0.034f), Vector3.forward);
                b.Tri(k[2], V(-w * 0.05f, -h / 2, 0.038f), V(w * 0.25f, 0, 0.038f), V(w / 2, -h / 2, 0.038f), Vector3.forward);
            });
        }

        static void Bench(Transform p, float x, float z, float yaw, string seat)
        {
            var go = Obj("Bank", p, OnGround(x, z), yaw, "Bank" + seat, b =>
            {
                b.Round(seat, V(0, 0.43f, 0), V(1.7f, 0.14f, 0.55f), 0.06f, 3);
                b.Box("AhsapKoyu", V(0, 0.34f, 0), V(1.6f, 0.07f, 0.5f), 0.015f);
                for (int a = -1; a <= 1; a += 2) for (int c = -1; c <= 1; c += 2) b.Cyl("Pirinc", V(a * 0.72f, 0, c * 0.2f), V(a * 0.68f, 0.32f, c * 0.18f), 0.025f, 0.035f, 8);
            });
            Solid(go, V(0, 0.35f, 0), V(1.6f, 0.7f, 0.5f));
        }

        // =====================================================================
        //  3 · DOĞA TARİHİ: tepeler, patika, orman, dinozor iskeleti
        // =====================================================================
        static readonly Vector2[] TrailA = { new Vector2(56, 42), new Vector2(62, 43.5f), new Vector2(67, 45), new Vector2(73.5f, 42), new Vector2(72, 36), new Vector2(70, 30) };
        static readonly Vector2[] TrailB = { new Vector2(67, 45), new Vector2(65, 50), new Vector2(66, 55), new Vector2(73, 56.5f), new Vector2(79, 52), new Vector2(79, 45), new Vector2(73.5f, 42) };

        static float DistTo(Vector2 p, Vector2[] line)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 d = line[i + 1] - line[i];
                float t = Mathf.Clamp01(Vector2.Dot(p - line[i], d) / d.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, line[i] + d * t));
            }
            return best;
        }

        static float NatureHeight(float x, float z)
        {
            float Hill(float cx, float cz, float h, float s) => h * Mathf.Exp(-((x - cx) * (x - cx) + (z - cz) * (z - cz)) / (2 * s * s));
            float y = Hill(61, 55.5f, 1.7f, 2.9f) + Hill(79.5f, 48.5f, 1.8f, 3.1f) + Hill(63, 36, 1.3f, 2.6f) + Hill(79, 34.5f, 1.2f, 2.6f) + Hill(75, 57, 0.8f, 2.4f) + Hill(67, 45, 0.45f, 2.2f);
            y += (Mathf.PerlinNoise(x * 0.33f, z * 0.33f) - 0.45f) * 0.3f;
            // Kapı önleri ve iskeletin altı düz
            float door = Mathf.Min(Vector2.Distance(new Vector2(x, z), new Vector2(56, 42)), Vector2.Distance(new Vector2(x, z), new Vector2(70, 30)));
            float flat = Mathf.SmoothStep(0, 1, (door - 2.3f) / 4f);
            var plinth = R(66.5f, 48.6f, 75.5f, 53.2f);
            float dp = Mathf.Max(Mathf.Max(plinth.xMin - x, x - plinth.xMax), Mathf.Max(plinth.yMin - z, z - plinth.yMax));
            return y * flat * Mathf.SmoothStep(0, 1, dp / 2.5f);
        }

        static void NatureTerrain(Transform parent)
        {
            const int n = 28, m = 30;
            var rnd = new Random(11);
            var g = new Vector3[n + 1, m + 1];
            for (int j = 0; j <= m; j++)
            for (int i = 0; i <= n; i++)
            {
                float x = 56 + i, z = 30 + j;
                if (i > 0 && i < n) x += ((float)rnd.NextDouble() - 0.5f) * 0.45f;
                if (j > 0 && j < m) z += ((float)rnd.NextDouble() - 0.5f) * 0.45f;
                g[i, j] = V(x, NatureHeight(x, z), z);
            }
            var go = Obj("Zemin 3 · Doğa tarihi", parent, Vector3.zero, 0, null, b =>
            {
                void T(Vector3 p, Vector3 q, Vector3 s)
                {
                    Vector3 c = (p + q + s) / 3;
                    float d = Mathf.Min(DistTo(new Vector2(c.x, c.z), TrailA), DistTo(new Vector2(c.x, c.z), TrailB));
                    b.Tri(d < 1.05f ? "Toprak" : Mathf.PerlinNoise(c.x * 0.4f + 9, c.z * 0.4f) > 0.55f ? "CimAcik" : "Cim", p, q, s, Vector3.up);
                }
                for (int j = 0; j < m; j++)
                for (int i = 0; i < n; i++)
                {
                    if ((i + j) % 2 == 0) { T(g[i, j], g[i, j + 1], g[i + 1, j + 1]); T(g[i, j], g[i + 1, j + 1], g[i + 1, j]); }
                    else { T(g[i, j], g[i, j + 1], g[i + 1, j]); T(g[i + 1, j], g[i, j + 1], g[i + 1, j + 1]); }
                }
            });
            GroundCollider(go, go.GetComponent<MeshFilter>().sharedMesh);
        }

        static void BuildRegion3(Transform r)
        {
            // Saklanma engelleri (Görev 3): kaya öbekleri ve devrik kütük, blokajdaki yerlerinde
            Boulder(r, 62, 50.5f, V(3, 2.2f, 3), 1); Boulder(r, 69.5f, 40, V(2, 2.1f, 3.4f), 2); Boulder(r, 79, 38.5f, V(3, 2.2f, 2.8f), 3);
            var log = Obj("Devrik kütük", r, OnGround(76, 54.4f) + Vector3.down * 0.05f, 6, "Kutuk", b =>
            {
                b.Cyl("AhsapKoyu", V(-2.1f, 0.62f, 0), V(2.1f, 0.7f, 0), 0.68f, 0.6f, 11); b.Cyl("Ahsap", V(2.1f, 0.7f, 0), V(2.13f, 0.7f, 0), 0.5f, 0.5f, 11);
                b.Cyl("AhsapKoyu", V(-0.5f, 1.1f, 0), V(-0.9f, 1.9f, 0.3f), 0.18f, 0.08f, 7);
                for (int i = 0; i < 5; i++) b.Rock("YaprakAcik", V(-1.7f + i * 0.85f, 1.22f, 0.1f * (i % 2)), V(0.9f, 0.28f, 0.8f), i, 0.3f);
                for (int i = 0; i < 3; i++) Mushroom(b, V(-1 + i * 0.9f, 0.05f, -0.75f - 0.08f * i), 0.8f + i * 0.2f);
            });
            Solid(log, V(0, 0.9f, 0), V(4.3f, 1.9f, 1.4f));

            Dinosaur(r, V(71, 0, 51));

            // Ağaçlar: kenarlarda toplu, ortası açık (kamera yukarıdan bakıyor)
            var rnd = new Random(5);
            (float x, float z, int t)[] trees =
            {
                (57.6f, 58.3f, 0), (60, 58.6f, 1), (63.4f, 58.8f, 0), (69, 58.8f, 1), (82.4f, 58.2f, 0), (79.4f, 58.6f, 1), (82.5f, 54.3f, 1), (82.6f, 50, 0),
                (82.5f, 45.2f, 1), (82.4f, 41, 0), (82.6f, 36, 1), (82.3f, 32, 0), (77.2f, 31.8f, 1), (57.6f, 53.6f, 1), (57.5f, 48.4f, 0), (57.6f, 36.4f, 0), (58, 32.2f, 1),
                (62.6f, 32, 0), (65.8f, 33.6f, 1), (60.2f, 46.7f, 1), (75.6f, 47, 0)
            };
            foreach (var t in trees) Tree(r, t.x, t.z, t.t, (float)rnd.NextDouble() * 360, 0.85f + (float)rnd.NextDouble() * 0.35f);

            // Çalı, ot, çiçek, mantar: yürünmeye engel değil
            for (int i = 0; i < 95; i++)
            {
                float x = 57 + (float)rnd.NextDouble() * 26, z = 31 + (float)rnd.NextDouble() * 28;
                var q = new Vector2(x, z);
                if (Mathf.Min(DistTo(q, TrailA), DistTo(q, TrailB)) < 1.4f || R(66, 48, 76.4f, 53.6f).Contains(q)) continue;
                int k = i % 5;
                Obj("Bitki", r, OnGround(x, z) - Vector3.up * 0.03f, (float)rnd.NextDouble() * 360, "Bitki" + k, b =>
                {
                    if (k == 0) for (int s = 0; s < 3; s++) b.Rock(s == 1 ? "YaprakAcik" : "Yaprak", V((s - 1) * 0.3f, 0.22f, (s % 2) * 0.2f), V(0.55f, 0.5f, 0.55f), s + 20, 0.3f);
                    else if (k == 1) for (int s = 0; s < 3; s++) Mushroom(b, V((s - 1) * 0.22f, 0, (s % 2) * 0.2f), 0.7f + s * 0.25f);
                    else if (k == 2) for (int s = 0; s < 5; s++) { float a = s * 1.3f; Vector3 o = V(Mathf.Cos(a) * 0.2f, 0, Mathf.Sin(a) * 0.2f); b.Cyl("Yaprak", o, o + V(0, 0.3f, 0), 0.012f, 0.01f, 5); b.Rock(s % 2 == 0 ? "PlastikSari" : "Beyaz", o + V(0, 0.33f, 0), V(0.13f, 0.08f, 0.13f), s, 0.1f, 0); }
                    else for (int s = 0; s < 7; s++) { float a = s * 0.9f; Vector3 o = V(Mathf.Cos(a) * 0.1f, 0, Mathf.Sin(a) * 0.1f); b.Cyl(s % 2 == 0 ? "YaprakAcik" : "Yaprak", o, o * 3.2f + V(0, 0.38f + 0.1f * (s % 3), 0), 0.035f, 0.003f, 4); }
                });
            }

            Spot("İskelet spotu", r, V(69, 8, 46.5f), V(71, 1.5f, 51), "FFF0CF", 13, 150, 48, true);
            Spot("Ay hüzmesi", r, V(79, 9, 45), V(79.5f, 1.5f, 48.5f), "BFD4FF", 14, 110, 46);
            Spot("Ay hüzmesi", r, V(61, 9, 52), V(61, 1.5f, 55.5f), "BFD4FF", 14, 110, 46);
            PointLight("Orman ışığı", r, V(62, 3.6f, 41), "B9E08A", 10, 11); PointLight("Orman ışığı", r, V(74, 3.6f, 38), "B9E08A", 10, 11);
            PointLight("Mantar ışığı", r, V(76, 1.2f, 53), "35E8D8", 5, 4); PointLight("Mantar ışığı", r, V(64, 2.0f, 35), "35E8D8", 6, 5);
            Lantern(r, 58.2f, 44.6f); Lantern(r, 73.2f, 32); Lantern(r, 65.2f, 46.6f); Lantern(r, 77.6f, 43.4f);
            FloorLabel(r, "DOĞA TARİHİ", V(71, 0.0f, 48.3f), 0.8f);
        }

        static void Mushroom(MeshYapici b, Vector3 o, float s)
        {
            b.Cyl("Kemik", o, o + V(0, 0.2f, 0) * s, 0.035f * s, 0.028f * s, 8);
            b.Lathe("Mantar", o + V(0, 0.17f, 0) * s, new[] { new Vector2(0.12f, 0) * s, new Vector2(0.11f, 0.05f) * s, new Vector2(0.06f, 0.1f) * s, new Vector2(0, 0.12f) * s }, 10, true);
            b.Lathe("IsikTurkuaz", o + V(0, 0.165f, 0) * s, new[] { new Vector2(0, 0) * s, new Vector2(0.11f, 0.001f) * s }, 10);
        }

        static void Boulder(Transform p, float x, float z, Vector3 size, int seed)
        {
            var go = Obj("Kaya (saklanma)", p, OnGround(x, z), 0, "KayaObegi" + seed, b =>
            {
                b.Rock("Kaya", V(0, size.y * 0.42f, 0), V(size.x * 1.15f, size.y * 1.25f, size.z * 1.1f), seed, 0.16f, 2);
                b.Rock("Kaya", V(size.x * 0.45f, 0.35f, -size.z * 0.4f), V(1.1f, 1, 1), seed + 9, 0.25f); b.Rock("Kaya", V(-size.x * 0.5f, 0.3f, size.z * 0.2f), V(0.9f, 0.8f, 1.1f), seed + 4, 0.25f);
                b.Rock("YaprakAcik", V(-0.1f, size.y * 0.98f, 0), V(size.x * 0.75f, 0.4f, size.z * 0.7f), seed + 2, 0.25f);
            });
            Solid(go, V(0, size.y / 2, 0), size);
        }

        static void Tree(Transform p, float x, float z, int type, float yaw, float s)
        {
            var go = Obj("Ağaç", p, OnGround(x, z) - Vector3.up * 0.1f, yaw, "Agac" + type, b =>
            {
                if (type == 0)
                {
                    b.Cyl("AhsapKoyu", V(0, 0, 0), V(0.08f, 1.5f, 0), 0.22f, 0.13f, 8); b.Cyl("AhsapKoyu", V(0.05f, 1.2f, 0), V(0.5f, 1.9f, 0.2f), 0.09f, 0.05f, 6);
                    b.Rock("YaprakKoyu", V(0.05f, 2.05f, 0), V(1.9f, 1.5f, 1.9f), 1, 0.2f); b.Rock("Yaprak", V(0.5f, 2.35f, 0.3f), V(1.4f, 1.2f, 1.3f), 2, 0.2f); b.Rock("YaprakAcik", V(-0.25f, 2.75f, -0.1f), V(1.2f, 1, 1.2f), 3, 0.2f);
                }
                else
                {
                    b.Cyl("AhsapKoyu", V(0, 0, 0), V(0, 0.9f, 0), 0.17f, 0.13f, 8);
                    for (int i = 0; i < 4; i++)
                        b.Lathe(i % 2 == 0 ? "YaprakKoyu" : "Yaprak", V(0, 0.65f + i * 0.62f, 0), new[] { new Vector2(0, 0.08f), new Vector2(0.98f - i * 0.22f, 0), new Vector2(0.04f, 1.0f) }, 9, false, Rot(0, i * 25, 0));
                }
            });
            go.transform.localScale = Vector3.one * s;
            Solid(go, V(0, 1, 0), V(0.5f, 2, 0.5f));
        }

        static void Lantern(Transform p, float x, float z)
        {
            Vector3 pos = OnGround(x, z);
            var go = Obj("Patika feneri", p, pos, 0, "PatikaFeneri", b =>
            {
                b.Cyl("AhsapKoyu", V(0, -0.1f, 0), V(0, 1.15f, 0), 0.05f, 0.04f, 8); b.Round("IsikSicak", V(0, 1.28f, 0), V(0.17f, 0.22f, 0.17f), 0.04f, 2);
                for (int a = -1; a <= 1; a += 2) for (int c = -1; c <= 1; c += 2) b.Cyl("AhsapKoyu", V(a * 0.1f, 1.14f, c * 0.1f), V(a * 0.1f, 1.42f, c * 0.1f), 0.012f, 0.012f, 5);
                b.Lathe("AhsapKoyu", V(0, 1.41f, 0), new[] { new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(0, 0.14f) }, 4, false, Rot(0, 45, 0));
            });
            Solid(go, V(0, 0.7f, 0), V(0.2f, 1.4f, 0.2f));
            PointLight("Fener ışığı", p, pos + V(0, 1.6f, 0), "FFC27A", 6, 6);
        }

        static void Dinosaur(Transform r, Vector3 pos)
        {
            var go = Obj("Dinozor iskeleti", r, pos, 0, "Dinozor", b =>
            {
                b.Box("AhsapKoyu", V(0, 0.1f, 0), V(8.6f, 0.4f, 2.8f), 0.05f); b.Box("Toprak", V(0, 0.31f, 0), V(8.3f, 0.06f, 2.5f), 0.02f); b.Box("Pirinc", V(0, 0.17f, -1.42f), V(1.5f, 0.2f, 0.04f), 0.01f);
                Vector3[] s = { V(-4.4f, 1.15f, 0.35f), V(-3.4f, 1.35f, 0.15f), V(-2.3f, 1.75f, 0), V(-1.2f, 2.15f, 0), V(0, 2.3f, 0), V(1.1f, 2.25f, 0), V(1.9f, 2.6f, 0), V(2.6f, 3.2f, 0.05f), V(3.2f, 3.65f, 0.1f) };
                Vector3 At(float t)
                {
                    int i = Mathf.Clamp(Mathf.FloorToInt(t), 1, s.Length - 3); float f = t - i;
                    Vector3 a = s[i - 1], c = s[i], d = s[i + 1], e = s[i + 2];
                    return 0.5f * (2 * c + (d - a) * f + (2 * a - 5 * c + 4 * d - e) * f * f + (3 * c - a - 3 * d + e) * f * f * f);
                }
                const string k = "Kemik";
                for (int i = 0; i <= 44; i++)
                {
                    float t = Mathf.Lerp(0.05f, 7.95f, i / 44f), size = Mathf.Lerp(0.08f, 0.25f, Mathf.Sin(Mathf.Clamp01(i / 44f) * Mathf.PI));
                    Vector3 p = At(t); b.Rock(k, p, Vector3.one * size, i, 0.12f); b.Cyl(k, p, p + V(-0.05f, size * 1.15f, 0), size * 0.22f, size * 0.08f, 5);
                }
                for (int i = 0; i < 9; i++)
                {
                    float t = 2.9f + i * 0.27f, rad = 0.36f + 0.3f * Mathf.Sin((i + 1) / 10f * Mathf.PI); Vector3 p = At(t);
                    b.Torus(k, p + V(0, -rad * 0.95f, 0), rad, 0.033f, Rot(0, 90, 0) * Rot(90, 0, 0) * Rot(0, -70, 0), 18, 320, 6);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Rock(k, At(2.7f) + V(0, -0.12f, side * 0.24f), V(0.62f, 0.42f, 0.14f), 3, 0.15f);
                    Leg(b, At(2.7f) + V(0, -0.2f, side * 0.34f), V(-1.05f, 1.2f, side * 0.5f), V(-1.75f, 0.75f, side * 0.5f), V(-1.45f, 0.36f, side * 0.52f), 0.1f);
                    Leg(b, At(5.1f) + V(0, -0.35f, side * 0.34f), V(0.85f, 1.25f, side * 0.45f), V(1.25f, 0.8f, side * 0.45f), V(1.05f, 0.36f, side * 0.46f), 0.075f);
                }
                // Kafatası
                Vector3 h = V(3.55f, 3.72f, 0.1f);
                b.Round(k, h, V(0.62f, 0.36f, 0.4f), 0.13f, 4, Rot(0, 0, -10)); b.Round(k, h + V(0.45f, -0.1f, 0), V(0.62f, 0.22f, 0.3f), 0.08f, 3, Rot(0, 0, -12)); b.Round(k, h + V(0.35f, -0.34f, 0), V(0.8f, 0.09f, 0.26f), 0.04f, 3, Rot(0, 0, -22));
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Sphere("Siyah", h + V(0.05f, 0.03f, side * 0.185f), V(0.16f, 0.14f, 0.06f), 4);
                    for (int i = 0; i < 6; i++) b.Cyl("Beyaz", h + V(0.22f + i * 0.09f, -0.19f - i * 0.02f, side * 0.11f), h + V(0.22f + i * 0.09f, -0.29f - i * 0.02f, side * 0.11f), 0.02f, 0.003f, 4);
                }
                b.Cyl("MetalKoyu", V(-0.4f, 0.3f, 0), At(3.6f), 0.03f); b.Cyl("MetalKoyu", V(2.2f, 0.3f, 0), At(6.2f), 0.03f); b.Cyl("MetalKoyu", V(-3, 0.3f, 0.1f), At(1.3f), 0.025f);
            });
            Solid(go, V(0, 1.2f, 0), V(8.6f, 2.4f, 2.8f));
        }

        static void Leg(MeshYapici b, Vector3 hip, Vector3 knee, Vector3 ankle, Vector3 foot, float w)
        {
            b.Cyl("Kemik", hip, knee, w, w * 0.7f, 8); b.Rock("Kemik", knee, Vector3.one * w * 2.6f, 4, 0.12f);
            b.Cyl("Kemik", knee, ankle, w * 0.75f, w * 0.5f, 8); b.Rock("Kemik", ankle, Vector3.one * w * 1.9f, 5, 0.12f); b.Cyl("Kemik", ankle, foot, w * 0.55f, w * 0.6f, 8);
            for (int i = -1; i <= 1; i++) b.Cyl("Kemik", foot, foot + V(0.36f, -0.02f, i * 0.14f), w * 0.45f, w * 0.12f, 6);
        }

        // =====================================================================
        //  4 · ATRIUM: çukur meydan + havuz, doğuda teras, güneydoğuda şarj istasyonu
        // =====================================================================
        static void BuildRegion4(Transform r)
        {
            Stepped("Çukur meydan", r, R(60, 8, 73, 24), 2.5f, 0f, -0.9f, "KumTasiKoyu", "Pirinc", "AcikMermer");
            var fountain = Obj("Fıskiyeli havuz", r, V(66.5f, -0.9f, 16), 0, "Havuz", b =>
            {
                b.Lathe("KumTasi", Vector3.zero, new[] { new Vector2(2.1f, 0), new Vector2(2.1f, 0.12f), new Vector2(1.95f, 0.16f), new Vector2(1.95f, 0.5f), new Vector2(2.08f, 0.56f), new Vector2(2.08f, 0.66f), new Vector2(1.72f, 0.66f), new Vector2(1.7f, 0.3f), new Vector2(0, 0.28f) }, 28);
                b.Lathe("SuTemiz", V(0, 0.54f, 0), new[] { new Vector2(1.72f, 0), new Vector2(0, 0.002f) }, 28);
                b.Lathe("AcikMermer", V(0, 0.28f, 0), new[] { new Vector2(0.34f, 0), new Vector2(0.2f, 0.2f), new Vector2(0.14f, 0.8f), new Vector2(0.22f, 0.92f), new Vector2(0.85f, 1.12f), new Vector2(0.9f, 1.2f), new Vector2(0.8f, 1.2f), new Vector2(0.2f, 1.08f), new Vector2(0.1f, 1.5f), new Vector2(0.34f, 1.64f), new Vector2(0.38f, 1.7f), new Vector2(0, 1.66f) }, 20, true);
                b.Lathe("SuTemiz", V(0, 1.44f, 0), new[] { new Vector2(0.8f, 0), new Vector2(0, 0.002f) }, 20);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)), p = d * 0.86f + V(0, 1.46f, 0);
                    for (int k = 1; k <= 5; k++) { float t = k / 5f; Vector3 q = d * (0.86f + 0.45f * t) + V(0, 1.46f - 0.92f * t * t, 0); b.Cyl("SuTemiz", p, q, 0.022f, 0.028f, 5); p = q; }
                }
                b.Sphere("IsikTurkuaz", V(0, 2.02f, 0), Vector3.one * 0.2f, 4);
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; b.Sphere("IsikTurkuaz", V(Mathf.Cos(a) * 1.45f, 0.35f, Mathf.Sin(a) * 1.45f), V(0.2f, 0.08f, 0.2f), 3); }
            });
            Solid(fountain, V(0, 0.8f, 0), V(3.2f, 1.6f, 3.2f));
            var fc = new GameObject("Havuz engeli (çapraz)"); fc.transform.SetParent(fountain.transform, false); fc.transform.localRotation = Rot(0, 45, 0); Solid(fc, V(0, 0.8f, 0), V(3.2f, 1.6f, 3.2f));
            PointLight("Havuz ışığı", r, V(66.5f, 0.9f, 16), "3FE0E8", 7.5f, 7); PointLight("Havuz ışığı", r, V(66.5f, 0.6f, 13.2f), "3FE0E8", 5, 5);

            // Teras
            Platform("Teras", r, R(77, 16, 83.9f, 29.9f), 0f, 0.9f, "Parke", "KumTasi", "Pirinc");
            Ramp("Teras merdiveni", r, R(74.5f, 20, 77, 25), Vector2Int.right, 0f, 0.9f, "KumTasi", true, "Pirinc");
            Rail(r, new Vector2(77, 16), new Vector2(77, 20), 0, 0.9f, 0.9f, "pirinc"); Rail(r, new Vector2(77, 25), new Vector2(77, 29.8f), 0, 0.9f, 0.9f, "pirinc");
            Rail(r, new Vector2(77, 16), new Vector2(83.8f, 16), 0, 0.9f, 0.9f, "pirinc");
            Rail(r, new Vector2(74.5f, 20), new Vector2(77, 20), 0, 0f, 0.9f, "pirinc"); Rail(r, new Vector2(74.5f, 25), new Vector2(77, 25), 0, 0f, 0.9f, "pirinc");
            Table(r, 80, 19); Table(r, 81.5f, 23); Table(r, 79.8f, 26.6f);
            Planter(r, 83, 29, 1); Planter(r, 78, 29, 0); Planter(r, 83, 17, 1);

            // Şarj istasyonu (Görev 4)
            Obj("Şarj istasyonu (alan)", r, V(78, 0, 6), 0, "SarjAlani", b =>
            {
                b.Lathe("MetalKoyu", Vector3.zero, new[] { new Vector2(3.6f, 0), new Vector2(3.5f, 0.05f), new Vector2(0, 0.055f) }, 32);
                b.Torus("IsikYesil", V(0, 0.05f, 0), 3.1f, 0.03f, null, 40, 360, 6); b.Torus("IsikYesil", V(0, 0.05f, 0), 1.2f, 0.025f, null, 28, 360, 6);
                b.Tri("IsikYesil", V(0.28f, 0.07f, 0.95f), V(-0.42f, 0.07f, -0.1f), V(0.05f, 0.07f, -0.1f), Vector3.up); b.Tri("IsikYesil", V(-0.28f, 0.07f, -0.95f), V(0.42f, 0.07f, 0.1f), V(-0.05f, 0.07f, 0.1f), Vector3.up);
            });
            for (int i = 0; i < 4; i++)
            {
                float a = (45 + i * 90) * Mathf.Deg2Rad;
                var pyl = Obj("Şarj direği", r, V(78 + Mathf.Cos(a) * 3.1f, 0, 6 + Mathf.Sin(a) * 3.1f), 180 - (45 + i * 90) + 90, "SarjDiregi", b =>
                {
                    b.Round("DroneBeyaz", V(0, 0.75f, 0), V(0.5f, 1.5f, 0.36f), 0.1f, 4); b.Box("DroneKoyu", V(0, 0.08f, 0), V(0.62f, 0.16f, 0.5f), 0.03f);
                    b.Box("IsikYesil", V(0, 0.95f, -0.185f), V(0.08f, 0.7f, 0.02f), 0.008f); b.Box("IsikYesil", V(0, 0.95f, 0.185f), V(0.08f, 0.7f, 0.02f), 0.008f); b.Sphere("IsikYesil", V(0, 1.55f, 0), Vector3.one * 0.16f, 4);
                });
                Solid(pyl, V(0, 0.75f, 0), V(0.5f, 1.5f, 0.4f));
            }
            PointLight("Şarj ışığı", r, V(78, 2, 6), "5CFF8C", 8, 10);

            foreach (var c in new[] { new Vector2(58, 2), new Vector2(58, 28), new Vector2(65, 1.7f), new Vector2(72, 1.7f), new Vector2(66, 28.4f), new Vector2(74, 28.4f), new Vector2(58, 9), new Vector2(58, 21) }) Planter(r, c.x, c.y, ((int)c.x + (int)c.y) % 2);
            Bench(r, 62, 6, 0, "DuvarTurkuaz"); Bench(r, 70, 6, 0, "DuvarTurkuaz"); Bench(r, 62.6f, 26, 0, "DuvarTurkuaz");
            foreach (float z in new[] { 5f, 12f, 18f, 25f }) Column(r, 56.75f, z, "KumTasi", "Pirinc");
            foreach (float x in new[] { 60f, 64f }) Column(r, x, 29.2f, "KumTasi", "Pirinc");
            // Danışma bankosu
            var desk = Obj("Danışma", r, V(75.2f, 0, 15), -60, "Danisma", b =>
            {
                for (int i = 0; i < 5; i++) { float a = -50 + i * 25; b.matrix = Matrix4x4.Rotate(Rot(0, a, 0)); b.Box("AhsapKoyu", V(0, 0.5f, 1.3f), V(0.62f, 1, 0.35f), 0.02f); b.Box("AcikMermer", V(0, 1.03f, 1.3f), V(0.7f, 0.07f, 0.5f), 0.02f); b.Box("Pirinc", V(0, 0.72f, 1.49f), V(0.6f, 0.04f, 0.02f), 0.005f); }
                b.matrix = Matrix4x4.identity; b.Round("Siyah", V(-0.3f, 1.3f, 1.2f), V(0.5f, 0.34f, 0.05f), 0.02f, 2); b.Box("Ekran", V(-0.3f, 1.3f, 1.17f), V(0.44f, 0.28f, 0.01f), 0.003f);
            });
            Solid(desk, V(0, 0.55f, 1.1f), V(2.6f, 1.1f, 0.9f));

            Sconce(r, V(62, 1.8f, 29.7f), 180, "FFE0B0", 9); Sconce(r, V(74, 1.8f, 29.7f), 180, "FFE0B0", 9); Sconce(r, V(80.5f, 2.1f, 29.7f), 180, "FFE0B0", 9);
            Sconce(r, V(56.3f, 1.8f, 8), 90, "FFE0B0", 9); Sconce(r, V(56.3f, 1.8f, 22.5f), 90, "FFE0B0", 9); Sconce(r, V(83.7f, 1.8f, 11.5f), 270, "FFE0B0", 9);
            PointLight("Atrium dolgu", r, V(66.5f, 4, 22.5f), "FFE6C4", 11, 11); PointLight("Atrium dolgu", r, V(66.5f, 4, 7), "FFE6C4", 11, 11);
            Obj("Tavan hüzmesi", r, Vector3.zero, 0, null, b => b.Beam("Huzme", V(64, 11, 21), V(66.5f, -0.8f, 15.5f), 1.6f, 4f), false);
            FloorLabel(r, "ATRIUM", V(70, 0, 26.6f), 1.2f); FloorLabel(r, "ŞARJ", V(78, 0.0f, 10.4f), 0.8f);
        }

        static void Planter(Transform p, float x, float z, int type)
        {
            var go = Obj("Saksı", p, OnGround(x, z), x * 37 + z * 11, "Saksi" + type, b =>
            {
                b.Lathe(type == 0 ? "Terakota" : "KumTasiKoyu", Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.42f, 0), new Vector2(0.56f, 0.55f), new Vector2(0.62f, 0.6f), new Vector2(0.62f, 0.7f), new Vector2(0.5f, 0.7f), new Vector2(0.48f, 0.6f), new Vector2(0, 0.6f) }, 16);
                b.Lathe("Toprak", V(0, 0.61f, 0), new[] { new Vector2(0.5f, 0), new Vector2(0, 0.03f) }, 14);
                if (type == 0)
                    for (int i = 0; i < 5; i++) { float a = i * 1.26f; b.Rock(i % 2 == 0 ? "Yaprak" : "YaprakAcik", V(Mathf.Cos(a) * 0.26f, 0.95f + (i % 3) * 0.16f, Mathf.Sin(a) * 0.26f), V(0.72f, 0.66f, 0.72f), i + 30, 0.25f); }
                else
                {
                    Vector3 q = V(0, 0.6f, 0);
                    for (int i = 0; i < 5; i++) { Vector3 n = q + V(0.05f, 0.3f, 0.01f); b.Cyl("AhsapKoyu", q, n, 0.1f - i * 0.008f, 0.085f - i * 0.008f, 8); q = n; }
                    for (int i = 0; i < 8; i++)
                    {
                        Quaternion rot = Rot(0, i * 45 + 10, 0); Vector3 a = q;
                        for (int k = 1; k <= 4; k++)
                        {
                            float t = k / 4f; Vector3 c = q + rot * V(0, 0.32f * Mathf.Sin(t * 2.4f) - t * t * 0.35f, t * 1.05f);
                            Vector3 side = rot * V(1, 0, 0); float w0 = 0.15f * Mathf.Sin((k - 1) / 4f * 2.6f + 0.35f), w1 = k == 4 ? 0.01f : 0.15f * Mathf.Sin(t * 2.6f + 0.35f);
                            string m = i % 2 == 0 ? "Yaprak" : "YaprakAcik";
                            b.Quad(m, a - side * w0, a + side * w0, c + side * w1, c - side * w1, Vector3.up); b.Quad(m, a - side * w0, a + side * w0, c + side * w1, c - side * w1, Vector3.down);
                            a = c;
                        }
                    }
                }
            });
            Solid(go, V(0, 0.6f, 0), V(1, 1.2f, 1));
        }

        static void Table(Transform p, float x, float z)
        {
            var go = Obj("Kafe masası", p, OnGround(x, z), x * 30, "Masa", b =>
            {
                b.Lathe("AcikMermer", V(0, 0.72f, 0), new[] { new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(0.52f, 0.02f), new Vector2(0.5f, 0.05f), new Vector2(0, 0.05f) }, 20); b.Cyl("Pirinc", V(0, 0.03f, 0), V(0, 0.72f, 0), 0.04f); b.Cyl("Pirinc", V(0, 0, 0), V(0, 0.04f, 0), 0.28f, 0.22f, 16);
                b.Lathe("IsikSicak", V(0, 0.77f, 0), new[] { new Vector2(0, 0), new Vector2(0.05f, 0), new Vector2(0.04f, 0.1f), new Vector2(0, 0.12f) }, 10);
                for (int i = 0; i < 3; i++) { b.matrix = Matrix4x4.Rotate(Rot(0, i * 120, 0)); b.Round("DuvarTurkuaz", V(0, 0.45f, 0.82f), V(0.4f, 0.08f, 0.4f), 0.04f, 2); b.Round("DuvarTurkuaz", V(0, 0.72f, 1.02f), V(0.4f, 0.4f, 0.05f), 0.02f, 2, Rot(8, 0, 0)); for (int s = -1; s <= 1; s += 2) for (int d = -1; d <= 1; d += 2) b.Cyl("Pirinc", V(s * 0.17f, 0, 0.82f + d * 0.17f), V(s * 0.15f, 0.42f, 0.82f + d * 0.15f), 0.015f, 0.015f, 6); }
                b.matrix = Matrix4x4.identity;
            });
            Solid(go, V(0, 0.5f, 0), V(1.7f, 1, 1.7f));
        }

        // =====================================================================
        //  5 · ELMAS KANADI: üç salon, her birinde basamaklı kürsüde bir elmas
        // =====================================================================
        static void BuildRegion5(Transform r)
        {
            WZ(r, 18, 0, 22, ElmasD, ElmasD); WZ(r, 37, 0, 22, ElmasD, ElmasD);
            string[] names = { "KASA ODASI", "LAZERLİ SALON", "ÇATI CAMI" };
            float[] xs = { 9f, 27.5f, 46.5f };
            string[] hex = { "7FE9FF", "FF6FA0", "B08BFF" };
            for (int i = 0; i < 3; i++)
            {
                float x = xs[i];
                Stepped("Elmas kürsüsü", r, R(x - 4, 6, x + 4, 14), 2f, 0f, 0.8f, "KoyuMermer", "Altin", "AcikMermer");
                var ped = Obj("Kaide", r, V(x, 0.8f, 10), 0, "ElmasKaidesi", b =>
                {
                    b.Lathe("KoyuMermer", Vector3.zero, new[] { new Vector2(0.62f, 0), new Vector2(0.62f, 0.12f), new Vector2(0.42f, 0.2f), new Vector2(0.36f, 0.75f), new Vector2(0.5f, 0.9f), new Vector2(0.52f, 1), new Vector2(0, 1) }, 8);
                    b.Torus("Altin", V(0, 0.15f, 0), 0.57f, 0.035f); b.Torus("Altin", V(0, 0.95f, 0), 0.5f, 0.03f); b.Sphere("Kadife", V(0, 1, 0), V(0.7f, 0.2f, 0.7f), 5);
                });
                Solid(ped, V(0, 0.5f, 0), V(1.1f, 1, 1.1f));
                var gem = Obj("Elmas", r, V(x, 2.18f, 10), 0, "Elmas" + (i + 1), b =>
                    b.Lathe("Elmas" + (i + 1), V(0, -0.24f, 0), new[] { new Vector2(0, 0), new Vector2(0.42f, 0.46f), new Vector2(0.42f, 0.50f), new Vector2(0.27f, 0.68f), new Vector2(0, 0.68f) }, 8), false);
                gem.AddComponent<DonenObje>();
                Spot("Elmas spotu", r, V(x, 7.5f, 8.2f), V(x, 1.6f, 10), hex[i], 10, 45, 40, true);
                PointLight("Elmas parıltısı", r, V(x, 2.7f, 10), hex[i], 7.5f, 7);
                Obj("Elmas hüzmesi", r, Vector3.zero, 0, null, b => b.Beam("Huzme", V(x, 8, 10), V(x, 0.8f, 10), 0.35f, 1.5f), false);
                for (int a = -1; a <= 1; a += 2) for (int c = -1; c <= 1; c += 2) RopePost(r, V(x + a * 1.55f, 0.8f, 10 + c * 1.55f));
                Carpet(r, R(x - 1.2f, 14.1f, x + 1.2f, 24.5f), 0f, "HaliMor");
                FloorLabel(r, names[i], V(x, 0, 4.4f), 0.85f);
            }
            Carpet(r, R(1, 24.6f, 55.6f, 27.4f), 0f, "HaliMor");

            // Kasa odası: altın külçeler, çelik kasalar
            GoldPallet(r, 3, 6); GoldPallet(r, 15, 6); GoldPallet(r, 3, 14.5f); GoldPallet(r, 15, 14.5f);
            for (int i = 0; i < 3; i++) { if (i != 1) Safe(r, V(1, 0, 7 + i * 3f), 90); Safe(r, V(17, 0, 9 + i * 1.5f), 270); }
            Obj("Kasa kapısı", r, V(0.38f, 0, 10), 90, "KasaKapisi", b =>
            {
                Quaternion f = Rot(90, 0, 0); b.Lathe("Metal", V(0, 1.35f, 0), new[] { new Vector2(1.3f, 0), new Vector2(1.3f, 0.12f), new Vector2(1.1f, 0.2f), new Vector2(0, 0.2f) }, 32, false, f); b.Torus("Altin", V(0, 1.35f, 0.14f), 1.15f, 0.05f, f, 36);
                for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; b.Sphere("Altin", V(Mathf.Cos(a) * 0.95f, 1.35f + Mathf.Sin(a) * 0.95f, 0.2f), Vector3.one * 0.11f, 3); }
                b.Torus("MetalKoyu", V(0, 1.35f, 0.36f), 0.42f, 0.04f, f, 24); for (int i = 0; i < 3; i++) b.Cyl("MetalKoyu", V(Mathf.Cos(i * Mathf.PI / 3) * -0.55f, 1.35f - Mathf.Sin(i * Mathf.PI / 3) * 0.55f, 0.36f), V(Mathf.Cos(i * Mathf.PI / 3) * 0.55f, 1.35f + Mathf.Sin(i * Mathf.PI / 3) * 0.55f, 0.36f), 0.03f);
            });

            // Lazerler: şimdilik yalnızca görsel (Görev 5'te davranış eklenecek)
            for (int k = 0; k < 3; k++)
            {
                float z = 4.6f + k * 5.4f;
                foreach (float x in new[] { 19.4f, 35.6f })
                    Solid(Obj("Lazer direği", r, V(x, 0, z), 0, "LazerDiregi", b => { b.Box("DroneKoyu", V(0, 0.06f, 0), V(0.5f, 0.12f, 0.5f), 0.03f); b.Round("DroneBeyaz", V(0, 1, 0), V(0.26f, 2, 0.26f), 0.08f, 3); for (int i = 0; i < 3; i++) b.Torus("Plastik", V(0, 0.55f + i * 0.55f, 0), 0.14f, 0.025f, null, 14); }), V(0, 1, 0), V(0.4f, 2, 0.4f));
                Obj("Lazer ışınları (görsel)", r, V(27.5f, 0, z), 0, "Lazer" + (k == 1), b =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 0.55f + i * 0.55f;
                        if (k == 1) { b.Cyl("Lazer", V(-7.9f, y, 0), V(-4.2f, y, 0), 0.018f, 0.018f, 6); b.Cyl("Lazer", V(4.2f, y, 0), V(7.9f, y, 0), 0.018f, 0.018f, 6); }
                        else b.Cyl("Lazer", V(-7.9f, y, 0), V(7.9f, 2.2f - y, 0), 0.018f, 0.018f, 6);
                    }
                }, false);
            }
            PointLight("Lazer parıltısı", r, V(22, 1.2f, 6), "FF2A2A", 6, 6); PointLight("Lazer parıltısı", r, V(33, 1.2f, 14), "FF2A2A", 6, 6);

            // Çatı camı altı: yerde renkli cam yansıması ve ay hüzmesi
            Obj("Vitray yansıması", r, V(46.5f, 0.004f, 10), 0, null, b =>
            {
                string[] c = { "IsikMor", "IsikTurkuaz", "IsikSoguk" };
                for (int i = 0; i < 12; i++) { float a0 = i * 30 * Mathf.Deg2Rad, a1 = (i * 30 + 22) * Mathf.Deg2Rad; Vector3 P(float a, float q) => V(Mathf.Cos(a) * q, 0.01f, Mathf.Sin(a) * q); b.Quad(c[i % 3], P(a0, 6.1f), P(a1, 6.1f), P(a1, 6.8f), P(a0, 6.8f), Vector3.up); }
            });
            Obj("Ay hüzmesi", r, Vector3.zero, 0, null, b => b.Beam("Huzme", V(50, 11, 14), V(46.5f, 0, 10), 2.2f, 5.5f), false);
            Spot("Ay ışığı", r, V(50, 10, 15), V(46.5f, 0, 10), "BFD0FF", 17, 90, 60);

            foreach (float x in new[] { 18f, 37f }) Column(r, x, 22.6f, "KoyuMermer", "Altin");
            foreach (float x in new[] { 2f, 22f, 33f, 41.5f, 52f }) Column(r, x, 29.2f, "KoyuMermer", "Altin");
            Bench(r, 13.4f, 23, 0, "HaliMor"); Bench(r, 23, 23, 0, "HaliMor"); Bench(r, 32, 23, 0, "HaliMor"); Bench(r, 42, 23, 0, "HaliMor");
            Painting(r, V(27.5f, 1.55f, 29.74f), 180, 2.4f, 1.2f, 1); Painting(r, V(37, 1.55f, 29.74f), 180, 1.8f, 1.1f, 2); Painting(r, V(46.7f, 1.55f, 29.74f), 180, 2.4f, 1.2f, 5);
            foreach (float x in new[] { 4.2f, 23.8f, 31.2f, 43.2f, 50.3f }) Sconce(r, V(x, 1.8f, 29.7f), 180, "FFC98A", 8);
            foreach (float x in new[] { 9f, 27.5f, 46.5f }) PointLight("Koridor dolgu", r, V(x, 3.4f, 20), "FFD2A6", 11, 13);
            FloorLabel(r, "ELMAS KANADI", V(27.5f, 0.02f, 26), 1.2f);
        }

        static void RopePost(Transform p, Vector3 pos) => Obj("Kordon direği", p, pos, 0, "KordonDiregi", b =>
        { b.Cyl("Altin", Vector3.zero, V(0, 0.04f, 0), 0.15f, 0.12f, 14); b.Cyl("Altin", V(0, 0.04f, 0), V(0, 0.8f, 0), 0.025f); b.Sphere("Altin", V(0, 0.83f, 0), Vector3.one * 0.1f, 3); });

        static void GoldPallet(Transform p, float x, float z)
        {
            var go = Obj("Altın külçeler", p, V(x, 0, z), x * 7, "Kulceler", b =>
            {
                b.Box("AhsapKoyu", V(0, 0.07f, 0), V(1.4f, 0.14f, 1.1f), 0.02f);
                for (int y = 0; y < 4; y++) for (int i = 0; i < 4 - y; i++) for (int k = 0; k < 2; k++) b.Box("Altin", V((i - (3 - y) / 2f) * 0.32f, 0.22f + y * 0.15f, (k - 0.5f) * 0.48f), V(0.28f, 0.13f, 0.44f), 0.03f);
            });
            Solid(go, V(0, 0.4f, 0), V(1.4f, 0.8f, 1.1f));
        }

        static void Safe(Transform p, Vector3 pos, float yaw)
        {
            var go = Obj("Çelik kasa", p, pos, yaw, "CelikKasa", b =>
            {
                b.Round("Metal", V(0, 0.75f, 0), V(1.3f, 1.5f, 1), 0.06f, 2); b.Round("MetalKoyu", V(0, 0.75f, 0.48f), V(1.1f, 1.3f, 0.1f), 0.04f, 2);
                b.Torus("Altin", V(0.1f, 0.8f, 0.58f), 0.16f, 0.025f, Rot(90, 0, 0), 18); b.Box("Altin", V(0.1f, 0.8f, 0.57f), V(0.3f, 0.03f, 0.03f), 0.01f); b.Box("IsikYesil", V(-0.3f, 1.15f, 0.54f), V(0.12f, 0.05f, 0.02f), 0.005f);
            });
            Solid(go, V(0, 0.75f, 0), V(1.3f, 1.5f, 1));
        }

        // =====================================================================
        //  Kapılar
        // =====================================================================
        /// <summary>center: kapının zemindeki orta noktası. alongX: kapı x ekseni boyunca mı uzanıyor.</summary>
        static Door MakeDoor(string name, Transform parent, Vector3 center, float width, bool alongX, bool locked, bool open, bool playerToggle, string style)
        {
            Vector3 size = alongX ? V(width, WallHeight, WallThickness) : V(WallThickness, WallHeight, width);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = center + Vector3.up * (WallHeight / 2);
            root.layer = layerEngel;
            var col = root.AddComponent<BoxCollider>();
            col.size = size;
            col.enabled = !open;

            var panel = new GameObject("Panel");
            panel.transform.SetParent(root.transform, false);
            panel.transform.localRotation = Rot(0, alongX ? 0 : 90, 0);
            Attach(panel, "KapiPanel" + style + width, b =>
            {
                string body = style == "metal" ? "Metal" : "AhsapKoyu", trim = style == "metal" ? "PlastikSari" : "Pirinc";
                for (int s = -1; s <= 1; s += 2)
                {
                    float w = width / 2 - 0.03f, x = s * width / 4;
                    b.Box(body, V(x, 0, 0), V(w, WallHeight - 0.1f, 0.2f), 0.02f);
                    for (int f = -1; f <= 1; f += 2)
                    {
                        for (int k = -1; k <= 1; k += 2) b.Box(style == "metal" ? "MetalKoyu" : "Ahsap", V(x, k * 0.56f, f * 0.1f), V(w - 0.4f, 0.9f, 0.05f), 0.03f);
                        b.Box(trim, V(x, -1.12f, f * 0.105f), V(w - 0.1f, 0.12f, 0.03f), 0.01f); b.Cyl(trim, V(s * 0.18f, -0.25f, f * 0.17f), V(s * 0.18f, 0.25f, f * 0.17f), 0.03f);
                    }
                    b.Box(trim, V(x, WallHeight / 2 - 0.06f, 0), V(w, 0.06f, 0.22f), 0.015f);
                }
            });

            // Çerçeve + durum lambaları (kapı inip kalksa da yerinde durur)
            var frame = Obj(name + " çerçevesi", parent, center, alongX ? 0 : 90, "KapiCerceve" + style + width, b =>
            {
                string m = style == "metal" ? "MetalKoyu" : "AcikMermer";
                for (int s = -1; s <= 1; s += 2) { b.Box(m, V(s * (width / 2 + 0.12f), WallHeight / 2 + 0.08f, 0), V(0.34f, WallHeight + 0.16f, 0.62f), 0.04f); b.Box(style == "metal" ? "PlastikSari" : "Pirinc", V(s * (width / 2 + 0.12f), WallHeight + 0.2f, 0), V(0.42f, 0.1f, 0.7f), 0.03f); }
                b.Box("Pirinc", V(0, 0.012f, 0), V(width, 0.024f, 0.5f), 0.006f);
            });
            var lamps = Obj(name + " lambaları", parent, center, alongX ? 0 : 90, "KapiLamba" + width, b =>
            { for (int s = -1; s <= 1; s += 2) { b.Sphere("DurumIsigi", V(s * (width / 2 + 0.12f), WallHeight + 0.33f, 0), Vector3.one * 0.22f, 4); for (int f = -1; f <= 1; f += 2) b.Box("DurumIsigi", V(s * (width / 2 + 0.12f), 1.4f, f * 0.315f), V(0.08f, 0.7f, 0.02f), 0.008f); } }, false);

            var door = root.AddComponent<Door>();
            door.doorName = name; door.isOpen = open; door.locked = locked; door.playerCanToggle = playerToggle;
            door.blocker = col; door.panel = panel.transform;
            var glow = lamps.AddComponent<KapiIsigi>();
            glow.door = door; glow.lamps = new Renderer[] { lamps.GetComponent<Renderer>() };
            return door;
        }
    }
}
