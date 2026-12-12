using System.Collections.Generic;
using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.Combat;
using Grafkom.SpaceShooter.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Grafkom.SpaceShooter.Player
{
    public enum WeaponType
    {
        Laser = 1,
        Missile = 2
    }

    /// <summary>
    /// Handles weapon selection (1: Laser, 2: Missile), ammo & reload timers,
    /// timed missile lock-on, and firing (Left Mouse).
    /// </summary>
    public class PlayerWeaponController : MonoBehaviour
    {
        [Header("Weapon Prefabs")]
        [SerializeField] private GameObject laserPrefab;
        [SerializeField] private GameObject missilePrefab;

        [Header("Mount Points")]
        [SerializeField] private Transform[] laserMuzzles;
        [SerializeField] private Transform[] missileBays;

        [Header("Laser Ammo & Reload")]
        [SerializeField] private int laserMaxAmmo = 30;
        [SerializeField] private float laserInterval = 0.14f;
        [SerializeField] private float laserReloadDuration = 1.6f;

        [Header("Laser Aim Magnet")]
        [SerializeField] private float laserMagnetCone = 8.5f;
        [SerializeField] private float laserAimMagnetCone = 12f;
        [SerializeField] private float laserMagnetTurnSpeed = 18f;
        [SerializeField] private float laserHitboxRadius = 0.58f;

        [Header("Missile Ammo & Reload")]
        [SerializeField] private int missileMaxAmmo = 4;
        [SerializeField] private float missileInterval = 0.45f;
        [SerializeField] private float missileReloadDuration = 2.8f;

        [Header("Missile Lock-On Timer")]
        [SerializeField] private float lockOnRange = 280f;
        [SerializeField] private float normalLockAngle = 16f;
        [SerializeField] private float aimLockAngle = 24f;
        [SerializeField] private float lockOnDuration = 1.25f;
        [SerializeField] private float aimLockOnDuration = 0.65f;

        [Header("Fallback Audio")]
        [SerializeField] private AudioClip laserClip;
        [SerializeField] private AudioClip missileClip;
        [SerializeField] [Range(0f, 1f)] private float sfxVolume = 0.7f;

        private PlayerFlightController _flight;
        private AudioSource _audioSource;

        private int _laserAmmo;
        private int _missileAmmo;
        private bool _isReloadingLaser;
        private bool _isReloadingMissile;
        private float _laserReloadEndTime;
        private float _missileReloadEndTime;

        private int _laserMuzzleIndex;
        private int _missileBayIndex;
        private float _nextLaserTime;
        private float _nextMissileTime;

        private HealthTarget _lockingTarget;
        private float _lockProgress;
        private float _nextLockBeepTime;
        private bool _playedLockedTone;

        public WeaponType ActiveWeapon { get; private set; } = WeaponType.Laser;
        public float PrimaryLaserSpeed
        {
            get
            {
                if (laserPrefab != null && laserPrefab.TryGetComponent(out LaserProjectile proj))
                {
                    return proj.BaseSpeed;
                }
                return 135f;
            }
        }

        // Ammo & Reload properties for HUD
        public int LaserAmmo => _laserAmmo;
        public int LaserMaxAmmo => laserMaxAmmo;
        public bool IsReloadingLaser => _isReloadingLaser;
        public float LaserReloadRemaining => _isReloadingLaser ? Mathf.Max(0f, _laserReloadEndTime - Time.time) : 0f;
        public float LaserReloadProgress => _isReloadingLaser && laserReloadDuration > 0f
            ? 1f - Mathf.Clamp01(LaserReloadRemaining / laserReloadDuration)
            : 1f;

        public int MissileAmmo => _missileAmmo;
        public int MissileMaxAmmo => missileMaxAmmo;
        public bool IsReloadingMissile => _isReloadingMissile;
        public float MissileReloadRemaining => _isReloadingMissile ? Mathf.Max(0f, _missileReloadEndTime - Time.time) : 0f;
        public float MissileReloadProgress => _isReloadingMissile && missileReloadDuration > 0f
            ? 1f - Mathf.Clamp01(MissileReloadRemaining / missileReloadDuration)
            : 1f;

        // Lock-on properties for HUD
        public HealthTarget LockingTarget => _lockingTarget;
        public float LockOnProgress => _lockProgress;
        public bool IsTargetLocked => _lockingTarget != null && _lockProgress >= 1f;
        public HealthTarget LockedTarget => IsTargetLocked ? _lockingTarget : null;

        private void Awake()
        {
            _flight = GetComponent<PlayerFlightController>();
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
            }

            _laserAmmo = laserMaxAmmo;
            _missileAmmo = missileMaxAmmo;

            GameObject preview = GameObject.Find("CombatPreview_Bullets");
            if (preview != null)
            {
                preview.SetActive(false);
            }
        }

        private void Update()
        {
            UpdateReloads();

            if (!GameMenuController.IsPlaying) return;

            HandleWeaponAndReloadInput();
            UpdateLockOnTarget();
            HandleFiring();
        }

        public void Configure(
            GameObject laser,
            GameObject missile,
            Transform[] muzzles,
            Transform[] bays,
            AudioClip laserSfx)
        {
            laserPrefab = laser;
            missilePrefab = missile;
            laserMuzzles = muzzles;
            missileBays = bays;
            laserClip = laserSfx;
        }

        private void HandleWeaponAndReloadInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame)
            {
                if (ActiveWeapon != WeaponType.Laser)
                {
                    ActiveWeapon = WeaponType.Laser;
                    ResetLockOn();
                    SoundManager.PlayWeaponSwitch(isMissile: false);
                }
            }
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame)
            {
                if (ActiveWeapon != WeaponType.Missile)
                {
                    ActiveWeapon = WeaponType.Missile;
                    SoundManager.PlayWeaponSwitch(isMissile: true);
                }
            }

            if (kb.rKey.wasPressedThisFrame)
            {
                if (ActiveWeapon == WeaponType.Laser && !_isReloadingLaser && _laserAmmo < laserMaxAmmo)
                {
                    StartLaserReload();
                }
                else if (ActiveWeapon == WeaponType.Missile && !_isReloadingMissile && _missileAmmo < missileMaxAmmo)
                {
                    StartMissileReload();
                }
            }
        }

        private void UpdateReloads()
        {
            if (_isReloadingLaser && Time.time >= _laserReloadEndTime)
            {
                _isReloadingLaser = false;
                _laserAmmo = laserMaxAmmo;
                SoundManager.PlayReloadReady(isMissile: false);
            }

            if (_isReloadingMissile && Time.time >= _missileReloadEndTime)
            {
                _isReloadingMissile = false;
                _missileAmmo = missileMaxAmmo;
                SoundManager.PlayReloadReady(isMissile: true);
            }
        }

        private void StartLaserReload()
        {
            _isReloadingLaser = true;
            _laserReloadEndTime = Time.time + laserReloadDuration;
            SoundManager.PlayReloadStart(isMissile: false);
        }

        private void StartMissileReload()
        {
            _isReloadingMissile = true;
            _missileReloadEndTime = Time.time + missileReloadDuration;
            SoundManager.PlayReloadStart(isMissile: true);
        }

        private void UpdateLockOnTarget()
        {
            if (ActiveWeapon != WeaponType.Missile)
            {
                ResetLockOn();
                return;
            }

            bool aiming = _flight != null && _flight.IsAiming;
            float maxAngle = aiming ? aimLockAngle : normalLockAngle;

            HealthTarget bestTarget = FindBestTargetInCone(maxAngle);
            if (bestTarget == null)
            {
                _lockProgress = Mathf.Max(0f, _lockProgress - Time.deltaTime * 1.6f);
                if (_lockProgress <= 0f) _lockingTarget = null;
                _playedLockedTone = false;
                return;
            }

            if (bestTarget != _lockingTarget)
            {
                _lockingTarget = bestTarget;
                _lockProgress = 0f;
                _playedLockedTone = false;
                _nextLockBeepTime = Time.time;
            }

            float duration = aiming ? aimLockOnDuration : lockOnDuration;
            _lockProgress = Mathf.Clamp01(_lockProgress + Time.deltaTime / Mathf.Max(0.1f, duration));

            if (_lockProgress < 1f)
            {
                if (Time.time >= _nextLockBeepTime)
                {
                    SoundManager.PlayLockBeep(isFullyLocked: false);
                    _nextLockBeepTime = Time.time + 0.25f;
                }
            }
            else if (!_playedLockedTone)
            {
                _playedLockedTone = true;
                SoundManager.PlayLockBeep(isFullyLocked: true);
            }
        }

        private HealthTarget FindBestTargetInCone(float maxAngle)
        {
            HealthTarget bestTarget = null;
            float bestScore = float.MaxValue;

            List<HealthTarget> enemies = HealthTarget.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                HealthTarget enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;

                Vector3 toEnemy = enemy.transform.position - transform.position;
                float dist = toEnemy.magnitude;
                if (dist > lockOnRange || dist < 1f) continue;

                float angle = Vector3.Angle(transform.forward, toEnemy);
                if (angle > maxAngle) continue;

                float score = angle + dist * 0.03f;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestTarget = enemy;
                }
            }

            return bestTarget;
        }

        private void ResetLockOn()
        {
            _lockingTarget = null;
            _lockProgress = 0f;
            _playedLockedTone = false;
        }

        private void HandleFiring()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            if (ActiveWeapon == WeaponType.Laser)
            {
                if (_isReloadingLaser) return;

                if (mouse.leftButton.isPressed && Time.time >= _nextLaserTime)
                {
                    if (_laserAmmo <= 0)
                    {
                        StartLaserReload();
                        return;
                    }

                    FireLaser();
                    _laserAmmo--;
                    _nextLaserTime = Time.time + laserInterval;

                    if (_laserAmmo <= 0)
                    {
                        StartLaserReload();
                    }
                }
            }
            else if (ActiveWeapon == WeaponType.Missile)
            {
                if (_isReloadingMissile) return;

                if (mouse.leftButton.wasPressedThisFrame && Time.time >= _nextMissileTime)
                {
                    if (_missileAmmo <= 0)
                    {
                        StartMissileReload();
                        return;
                    }

                    FireMissile();
                    _missileAmmo--;
                    _nextMissileTime = Time.time + missileInterval;

                    if (_missileAmmo <= 0)
                    {
                        StartMissileReload();
                    }
                }
            }
        }

        private void FireLaser()
        {
            if (laserPrefab == null) return;

            Transform spawn = GetNextMount(laserMuzzles, ref _laserMuzzleIndex);
            Vector3 spawnPos = spawn != null ? spawn.position : transform.position + transform.forward * 3.2f;

            bool aiming = _flight != null && _flight.IsAiming;
            HealthTarget magnetEnemy = FindBestTargetInCone(aiming ? laserAimMagnetCone : laserMagnetCone);
            Transform magnetTransform = magnetEnemy != null ? magnetEnemy.transform : null;

            Vector3 aimDirection = GetAimDirection(spawnPos, allowLockAssist: false);
            if (magnetTransform != null)
            {
                Vector3 toTarget = (magnetTransform.position - spawnPos).normalized;
                aimDirection = Vector3.RotateTowards(aimDirection, toTarget, 5.5f * Mathf.Deg2Rad, 0f);
            }

            GameObject projObj = Instantiate(laserPrefab, spawnPos, Quaternion.LookRotation(aimDirection, transform.up));
            var laser = projObj.GetComponent<LaserProjectile>();
            if (laser != null)
            {
                float shipSpeed = _flight != null ? _flight.CurrentSpeed : 0f;
                laser.Initialize(
                    gameObject,
                    Faction.Player,
                    aimDirection,
                    shipSpeed,
                    -1f,
                    null,
                    -1f,
                    magnetTransform,
                    laserMagnetTurnSpeed,
                    laserHitboxRadius
                );
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.PlayLaser();
            }
            else if (laserClip != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(laserClip, sfxVolume);
            }
        }

        private void FireMissile()
        {
            if (missilePrefab == null) return;

            Transform spawn = GetNextMount(missileBays, ref _missileBayIndex);
            Vector3 spawnPos = spawn != null ? spawn.position : transform.position + transform.forward * 1.5f;

            // Misil hanya mengejar jika proses lock-on sudah selesai (100%)
            Transform target = IsTargetLocked ? _lockingTarget.transform : null;
            Vector3 launchDir = GetAimDirection(spawnPos, allowLockAssist: target != null);

            GameObject missileObj = Instantiate(missilePrefab, spawnPos, Quaternion.LookRotation(launchDir, transform.up));
            var missile = missileObj.GetComponent<HomingMissile>();
            if (missile != null)
            {
                float shipSpeed = _flight != null ? _flight.CurrentSpeed : 0f;
                missile.Initialize(gameObject, Faction.Player, target, launchDir, shipSpeed);
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.PlayMissileLaunch();
            }
            else if ((missileClip != null || laserClip != null) && _audioSource != null)
            {
                _audioSource.PlayOneShot(missileClip != null ? missileClip : laserClip, sfxVolume);
            }

            PlayerCameraFollow.TriggerShake(0.24f);
        }

        private Vector3 GetAimDirection(Vector3 spawnPos, bool allowLockAssist)
        {
            if (allowLockAssist && LockedTarget != null)
            {
                return (LockedTarget.transform.position - spawnPos).normalized;
            }

            Vector3 convergencePoint = transform.position + transform.forward * 140f;
            return (convergencePoint - spawnPos).normalized;
        }

        private static Transform GetNextMount(Transform[] mounts, ref int index)
        {
            if (mounts == null || mounts.Length == 0) return null;
            Transform chosen = mounts[index % mounts.Length];
            index = (index + 1) % mounts.Length;
            return chosen;
        }
    }
}
