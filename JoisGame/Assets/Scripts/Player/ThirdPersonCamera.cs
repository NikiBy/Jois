using UnityEngine;
using UnityEngine.EventSystems;
using Jois.UI;
#if UNITY_WEBGL
using UnityEngine.Rendering.Universal;
#endif
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Jois.Player
{
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Distance & Offset")]
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);
        [SerializeField] private float distance = 5f;
        [SerializeField] private float minDistance = 2f;
        [SerializeField] private float maxDistance = 10f;

        [Header("Sensitivity")]
        [SerializeField, Range(0.1f, 10f)] private float mouseSensitivity = 1.5f;
        [SerializeField] private float minPitch = -20f;
        [SerializeField] private float maxPitch = 60f;

        [Header("Smoothing")]
        [SerializeField] private float smoothTime = 0.04f;

        private float yaw = 0f;
        private float pitch = 15f;
        private float currentYaw = 0f;
        private float currentPitch = 15f;
        private float yawVelocity = 0f;
        private float pitchVelocity = 0f;
        private int ignoreMouseFrames = 0;

        private void Start()
        {
            if (target == null)
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }

            Vector3 angles = transform.eulerAngles;
            yaw = angles.y;
            pitch = angles.x > 180f ? angles.x - 360f : angles.x;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            currentYaw = yaw;
            currentPitch = pitch;

            // Disable URP PostProcessing & HDR on WebGL to prevent stripped UberPost shader black screen
#if UNITY_WEBGL
            var cam = GetComponent<Camera>();
            if (cam != null) cam.allowHDR = false;
            var urpCamData = GetComponent<UniversalAdditionalCameraData>();
            if (urpCamData != null) urpCamData.renderPostProcessing = false;
#endif

            SetCursorState(true);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            HandleInput();

            currentYaw = Mathf.SmoothDampAngle(currentYaw, yaw, ref yawVelocity, smoothTime);
            currentPitch = Mathf.SmoothDampAngle(currentPitch, pitch, ref pitchVelocity, smoothTime);

            Quaternion rotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
            Vector3 targetPosition = target.position + targetOffset;
            Vector3 desiredPosition = targetPosition - (rotation * Vector3.forward * distance);

            transform.position = desiredPosition;
            transform.LookAt(targetPosition);
        }

        private void HandleInput()
        {
            if (LessonUI.Instance != null && LessonUI.Instance.IsWindowOpen) return;

            // Allow clicking canvas (outside UI buttons) to lock pointer in WebGL/Desktop
            if (Cursor.lockState != CursorLockMode.Locked)
            {
#if ENABLE_INPUT_SYSTEM
                bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
                bool clicked = Input.GetMouseButtonDown(0);
#endif
                if (clicked && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                {
                    SetCursorState(true);
                }
            }

            Vector2 mouseDelta = GetMouseDelta();

            yaw += mouseDelta.x * mouseSensitivity;
            pitch -= mouseDelta.y * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            // Scroll wheel zoom
            float scroll = GetScrollInput();
            if (Mathf.Abs(scroll) > 0.01f)
            {
                distance = Mathf.Clamp(distance - scroll * 0.5f, minDistance, maxDistance);
            }

            // Toggle cursor lock with Escape
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ToggleCursor();
            }
#else
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ToggleCursor();
            }
#endif
        }

        private Vector2 GetMouseDelta()
        {
            if (ignoreMouseFrames > 0)
            {
                ignoreMouseFrames--;
                return Vector2.zero;
            }

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 rawDelta = Mouse.current.delta.ReadValue();
                // Reject single-frame Pointer Lock warp/recenter spikes (>220px in one frame)
                if (rawDelta.sqrMagnitude > 220f * 220f)
                {
                    return Vector2.zero;
                }
                return Vector2.ClampMagnitude(rawDelta * 0.1f, 15f);
            }
            return Vector2.zero;
#else
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 raw = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
                if (raw.sqrMagnitude > 22f * 22f) return Vector2.zero;
                return Vector2.ClampMagnitude(raw, 15f);
            }
            return Vector2.zero;
#endif
        }

        private float GetScrollInput()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            {
                return Mouse.current.scroll.ReadValue().y * 0.01f;
            }
            return 0f;
#else
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                return Input.GetAxis("Mouse ScrollWheel") * 10f;
            }
            return 0f;
#endif
        }

        public void SetCursorState(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            if (locked)
            {
                // Ignore the cursor-centering delta spike when Pointer Lock engages
                ignoreMouseFrames = 3;
            }
        }

        private void ToggleCursor()
        {
            bool isLocked = Cursor.lockState == CursorLockMode.Locked;
            SetCursorState(!isLocked);
        }
    }
}
