using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>Kapı çerçevesindeki ışık: kilitli kırmızı, kapalı turuncu, açık yeşil.</summary>
    public class KapiIsigi : MonoBehaviour
    {
        public Door door;
        public Renderer[] lamps;
        [ColorUsage(false, true)] public Color locked = new Color(1f, 0.08f, 0.05f) * 3f;
        [ColorUsage(false, true)] public Color closed = new Color(1f, 0.55f, 0.1f) * 2.5f;
        [ColorUsage(false, true)] public Color open = new Color(0.15f, 1f, 0.35f) * 2.5f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;

        void Start()
        {
            block = new MaterialPropertyBlock();
            door.Changed += Refresh;
            Refresh(door);
        }

        void OnDestroy() { if (door != null) door.Changed -= Refresh; }

        void Refresh(Door d)
        {
            block.SetColor(EmissionId, d.isOpen ? open : d.locked ? locked : closed);
            foreach (var r in lamps) r.SetPropertyBlock(block);
        }
    }
}
