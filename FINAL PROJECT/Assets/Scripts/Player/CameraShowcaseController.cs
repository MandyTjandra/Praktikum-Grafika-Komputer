using System;
using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Grafkom.SpaceShooter.Player
{
    [Serializable]
    public struct CameraShowcaseAngle
    {
        public string label;
        public Transform viewpoint;
        public float fieldOfView;
        public bool enableDepthOfField;
    }

    /// <summary>
    /// Allows switching between the live Chase Camera and curated Showcase Camera Angles [V],
    /// and toggling Post-Processing ON/OFF [B] from the exact same camera angle for comparison.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraShowcaseController : MonoBehaviour
    {
        [Header("Showcase Viewpoints")]
        [SerializeField] private CameraShowcaseAngle[] showcaseAngles;
        [SerializeField] private bool allowVKeyAngleCycle = true;

        [Header("Post-Processing References")]
        [SerializeField] private Volume globalVolume;
        [SerializeField] private bool postProcessingEnabled = true;
        [SerializeField] private float toastDuration = 2.0f;

        private Camera _cam;
        private UniversalAdditionalCameraData _camData;
        private PlayerCameraFollow _followCam;
        private FirstPersonWalker _walker;
        private DepthOfField _depthOfField;
        private Vector3 _defaultLocalPos;
        private Quaternion _defaultLocalRot;
        private float _defaultFov = 60f;
        private int _activeIndex = -1; // -1 = Live Player Follow / First-Person Camera
        private string _toastMessage;
        private float _toastClearTime;

        public bool PostProcessingEnabled => postProcessingEnabled;
        public int ActiveAngleIndex => _activeIndex;
        public string ToastMessage => Time.unscaledTime < _toastClearTime ? _toastMessage : string.Empty;
        public string ActiveCameraLabel =>
            _activeIndex < 0 || showcaseAngles == null || _activeIndex >= showcaseAngles.Length
                ? "First-Person"
                : showcaseAngles[_activeIndex].label;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _camData = GetComponent<UniversalAdditionalCameraData>();
            _followCam = GetComponent<PlayerCameraFollow>();
            _walker = GetComponentInParent<FirstPersonWalker>();
            _defaultLocalPos = transform.localPosition;
            _defaultLocalRot = transform.localRotation;
            if (_cam != null) _defaultFov = _cam.fieldOfView;

            if (globalVolume == null)
            {
                globalVolume = FindFirstObjectByType<Volume>();
            }

            if (globalVolume != null && globalVolume.profile != null)
            {
                globalVolume.profile.TryGet(out _depthOfField);
            }

            ApplyPostProcessingState();
        }

        private void Update()
        {
            if (!GameMenuController.IsPlaying) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (allowVKeyAngleCycle && kb.vKey.wasPressedThisFrame)
            {
                CycleCameraAngle();
            }

            if (kb.bKey.wasPressedThisFrame)
            {
                TogglePostProcessing();
            }
        }

        private void LateUpdate()
        {
            if (_activeIndex >= 0 && showcaseAngles != null && _activeIndex < showcaseAngles.Length)
            {
                CameraShowcaseAngle angle = showcaseAngles[_activeIndex];
                if (angle.viewpoint != null)
                {
                    transform.SetPositionAndRotation(angle.viewpoint.position, angle.viewpoint.rotation);
                    if (angle.fieldOfView > 10f)
                    {
                        _cam.fieldOfView = angle.fieldOfView;
                    }
                }
            }
        }

        public void CycleCameraAngle()
        {
            if (showcaseAngles == null || showcaseAngles.Length == 0)
            {
                _activeIndex = -1;
                return;
            }

            _activeIndex++;
            if (_activeIndex >= showcaseAngles.Length)
            {
                _activeIndex = -1;
            }

            bool isFollow = _activeIndex < 0;
            if (_followCam != null)
            {
                _followCam.enabled = isFollow;
            }

            if (_depthOfField != null)
            {
                _depthOfField.active = !isFollow && showcaseAngles[_activeIndex].enableDepthOfField;
            }

            if (!isFollow)
            {
                CameraShowcaseAngle angle = showcaseAngles[_activeIndex];
                if (angle.viewpoint != null)
                {
                    transform.SetPositionAndRotation(angle.viewpoint.position, angle.viewpoint.rotation);
                    if (angle.fieldOfView > 10f && _cam != null)
                    {
                        _cam.fieldOfView = angle.fieldOfView;
                    }
                }
            }
            else
            {
                RestoreDefaultLocalCamera();
            }

            ShowToast($"CAMERA: {ActiveCameraLabel}");
            SoundManager.PlayUiClick(1.15f);
        }

        private void RestoreDefaultLocalCamera()
        {
            if (_walker == null) _walker = GetComponentInParent<FirstPersonWalker>();
            if (_walker != null)
            {
                _walker.ResetView();
            }
            else if (_followCam == null)
            {
                transform.localPosition = _defaultLocalPos;
                transform.localRotation = _defaultLocalRot;
            }

            if (_cam != null)
            {
                _cam.fieldOfView = _defaultFov;
            }
        }

        public void TogglePostProcessing()
        {
            postProcessingEnabled = !postProcessingEnabled;
            ApplyPostProcessingState();
            SoundManager.PlayUiClick(postProcessingEnabled ? 1.28f : 0.88f);
            ShowToast($"POST-PROCESSING: {(postProcessingEnabled ? "ON" : "OFF")}");
        }

        public void ResetToDefaultView()
        {
            _activeIndex = -1;
            if (_followCam != null)
            {
                _followCam.enabled = true;
                _followCam.ResetCamera();
            }

            if (_depthOfField != null)
            {
                _depthOfField.active = false;
            }

            RestoreDefaultLocalCamera();
            SoundManager.PlayUiClick(0.95f);
            ShowToast("CAMERA RESET");
        }

        private void ShowToast(string msg)
        {
            _toastMessage = msg;
            _toastClearTime = Time.unscaledTime + toastDuration;
        }

        public void Configure(CameraShowcaseAngle[] angles, Volume volume, bool enableVKeyCycle = true)
        {
            showcaseAngles = angles;
            globalVolume = volume;
            allowVKeyAngleCycle = enableVKeyCycle;
        }

        private void ApplyPostProcessingState()
        {
            if (_camData != null)
            {
                _camData.renderPostProcessing = postProcessingEnabled;
            }

            if (globalVolume != null)
            {
                globalVolume.enabled = postProcessingEnabled;
            }
        }
    }
}
