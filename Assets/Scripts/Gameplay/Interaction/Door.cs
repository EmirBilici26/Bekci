using System;
using Bekci.AI;
using UnityEngine;

namespace Bekci.Oyun
{
    /// <summary>
    /// Açılır kapanır kapı. Kapalıyken Engel katmanındaki BoxCollider yolu keser.
    /// Durumu değişince GridGraph'a "bu bölgeyi yeniden tara" der (graf değişti olayı, Y-04).
    /// Bölge kapıları kilitli başlar; görev bitince QuestManager kilidi açar.
    /// </summary>
    public class Door : MonoBehaviour, IInteractable, IAIDebugDrawable
    {
        public string doorName = "Kapı";
        public bool isOpen;
        public bool locked;
        [Tooltip("Oyuncu E ile açıp kapatabilir mi? (Bölge kapıları: hayır)")]
        public bool playerCanToggle = true;

        [Header("Parçalar")]
        public BoxCollider blocker;
        public Transform panel;
        [Min(0.1f)] public float animationSpeed = 6f;

        public event Action<Door> Changed;

        Vector3 panelClosedLocal;
        Vector3 panelOpenLocal;
        Bounds worldBounds;

        public Vector3 InteractPosition => transform.position;
        public bool CanInteract => playerCanToggle;
        public string Prompt => locked ? $"{doorName} (kilitli)" : $"{doorName}: {(isOpen ? "kapat" : "aç")}";

        void Awake()
        {
            if (blocker == null) blocker = GetComponent<BoxCollider>();
            // Bounds'ı collider kapalıyken de bilmek için elle hesapla
            Transform t = blocker.transform;
            Vector3 size = Vector3.Scale(blocker.size, t.lossyScale);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            worldBounds = new Bounds(t.TransformPoint(blocker.center), size);

            if (panel != null)
            {
                panelClosedLocal = panel.localPosition;
                panelOpenLocal = panelClosedLocal + Vector3.down * (size.y + 0.05f);
                panel.localPosition = isOpen ? panelOpenLocal : panelClosedLocal;
            }
            blocker.enabled = !isOpen;
        }

        void OnEnable()
        {
            Interactables.Register(this);
            AIDebugView.Register(this);
        }

        void OnDisable()
        {
            Interactables.Unregister(this);
            AIDebugView.Unregister(this);
        }

        void Update()
        {
            if (panel == null) return;
            Vector3 target = isOpen ? panelOpenLocal : panelClosedLocal;
            panel.localPosition = Vector3.MoveTowards(panel.localPosition, target, animationSpeed * Time.deltaTime);
        }

        public void Interact(PlayerController player)
        {
            if (locked)
            {
                QuestManager.Instance?.ShowMessage($"{doorName} kilitli.", 1.5f);
                return;
            }
            SetOpen(!isOpen);
        }

        public void SetOpen(bool open)
        {
            if (isOpen == open) return;
            isOpen = open;
            blocker.enabled = !open;
            Debug.Log($"[Kapı] {doorName} {(open ? "açıldı" : "kapandı")}");
            if (GridGraph.Instance != null) GridGraph.Instance.UpdateArea(worldBounds);
            Changed?.Invoke(this);
        }

        public void Unlock(bool openNow)
        {
            locked = false;
            if (openNow) SetOpen(true);
        }

        public void DrawDebug(AIDebugDraw draw)
        {
            Color c = isOpen ? new Color(0.3f, 1f, 0.3f) : (locked ? new Color(1f, 0.3f, 0.3f) : new Color(1f, 0.7f, 0.2f));
            draw.Label(transform.position + Vector3.up * 3f,
                $"{doorName}: {(isOpen ? "açık" : "kapalı")}{(locked ? " (kilitli)" : "")}", c);
        }
    }
}
