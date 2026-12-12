using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Grafkom.SpaceShooter.Player
{
    /// <summary>
    /// First-person walking controller for exploring the Orbital Hangar on foot.
    /// Controls: W/A/S/D walk, Left Shift sprint, Space jump, Mouse look.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonWalker : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5.5f;
        [SerializeField] private float sprintSpeed = 9.0f;
        [SerializeField] private float jumpHeight = 1.4f;
        [SerializeField] private float gravity = -18f;

        [Header("Mouse Look")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] [Range(0.1f, 8f)] private float mouseSensitivity = 2.0f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        private CharacterController _controller;
        private float _verticalVelocity;
        private float _pitch;
        private float _stepDistanceAccum;
        private bool _wasGrounded = true;

        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float JumpHeight => jumpHeight;
        public float MouseSensitivity => mouseSensitivity;
        public bool IsSprinting { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (cameraPivot == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam == null) cam = EnsureFallbackFirstPersonCamera();
                if (cam != null) cameraPivot = cam.transform;
            }

            if (cameraPivot != null)
            {
                float startPitch = cameraPivot.localEulerAngles.x;
                if (startPitch > 180f) startPitch -= 360f;
                _pitch = Mathf.Clamp(startPitch, minPitch, maxPitch);
            }
        }

        private Camera EnsureFallbackFirstPersonCamera()
        {
            Camera existing = Camera.main;
            if (existing != null)
            {
                existing.transform.SetParent(transform, false);
                existing.transform.localPosition = new Vector3(0f, 1.65f, 0f);
                existing.transform.localRotation = Quaternion.identity;
                return existing;
            }

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(transform, false);
            camObj.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            camObj.transform.localRotation = Quaternion.identity;

            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 2000f;
            cam.fieldOfView = 60f;
            camObj.AddComponent<AudioListener>();

            var camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var showcase = camObj.AddComponent<CameraShowcaseController>();
            Volume vol = FindFirstObjectByType<Volume>();
            GameObject spotsRoot = GameObject.Find("03_Camera_Showcase_Spots");
            if (spotsRoot != null)
            {
                Transform s1 = spotsRoot.transform.Find("CamSpot_Outpost_Establishing");
                Transform s2 = spotsRoot.transform.Find("CamSpot_Materials_And_Crystal_CloseUp");
                Transform s3 = spotsRoot.transform.Find("CamSpot_Sector_Overview");
                showcase.Configure(
                    new[]
                    {
                        new CameraShowcaseAngle { label = "Hangar Wide", viewpoint = s1, fieldOfView = 58f, enableDepthOfField = false },
                        new CameraShowcaseAngle { label = "Crystal Close-Up", viewpoint = s2, fieldOfView = 45f, enableDepthOfField = true },
                        new CameraShowcaseAngle { label = "Sector Overview", viewpoint = s3, fieldOfView = 62f, enableDepthOfField = false }
                    },
                    vol,
                    enableVKeyCycle: true
                );
            }

            return cam;
        }

        private void Update()
        {
            if (!GameMenuController.IsPlaying) return;

            HandleMouseLook();
            HandleMovement();
        }

        public void ConfigureCameraPivot(Transform pivot)
        {
            cameraPivot = pivot;
        }

        public void ResetView()
        {
            _pitch = 0f;
            if (cameraPivot != null)
            {
                cameraPivot.localPosition = new Vector3(0f, 1.65f, 0f);
                cameraPivot.localRotation = Quaternion.identity;
            }
        }

        private void HandleMouseLook()
        {
            // Skip mouse look if Showcase Camera Override is active
            if (cameraPivot != null && cameraPivot.TryGetComponent(out CameraShowcaseController showcase) && showcase.ActiveAngleIndex >= 0)
            {
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 delta = mouse.delta.ReadValue();
            if (delta.sqrMagnitude < 0.001f) return;

            float scale = mouseSensitivity * GameSettings.MouseSensitivityMultiplier * 0.1f;
            transform.Rotate(Vector3.up, delta.x * scale, Space.Self);

            float pitchInvert = GameSettings.InvertPitch ? 1f : -1f;
            _pitch = Mathf.Clamp(_pitch + delta.y * scale * pitchInvert, minPitch, maxPitch);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void HandleMovement()
        {
            Keyboard kb = Keyboard.current;
            Vector2 moveInput = Vector2.zero;
            bool jumpPressed = false;
            IsSprinting = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed) moveInput.x -= 1f;
                if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

                IsSprinting = kb.leftShiftKey.isPressed;
                jumpPressed = kb.spaceKey.wasPressedThisFrame;
            }

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            if (jumpPressed && _controller.isGrounded)
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                SoundManager.PlayFootstep(sprinting: true);
            }

            _verticalVelocity += gravity * Time.deltaTime;

            float speed = IsSprinting ? sprintSpeed : walkSpeed;
            Vector3 moveDir = transform.right * moveInput.x + transform.forward * moveInput.y;
            Vector3 velocity = moveDir * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            bool grounded = _controller.isGrounded;
            if (! _wasGrounded && grounded)
            {
                SoundManager.PlayFootstep(sprinting: true);
                _stepDistanceAccum = 0f;
            }
            else if (grounded && moveInput.sqrMagnitude > 0.05f)
            {
                _stepDistanceAccum += speed * Time.deltaTime;
                float stepStride = IsSprinting ? 2.25f : 1.75f;
                if (_stepDistanceAccum >= stepStride)
                {
                    _stepDistanceAccum = 0f;
                    SoundManager.PlayFootstep(IsSprinting);
                }
            }
            _wasGrounded = grounded;
        }
    }
}
