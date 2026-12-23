using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using UnityEngine;

namespace DeepCore.Player
{
    /// <summary>
    /// URP-native FPS CharacterController matching Starter Assets NestedParent_Unpack hierarchy
    /// (PlayerArmature -> PlayerCameraRoot -> Main Camera). Supports WASD, Sprint, Jump, Mouse Look,
    /// [Q] Combat Dash with 0.30s i-frames & FOV kick, live sensitivity, and screen shake toggle.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFPSController : MonoBehaviour
    {
        public static PlayerFPSController Instance { get; private set; }

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 6.5f;
        [SerializeField] private float sprintSpeed = 9.2f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -22f;

        [Header("Combat Dash [Q]")]
        [SerializeField] private float dashSpeed = 19.5f;
        [SerializeField] private float dashDuration = 0.22f;
        [SerializeField] private float dashIframes = 0.30f;
        [SerializeField] private float dashCooldown = 1.80f;
        [SerializeField] private float dashFovBoost = 5.0f;

        [Header("Camera & Hierarchy")]
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float pitchMin = -80f;
        [SerializeField] private float pitchMax = 80f;

        private CharacterController _controller;
        private Camera _cam;
        private float _baseFov = 65f;
        private float _yaw;
        private float _pitch;
        private float _verticalVelocity;
        private Vector3 _cameraRootBaseLocalPos;
        private Vector3 _cameraBaseLocalPos;
        private float _bobPhase;
        private float _footstepTimer;
        private Coroutine _shakeRoutine;

        private float _dashTimer;
        private float _iframeTimer;
        private float _dashCooldownTimer;
        private Vector3 _dashDir;

        public bool IsDashing => _dashTimer > 0f;
        public bool IsInvulnerable => _iframeTimer > 0f;
        public float DashCooldownNormalized => dashCooldown > 0.01f ? Mathf.Clamp01(_dashCooldownTimer / dashCooldown) : 0f;

        private void Awake()
        {
            Instance = this;
            _controller = GetComponent<CharacterController>();
            if (cameraRoot == null && transform.childCount > 0)
                cameraRoot = transform.Find("PlayerCameraRoot");
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
            if (cameraTransform != null)
            {
                _cam = cameraTransform.GetComponent<Camera>();
                if (_cam != null) _baseFov = _cam.fieldOfView;
            }

            if (cameraRoot != null)
                _cameraRootBaseLocalPos = cameraRoot.localPosition;
            if (cameraTransform != null)
                _cameraBaseLocalPos = cameraTransform.localPosition;

            _yaw = transform.eulerAngles.y;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && (gm.CurrentState != GameState.Playing || gm.IsModalOverlayOpen))
                return;

            HandleLook();
            HandleDashInput();
            HandleMovement();
            UpdateDashFov();
        }

        public void TeleportTo(Vector3 worldPosition, float? yawDegrees = null)
        {
            if (_controller != null) _controller.enabled = false;
            transform.position = worldPosition;
            _verticalVelocity = 0f;
            if (yawDegrees.HasValue)
            {
                _yaw = yawDegrees.Value;
                _pitch = 0f;
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                if (cameraRoot != null)
                    cameraRoot.localRotation = Quaternion.identity;
            }
            if (_controller != null) _controller.enabled = true;
        }

        public void LookAtWorldPoint(Vector3 targetWorldPos)
        {
            Vector3 eye = cameraTransform != null ? cameraTransform.position : (transform.position + Vector3.up * 1.6f);
            Vector3 dir = targetWorldPos - eye;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion q = Quaternion.LookRotation(dir.normalized, Vector3.up);
            Vector3 e = q.eulerAngles;
            _yaw = e.y;
            float px = e.x > 180f ? e.x - 360f : e.x;
            _pitch = Mathf.Clamp(px, pitchMin, pitchMax);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraRoot != null)
                cameraRoot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        public void TriggerCameraShake(float amplitude = 0.08f, float duration = 0.14f)
        {
            if (cameraTransform == null) return;
            if (GameManager.Instance != null && GameManager.Instance.ReduceScreenShake)
                return;

            if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
            _shakeRoutine = StartCoroutine(CameraShakeRoutine(amplitude, duration));
        }

        private void HandleLook()
        {
            float sens = GameManager.Instance != null ? GameManager.Instance.MouseSensitivity : 1.0f;
            Vector2 delta = GameInput.GetLookDelta() * sens;

            _yaw += delta.x;
            _pitch = Mathf.Clamp(_pitch - delta.y, pitchMin, pitchMax);

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraRoot != null)
                cameraRoot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            bool grounded = _controller.isGrounded;
            if (grounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            Vector2 moveInput = GameInput.GetMoveAxis();
            float speed = GameInput.IsSprintHeld() ? sprintSpeed : walkSpeed;
            Vector3 moveDir = transform.right * moveInput.x + transform.forward * moveInput.y;

            if (grounded && GameInput.WasJumpPressed())
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

            _verticalVelocity += gravity * Time.deltaTime;
            Vector3 horizontalVel = _dashTimer > 0f ? _dashDir * dashSpeed : moveDir * speed;
            Vector3 velocity = horizontalVel + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            // Subtle movement head-bob (disabled if Reduce Screen Shake is enabled)
            bool isMovingGrounded = grounded && _dashTimer <= 0f && moveInput.sqrMagnitude > 0.05f;
            if (isMovingGrounded)
            {
                _footstepTimer -= Time.deltaTime;
                if (_footstepTimer <= 0f)
                {
                    bool sprinting = GameInput.IsSprintHeld();
                    ProceduralAudioManager.Instance?.PlayFootstep(sprinting);
                    _footstepTimer = sprinting ? 0.34f : 0.48f;
                }
            }
            else
            {
                _footstepTimer = Mathf.Min(_footstepTimer, 0.12f);
            }

            if (cameraRoot != null)
            {
                bool reduceShake = GameManager.Instance != null && GameManager.Instance.ReduceScreenShake;
                if (!reduceShake && grounded && moveInput.sqrMagnitude > 0.05f)
                {
                    _bobPhase += Time.deltaTime * (GameInput.IsSprintHeld() ? 13f : 9.5f);
                    float offsetY = Mathf.Sin(_bobPhase) * 0.035f;
                    cameraRoot.localPosition = _cameraRootBaseLocalPos + new Vector3(0f, offsetY, 0f);
                }
                else
                {
                    cameraRoot.localPosition = Vector3.Lerp(
                        cameraRoot.localPosition, _cameraRootBaseLocalPos, Time.deltaTime * 10f);
                }
            }
        }

        private IEnumerator CameraShakeRoutine(float amplitude, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damp = 1f - Mathf.Clamp01(elapsed / duration);
                Vector3 offset = Random.insideUnitSphere * (amplitude * damp);
                offset.z = 0f;
                if (cameraTransform != null)
                    cameraTransform.localPosition = _cameraBaseLocalPos + offset;
                yield return null;
            }
            if (cameraTransform != null)
                cameraTransform.localPosition = _cameraBaseLocalPos;
        }

        private void HandleDashInput()
        {
            float dt = Time.deltaTime;
            if (_dashTimer > 0f) _dashTimer = Mathf.Max(0f, _dashTimer - dt);
            if (_iframeTimer > 0f) _iframeTimer = Mathf.Max(0f, _iframeTimer - dt);
            if (_dashCooldownTimer > 0f) _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - dt);

            if (_dashCooldownTimer <= 0f && GameInput.WasDashPressed())
            {
                Vector2 moveInput = GameInput.GetMoveAxis();
                Vector3 dir = (transform.right * moveInput.x + transform.forward * moveInput.y);
                _dashDir = dir.sqrMagnitude > 0.04f ? dir.normalized : transform.forward;
                _dashTimer = dashDuration;
                _iframeTimer = dashIframes;
                _dashCooldownTimer = dashCooldown;
                ProceduralAudioManager.Instance?.PlayDashWhoosh();
            }
        }

        private void UpdateDashFov()
        {
            if (_cam == null)
            {
                if (cameraTransform != null) _cam = cameraTransform.GetComponent<Camera>();
                if (_cam != null) _baseFov = _cam.fieldOfView;
                else return;
            }

            if (GameManager.Instance != null)
                _baseFov = GameManager.Instance.FieldOfView;
            float targetFov = _dashTimer > 0f ? (_baseFov + dashFovBoost) : _baseFov;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 16f);
        }
    }
}
