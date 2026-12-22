using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// F1 görünümüne çizim yapmak isteyen her bileşen bu arayüzü uygular ve
    /// OnEnable'da AIDebugView.Register(this) çağırır. Ortak çizim arayüzü (G-01).
    /// </summary>
    public interface IAIDebugDrawable
    {
        void DrawDebug(AIDebugDraw draw);
    }

    /// <summary>
    /// Bir karelik çizim komutlarını toplar: çizgiler bir mesh'e, yazılar OnGUI'ye gider.
    /// Çizimler oyun ekranında görünür (yalnızca Sahne görünümünde değil).
    /// </summary>
    public class AIDebugDraw
    {
        public struct LabelItem
        {
            public Vector3 position;
            public string text;
            public Color color;
        }

        internal readonly List<Vector3> vertices = new List<Vector3>(4096);
        internal readonly List<Color> colors = new List<Color>(4096);
        internal readonly List<LabelItem> labels = new List<LabelItem>(64);

        internal void Clear()
        {
            vertices.Clear();
            colors.Clear();
            labels.Clear();
        }

        public void Line(Vector3 a, Vector3 b, Color color)
        {
            vertices.Add(a); colors.Add(color);
            vertices.Add(b); colors.Add(color);
        }

        public void Polyline(IReadOnlyList<Vector3> points, Color color, float lift = 0.08f)
        {
            Vector3 up = Vector3.up * lift;
            for (int i = 1; i < points.Count; i++) Line(points[i - 1] + up, points[i] + up, color);
        }

        public void Circle(Vector3 center, float radius, Color color, int segments = 32)
        {
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                Vector3 p = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                Line(prev, p, color);
                prev = p;
            }
        }

        /// <summary>Görüş konisi: iki kenar çizgisi ve yay.</summary>
        public void Cone(Vector3 origin, Vector3 forward, float angleDegrees, float range, Color color, int segments = 20)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();
            float half = angleDegrees * 0.5f;
            Vector3 prev = origin + Quaternion.Euler(0f, -half, 0f) * forward * range;
            Line(origin, prev, color);
            for (int i = 1; i <= segments; i++)
            {
                float a = -half + angleDegrees * i / segments;
                Vector3 p = origin + Quaternion.Euler(0f, a, 0f) * forward * range;
                Line(prev, p, color);
                prev = p;
            }
            Line(origin, prev, color);
        }

        public void Cross(Vector3 p, float size, Color color)
        {
            Line(p + new Vector3(-size, 0f, -size), p + new Vector3(size, 0f, size), color);
            Line(p + new Vector3(-size, 0f, size), p + new Vector3(size, 0f, -size), color);
        }

        /// <summary>Yere paralel kare (ızgara hücresi gibi).</summary>
        public void Square(Vector3 center, float size, Color color, bool diagonal = false)
        {
            float h = size * 0.5f;
            Vector3 a = center + new Vector3(-h, 0f, -h);
            Vector3 b = center + new Vector3(h, 0f, -h);
            Vector3 c = center + new Vector3(h, 0f, h);
            Vector3 d = center + new Vector3(-h, 0f, h);
            Line(a, b, color); Line(b, c, color); Line(c, d, color); Line(d, a, color);
            if (diagonal) Line(a, c, color);
        }

        public void Arrow(Vector3 from, Vector3 to, Color color)
        {
            Line(from, to, color);
            Vector3 dir = to - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir) * 0.15f;
            Line(to, to - dir * 0.3f + side, color);
            Line(to, to - dir * 0.3f - side, color);
        }

        /// <summary>Dünya konumunda ekrana yazı (NPC'nin üstünde durum adı vb.).</summary>
        public void Label(Vector3 worldPosition, string text, Color color)
        {
            labels.Add(new LabelItem { position = worldPosition, text = text, color = color });
        }

        public void Label(Vector3 worldPosition, string text) => Label(worldPosition, text, Color.white);
    }
}
