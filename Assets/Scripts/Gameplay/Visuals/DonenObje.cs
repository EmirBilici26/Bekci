using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>Sergilenen parça (elmas): yerinde döner ve hafifçe yükselip alçalır.</summary>
    public class DonenObje : MonoBehaviour
    {
        public float degreesPerSecond = 40f;
        public float bobHeight = 0.08f;
        public float bobSpeed = 1.6f;
        Vector3 rest;

        void Awake() => rest = transform.localPosition;

        void Update()
        {
            transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
            transform.localPosition = rest + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        }
    }
}
