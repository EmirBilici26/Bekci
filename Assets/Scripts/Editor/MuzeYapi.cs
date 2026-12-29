using System;
using System.Collections.Generic;
using System.Linq;
using Bekci.Oyun;
using UnityEditor;
using UnityEngine;

namespace Bekci.EditorTools
{
    /// <summary>
    /// Sahne kurucunun yapı taşları: duvar, zemin, platform, basamak, korkuluk, ışık, yazı.
    /// Yürünen yüzeylerin colliderları "Yer" katmanındadır (basamakların altı düz rampadır, takılma olmaz).
    /// Engeller "Engel" katmanındadır.
    /// </summary>
    public static partial class MuzeSahneKurucu
    {
        const string ModelPath = "Assets/Art/MuzeModelleri.asset";

        class CachedModel { public Mesh mesh; public Material[] materials; }
        static readonly Dictionary<string, CachedModel> models = new Dictionary<string, CachedModel>();
        static Mesh container;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Quaternion Rot(float x, float y, float z) => Quaternion.Euler(x, y, z);

        static void ResetModels()
        {
            models.Clear();
            savedMeshes = null;
            AssetDatabase.DeleteAsset(ModelPath);
            container = new Mesh { name = "MuzeModelleri" };
            AssetDatabase.CreateAsset(container, ModelPath);
        }

        /// <summary>Sahneyi baştan kurmadan ekleme yapmak için var olan model dosyasını kullan.</summary>
        static void UseSavedModels()
        {
            models.Clear();
            container = AssetDatabase.LoadAssetAtPath<Mesh>(ModelPath);
            if (container == null) ResetModels();
            savedMeshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>()
                .GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First());
        }

        static Dictionary<string, Mesh> savedMeshes;
        static Mesh LoadSavedMesh(string key) => savedMeshes != null && savedMeshes.TryGetValue(key, out Mesh m) ? m : null;

        /// <summary>Modeli objeye takar. Aynı anahtar ikinci kez istenirse aynı mesh paylaşılır.</summary>
        public static void Attach(GameObject go, string key, Action<MeshYapici> build)
        {
            if (!models.TryGetValue(key, out CachedModel m))
            {
                var b = new MeshYapici { uvOrigin = go.transform.position };
                build(b);
                m = new CachedModel { mesh = b.Build(key), materials = b.Materials.Select(MuzeMalzemeleri.Get).ToArray() };
                // Var olan sahneye ekleme yapılırken (Görev 3-4) aynı adlı mesh dosyada varsa onu kullan
                Mesh saved = LoadSavedMesh(key);
                if (saved != null) { UnityEngine.Object.DestroyImmediate(m.mesh); m.mesh = saved; }
                else AssetDatabase.AddObjectToAsset(m.mesh, container);
                models[key] = m;
            }
            go.AddComponent<MeshFilter>().sharedMesh = m.mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = m.materials;
        }

        static GameObject Obj(string name, Transform parent, Vector3 pos, float yaw, string key, Action<MeshYapici> build, bool isStatic = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            Attach(go, key ?? $"{name} #{models.Count}", build);
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        /// <summary>Objeyi engel yapar (NPC yolu ve görüşü keser).</summary>
        static GameObject Solid(GameObject go, Vector3 center, Vector3 size)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center; c.size = size;
            go.layer = layerEngel;
            return go;
        }

        static float GroundY(float x, float z)
        {
            Physics.SyncTransforms();
            return Physics.Raycast(new Vector3(x, 10f, z), Vector3.down, out RaycastHit h, 20f, 1 << layerYer) ? h.point.y : 0f;
        }

        static Vector3 OnGround(float x, float z) => new Vector3(x, GroundY(x, z), z);

        // ---------- Duvar ----------
        static (string lower, string trim) WallTrim(string mat)
        {
            switch (mat)
            {
                case "Tugla": return ("BetonKoyu", "MetalKoyu");
                case "DuvarKagidi": return ("AhsapKoyu", "Pirinc");
                case "DuvarYosun": return ("Ahsap", "AhsapKoyu");
                case "DuvarTurkuaz": return ("KumTasi", "Pirinc");
                default: return ("KoyuMermer", "Altin");
            }
        }

        /// <summary>İki yüzü ayrı temada duvar. negMat: güney / batı yüzü, posMat: kuzey / doğu yüzü. h yalnızca görünen yükseklik (collider hep tam boy).</summary>
        static void Wall(Transform parent, bool alongX, float fixedAt, float from, float to, string negMat, string posMat, float h = WallHeight)
        {
            float len = to - from, mid = (from + to) * 0.5f;
            Vector3 pos = alongX ? V(mid, 0, fixedAt) : V(fixedAt, 0, mid);
            var go = Obj("Duvar", parent, pos, alongX ? 0f : 90f, null, b =>
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    string mat = s < 0 ? negMat : posMat;
                    (string lower, string trim) = WallTrim(mat);
                    b.Box(mat, V(0, h * 0.5f, s * 0.095f), V(len, h, 0.19f), 0.004f);
                    b.Box(lower, V(0, 0.44f, s * 0.195f), V(len, 0.88f, 0.03f), 0.004f);
                    b.Box(trim, V(0, 0.09f, s * 0.21f), V(len, 0.18f, 0.05f), 0.015f);
                    b.Box(trim, V(0, 0.90f, s * 0.21f), V(len, 0.05f, 0.06f), 0.015f);
                    b.Box(trim, V(0, h - 0.12f, s * 0.205f), V(len, 0.05f, 0.05f), 0.015f);
                }
                b.Box("DuvarUst", V(0, h + 0.03f, 0), V(len + 0.1f, 0.10f, 0.50f), 0.03f);
            });
            Solid(go, V(0, WallHeight / 2, 0), V(len, WallHeight, WallThickness));
        }

        static void WX(Transform p, float z, float x1, float x2, string south, string north, float h = WallHeight) => Wall(p, true, z, x1, x2, south, north, h);
        static void WZ(Transform p, float x, float z1, float z2, string west, string east) => Wall(p, false, x, z1, z2, west, east);

        // ---------- Zemin ----------
        static MeshCollider GroundCollider(GameObject go, Mesh mesh)
        {
            var c = go.AddComponent<MeshCollider>();
            c.sharedMesh = mesh;
            go.layer = layerYer;
            return c;
        }

        /// <summary>Düz zemin; çukurların geleceği dikdörtgenler boş bırakılır.</summary>
        static void Floor(string name, Transform parent, Rect r, string mat, params Rect[] holes)
        {
            var xs = new SortedSet<float> { r.xMin, r.xMax };
            var zs = new SortedSet<float> { r.yMin, r.yMax };
            foreach (Rect h in holes) { xs.Add(h.xMin); xs.Add(h.xMax); zs.Add(h.yMin); zs.Add(h.yMax); }
            float[] x = xs.ToArray(), z = zs.ToArray();
            var go = Obj(name, parent, Vector3.zero, 0f, null, b =>
            {
                for (int i = 0; i + 1 < x.Length; i++)
                for (int j = 0; j + 1 < z.Length; j++)
                {
                    var c = new Vector2((x[i] + x[i + 1]) * 0.5f, (z[j] + z[j + 1]) * 0.5f);
                    if (holes.Any(h => h.Contains(c))) continue;
                    b.Quad(mat, V(x[i], 0, z[j]), V(x[i + 1], 0, z[j]), V(x[i + 1], 0, z[j + 1]), V(x[i], 0, z[j + 1]), Vector3.up);
                }
            });
            GroundCollider(go, go.GetComponent<MeshFilter>().sharedMesh);
        }

        static void Platform(string name, Transform parent, Rect r, float yBottom, float yTop, string top, string side, string trim)
        {
            Vector3 c = V(r.center.x, 0, r.center.y);
            var go = Obj(name, parent, c, 0f, null, b =>
            {
                if (yTop - yBottom > 0.08f)
                    b.Box(side, V(0, (yBottom + yTop) * 0.5f - 0.03f, 0), V(r.width - 0.04f, yTop - yBottom - 0.06f, r.height - 0.04f), 0.01f);
                b.Box(top, V(0, yTop - 0.04f, 0), V(r.width, 0.08f, r.height), 0.015f);
                if (trim != null)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Box(trim, V(0, yTop - 0.035f, s * (r.height / 2 - 0.02f)), V(r.width + 0.02f, 0.05f, 0.06f), 0.01f);
                        b.Box(trim, V(s * (r.width / 2 - 0.02f), yTop - 0.035f, 0), V(0.06f, 0.05f, r.height + 0.02f), 0.01f);
                    }
            });
            var col = go.AddComponent<BoxCollider>();
            col.center = V(0, (yBottom + yTop) * 0.5f, 0);
            col.size = V(r.width, Mathf.Max(0.05f, yTop - yBottom), r.height);
            go.layer = layerYer;
        }

        /// <summary>
        /// r alanında uphill yönünde y0'dan y1'e çıkış. steps: basamak görünümü (collider yine düz rampa).
        /// </summary>
        static void Ramp(string name, Transform parent, Rect r, Vector2Int uphill, float y0, float y1, string mat, bool steps, string trim = null)
        {
            var dir = V(uphill.x, 0, uphill.y);
            float run = uphill.x != 0 ? r.width : r.height, width = uphill.x != 0 ? r.height : r.width;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float low = Mathf.Min(y0, 0f) - 0.05f;
            var center = V(r.center.x, 0, r.center.y);
            float hw = width / 2, hr = run / 2;
            var go = Obj(name, parent, center, yaw, null, b =>
            {
                if (steps)
                {
                    int n = Mathf.Max(2, Mathf.RoundToInt((y1 - y0) / 0.13f));
                    for (int i = 0; i < n; i++)
                    {
                        float top = Mathf.Lerp(y0, y1, (i + 0.5f) / n) + (y1 - y0) / n * 0.25f;
                        float zc = -hr + run * (i + 0.5f) / n;
                        b.Box(mat, V(0, (low + top) * 0.5f, zc), V(width, top - low, run / n + 0.004f), 0.012f);
                        if (trim != null) b.Box(trim, V(0, top - 0.008f, zc - run / n * 0.5f + 0.03f), V(width - 0.1f, 0.024f, 0.035f), 0.006f);
                    }
                }
                else
                {
                    Vector3 a = V(-hw, y0, -hr), c = V(hw, y0, -hr), d = V(hw, y1, hr), e = V(-hw, y1, hr);
                    b.Quad(mat, a, c, d, e, Vector3.up);
                    b.Quad(mat, a, e, V(-hw, low, hr), V(-hw, low, -hr), Vector3.left);
                    b.Quad(mat, c, d, V(hw, low, hr), V(hw, low, -hr), Vector3.right);
                    // Kaymaz şeritler
                    if (trim != null)
                    {
                        float pitch = -Mathf.Atan2(y1 - y0, run) * Mathf.Rad2Deg;
                        int n = Mathf.FloorToInt(run / 0.5f);
                        for (int i = 0; i < n; i++)
                        {
                            float t = (i + 0.5f) / n;
                            b.Box(trim, V(0, Mathf.Lerp(y0, y1, t) + 0.004f, Mathf.Lerp(-hr, hr, t)), V(width * 0.86f, 0.016f, 0.09f), 0.004f, Rot(pitch, 0, 0));
                        }
                    }
                }
            });
            var wb = new MeshYapici();
            wb.Quad("x", V(-hw, y0, -hr), V(hw, y0, -hr), V(hw, y1, hr), V(-hw, y1, hr), Vector3.up);
            Mesh wedge = wb.Build(name + " yürüme yüzeyi");
            AssetDatabase.AddObjectToAsset(wedge, container);
            GroundCollider(go, wedge);
        }

        /// <summary>
        /// Dört yanı basamaklı çukur (y1 &lt; y0) ya da kürsü (y1 &gt; y0). outer: dış sınır, inset: basamakların toplam eni.
        /// Çukur için zeminde outer kadar boşluk bırakılmalı.
        /// </summary>
        static void Stepped(string name, Transform parent, Rect outer, float inset, float y0, float y1, string mat, string trim, string innerMat = null)
        {
            var center = V(outer.center.x, 0, outer.center.y);
            float hx = outer.width / 2, hz = outer.height / 2;
            float low = Mathf.Min(y0, y1) - 0.05f;
            int n = Mathf.Max(3, Mathf.RoundToInt(Mathf.Abs(y1 - y0) / 0.13f));
            var go = Obj(name, parent, center, 0f, null, b =>
            {
                for (int i = 0; i < n; i++)
                {
                    float o0 = inset * i / n, o1 = inset * (i + 1) / n, w = o1 - o0;
                    float top = Mathf.Lerp(y0, y1, (i + 0.5f) / n) + Mathf.Abs(y1 - y0) / n * 0.2f;
                    float x = hx - o0, z = hz - o0, yc = (low + top) / 2, h = top - low;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Box(mat, V(0, yc, s * (z - w / 2)), V(x * 2, h, w + 0.004f), 0.012f);
                        b.Box(mat, V(s * (x - w / 2), yc, 0), V(w + 0.004f, h, (z - w) * 2), 0.012f);
                        if (trim == null) continue;
                        // Pirinç kenar: basamağın alçak tarafındaki burunda
                        float e = y1 > y0 ? 0.03f : w - 0.03f;
                        b.Box(trim, V(0, top - 0.006f, s * (z - e)), V((x - e) * 2, 0.022f, 0.035f), 0.006f);
                        b.Box(trim, V(s * (x - e), top - 0.006f, 0), V(0.035f, 0.022f, (z - e) * 2), 0.006f);
                    }
                }
                b.Box(innerMat ?? mat, V(0, y1 - 0.06f, 0), V((hx - inset) * 2, 0.12f, (hz - inset) * 2), 0.01f);
            });
            var c = new MeshYapici();
            Vector3[] o = { V(-hx, y0, -hz), V(hx, y0, -hz), V(hx, y0, hz), V(-hx, y0, hz) };
            float ix = hx - inset, iz = hz - inset;
            Vector3[] q = { V(-ix, y1, -iz), V(ix, y1, -iz), V(ix, y1, iz), V(-ix, y1, iz) };
            for (int i = 0; i < 4; i++) c.Quad("x", o[i], o[(i + 1) % 4], q[(i + 1) % 4], q[i], Vector3.up);
            c.Quad("x", q[0], q[1], q[2], q[3], Vector3.up);
            Mesh m = c.Build(name + " yürüme yüzeyi");
            AssetDatabase.AddObjectToAsset(m, container);
            GroundCollider(go, m);
        }

        /// <summary>Platform kenarı korkuluğu. İnce collider hem düşmeyi hem kenardan tırmanmayı engeller.</summary>
        static void Rail(Transform parent, Vector2 a, Vector2 b, float yLow, float yA, float yB, string style)
        {
            const float h = 0.5f;
            Vector2 d = b - a;
            float len = d.magnitude;
            float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            var go = Obj("Korkuluk", parent, V((a.x + b.x) / 2, 0, (a.y + b.y) / 2), yaw, null, m =>
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.3f));
                Vector3 P(float t, float up) => V(0, Mathf.Lerp(yA, yB, t) + up, (t - 0.5f) * len);
                string post = style == "tas" ? "AcikMermer" : style == "ahsap" ? "AhsapKoyu" : style == "metal" ? "PlastikSari" : "Pirinc";
                for (int i = 0; i <= n; i++)
                {
                    float t = (float)i / n;
                    if (style == "tas") m.Lathe(post, P(t, 0), new[] { new Vector2(0.09f, 0), new Vector2(0.09f, 0.06f), new Vector2(0.045f, 0.1f), new Vector2(0.075f, 0.24f), new Vector2(0.04f, 0.38f), new Vector2(0.08f, 0.44f) }, 10, true);
                    else m.Cyl(post, P(t, 0), P(t, h), 0.028f, 0.028f, 8);
                    if (style == "pirinc") m.Sphere(post, P(t, h + 0.04f), Vector3.one * 0.1f, 3);
                }
                if (style == "tas")
                {
                    Vector3 p0 = P(0, h - 0.04f), p1 = P(1, h - 0.04f);
                    m.Box(post, (p0 + p1) / 2, V(0.16f, 0.09f, Vector3.Distance(p0, p1) + 0.12f), 0.025f, Quaternion.LookRotation(p1 - p0));
                }
                else
                {
                    m.Cyl(post, P(0, h), P(1, h), 0.032f, 0.032f, 8);
                    m.Cyl(post, P(0, h * 0.5f), P(1, h * 0.5f), 0.018f, 0.018f, 6);
                }
            });
            float top = Mathf.Max(yA, yB) + h - 0.05f;
            Solid(go, V(0, (yLow + top) / 2, 0), V(0.14f, top - yLow, len));
        }

        // ---------- Işık ----------
        static Light PointLight(string name, Transform parent, Vector3 pos, string hex, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            l.color = c; l.range = range; l.intensity = intensity;
            return l;
        }

        static Light Spot(string name, Transform parent, Vector3 pos, Vector3 target, string hex, float range, float intensity, float angle, bool shadows = false)
        {
            Light l = PointLight(name, parent, pos, hex, range, intensity);
            l.type = LightType.Spot;
            l.spotAngle = angle; l.innerSpotAngle = angle * 0.55f;
            l.transform.rotation = Quaternion.LookRotation(target - pos, Vector3.forward);
            if (shadows) l.shadows = LightShadows.Soft;
            return l;
        }

        /// <summary>Duvar lambası. yaw: ışığın baktığı yön.</summary>
        static Light Sconce(Transform parent, Vector3 pos, float yaw, string hex, float intensity, bool cage = false)
        {
            Obj("Duvar lambası", parent, pos, yaw, cage ? "LambaKafes" : "LambaAplik", b =>
            {
                if (cage)
                {
                    b.Round("MetalKoyu", V(0, 0, 0.03f), V(0.22f, 0.3f, 0.06f), 0.03f, 2);
                    b.Sphere("IsikSari", V(0, 0, 0.13f), V(0.15f, 0.22f, 0.15f), 4);
                    for (int i = 0; i < 3; i++) b.Torus("MetalKoyu", V(0, -0.08f + i * 0.08f, 0.12f), 0.1f, 0.008f, null, 14, 360, 5);
                }
                else
                {
                    b.Lathe("Pirinc", V(0, -0.16f, 0.12f), new[] { new Vector2(0, 0), new Vector2(0.03f, 0.02f), new Vector2(0.1f, 0.14f), new Vector2(0.12f, 0.17f) }, 14, true);
                    b.Sphere("IsikSicak", V(0, 0.06f, 0.12f), V(0.17f, 0.2f, 0.17f), 5);
                    b.Box("Pirinc", V(0, -0.04f, 0.03f), V(0.09f, 0.28f, 0.05f), 0.02f);
                }
            });
            Vector3 dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            return PointLight("Lamba ışığı", parent, pos + dir * 0.75f + Vector3.up * 0.1f, hex, 7.5f, intensity);
        }

        // ---------- Yazı ----------
        static void FloorLabel(Transform parent, string text, Vector3 pos, float scale)
        {
            var go = new GameObject("Yazı: " + text);
            go.transform.SetParent(parent, false);
            go.transform.position = pos + Vector3.up * 0.03f;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.fontSize = 64;
            tm.fontStyle = FontStyle.Bold;
            tm.characterSize = 0.09f * scale;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 1f, 1f, 0.75f);
            go.GetComponent<MeshRenderer>().sharedMaterial = MuzeMalzemeleri.Get("ZeminYazisi");
            go.AddComponent<ZeminYazisi>();
        }
    }
}
