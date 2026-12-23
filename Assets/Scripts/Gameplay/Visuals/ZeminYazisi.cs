using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>Dinamik fontun dokusu çalışırken yeniden oluşabilir; zemin yazısının malzemesine güncel dokuyu bağlar.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
    public class ZeminYazisi : MonoBehaviour
    {
        static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        MaterialPropertyBlock block;

        void OnEnable() { Font.textureRebuilt += OnRebuilt; Bind(); }
        void OnDisable() => Font.textureRebuilt -= OnRebuilt;
        void Start() => Bind();
        void OnRebuilt(Font f) { if (f == GetComponent<TextMesh>().font) Bind(); }

        void Bind()
        {
            Font font = GetComponent<TextMesh>().font;
            if (font == null || font.material == null || font.material.mainTexture == null) return;
            block ??= new MaterialPropertyBlock();
            block.SetTexture(MainTexId, font.material.mainTexture);
            GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }
    }
}
