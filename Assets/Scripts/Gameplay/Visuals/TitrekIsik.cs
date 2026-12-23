using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>Bozuk bodrum lambası: ara sıra titrer.</summary>
    [RequireComponent(typeof(Light))]
    public class TitrekIsik : MonoBehaviour
    {
        [Range(0f, 1f)] public float dimLevel = 0.35f;
        public float speed = 9f;
        Light lamp;
        float full, seed;

        void Awake()
        {
            lamp = GetComponent<Light>();
            full = lamp.intensity;
            seed = transform.position.x * 3.1f + transform.position.z;
        }

        void Update()
        {
            bool failing = Mathf.PerlinNoise(seed, Time.time * 0.35f) > 0.62f;
            float n = Mathf.PerlinNoise(Time.time * speed, seed);
            lamp.intensity = full * (failing ? Mathf.Lerp(dimLevel, 1f, n > 0.5f ? 1f : 0f) : Mathf.Lerp(0.92f, 1f, n));
        }
    }
}
