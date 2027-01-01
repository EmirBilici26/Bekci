using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Bekci.AI
{
    /// <summary>
    /// F1 görünümüne çizim yapan bileşenlerin ortak tabanı (G-01). Etkinken kendini görünüme kaydeder;
    /// türeyen sınıf yalnızca DrawDebug yazar.
    /// </summary>
    public abstract class AIBehaviour : MonoBehaviour
    {
        protected virtual void OnEnable() => AIDebugView.Drawables.Add(this);
        protected virtual void OnDisable() => AIDebugView.Drawables.Remove(this);
        public abstract void DrawDebug(AIDebugDraw draw);
    }

    /// <summary>
    /// YZ hata ayıklama görünümü (F1). Açıkken kayıtlı tüm bileşenleri oyun ekranına çizer:
    /// çizgiler tek bir dinamik mesh (MeshTopology.Lines) ile, yazılar OnGUI ile. URP'de ek ayar gerektirmez.
    /// </summary>
    public class AIDebugView : MonoBehaviour
    {
        internal static readonly List<AIBehaviour> Drawables = new List<AIBehaviour>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Drawables.Clear();

        [Tooltip("PlayerControls.inputactions (Debug/ToggleDebug eylemi)")]
        public InputActionAsset actions;
        public bool visibleOnStart = false;
        [Min(6)] public int labelFontSize = 13;

        readonly AIDebugDraw draw = new AIDebugDraw();
        readonly List<int> indices = new List<int>(4096);
        bool visible;
        InputAction toggleAction;
        Mesh mesh;
        MeshRenderer meshRenderer;
        Material material;
        GUIStyle labelStyle;
        Camera cam;

        void Awake()
        {
            toggleAction = actions != null ? actions.FindAction("Debug/ToggleDebug", true) : null;
            visible = visibleOnStart;

            // Çizgi noktaları dünya koordinatında: mesh objesi orijinde durmalı
            var go = new GameObject("AIDebugMesh");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            mesh = new Mesh { name = "AIDebugLines", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            material = new Material(Shader.Find("Sprites/Default")) { name = "AIDebugLines", renderQueue = 4000 };
            meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.sharedMaterial = material;
        }

        void OnEnable() => toggleAction?.actionMap.Enable();
        void OnDisable() => toggleAction?.actionMap.Disable();

        void OnDestroy()
        {
            Destroy(mesh);
            Destroy(material);
        }

        void LateUpdate()
        {
            if (toggleAction != null && toggleAction.WasPressedThisFrame())
            {
                visible = !visible;
                Debug.Log($"[F1] YZ görünümü {(visible ? "açık" : "kapalı")}");
            }
            meshRenderer.enabled = visible;
            if (!visible) return; // kapalıyken hiçbir maliyeti yok

            draw.Clear();
            foreach (AIBehaviour d in Drawables) d.DrawDebug(draw);

            for (int i = indices.Count; i < draw.vertices.Count; i++) indices.Add(i); // 0, 1, 2, ... (yalnızca gerekirse uzar)
            mesh.Clear();
            mesh.SetVertices(draw.vertices);
            mesh.SetColors(draw.colors);
            mesh.SetIndices(indices, 0, draw.vertices.Count, MeshTopology.Lines, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f); // kamera hep görsün
        }

        void OnGUI()
        {
            if (!visible) return;
            if (cam == null) cam = Camera.main;
            labelStyle ??= new GUIStyle(GUI.skin.box) { fontSize = labelFontSize, alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = false };

            GUI.Label(new Rect(10, Screen.height - 30, 600, 24),
                "<b>F1</b> YZ görünümü açık · koni: görüş · halka: işitme · çizgi: yol · mavi kare: ıslak zemin", labelStyle);
            if (cam == null) return;

            Color old = GUI.contentColor;
            foreach (var (position, text, color) in draw.labels)
            {
                Vector3 sp = cam.WorldToScreenPoint(position);
                if (sp.z <= 0f) continue; // kameranın arkasında
                Vector2 size = labelStyle.CalcSize(new GUIContent(text));
                GUI.contentColor = color;
                GUI.Label(new Rect(sp.x - size.x * 0.5f, Screen.height - sp.y - size.y, size.x, size.y), text, labelStyle);
            }
            GUI.contentColor = old;
        }
    }

    /// <summary>Bir karelik çizim komutlarını toplar: çizgiler mesh'e, yazılar OnGUI'ye gider.</summary>
    public class AIDebugDraw
    {
        internal readonly List<Vector3> vertices = new List<Vector3>(4096);
        internal readonly List<Color> colors = new List<Color>(4096);
        internal readonly List<(Vector3 position, string text, Color color)> labels = new List<(Vector3, string, Color)>(64);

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

        /// <summary>direction'ın iki yanına eşit açılan yay.</summary>
        void Arc(Vector3 center, Vector3 direction, float angle, float radius, Color color, int segments)
        {
            Vector3 At(int i) => center + Quaternion.Euler(0f, angle * ((float)i / segments - 0.5f), 0f) * direction * radius;
            for (int i = 0; i < segments; i++) Line(At(i), At(i + 1), color);
        }

        public void Circle(Vector3 center, float radius, Color color, int segments = 32) =>
            Arc(center, Vector3.forward, 360f, radius, color, segments);

        /// <summary>Görüş konisi: iki kenar çizgisi ve yay.</summary>
        public void Cone(Vector3 origin, Vector3 forward, float angle, float range, Color color)
        {
            forward = forward.Flat().normalized;
            Arc(origin, forward, angle, range, color, 20);
            for (int s = -1; s <= 1; s += 2) Line(origin, origin + Quaternion.Euler(0f, s * angle * 0.5f, 0f) * forward * range, color);
        }

        public void Cross(Vector3 p, float size, Color color)
        {
            Line(p + new Vector3(-size, 0f, -size), p + new Vector3(size, 0f, size), color);
            Line(p + new Vector3(-size, 0f, size), p + new Vector3(size, 0f, -size), color);
        }

        /// <summary>Yere paralel dikdörtgen (köşelerin yalnızca x ve z'si kullanılır).</summary>
        public void Rectangle(Vector3 min, Vector3 max, float y, Color color, bool diagonal = false)
        {
            Vector3 a = new Vector3(min.x, y, min.z), b = new Vector3(max.x, y, min.z), c = new Vector3(max.x, y, max.z), d = new Vector3(min.x, y, max.z);
            Line(a, b, color); Line(b, c, color); Line(c, d, color); Line(d, a, color);
            if (diagonal) Line(a, c, color);
        }

        /// <summary>Yere paralel kare (ızgara hücresi gibi).</summary>
        public void Square(Vector3 center, float size, Color color, bool diagonal = false)
        {
            Vector3 half = new Vector3(size, 0f, size) * 0.5f;
            Rectangle(center - half, center + half, center.y, color, diagonal);
        }

        public void Arrow(Vector3 from, Vector3 to, Color color)
        {
            Line(from, to, color);
            Vector3 dir = (to - from).Flat();
            if (dir.sqrMagnitude < 0.0001f) return;
            dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir) * 0.15f;
            Line(to, to - dir * 0.3f + side, color);
            Line(to, to - dir * 0.3f - side, color);
        }

        /// <summary>Dünya konumunda ekrana yazı (NPC'nin üstünde durum adı vb.).</summary>
        public void Label(Vector3 worldPosition, string text, Color color) => labels.Add((worldPosition, text, color));
    }
}
