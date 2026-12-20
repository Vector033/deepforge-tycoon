using System.Collections;
using DeepCore.Core;
using UnityEngine;

namespace DeepCore.Player
{
    /// <summary>
    /// URP-native FPS CharacterController matching Starter Assets NestedParent_Unpack hierarchy
    /// (PlayerArmature -> PlayerCameraRoot -> Main Camera). Supports WASD, Sprint, Jump, Mouse Look,
    /// live sensitivity, and screen shake toggle.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFPSController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 6.5f;
        [SerializeField] private float sprintSpeed = 9.2f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -22f;

        [Header("Camera & Hierarchy")]
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float pitchMin = -80f;
        [SerializeField] private float pitchMax = 80f;

        private CharacterController _controller;
        private float _yaw;
        private float _pitch;
        private float _verticalVelocity;
        private Vector3 _cameraRootBaseLocalPos;
        private Vector3 _cameraBaseLocalPos;
        private float _bobPhase;
        private Coroutine _shakeRoutine;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (cameraRoot == null && transform.childCount > 0)
                cameraRoot = transform.Find("PlayerCameraRoot");
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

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
            HandleMovement();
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
            Vector3 velocity = moveDir * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            // Subtle movement head-bob (disabled if Reduce Screen Shake is enabled)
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
    }
}
