using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Ses olayı biçimi (ilk gün anlaşılan arayüz): konum, şiddet, kaynak, zaman.
    /// loudness 1 = normal koşma sesi; Hearing yarıçapı bununla çarpılır.
    /// </summary>
    public struct NoiseEvent
    {
        public Vector3 position;
        public float loudness;
        public GameObject source;
        public float time;
    }

    /// <summary>
    /// Ses olaylarının dağıtıcısı. Oyuncu koşunca Emit çağırır; tüm Hearing bileşenleri dinler.
    /// </summary>
    public static class NoiseSystem
    {
        public static event Action<NoiseEvent> NoiseEmitted;

        /// <summary>F1 görünümü için son sesler (kısa süre ekranda halka olarak çizilir).</summary>
        public static readonly List<NoiseEvent> Recent = new List<NoiseEvent>();
        public const float RecentLifetime = 0.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            NoiseEmitted = null;
            Recent.Clear();
        }

        public static void Emit(Vector3 position, float loudness, GameObject source)
        {
            var e = new NoiseEvent { position = position, loudness = loudness, source = source, time = Time.time };
            Recent.Add(e);
            if (Recent.Count > 32) Recent.RemoveAt(0);
            NoiseEmitted?.Invoke(e);
        }
    }
}
