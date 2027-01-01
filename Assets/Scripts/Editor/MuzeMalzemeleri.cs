using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bekci.EditorTools
{
    /// <summary>
    /// Müzenin renk paleti, dokuları ve malzemeleri (Assets/Art/Malzemeler, Assets/Art/Dokular). Hepsi kodla üretilir.
    /// Üslup: kapanış saatinden sonra müze. Yumuşak kenarlı low-poly parçalar, soğuk ay ışığı, sıcak lamba adacıkları.
    /// Oda renkleri: bodrum pas + beton, galeri krem mermer + bordo, doğa yosun + toprak, atrium kum taşı + turkuaz,
    /// elmas kanadı gece moru + altın. Vurgu rengi pirinç (#E2B04A) bütün odalarda ortak.
    /// </summary>
    public static class MuzeMalzemeleri
    {
        const string MatFolder = "Assets/Art/Malzemeler";
        const string TexFolder = "Assets/Art/Dokular";
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static Material Get(string name)
        {
            if (mats.TryGetValue(name, out Material m) && m != null) return m;
            // Sahne baştan kurulmadan ekleme yapılıyorsa CreateAll çalışmamıştır: kayıtlı malzemeyi yükle
            m = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/{name}.mat");
            return m != null ? mats[name] = m : throw new Exception($"Malzeme tanımlı değil: {name}");
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out Color c); return c; }

        public static void CreateAll()
        {
            Directory.CreateDirectory(MatFolder);
            Directory.CreateDirectory(TexFolder);
            mats.Clear();

            // ---- Dokular ----
            Texture2D beton = Tex("Beton", 512, (u, v) => Shade(Hex("6E6C68"), Fbm(u, v, 5, 5) * 0.34f - Line(u, v, 2, 2, 0.006f) * 0.22f));
            Texture2D tugla = Tex("Tugla", 512, (u, v) => Brick(u, v, Hex("7A4636"), Hex("4A413C"), 4, 10));
            Texture2D dama = Tex("DamaMermer", 1024, (u, v) =>
            {
                bool dark = (Mathf.FloorToInt(u * 2f) + Mathf.FloorToInt(v * 2f)) % 2 == 0;
                Color c = dark ? Hex("5B4A4A") : Hex("D8CDB8");
                c = Color.Lerp(c, dark ? Hex("8C7770") : Hex("A99B86"), Vein(u, v, 3) * 0.55f);
                return Shade(c, -Line(u, v, 2, 2, 0.004f) * 0.35f);
            });
            Texture2D acik = Tex("AcikMermer", 512, (u, v) => Color.Lerp(Hex("E6DFD0"), Hex("B3A892"), Vein(u, v, 2) * 0.5f));
            Texture2D koyu = Tex("KoyuMermer", 1024, (u, v) =>
            {
                Color c = Color.Lerp(Hex("3A3640"), Hex("57505C"), Fbm(u, v, 4, 4));
                c = Color.Lerp(c, Hex("C9A15A"), Mathf.Pow(Vein(u, v, 2), 4f) * 0.32f);
                return Shade(c, -Line(u, v, 2, 2, 0.003f) * 0.5f);
            });
            Texture2D tas = Tex("KumTasi", 1024, (u, v) =>
            {
                float row = Mathf.Floor(v * 4f), uu = u + (row % 2) * 0.125f;
                float id = Hash(Mathf.FloorToInt(uu * 4f) % 4, (int)row, 7);
                Color c = Color.Lerp(Hex("B9AA8D"), Hex("D3C6A9"), id);
                c = Shade(c, (Fbm(u, v, 8, 4) - 0.5f) * 0.18f);
                float gap = Mathf.Max(Edge(uu * 4f, 0.018f), Edge(v * 4f, 0.018f));
                return Color.Lerp(c, Hex("7C7460"), gap);
            });
            Texture2D parke = Tex("Parke", 512, (u, v) => Planks(u, v, Hex("8A5C36"), Hex("5E3B22"), 6));
            Texture2D cim = Tex("Cim", 512, (u, v) => Color.Lerp(Hex("3E5A30"), Hex("6F8C46"), Fbm(u, v, 10, 4)));
            Texture2D toprak = Tex("Toprak", 512, (u, v) => Color.Lerp(Hex("6B5236"), Hex("9A7B52"), Fbm(u, v, 8, 5)));
            Texture2D kagit = Tex("DuvarKagidi", 512, (u, v) =>
            {
                float s = Mathf.Repeat(u * 4f, 1f);
                float d = Mathf.Abs(Mathf.Repeat(v * 4f + Mathf.Floor(u * 4f) * 0.5f, 1f) - 0.5f) + Mathf.Abs(s - 0.5f);
                Color c = Hex("6B2430");
                if (d < 0.26f && d > 0.17f || d < 0.08f) c = Hex("8E3B40");
                return Shade(c, (Fbm(u, v, 16, 2) - 0.5f) * 0.1f);
            });
            Texture2D hali = Tex("Hali", 256, (u, v) => Shade(Color.white, (Hash((int)(u * 128), (int)(v * 128), 3) - 0.5f) * 0.2f - 0.08f));

            // ---- Yapı ----
            Lit("Beton", Color.white, 0.18f, 0, beton, 3f);
            Lit("BetonKoyu", Hex("8B8782"), 0.2f, 0, beton, 3f);
            Lit("BetonIslak", Hex("6C7884"), 0.5f, 0, beton, 3f);
            Lit("Tugla", Color.white, 0.12f, 0, tugla, 2f);
            Lit("DamaMermer", new Color(0.86f, 0.84f, 0.82f), 0.5f, 0, dama, 4f);
            Lit("AcikMermer", new Color(0.86f, 0.85f, 0.83f), 0.45f, 0, acik, 3f);
            Lit("Heykel", Hex("EFE9DC"), 0.38f, 0, acik, 2.5f);
            Lit("KoyuMermer", Color.white, 0.5f, 0, koyu, 4f);
            Lit("KumTasi", Color.white, 0.3f, 0, tas, 4f);
            Lit("KumTasiKoyu", Hex("B7AB98"), 0.3f, 0, tas, 4f);
            Lit("Parke", Color.white, 0.4f, 0, parke, 1.6f);
            Lit("Cim", Color.white, 0.05f, 0, cim, 4f);
            Lit("CimAcik", Hex("D8E8A8"), 0.05f, 0, cim, 4f);
            Lit("Toprak", Color.white, 0.05f, 0, toprak, 3f);
            Lit("DuvarKagidi", Color.white, 0.15f, 0, kagit, 2f);
            Lit("DuvarYosun", Hex("56684F"), 0.15f, 0, beton, 3f);
            Lit("DuvarTurkuaz", Hex("3F7F86"), 0.2f, 0, null, 1f);
            Lit("DuvarGece", Hex("54405A"), 0.3f, 0, null, 1f);
            Lit("DuvarUst", Hex("26222B"), 0.3f);
            Lit("Hali", Hex("A3283A"), 0.05f, 0, hali, 1f);
            Lit("HaliMor", Hex("74283F"), 0.05f, 0, hali, 1f);

            // ---- Objeler ----
            Lit("Ahsap", Hex("B98A5C"), 0.3f, 0, parke, 1f);
            Lit("AhsapKoyu", Hex("5C3D29"), 0.4f);
            Lit("Pirinc", Hex("E2B04A"), 0.72f, 0.75f);
            Lit("Altin", Hex("FFC94D"), 0.85f, 0.85f);
            Lit("Metal", Hex("7F8790"), 0.55f, 0.6f);
            Lit("MetalKoyu", Hex("33383F"), 0.5f, 0.5f);
            Lit("Pas", Hex("A5562B"), 0.3f, 0.25f);
            Lit("BoruYesil", Hex("4E7362"), 0.5f, 0.2f);
            Lit("Plastik", Hex("D9472F"), 0.55f);
            Lit("PlastikSari", Hex("E9B12C"), 0.5f);
            Lit("Yaprak", Hex("4F8A3C"), 0.12f);
            Lit("YaprakKoyu", Hex("2F6238"), 0.12f);
            Lit("YaprakAcik", Hex("8DB548"), 0.12f);
            Lit("Kaya", Hex("807C74"), 0.15f);
            Lit("Kemik", Hex("E8DBBB"), 0.3f);
            Lit("Mantar", Hex("C8503A"), 0.35f);
            Lit("Terakota", Hex("B9643F"), 0.2f);
            Lit("Kadife", Hex("4B1424"), 0.08f);
            Transparent("Cam", new Color(0.65f, 0.85f, 0.95f, 0.16f), 0.95f);
            Transparent("Su", new Color(0.10f, 0.32f, 0.42f, 0.72f), 0.7f);
            Transparent("SuTemiz", new Color(0.12f, 0.55f, 0.62f, 0.62f), 0.96f);

            // ---- Karakterler ----
            Lit("Ten", Hex("E3A57E"), 0.3f);
            Lit("Sac", Hex("3A2418"), 0.25f);
            Lit("SacKir", Hex("B9B4AA"), 0.25f);
            Lit("Uniforma", Hex("2B4A8C"), 0.22f);
            Lit("UniformaKoyu", Hex("1B2B52"), 0.22f);
            Lit("UniformaYesil", Hex("3F7A54"), 0.22f);
            Lit("UniformaYesilKoyu", Hex("27473A"), 0.22f);
            Lit("Gomlek", Hex("DCE4EE"), 0.2f);
            Lit("Siyah", Hex("17171C"), 0.45f);
            Lit("Beyaz", Hex("F2F0EA"), 0.4f);
            Lit("DroneBeyaz", Hex("E4E8EC"), 0.68f, 0.1f);
            Lit("DroneKoyu", Hex("262B33"), 0.6f, 0.35f);

            // ---- Işıklı ----
            Glow("IsikSicak", Hex("FFD08A"), 3.2f);
            Glow("IsikSari", Hex("FFB84A"), 3.2f);
            Glow("IsikSoguk", Hex("9FD8FF"), 3f);
            Glow("IsikTurkuaz", Hex("35E8D8"), 2.6f);
            Glow("IsikYesil", Hex("4BFF7A"), 2.2f);
            Glow("IsikMor", Hex("A26BFF"), 2.6f);
            Glow("DurumIsigi", Hex("3FA9FF"), 3f);
            Glow("Ekran", Hex("2FB8C8"), 1.6f);
            Glow("Elmas1", Hex("7FE9FF"), 1.5f, 0.95f);
            Glow("Elmas2", Hex("FF6FA0"), 1.5f, 0.95f);
            Glow("Elmas3", Hex("B08BFF"), 1.5f, 0.95f);

            Shader isima = Shader.Find("Bekci/Isima");
            Additive(isima, "Lazer", new Color(1.5f, 0.02f, 0.03f), 0f);
            Additive(isima, "Huzme", Hex("BFD4FF") * 0.12f, 1f);
            Additive(isima, "HuzmeSicak", Hex("FFD9A0") * 0.10f, 1f);
            var yazi = Make("ZeminYazisi", Shader.Find("Bekci/ZeminYazisi"));
            yazi.SetColor("_BaseColor", Hex("FFE2A6"));
            AssetDatabase.SaveAssets();
        }

        // ---------- Malzeme ----------
        static Material Make(string name, Shader shader)
        {
            if (shader == null) throw new Exception($"Shader bulunamadı ({name})");
            string path = $"{MatFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            mats[name] = m;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Lit(string name, Color color, float smooth, float metallic = 0f, Texture2D tex = null, float metersPerTile = 1f)
        {
            var m = Make(name, Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metallic);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", Vector2.one / metersPerTile);
            return m;
        }

        static void Glow(string name, Color color, float strength, float smooth = 0.4f)
        {
            var m = Lit(name, color * 0.6f, smooth);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", color.linear * strength);
        }

        static void Transparent(string name, Color color, float smooth)
        {
            var m = Lit(name, color, smooth);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetShaderPassEnabled("DepthOnly", false);
            m.renderQueue = 3000;
        }

        static void Additive(Shader s, string name, Color color, float fade)
        {
            var m = Make(name, s);
            color.a = 1f;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Fade", fade);
        }

        // ---------- Doku ----------
        static Texture2D Tex(string name, int size, Func<float, float, Color> f)
        {
            string path = $"{TexFolder}/{name}.png";
            if (!File.Exists(path))
            {
                var t = new Texture2D(size, size, TextureFormat.RGB24, false);
                var px = new Color[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = f((x + 0.5f) / size, (y + 0.5f) / size);
                t.SetPixels(px);
                File.WriteAllBytes(path, t.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.anisoLevel = 8;
                imp.maxTextureSize = 1024;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Rengi d oranında aç / koyult.</summary>
        static Color Shade(Color c, float d) => new Color(Mathf.Clamp01(c.r + d * c.r), Mathf.Clamp01(c.g + d * c.g), Mathf.Clamp01(c.b + d * c.b));

        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Kenarları birleşen (döşenebilir) değer gürültüsü.</summary>
        static float Noise(float u, float v, int freq, int s)
        {
            float x = Mathf.Repeat(u, 1f) * freq, y = Mathf.Repeat(v, 1f) * freq;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = Mathf.SmoothStep(0, 1, x - xi), fy = Mathf.SmoothStep(0, 1, y - yi);
            float a = Hash(xi % freq, yi % freq, s), b = Hash((xi + 1) % freq, yi % freq, s);
            float c = Hash(xi % freq, (yi + 1) % freq, s), d = Hash((xi + 1) % freq, (yi + 1) % freq, s);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>Üst üste binen gürültü katmanları (0-1).</summary>
        static float Fbm(float u, float v, int freq, int octaves)
        {
            float sum = 0, amp = 0.5f, norm = 0;
            for (int i = 0; i < octaves; i++) { sum += Noise(u, v, freq << i, i) * amp; norm += amp; amp *= 0.5f; }
            return sum / norm;
        }

        /// <summary>Mermer damarı.</summary>
        static float Vein(float u, float v, int freq)
        {
            float n = Fbm(u + Fbm(u, v, 4, 3) * 0.25f, v, freq, 5);
            return Mathf.Pow(1f - Mathf.Abs(n - 0.5f) * 2f, 9f);
        }

        /// <summary>Izgara çizgisine w kadar yakınsa 1.</summary>
        static float Edge(float x, float w) { float f = Mathf.Repeat(x, 1f); return f < w || f > 1f - w ? 1f : 0f; }
        static float Line(float u, float v, int nx, int ny, float w) => Mathf.Max(Edge(u * nx, w * nx), Edge(v * ny, w * ny));

        static Color Brick(float u, float v, Color brick, Color mortar, int nx, int ny)
        {
            int row = Mathf.FloorToInt(v * ny);
            float x = u * nx + (row % 2) * 0.5f;
            if (Edge(x, 0.03f) > 0f || Edge(v * ny, 0.07f) > 0f) return Shade(mortar, (Fbm(u, v, 16, 2) - 0.5f) * 0.3f);
            float id = Hash(Mathf.FloorToInt(x) % nx, row, 5);
            return Shade(brick, (id - 0.5f) * 0.45f + (Fbm(u, v, 16, 3) - 0.5f) * 0.3f);
        }

        static Color Planks(float u, float v, Color a, Color b, int n)
        {
            int row = Mathf.FloorToInt(v * n);
            float shift = Hash(row, 1, 9);
            float grain = Noise(u * 1f, v, 4, 2) * 0.4f + Hash(0, Mathf.FloorToInt(v * 170f), 4) * 0.35f;
            Color c = Color.Lerp(a, b, grain + Hash(row, 0, 6) * 0.25f);
            float gap = Mathf.Max(Edge(v * n, 0.03f), Edge(u * 2f + shift, 0.004f));
            return Color.Lerp(c, b * 0.45f, gap);
        }
    }
}
