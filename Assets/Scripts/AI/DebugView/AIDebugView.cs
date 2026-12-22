using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Bekci.AI
{
    /// <summary>
    /// YZ hata ayıklama görünümü (F1). Açıkken kayıtlı tüm IAIDebugDrawable bileşenlerini
    /// oyun ekranına çizer: çizgiler tek bir dinamik mesh (MeshTopology.Lines) ile,
    /// yazılar OnGUI ile. URP'de ek ayar gerektirmez.
    /// </summary>
    public class AIDebugView : MonoBehaviour
    {
        static readonly List<IAIDebugDrawable> drawables = new List<IAIDebugDrawable>();

        public static bool IsVisible { get; private set; }

        public static void Register(IAIDebugDrawable d)
        {
            if (d != null && !drawables.Contains(d)) drawables.Add(d);
        }

        public static void Unregister(IAIDebugDrawable d) => drawables.Remove(d);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            drawables.Clear();
            IsVisible = false;
        }

        [Tooltip("PlayerControls.inputactions (Debug/ToggleDebug eylemi)")]
        public InputActionAsset actions;
        public bool visibleOnStart = false;
        [Min(6)] public int labelFontSize = 13;

        readonly AIDebugDraw draw = new AIDebugDraw();
        readonly List<int> indices = new List<int>(4096);
        InputAction toggleAction;
        Mesh mesh;
        MeshRenderer meshRenderer;
        Material material;
        GUIStyle labelStyle;
        Camera cam;

        void Awake()
        {
            if (actions != null)
            {
                var map = actions.FindActionMap("Debug", true);
                toggleAction = map.FindAction("ToggleDebug", true);
            }

            var go = new GameObject("AIDebugMesh");
            go.transform.SetParent(transform, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            mesh = new Mesh { name = "AIDebugLines", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            material = new Material(Shader.Find("Sprites/Default")) { name = "AIDebugLines" };
            material.renderQueue = 4000;
            meshRenderer.sharedMaterial = material;

            IsVisible = visibleOnStart;
        }

        void OnEnable() { toggleAction?.actionMap.Enable(); }
        void OnDisable() { toggleAction?.actionMap.Disable(); }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }

        void LateUpdate()
        {
            if (toggleAction != null && toggleAction.WasPressedThisFrame())
            {
                IsVisible = !IsVisible;
                Debug.Log($"[F1] YZ görünümü {(IsVisible ? "açık" : "kapalı")}");
            }

            draw.Clear();
            if (IsVisible)
            {
                for (int i = drawables.Count - 1; i >= 0; i--)
                {
                    var d = drawables[i];
                    if (d == null || (d is Object o && o == null)) { drawables.RemoveAt(i); continue; }
                    d.DrawDebug(draw);
                }
            }

            mesh.Clear();
            meshRenderer.enabled = IsVisible && draw.vertices.Count > 0;
            if (!meshRenderer.enabled) return;

            indices.Clear();
            for (int i = 0; i < draw.vertices.Count; i++) indices.Add(i);
            mesh.SetVertices(draw.vertices);
            mesh.SetColors(draw.colors);
            mesh.SetIndices(indices, MeshTopology.Lines, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
        }

        void OnGUI()
        {
            if (!IsVisible) return;
            if (cam == null) cam = Camera.main;
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = labelFontSize,
                    alignment = TextAnchor.MiddleCenter,
                    richText = true,
                    wordWrap = false
                };
            }

            GUI.Label(new Rect(10, Screen.height - 30, 600, 24),
                "<b>F1</b> YZ görünümü açık · koni: görüş · halka: işitme · çizgi: yol · mavi kare: ıslak zemin",
                labelStyle);

            if (cam == null) return;
            foreach (var l in draw.labels)
            {
                Vector3 sp = cam.WorldToScreenPoint(l.position);
                if (sp.z <= 0f) continue;
                var content = new GUIContent(l.text);
                Vector2 size = labelStyle.CalcSize(content);
                var rect = new Rect(sp.x - size.x * 0.5f, Screen.height - sp.y - size.y, size.x, size.y);
                Color old = GUI.contentColor;
                GUI.contentColor = l.color;
                GUI.Label(rect, content, labelStyle);
                GUI.contentColor = old;
            }
        }
    }
}
