using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.Combat;
using Grafkom.SpaceShooter.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Grafkom.SpaceShooter.Player
{
    /// <summary>
    /// Arcade 3D flight controller for the player fighter jet using the Unity Input System.
    /// Controls: W (nose down), S (nose up), A (bank/turn left), D (bank/turn right),
    /// Q (tail left), E (tail right), Left Shift (boost), Right Mouse (aim precision).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerFlightController : MonoBehaviour
    {
        [Header("Thrust & Boost")]
        [SerializeField] private float cruiseSpeed = 12f;
        [SerializeField] private float brakeSpeed = 4.5f;
        [SerializeField] private float boostSpeed = 26f;
        [SerializeField] [Range(0.3f, 1f)] private float aimSpeedMultiplier = 0.7f;
        [SerializeField] private float speedAcceleration = 22f;
        [Tooltip("Multiplies Unity world speed (u/s) for realistic starfighter HUD telemetry (m/s).")]
        [SerializeField] private float hudSpeedDisplayMultiplier = 35f;

        [Header("Afterburner Energy")]
        [SerializeField] private float maxBoostEnergy = 100f;
        [SerializeField] private float boostDrainPerSecond = 26f;
        [SerializeField] private float boostRechargePerSecond = 18f;
        [SerializeField] private float boostRechargeDelay = 0.75f;
        [SerializeField] private float minBoostToReignite = 22f;

        [Header("Rotation Speeds (deg/s)")]
        [SerializeField] private float pitchSpeed = 75f;
        [SerializeField] private float rollSpeed = 120f;
        [SerializeField] private float tailYawSpeed = 65f;
        [SerializeField] [Range(0f, 1f)] private float bankTurnAssist = 0.35f;
        [SerializeField] [Range(0.2f, 1f)] private float aimSensitivityMultiplier = 0.55f;

        [Header("Collision Damage")]
        [SerializeField] private float collisionDamage = 15f;
        [SerializeField] private float collisionCooldown = 0.9f;

        [Header("Axis Options")]
        [Tooltip("Jika dicentang, Q mengayunkan ekor ke kiri (hidung belok kanan) dan E sebaliknya. Jika tidak, Q membelokkan pesawat ke kiri.")]
        [SerializeField] private bool tailLeftTurnsNoseRight = false;

        private Rigidbody _rb;
        private HealthTarget _health;
        private float _currentSpeed;
        private float _pitchInput;
        private float _rollInput;
        private float _yawInput;
        private float _nextCollisionDamageTime;
        private bool _wasBoosting;
        private bool _wasBraking;
        private float _boostEnergy;
        private float _boostRechargeResumeTime;
        private bool _boostOverheated;

        public float CurrentSpeed => _currentSpeed;
        public float DisplaySpeedMps => _currentSpeed * hudSpeedDisplayMultiplier;
        public float CruiseSpeed => cruiseSpeed;
        public float BoostSpeed => boostSpeed;
        public float BoostEnergyNormalized => maxBoostEnergy > 0f ? Mathf.Clamp01(_boostEnergy / maxBoostEnergy) : 1f;
        public bool IsBoostOverheated => _boostOverheated;
        public bool IsBoosting { get; private set; }
        public bool IsBraking { get; private set; }
        public bool IsAiming { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _health = GetComponent<HealthTarget>();
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _currentSpeed = cruiseSpeed;
            _boostEnergy = maxBoostEnergy;
        }

        private void Update()
        {
            if (!GameMenuController.IsPlaying)
            {
                _pitchInput = 0f;
                _rollInput = 0f;
                _yawInput = 0f;
                IsBoosting = false;
                IsBraking = false;
                IsAiming = false;
                _wasBoosting = false;
                _wasBraking = false;
                SoundManager.UpdateFlightAudio(0f, false, false, false);
                PlayerCameraFollow.SetContinuousBoostRumble(0f);
                return;
            }

            ReadInputs();
            UpdateBoostEnergy(Time.deltaTime);

            if (IsBoosting && !_wasBoosting)
            {
                SoundManager.PlayBoostIgnition();
                PlayerCameraFollow.TriggerShake(0.32f);
                PlayerCameraFollow.TriggerBoostSurge();
            }
            if (IsBraking && !_wasBraking)
            {
                SoundManager.PlayBrakeEngage();
            }

            _wasBoosting = IsBoosting;
            _wasBraking = IsBraking;

            float speedNorm = Mathf.InverseLerp(brakeSpeed, boostSpeed, _currentSpeed);
            SoundManager.UpdateFlightAudio(speedNorm, IsBoosting, IsBraking, true);
            PlayerCameraFollow.SetContinuousBoostRumble(IsBoosting ? 1f : 0f);
        }

        private void OnDisable()
        {
            _wasBoosting = false;
            _wasBraking = false;
            SoundManager.UpdateFlightAudio(0f, false, false, false);
            PlayerCameraFollow.SetContinuousBoostRumble(0f);
        }

        private void UpdateBoostEnergy(float dt)
        {
            if (IsBoosting)
            {
                _boostEnergy = Mathf.Max(0f, _boostEnergy - boostDrainPerSecond * dt);
                _boostRechargeResumeTime = Time.time + boostRechargeDelay;
                if (_boostEnergy <= 0.01f)
                {
                    _boostEnergy = 0f;
                    _boostOverheated = true;
                    IsBoosting = false;
                    SoundManager.PlayBrakeEngage();
                }
            }
            else if (Time.time >= _boostRechargeResumeTime)
            {
                _boostEnergy = Mathf.Min(maxBoostEnergy, _boostEnergy + boostRechargePerSecond * dt);
                if (_boostOverheated && _boostEnergy >= minBoostToReignite)
                {
                    _boostOverheated = false;
                }
            }
        }

        private void FixedUpdate()
        {
            if (!GameMenuController.IsPlaying)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                return;
            }

            ApplyFlightMovement(Time.fixedDeltaTime);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!GameMenuController.IsPlaying || _health == null) return;
            if (Time.time < _nextCollisionDamageTime) return;
            if (collision.collider.isTrigger) return;

            _nextCollisionDamageTime = Time.time + collisionCooldown;
            Vector3 hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            _health.TakeDamage(collisionDamage, hitPoint);
        }

        private void ReadInputs()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            _pitchInput = 0f;
            _rollInput = 0f;
            _yawInput = 0f;

            if (kb != null)
            {
                // W: hidung ke bawah (+X), S: hidung ke atas (-X) (atau terbalik jika InvertPitch aktif)
                float pitchSign = GameSettings.InvertPitch ? -1f : 1f;
                if (kb.wKey.isPressed) _pitchInput += pitchSign;
                if (kb.sKey.isPressed) _pitchInput -= pitchSign;

                // A: miring/belok kiri (+Z roll), D: miring/belok kanan (-Z roll)
                if (kb.aKey.isPressed) _rollInput += 1f;
                if (kb.dKey.isPressed) _rollInput -= 1f;

                // Q: tail ke kiri, E: tail ke kanan
                float tailSign = tailLeftTurnsNoseRight ? 1f : -1f;
                if (kb.qKey.isPressed) _yawInput += tailSign;
                if (kb.eKey.isPressed) _yawInput -= tailSign;

                bool wantsBoost = kb.leftShiftKey.isPressed;
                IsBoosting = wantsBoost && !_boostOverheated && _boostEnergy > 0.5f;
                IsBraking = !IsBoosting && (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed);
            }
            else
            {
                IsBoosting = false;
                IsBraking = false;
            }

            IsAiming = mouse != null && mouse.rightButton.isPressed;
        }

        private void ApplyFlightMovement(float dt)
        {
            float baseTarget = IsBoosting ? boostSpeed : (IsBraking ? brakeSpeed : cruiseSpeed);
            float targetSpeed = IsAiming ? baseTarget * aimSpeedMultiplier : baseTarget;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, speedAcceleration * dt);

            float aimFactor = IsAiming ? aimSensitivityMultiplier : 1f;
            float pitchDelta = _pitchInput * pitchSpeed * aimFactor * dt;
            float rollDelta = _rollInput * rollSpeed * aimFactor * dt;

            float coordinatedYaw = -_rollInput * tailYawSpeed * bankTurnAssist;
            float yawDelta = (_yawInput * tailYawSpeed + coordinatedYaw) * aimFactor * dt;

            Quaternion deltaRotation = Quaternion.Euler(pitchDelta, yawDelta, rollDelta);
            _rb.MoveRotation(_rb.rotation * deltaRotation);
            _rb.angularVelocity = Vector3.zero;
            _rb.linearVelocity = transform.forward * _currentSpeed;
        }
    }
}
