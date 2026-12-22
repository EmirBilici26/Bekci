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
            Vector3 desired = target.position + offset;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
            transform.rotation = Quaternion.LookRotation(target.position + Vector3.up - transform.position);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation(target.position + Vector3.up - transform.position);
            velocity = Vector3.zero;
        }
    }
}
