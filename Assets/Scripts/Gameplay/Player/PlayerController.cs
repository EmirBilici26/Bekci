using Bekci.AI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Bekci.Oyun
{
    /// <summary>
    /// Oyuncu: Move, Sprint, Interact (yalnızca Input System, .inputactions dosyası).
    /// Koşan oyuncu belirli aralıklarla ses olayı üretir (NoiseSystem); sessiz yürüyen üretmez.
    /// Hareket kameraya göredir (izometrik kamera).
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerHealth))]
    public class PlayerController : AIBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Girdi")]
        public InputActionAsset actions;
        public Transform cameraTransform;

        [Header("Hareket")]
        [Min(0f)] public float walkSpeed = 3.5f;
        [Min(0f)] public float sprintSpeed = 6.5f;
        [Min(0f)] public float acceleration = 25f;
        public float gravity = -20f;
        [Min(0f)] public float turnSpeed = 720f;

        [Header("Ses (koşma)")]
        [Tooltip("Koşarken kaç saniyede bir ses olayı üretilsin")]
        [Min(0.05f)] public float noiseInterval = 0.3f;
        [Min(0f)] public float sprintLoudness = 1f;
        [Tooltip("Ses olaylarını Console'a yaz (Y-01 bitti ölçütü)")]
        public bool logNoise = true;

        [Header("Etkileşim")]
        [Min(0f)] public float interactRange = 2.2f;

        public Vector3 Velocity { get; private set; }
        public bool IsSprinting { get; private set; }
        public IInteractable Focused { get; private set; }
        public PlayerHealth Health { get; private set; }
        /// <summary>Görev başarısızlığı vb. sırasında girdiyi kilitle.</summary>
        public bool InputLocked { get; set; }

        CharacterController controller;
        InputAction moveAction, sprintAction, interactAction;
        // İvmelenme bu değerden sürdürülür. controller.velocity'den geri okunmamalı: yüksek FPS'te ilk adım
        // minMoveDistance'ın altında kalıp yok sayılır, hız her kare sıfırlanır ve oyuncu hiç kalkamaz.
        Vector3 horizontalVelocity;
        float verticalSpeed, noiseTimer, lastNoiseLogTime = -10f;

        void Awake()
        {
            Instance = this;
            controller = GetComponent<CharacterController>();
            Health = GetComponent<PlayerHealth>();
            if (actions != null)
            {
                moveAction = actions.FindAction("Player/Move", true);
                sprintAction = actions.FindAction("Player/Sprint", true);
                interactAction = actions.FindAction("Player/Interact", true);
            }
            else Debug.LogError("[Oyuncu] InputActionAsset atanmadı (Assets/Input/PlayerControls.inputactions).");
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            // NPC'ler oyuncuyu fiziksel olarak itmesin / önünü kesmesin (yakalama mesafe ile ölçülüyor)
            int npcLayer = LayerMask.NameToLayer("NPC");
            if (npcLayer >= 0) Physics.IgnoreLayerCollision(gameObject.layer, npcLayer, true);
        }

        protected override void OnEnable() { base.OnEnable(); moveAction?.actionMap.Enable(); }
        protected override void OnDisable() { base.OnDisable(); moveAction?.actionMap.Disable(); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector2 input = (!InputLocked && moveAction != null) ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            input = Vector2.ClampMagnitude(input, 1f);
            bool wantsSprint = !InputLocked && sprintAction != null && sprintAction.IsPressed();

            // Kameraya göre yön
            Vector3 forward = Vector3.forward, right = Vector3.right;
            if (cameraTransform != null)
            {
                forward = cameraTransform.forward.Flat().normalized;
                right = cameraTransform.right.Flat().normalized;
            }
            Vector3 wishDir = forward * input.y + right * input.x;

            Vector3 targetVelocity = wishDir * (wantsSprint ? sprintSpeed : walkSpeed);
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * dt);

            // Yerdeyken aşağı bastır: koşarak rampadan inerken havalanmasın
            verticalSpeed = controller.isGrounded ? -4f : verticalSpeed + gravity * dt;
            controller.Move((horizontalVelocity + Vector3.up * verticalSpeed) * dt);
            Velocity = controller.velocity.Flat();

            if (horizontalVelocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(horizontalVelocity), turnSpeed * dt);

            IsSprinting = wantsSprint && Velocity.magnitude > walkSpeed + 0.2f;
            UpdateNoise(dt);
            UpdateInteraction();
        }

        void UpdateNoise(float dt)
        {
            if (!IsSprinting) { noiseTimer = 0f; return; }
            noiseTimer -= dt;
            if (noiseTimer > 0f) return;
            noiseTimer = noiseInterval;
            NoiseSystem.Emit(transform.position, sprintLoudness, gameObject);
            if (logNoise && Time.time - lastNoiseLogTime > 1f)
            {
                lastNoiseLogTime = Time.time;
                Debug.Log($"[Ses] Oyuncu koşuyor: konum {transform.position:F1}, şiddet {sprintLoudness}");
            }
        }

        void UpdateInteraction()
        {
            Focused = null;
            float best = interactRange;
            foreach (var it in Interactables.All)
            {
                if (!it.CanInteract) continue;
                float d = transform.position.FlatDistance(it.InteractPosition);
                if (d <= best) { best = d; Focused = it; }
            }
            if (Focused != null && !InputLocked && interactAction != null && interactAction.WasPressedThisFrame())
                Focused.Interact(this);
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            Velocity = horizontalVelocity = Vector3.zero;
            verticalSpeed = 0f;
        }

        public override void DrawDebug(AIDebugDraw draw)
        {
            draw.Label(transform.position + Vector3.up * 2.3f,
                IsSprinting ? "Oyuncu: koşuyor (ses!)" : "Oyuncu: yürüyor", IsSprinting ? new Color(1f, 0.6f, 0.2f) : Color.white);
            foreach (var n in NoiseSystem.Recent)
            {
                float age = Time.time - n.time;
                if (age > NoiseSystem.RecentLifetime) continue;
                draw.Circle(n.position + Vector3.up * 0.1f, 0.5f + age * 4f, new Color(1f, 0.6f, 0.2f, 1f - age / NoiseSystem.RecentLifetime), 16);
            }
        }
    }
}
