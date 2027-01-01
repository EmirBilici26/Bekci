using System.Collections.Generic;
using UnityEngine;
using static Bekci.EditorTools.Kisa;

namespace Bekci.EditorTools
{
    /// <summary>Editör betiklerinin ortak kısaltmaları (using static ile kullanılır).</summary>
    public static class Kisa
    {
        /// <summary>Bir şeyin iki yanı: foreach (int s in Yanlar) x = s * genişlik.</summary>
        public static readonly int[] Yanlar = { -1, 1 };

        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public static Vector2 V2(float x, float y) => new Vector2(x, y);
        public static Quaternion Rot(float x, float y, float z) => Quaternion.Euler(x, y, z);
        public static Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(x0, z0, x1, z1);

        /// <summary>Torna profili: yarıçap, yükseklik, yarıçap, yükseklik...</summary>
        public static Vector2[] Profil(params float[] xy)
        {
            var points = new Vector2[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return points;
        }

        /// <summary>Açının (radyan) yatay düzlemdeki birim yönü.</summary>
        public static Vector3 Yon(float a) => new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
    }

    /// <summary>
    /// Kodla low-poly model kurar: yuvarlatılmış kutu, torna, boru, halka, kaya. Her malzeme ayrı alt mesh olur.
    /// UV'ler dünya ölçeğindedir (1 birim = 1 UV); dokular objeden objeye aynı büyüklükte görünür.
    /// </summary>
    public class MeshYapici
    {
        /// <summary>Tek malzemenin köşeleri (v), normalleri (n), UV'leri ve üçgenleri (t).</summary>
        class Part
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();
        }

        readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
        readonly List<string> order = new List<string>();
        /// <summary>UV'nin dünyada devam etmesi için objenin konumu.</summary>
        public Vector3 uvOrigin;
        /// <summary>Sonraki parçalara uygulanan dönüşüm.</summary>
        public Matrix4x4 matrix = Matrix4x4.identity;

        public IReadOnlyList<string> Materials => order;

        Part Get(string mat)
        {
            if (!parts.TryGetValue(mat, out Part p)) { p = new Part(); parts[mat] = p; order.Add(mat); }
            return p;
        }

        // ---------- Temel ----------
        int Vert(Part p, Vector3 v, Vector3 n, Vector2? uv = null)
        {
            v = matrix.MultiplyPoint3x4(v);
            n = matrix.MultiplyVector(n).normalized;
            p.v.Add(v); p.n.Add(n);
            if (uv.HasValue) p.uv.Add(uv.Value);
            else
            {
                Vector3 w = v + uvOrigin, a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                p.uv.Add(a.y >= a.x && a.y >= a.z ? new Vector2(w.x, w.z) : a.x > a.z ? new Vector2(w.z, w.y) : new Vector2(w.x, w.y));
            }
            return p.v.Count - 1;
        }

        static void Tri(Part p, int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(p.v[b] - p.v[a], p.v[c] - p.v[a]);
            if (face.sqrMagnitude < 1e-12f) return;
            // Sarım yönünü normallerden bul: hiçbir parça ters yüz olmaz
            if (Vector3.Dot(face, p.n[a] + p.n[b] + p.n[c]) < 0f) { int s = b; b = c; c = s; }
            p.t.Add(a); p.t.Add(b); p.t.Add(c);
        }

        /// <summary>Dörtgen: iki üçgen.</summary>
        static void Face(Part p, int a, int b, int c, int d) { Tri(p, a, b, c); Tri(p, a, c, d); }

        public MeshYapici Tri(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 facing)
        {
            Part p = Get(mat);
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, facing) < 0f) n = -n;
            Tri(p, Vert(p, a, n), Vert(p, b, n), Vert(p, c, n));
            return this;
        }

        public MeshYapici Quad(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            Tri(mat, a, b, c, facing);
            return Tri(mat, a, c, d, facing);
        }

        // ---------- Kutu ----------
        public MeshYapici Box(string mat, Vector3 center, Vector3 size, float bevel = 0.03f) => Round(mat, center, size, bevel, 1, Quaternion.identity);
        public MeshYapici Box(string mat, Vector3 center, Vector3 size, float bevel, Quaternion rot) => Round(mat, center, size, bevel, 1, rot);
        public MeshYapici Round(string mat, Vector3 center, Vector3 size, float radius, int seg = 4) => Round(mat, center, size, radius, seg, Quaternion.identity);

        /// <summary>Kenarları yuvarlak kutu. radius yarım kenara eşitse küre / kapsül olur.</summary>
        public MeshYapici Round(string mat, Vector3 center, Vector3 size, float radius, int seg, Quaternion rot)
        {
            Part p = Get(mat);
            Vector3 h = size * 0.5f;
            float r = Mathf.Max(0.0005f, Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z))));
            for (int axis = 0; axis < 3; axis++)
            {
                int ua = (axis + 1) % 3, va = (axis + 2) % 3;
                List<float> us = Coords(h[ua], r, seg), vs = Coords(h[va], r, seg);
                foreach (int side in Yanlar)
                {
                    int start = p.v.Count;
                    foreach (float v in vs)
                    foreach (float u in us)
                    {
                        Vector3 q = Vector3.zero;
                        q[axis] = side * h[axis]; q[ua] = u; q[va] = v;
                        var inner = new Vector3(Mathf.Clamp(q.x, -(h.x - r), h.x - r), Mathf.Clamp(q.y, -(h.y - r), h.y - r), Mathf.Clamp(q.z, -(h.z - r), h.z - r));
                        Vector3 n = (q - inner).normalized;
                        Vert(p, center + rot * (inner + n * r), rot * n);
                    }
                    int w = us.Count;
                    for (int y = 0; y + 1 < vs.Count; y++)
                    for (int x = 0; x + 1 < w; x++)
                    {
                        int i = start + y * w + x;
                        Face(p, i, i + 1, i + w + 1, i + w);
                    }
                }
            }
            return this;
        }

        static List<float> Coords(float h, float r, int seg)
        {
            var l = new List<float>();
            for (int k = 0; k <= seg; k++) l.Add(-h + r * k / seg);
            for (int k = seg; k >= 0; k--) { float c = h - r * k / seg; if (c - l[l.Count - 1] > 1e-5f) l.Add(c); }
            return l;
        }

        // ---------- Torna ----------
        /// <summary>Profil (x = yarıçap, y = yükseklik) y ekseni etrafında döndürülür.</summary>
        public MeshYapici Lathe(string mat, Vector3 pos, Vector2[] profile, int seg = 16, bool smooth = false, Quaternion? rot = null)
        {
            Part p = Get(mat);
            Quaternion q = rot ?? Quaternion.identity;
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                Vector2 a = profile[i], b = profile[i + 1];
                Vector2 na = SegNormal(a, b), nb = na;
                if (smooth)
                {
                    if (i > 0) na = (na + SegNormal(profile[i - 1], a)).normalized;
                    if (i + 2 < profile.Length) nb = (nb + SegNormal(b, profile[i + 2])).normalized;
                }
                int start = p.v.Count;
                for (int s = 0; s <= seg; s++)
                {
                    Vector3 d = Yon(s * Mathf.PI * 2f / seg);
                    Vert(p, pos + q * (d * a.x + Vector3.up * a.y), q * (d * na.x + Vector3.up * na.y));
                    Vert(p, pos + q * (d * b.x + Vector3.up * b.y), q * (d * nb.x + Vector3.up * nb.y));
                }
                for (int s = 0; s < seg; s++)
                {
                    int k = start + s * 2;
                    Face(p, k, k + 1, k + 3, k + 2);
                }
            }
            return this;
        }

        static Vector2 SegNormal(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            Vector2 n = new Vector2(d.y, -d.x);
            return n.sqrMagnitude < 1e-10f ? Vector2.up : n.normalized; // profil aşağıdan yukarıya yazılır
        }

        /// <summary>İki nokta arasında silindir / koni.</summary>
        public MeshYapici Cyl(string mat, Vector3 a, Vector3 b, float ra, float rb = -1f, int seg = 12)
        {
            if (rb < 0f) rb = ra;
            float len = Vector3.Distance(a, b);
            if (len < 1e-5f) return this;
            return Lathe(mat, a, Profil(0, 0, ra, 0, rb, len, 0, len), seg, false,
                Quaternion.FromToRotation(Vector3.up, (b - a) / len));
        }

        public MeshYapici Sphere(string mat, Vector3 c, Vector3 size, int seg = 5) => Sphere(mat, c, size, seg, Quaternion.identity);
        public MeshYapici Sphere(string mat, Vector3 c, Vector3 size, int seg, Quaternion rot)
        {
            Matrix4x4 old = matrix;
            matrix = old * Matrix4x4.TRS(c, rot, size);
            Round(mat, Vector3.zero, Vector3.one, 0.5f, seg);
            matrix = old;
            return this;
        }

        /// <summary>Halka (düzlemi rot ile döner; varsayılan yatay). arc &lt; 360 ise yay.</summary>
        public MeshYapici Torus(string mat, Vector3 c, float radius, float tube, Quaternion? rot = null, int seg = 24, float arc = 360f, int tubeSeg = 8)
        {
            Part p = Get(mat);
            Quaternion q = rot ?? Quaternion.identity;
            int start = p.v.Count;
            for (int i = 0; i <= seg; i++)
            {
                Vector3 d = Yon(arc * Mathf.Deg2Rad * i / seg);
                for (int j = 0; j <= tubeSeg; j++)
                {
                    float b = j * Mathf.PI * 2f / tubeSeg;
                    Vector3 n = d * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    Vert(p, c + q * (d * radius + n * tube), q * n);
                }
            }
            int w = tubeSeg + 1;
            for (int i = 0; i < seg; i++)
            for (int j = 0; j < tubeSeg; j++)
            {
                int k = start + i * w + j;
                Face(p, k, k + 1, k + w + 1, k + w);
            }
            return this;
        }

        /// <summary>Noktalar boyunca eklemli boru; köşelerde küre.</summary>
        public MeshYapici Pipe(string mat, float r, params Vector3[] pts)
        {
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Cyl(mat, pts[i], pts[i + 1], r, r, 10);
                if (i > 0) Sphere(mat, pts[i], Vector3.one * r * 2.3f, 3);
            }
            return this;
        }

        /// <summary>Köşeli kaya / yaprak kümesi (düz gölgeli, tohumlu gürültü).</summary>
        public MeshYapici Rock(string mat, Vector3 c, Vector3 size, int seed, float rough = 0.22f, int detail = 1)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var vs = new List<Vector3>
            {
                V(-1,t,0), V(1,t,0), V(-1,-t,0), V(1,-t,0),
                V(0,-1,t), V(0,1,t), V(0,-1,-t), V(0,1,-t),
                V(t,0,-1), V(t,0,1), V(-t,0,-1), V(-t,0,1)
            };
            for (int i = 0; i < vs.Count; i++) vs[i] = vs[i].normalized;
            var fs = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int d = 0; d < detail; d++)
            {
                var mid = new Dictionary<long, int>();
                var nf = new List<int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int m)) return m;
                    vs.Add(((vs[a] + vs[b]) * 0.5f).normalized);
                    return mid[key] = vs.Count - 1;
                }
                for (int i = 0; i < fs.Count; i += 3)
                {
                    int a = fs[i], b = fs[i + 1], e = fs[i + 2], ab = Mid(a, b), be = Mid(b, e), ea = Mid(e, a);
                    nf.AddRange(new[] { a, ab, ea, b, be, ab, e, ea, be, ab, be, ea });
                }
                fs = nf;
            }
            var rnd = new System.Random(seed);
            for (int i = 0; i < vs.Count; i++)
                vs[i] = c + Vector3.Scale(vs[i] * (0.5f * (1f + ((float)rnd.NextDouble() * 2f - 1f) * rough)), size);
            for (int i = 0; i < fs.Count; i += 3)
            {
                Vector3 a = vs[fs[i]], b = vs[fs[i + 1]], e = vs[fs[i + 2]];
                Tri(mat, a, b, e, (a + b + e) / 3f - c);
            }
            return this;
        }

        /// <summary>Işık hüzmesi: iki ucu açık koni; UV.y tepede 1, tabanda 0 (Bekci/Isima shader'ı söndürür).</summary>
        public MeshYapici Beam(string mat, Vector3 top, Vector3 bottom, float rTop, float rBottom, int seg = 20)
        {
            Part p = Get(mat);
            Quaternion q = Quaternion.FromToRotation(Vector3.up, (top - bottom).normalized);
            int start = p.v.Count;
            for (int s = 0; s <= seg; s++)
            {
                Vector3 d = q * Yon(s * Mathf.PI * 2f / seg);
                Vert(p, bottom + d * rBottom, d, new Vector2((float)s / seg, 0f));
                Vert(p, top + d * rTop, d, new Vector2((float)s / seg, 1f));
            }
            for (int s = 0; s < seg; s++)
            {
                int k = start + s * 2;
                Face(p, k, k + 1, k + 3, k + 2);
            }
            return this;
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            var tris = new List<int[]>();
            foreach (string m in order)
            {
                Part p = parts[m];
                int o = v.Count;
                v.AddRange(p.v); n.AddRange(p.n); uv.AddRange(p.uv);
                var t = p.t.ToArray();
                for (int i = 0; i < t.Length; i++) t[i] += o;
                tris.Add(t);
            }
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv);
            mesh.subMeshCount = tris.Count;
            for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
