using Bekci.Oyun;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Bekci.EditorTools.Kisa;

namespace Bekci.EditorTools
{
    /// <summary>Can sistemi kurulumu (Y-08): oyuncunun canı ve ıslak koridordaki elektrikli kablo. Sahneyi baştan yazmaz.</summary>
    public static partial class MuzeSahneKurucu
    {
        const string HealthRoot = "Can sistemi";

        [MenuItem("Bekci/Can sistemini sahneye ekle", priority = 2)]
        public static void AddHealthMenu() => AddToScene(AddHealth, "Can sistemi sahneye eklendi.");

        static void AddHealth()
        {
            GameObject old = GameObject.Find(HealthRoot);
            if (old != null) Object.DestroyImmediate(old);
            Transform root = Group(HealthRoot);

            GameObject player = InScene<PlayerController>()[0].gameObject;
            if (!player.TryGetComponent(out PlayerHealth _)) player.AddComponent<PlayerHealth>();

            // Kablo koridorun kuzey yarısında: güney yarısından hasarsız geçilir
            GameObject cable = Obj("Elektrikli kablo", root, V(14, -0.7f, 33), 0, "ElektrikliKablo", b =>
            {
                b.Pipe("MetalKoyu", 0.045f, V(0.5f, 3f, 0.85f), V(0.45f, 1.5f, 0.8f), V(0.2f, 0.45f, 0.45f), V(-0.25f, 0.34f, 0.1f), V(-0.6f, 0.36f, -0.3f));
                b.Cyl("IsikTurkuaz", V(-0.6f, 0.36f, -0.3f), V(-0.7f, 0.37f, -0.42f), 0.035f);
                b.Torus("PlastikSari", V(0, 0.3f, 0), 1f, 0.03f, null, 32, 360, 6); // tehlikeli alanın sınırı
            }, false);
            var zone = cable.AddComponent<HasarBolgesi>();
            zone.spark = PointLight("Kıvılcım ışığı", cable.transform, V(13.4f, 0.1f, 32.7f), "7FE8FF", 4.5f, zone.sparkIntensity);
        }
    }
}
