using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Grafkom.SpaceShooter.Player
{
    public enum FlightCameraMode
    {
        ThirdPerson = 0,
        CrosshairOnly = 1
    }

    /// <summary>
    /// Flight camera supporting 2 modes ([V]): Third-Person Chase and Crosshair View (Nose Cam),
    /// plus Hold [C] + Mouse Free Look in Third-Person mode.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PlayerCameraFollow : MonoBehaviour
    {
        [Header("Target & Mode")]
        [SerializeField] private Transform target;
        [SerializeField] private FlightCameraMode cameraMode = FlightCameraMode.ThirdPerson;

        [Header("Mouse Free Look (Hold C)")]
        [SerializeField] private bool enableMouseLook = true;
        [SerializeField] [Range(0.1f, 8f)] private float mouseSensitivity = 2.0f;
        [SerializeField] private float minPitchAngle = -42f;
        [SerializeField] private float maxPitchAngle = 55f;
        [SerializeField] private float recenterSpeed = 4.5f;

        [Header("Third-Person & Crosshair Offsets")]
        [SerializeField] private Vector3 normalOffset = new Vector3(0f, 2.1f, -10.5f);
        [SerializeField] private Vector3 aimOffset = new Vector3(0f, 1.45f, -7.8f);
        [SerializeField] private Vector3 lookAheadOffset = new Vector3(0f, 0.6f, 18f);
        [SerializeField] private Vector3 noseCrosshairOffset = new Vector3(0f, 0.45f, 3.35f);

        [Header("Damping & FOV")]
        [SerializeField] private float positionSmooth = 10f;
        [SerializeField] private float rotationSmooth = 8f;
        [SerializeField] private float normalFov = 60f;
        [SerializeField] private float boostFov = 75f;
        [SerializeField] private float brakeFov = 54f;
        [SerializeField] private float aimFov = 44f;
        [SerializeField] private float fovSmooth = 8f;

        [Header("Camera Shake & Boost Surge")]
        [SerializeField] private float traumaDecay = 1.9f;
        [SerializeField] private float maxShakePosOffset = 0.42f;
        [SerializeField] private float maxShakeAngle = 2.6f;
        [SerializeField] private float boostLensDistortion = -0.18f;
        [SerializeField] private float boostChromaticPeak = 0.24f;

        private static PlayerCameraFollow _activeInstance;

        private Camera _cam;
        private PlayerFlightController _flight;
        private GameObject _externalShipModel;
        private Vector3 _currentOffset;
        private Vector3 _unshakenPos;
        private Quaternion _unshakenRot;
        private bool _hasUnshakenState;
        private float _lookYaw;
        private float _lookPitch;
        private string _toastMessage;
        private float _toastClearTime;

        private float _trauma;
        private float _boostRumble;
        private float _boostSurge;
        private float _shakeSeed;
        private LensDistortion _lensDistortion;
        private ChromaticAberration _chromaticAberration;
        private bool _postFxBound;

        public FlightCameraMode CurrentMode => cameraMode;
        public string ModeToastMessage => Time.unscaledTime < _toastClearTime ? _toastMessage : string.Empty;

        public string CurrentModeLabel
        {
            get
            {
                switch (cameraMode)
                {
                    case FlightCameraMode.ThirdPerson: return "Third-Person";
                    case FlightCameraMode.CrosshairOnly: return "Crosshair View";
                    default: return "Third-Person";
                }
            }
        }

        private void Awake()
        {
            _activeInstance = this;
            _cam = GetComponent<Camera>();
            _currentOffset = normalOffset;
            _shakeSeed = Random.Range(10f, 999f);
            _unshakenPos = transform.position;
            _unshakenRot = transform.rotation;
            ResolveTarget();
            ApplyCameraVisualMode();
        }

        private void Start()
        {
            BindRuntimeBoostPostFx();
        }

        private void OnEnable()
        {
            _activeInstance = this;
        }

        private void OnDisable()
        {
            if (_activeInstance == this) _activeInstance = null;
            ResetRuntimeBoostPostFx();
        }

        public static void TriggerShake(float trauma)
        {
            if (_activeInstance == null || trauma <= 0f) return;
            _activeInstance._trauma = Mathf.Clamp01(_activeInstance._trauma + trauma);
        }

        public static void TriggerExplosionShake(Vector3 worldPos, float maxTrauma)
        {
            if (_activeInstance == null) return;
            float dist = Vector3.Distance(_activeInstance.transform.position, worldPos);
            float falloff = 1f - Mathf.Clamp01(dist / 160f);
            if (falloff > 0.04f)
            {
                TriggerShake(maxTrauma * falloff * falloff);
            }
        }

        public static void SetContinuousBoostRumble(float intensity01)
        {
            if (_activeInstance == null) return;
            _activeInstance._boostRumble = Mathf.Clamp01(intensity01);
        }

        public static void TriggerBoostSurge()
        {
            if (_activeInstance == null) return;
            _activeInstance._boostSurge = 1f;
        }

        private void Update()
        {
            if (!GameMenuController.IsPlaying) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.vKey.wasPressedThisFrame)
            {
                CycleCameraMode();
            }

            if (!enableMouseLook) return;

            Mouse mouse = Mouse.current;
            bool holdingFreeLook = kb != null && kb.cKey.isPressed && cameraMode != FlightCameraMode.CrosshairOnly;
            bool aiming = _flight != null && _flight.IsAiming;

            if (holdingFreeLook && !aiming)
            {
                if (UnityEngine.Cursor.lockState != CursorLockMode.Locked)
                {
                    UnityEngine.Cursor.lockState = CursorLockMode.Locked;
                    UnityEngine.Cursor.visible = false;
                }

                if (mouse != null)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    if (delta.sqrMagnitude > 0.01f)
                    {
                        float scale = mouseSensitivity * GameSettings.MouseSensitivityMultiplier * 0.08f;
                        _lookYaw = Mathf.Clamp(_lookYaw + delta.x * scale, -150f, 150f);
                        float pitchInvert = GameSettings.InvertPitch ? 1f : -1f;
                        _lookPitch = Mathf.Clamp(_lookPitch + delta.y * scale * pitchInvert, minPitchAngle, maxPitchAngle);
                    }
                }
            }
            else
            {
                if (UnityEngine.Cursor.lockState == CursorLockMode.Locked)
                {
                    UnityEngine.Cursor.lockState = CursorLockMode.Confined;
                }

                float speed = aiming ? recenterSpeed * 2.5f : recenterSpeed;
                _lookYaw = Mathf.Lerp(_lookYaw, 0f, speed * Time.deltaTime);
                _lookPitch = Mathf.Lerp(_lookPitch, 0f, speed * Time.deltaTime);
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                ResolveTarget();
                if (target == null) return;
            }

            if (_flight == null)
            {
                _flight = target.GetComponent<PlayerFlightController>();
            }

            bool aiming = _flight != null && _flight.IsAiming;
            bool boosting = _flight != null && _flight.IsBoosting;
            bool braking = _flight != null && _flight.IsBraking;

            if (cameraMode == FlightCameraMode.ThirdPerson)
            {
                _cam.nearClipPlane = 0.3f;
                Vector3 desiredOffset = aiming ? aimOffset : normalOffset;
                _currentOffset = Vector3.Lerp(_currentOffset, desiredOffset, fovSmooth * Time.deltaTime);

                Quaternion lookRot = Quaternion.Euler(_lookPitch, _lookYaw, 0f);
                Vector3 desiredPos = target.TransformPoint(lookRot * _currentOffset);
                Vector3 basePos = _hasUnshakenState ? _unshakenPos : transform.position;
                _unshakenPos = Vector3.Lerp(basePos, desiredPos, positionSmooth * Time.deltaTime);

                Vector3 lookTarget = target.TransformPoint(lookRot * lookAheadOffset);
                Quaternion desiredRot = Quaternion.LookRotation(lookTarget - _unshakenPos, target.up);
                Quaternion baseRot = _hasUnshakenState ? _unshakenRot : transform.rotation;
                _unshakenRot = Quaternion.Slerp(baseRot, desiredRot, rotationSmooth * Time.deltaTime);
                _hasUnshakenState = true;
            }
            else
            {
                _cam.nearClipPlane = 0.2f;
                _unshakenPos = target.TransformPoint(noseCrosshairOffset);
                _unshakenRot = target.rotation;
                _hasUnshakenState = true;
            }

            ApplyShakeAndBoostFx(boosting);

            float targetFov = aiming ? aimFov : (boosting ? boostFov : (braking ? brakeFov : normalFov));
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, fovSmooth * Time.deltaTime);
        }

        private void ApplyShakeAndBoostFx(bool boosting)
        {
            float dt = Time.deltaTime;
            _trauma = Mathf.Max(0f, _trauma - traumaDecay * dt);
            _boostSurge = Mathf.Max(0f, _boostSurge - dt * 2.2f);

            float rumble = boosting ? _boostRumble * 0.16f : 0f;
            float shake = Mathf.Clamp01(_trauma * _trauma + rumble);

            if (shake > 0.0005f && GameMenuController.IsPlaying)
            {
                float t = Time.time * 26f + _shakeSeed;
                float nx = (Mathf.PerlinNoise(t, 1.3f) * 2f - 1f);
                float ny = (Mathf.PerlinNoise(2.7f, t) * 2f - 1f);
                float nz = (Mathf.PerlinNoise(t * 0.8f, 4.1f) * 2f - 1f);

                float posScale = cameraMode == FlightCameraMode.CrosshairOnly ? maxShakePosOffset * 0.25f : maxShakePosOffset;
                Vector3 localShakePos = new Vector3(nx, ny, 0f) * (posScale * shake);
                Quaternion localShakeRot = Quaternion.Euler(ny * maxShakeAngle * shake, nx * maxShakeAngle * 0.6f * shake, nz * maxShakeAngle * 1.15f * shake);

                transform.position = _unshakenPos + _unshakenRot * localShakePos;
                transform.rotation = _unshakenRot * localShakeRot;
            }
            else
            {
                transform.position = _unshakenPos;
                transform.rotation = _unshakenRot;
            }

            if (_postFxBound)
            {
                float targetDistort = boosting ? boostLensDistortion : (_boostSurge * boostLensDistortion * 0.55f);
                float targetChromatic = Mathf.Clamp01(_boostSurge * boostChromaticPeak + (boosting ? 0.08f : 0f) + _trauma * 0.14f);

                if (_lensDistortion != null)
                {
                    float cur = _lensDistortion.intensity.value;
                    _lensDistortion.intensity.Override(Mathf.Lerp(cur, targetDistort, dt * 8f));
                }
                if (_chromaticAberration != null)
                {
                    float cur = _chromaticAberration.intensity.value;
                    _chromaticAberration.intensity.Override(Mathf.Lerp(cur, targetChromatic, dt * 10f));
                }
            }
        }

        private void BindRuntimeBoostPostFx()
        {
            Volume vol = FindFirstObjectByType<Volume>();
            if (vol == null || vol.profile == null) return;

            if (!vol.profile.TryGet(out _lensDistortion))
            {
                _lensDistortion = vol.profile.Add<LensDistortion>(true);
            }
            _lensDistortion.active = true;
            _lensDistortion.intensity.Override(0f);

            if (!vol.profile.TryGet(out _chromaticAberration))
            {
                _chromaticAberration = vol.profile.Add<ChromaticAberration>(true);
            }
            _chromaticAberration.active = true;
            _chromaticAberration.intensity.Override(0f);
            _postFxBound = true;
        }

        private void ResetRuntimeBoostPostFx()
        {
            if (!_postFxBound) return;
            if (_lensDistortion != null) _lensDistortion.intensity.Override(0f);
            if (_chromaticAberration != null) _chromaticAberration.intensity.Override(0f);
        }

        public void CycleCameraMode()
        {
            cameraMode = cameraMode == FlightCameraMode.ThirdPerson
                ? FlightCameraMode.CrosshairOnly
                : FlightCameraMode.ThirdPerson;

            ApplyModeResetSnap();
            SoundManager.PlayUiClick(1.15f);
            _toastMessage = $"CAMERA MODE: {CurrentModeLabel}";
            _toastClearTime = Time.unscaledTime + 2.0f;
        }

        public void ResetCamera()
        {
            cameraMode = FlightCameraMode.ThirdPerson;
            ApplyModeResetSnap();
            SoundManager.PlayUiClick(0.95f);
            _toastMessage = "CAMERA RESET: Third-Person";
            _toastClearTime = Time.unscaledTime + 2.0f;
        }

        private void ApplyModeResetSnap()
        {
            _lookYaw = 0f;
            _lookPitch = 0f;
            ApplyCameraVisualMode();

            if (target != null && _cam != null)
            {
                Vector3 offset = cameraMode == FlightCameraMode.CrosshairOnly ? noseCrosshairOffset : normalOffset;
                _unshakenPos = target.TransformPoint(offset);
                Vector3 lookTarget = target.TransformPoint(lookAheadOffset);
                _unshakenRot = cameraMode == FlightCameraMode.CrosshairOnly
                    ? target.rotation
                    : Quaternion.LookRotation(lookTarget - _unshakenPos, target.up);
                _hasUnshakenState = true;
                transform.position = _unshakenPos;
                transform.rotation = _unshakenRot;
                _cam.fieldOfView = normalFov;
            }
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            _flight = target != null ? target.GetComponent<PlayerFlightController>() : null;
            _externalShipModel = target != null ? target.Find("Model")?.gameObject : null;
            ApplyCameraVisualMode();
        }

        private void ApplyCameraVisualMode()
        {
            if (target == null) return;
            if (_externalShipModel == null) _externalShipModel = target.Find("Model")?.gameObject;

            if (_externalShipModel != null)
            {
                _externalShipModel.SetActive(cameraMode != FlightCameraMode.CrosshairOnly);
            }
        }

        private void ResolveTarget()
        {
            var found = FindFirstObjectByType<PlayerFlightController>();
            if (found != null)
            {
                SetTarget(found.transform);
            }
        }
    }
}
