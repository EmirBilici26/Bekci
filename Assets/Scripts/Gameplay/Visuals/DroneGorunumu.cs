using Bekci.AI;
using Bekci.NPC;
using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// Güvenlik drone'unun görünüşü: havada süzülme, hıza göre yatma, dönen pervaneler ve duruma göre ışık rengi.
    /// Karar vermez, yalnızca GuardAI'ı (Görev 2) ya da FlockDrone'u (Görev 4) okur. Kapalıyken yere iner ve söner.
    /// </summary>
    public class DroneGorunumu : MonoBehaviour
    {
        public GuardAI guard;
        [Tooltip("Sürü drone'uysa (Görev 4) guard yerine bu dolu")]
        public FlockDrone flock;
        public Vehicle vehicle;
        public Transform body;
        public Transform[] rotors;
        [Tooltip("Duruma göre renk değiştiren parlak parçalar")]
        public Renderer[] glow;
        public Light scanLight;
        public Light statusLight;

        [Header("Hareket")]
        public float hoverHeight = 1.35f;
        public float landedHeight = 0.3f;
        public float bobHeight = 0.07f;
        public float maxTilt = 16f;
        public float rotorSpeed = 1500f;

        [Header("Durum renkleri")]
        [ColorUsage(false, true)] public Color patrol = new Color(0.15f, 0.65f, 1f) * 3f;
        [ColorUsage(false, true)] public Color suspicious = new Color(1f, 0.65f, 0.05f) * 3f;
        [ColorUsage(false, true)] public Color chase = new Color(1f, 0.06f, 0.04f) * 4f;
        [ColorUsage(false, true)] public Color search = new Color(1f, 0.25f, 0.75f) * 3f;
        [ColorUsage(false, true)] public Color charging = new Color(0.2f, 1f, 0.4f) * 3f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        float power, seed, scanIntensity, statusIntensity;
        Color shown;
        Vector2 tilt;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            seed = Mathf.Abs(transform.position.x * 1.7f + transform.position.z);
            shown = patrol;
            if (scanLight) scanIntensity = scanLight.intensity;
            if (statusLight) statusIntensity = statusLight.intensity;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if ((guard == null && flock == null) || body == null) return;

            bool flying = guard != null ? guard.Active : !flock.Docked;
            power = Mathf.MoveTowards(power, flying ? 1f : 0f, dt / 1.2f);
            float eased = Mathf.SmoothStep(0f, 1f, power);

            // Gittiği yöne yatar, havada hafifçe salınır
            Vector3 local = vehicle != null ? transform.InverseTransformDirection(vehicle.Velocity) : Vector3.zero;
            Vector2 want = new Vector2(local.z, -local.x) / 5f * maxTilt;
            tilt = Vector2.Lerp(tilt, Vector2.ClampMagnitude(want, maxTilt), 1f - Mathf.Exp(-6f * dt));
            float bob = Mathf.Sin(Time.time * 2.1f + seed) * bobHeight * eased;
            body.localPosition = Vector3.up * (Mathf.Lerp(landedHeight, hoverHeight, eased) + bob);
            body.localRotation = Quaternion.Euler(tilt.x * eased, 0f, tilt.y * eased + Mathf.Sin(Time.time * 1.3f + seed) * 2f * eased);

            for (int i = 0; i < rotors.Length; i++)
                rotors[i].Rotate(0f, (i % 2 == 0 ? 1f : -1f) * rotorSpeed * eased * dt, 0f, Space.Self);

            shown = Color.Lerp(shown, StateColor(), 1f - Mathf.Exp(-10f * dt));
            float pulse = guard != null && guard.FSM.Current == guard.Chase ? 0.65f + 0.35f * Mathf.Sin(Time.time * 18f) : 1f;
            Color c = shown * ((flock != null ? 1f : eased) * pulse); // istasyondaki drone yeşil yanmaya devam eder
            block.SetColor(EmissionId, c);
            foreach (var r in glow) r.SetPropertyBlock(block);

            Color lightColor = shown / Mathf.Max(0.001f, shown.maxColorComponent);
            SetLight(scanLight, Color.Lerp(lightColor, Color.white, 0.25f), scanIntensity * eased, eased);
            SetLight(statusLight, lightColor, statusIntensity * eased * pulse, eased);
        }

        static void SetLight(Light l, Color color, float intensity, float power)
        {
            if (!l) return;
            l.color = color;
            l.intensity = intensity;
            l.enabled = power > 0.01f;
        }

        Color StateColor()
        {
            if (guard == null) return flock.Docked ? charging : flock.Threatened ? suspicious : patrol;
            var state = guard.FSM.Current;
            return state == guard.Chase ? chase : state == guard.Search ? search : state == guard.Suspicious ? suspicious : patrol;
        }
    }
}
