using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// İskeletsiz karakter için kodla yürüme / koşma / nefes alma animasyonu.
    /// Hızı kök nesnenin yer değiştirmesinden ölçer; oyuncuda da NPC'de de aynı bileşen çalışır.
    /// </summary>
    public class KarakterAnimasyonu : MonoBehaviour
    {
        [Header("Parçalar")]
        public Transform model;
        public Transform torso, head;
        public Transform armL, armR, foreArmL, foreArmR;
        public Transform legL, legR, shinL, shinR;

        [Header("Adım")]
        [Tooltip("Bir tam adım döngüsünde alınan yol (birim)")]
        [Min(0.1f)] public float strideLength = 1.9f;
        [Min(0.1f)] public float runSpeed = 6.5f;
        public float legSwing = 34f;
        public float armSwing = 30f;
        public float kneeBend = 55f;
        public float bobHeight = 0.05f;
        public float runLean = 11f;
        [Tooltip("Sağ kol feneri ileri tutsun")]
        public bool holdsFlashlight = true;

        Vector3 lastPosition;
        Vector3 modelRest;
        float speed, phase, amount, bank;
        float lastYaw;

        void Awake() { if (model != null) modelRest = model.localPosition; }

        void OnEnable()
        {
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || model == null) return;

            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            delta.y = 0f;
            float measured = delta.magnitude / dt;
            if (measured > 20f) measured = 0f; // ışınlanma
            speed = Mathf.Lerp(speed, measured, 1f - Mathf.Exp(-12f * dt));

            float yaw = transform.eulerAngles.y;
            float turn = Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -360f, 360f);
            lastYaw = yaw;

            float run = Mathf.Clamp01(speed / runSpeed);
            amount = Mathf.MoveTowards(amount, speed > 0.15f ? 1f : 0f, dt / 0.25f);
            // Adım boyu koşarken uzar: ayaklar kaymasın, bacaklar da pervane gibi dönmesin
            phase += speed / (strideLength * Mathf.Lerp(0.85f, 1.45f, run)) * Mathf.PI * 2f * dt;
            bank = Mathf.Lerp(bank, -turn / 360f * 7f * run, 1f - Mathf.Exp(-8f * dt));

            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float legA = legSwing * Mathf.Lerp(0.7f, 1.25f, run) * amount;
            float armA = armSwing * Mathf.Lerp(0.6f, 1.4f, run) * amount;
            float breath = Mathf.Sin(Time.time * 1.9f);

            Set(legL, s * -legA);
            Set(legR, s * legA);
            Set(shinL, Mathf.Max(0f, c) * kneeBend * Mathf.Lerp(0.6f, 1.3f, run) * amount + 2f);
            Set(shinR, Mathf.Max(0f, -c) * kneeBend * Mathf.Lerp(0.6f, 1.3f, run) * amount + 2f);

            if (armL) armL.localRotation = Quaternion.Euler(s * armA, 0f, -7f - breath * 1.2f);
            Set(foreArmL, -Mathf.Lerp(12f, 70f, run) * amount - 10f);
            if (holdsFlashlight)
            {
                if (armR) armR.localRotation = Quaternion.Euler(-18f - s * armA * 0.2f, 0f, 6f + breath);
                Set(foreArmR, -62f);
            }
            else
            {
                if (armR) armR.localRotation = Quaternion.Euler(-s * armA, 0f, 7f + breath * 1.2f);
                Set(foreArmR, -Mathf.Lerp(12f, 70f, run) * amount - 10f);
            }

            float bob = Mathf.Abs(c) * bobHeight * Mathf.Lerp(0.6f, 1.5f, run) * amount;
            model.localPosition = modelRest + Vector3.up * bob;
            model.localRotation = Quaternion.Euler(runLean * run * amount, 0f, bank + s * 1.5f * amount);
            if (torso)
            {
                torso.localRotation = Quaternion.Euler(0f, s * 6f * amount, 0f);
                torso.localScale = new Vector3(1f, 1f + breath * 0.008f, 1f + breath * 0.012f);
            }
            // Baş gövdenin salınımını dengeler; dururken yavaşça etrafa bakar
            if (head)
            {
                float look = Mathf.Sin(Time.time * 0.55f) * Mathf.Sin(Time.time * 0.23f) * 28f * (1f - amount);
                head.localRotation = Quaternion.Euler(-runLean * run * 0.7f * amount, look - s * 5f * amount, 0f);
            }
        }

        static void Set(Transform t, float pitch)
        {
            if (t) t.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
