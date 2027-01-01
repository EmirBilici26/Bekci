using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>Oyuncuyu yukarıdan-çapraz (izometrik benzeri) açıyla izleyen kamera.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 17f, -11f);
        [Min(0f)] public float smoothTime = 0.15f;

        Vector3 velocity;

        void LateUpdate()
        {
            if (target == null) return;
            MoveTo(Vector3.SmoothDamp(transform.position, target.position + offset, ref velocity, smoothTime));
        }

        /// <summary>Yumuşatmadan hemen hedefe geç (sahne kurulurken).</summary>
        public void SnapToTarget()
        {
            if (target == null) return;
            velocity = Vector3.zero;
            MoveTo(target.position + offset);
        }

        /// <summary>Konuma geç ve hedefe bak.</summary>
        void MoveTo(Vector3 position)
        {
            transform.position = position;
            transform.rotation = Quaternion.LookRotation(target.position + Vector3.up - position);
        }
    }
}
