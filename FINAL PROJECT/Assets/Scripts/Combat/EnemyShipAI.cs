using System.Collections.Generic;
using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.Player;
using Grafkom.SpaceShooter.UI;
using UnityEngine;

namespace Grafkom.SpaceShooter.Combat
{
    public enum EnemyArchetype
    {
        Fighter = 0,
        Interceptor = 1,
        HeavyGunship = 2
    }

    /// <summary>
    /// Ace Combat-style dogfight AI: flies continuously in wide 3D arcs with realistic wing banking,
    /// maintains strong separation from wingmen so enemies never clump, tries to loop behind the player's tail,
    /// and performs evasive break turns when close or under fire.
    /// </summary>
    public class EnemyShipAI : MonoBehaviour
    {
        private enum DogfightState
        {
            FlankToRear,
            AttackRun,
            ExtendAndLoop
        }

        [Header("Archetype")]
        [SerializeField] private EnemyArchetype archetype = EnemyArchetype.Fighter;

        [Header("Ace Combat Flight")]
        [SerializeField] private float minSpeed = 17f;
        [SerializeField] private float maxSpeed = 23f;
        [SerializeField] private float turnSpeedDegrees = 48f;
        [SerializeField] private float directionSmoothSpeed = 2.0f;
        [SerializeField] private float bankMultiplier = 0.9f;

        [Header("Dogfight Envelope")]
        [SerializeField] private float breakAwayDistance = 34f;
        [SerializeField] private float loopOutDistance = 135f;
        [SerializeField] private float rearOffsetDistance = 58f;

        [Header("Anti-Clump Separation")]
        [SerializeField] private float separationRadius = 55f;
        [SerializeField] private float separationStrength = 3.6f;

        [Header("Laser Attack")]
        [SerializeField] private GameObject laserPrefab;
        [SerializeField] private float fireRange = 125f;
        [SerializeField] private float fireConeAngle = 15f;
        [SerializeField] private float burstCooldownMin = 3.6f;
        [SerializeField] private float burstCooldownMax = 5.6f;
        [SerializeField] private int shotsPerBurstMin = 1;
        [SerializeField] private int shotsPerBurstMax = 3;
        [SerializeField] private float shotIntervalInBurst = 0.18f;
        [SerializeField] private float laserDamage = 6f;
        [SerializeField] private float enemyLaserSpeed = 80f;
        [SerializeField] private float aimInaccuracyRadius = 5.8f;
        [SerializeField] [ColorUsage(true, true)] private Color enemyLaserColor = new Color(4.2f, 0.25f, 0.45f, 1f);

        public EnemyArchetype Archetype => archetype;
        public Vector3 CurrentVelocity => transform.forward * _currentSpeed;

        private Transform _player;
        private Rigidbody _rb;
        private DogfightState _state = DogfightState.FlankToRear;

        private float _currentSpeed;
        private float _baseSpeed;
        private float _stateTimer;
        private float _personalSide;
        private float _personalAltOffset;
        private float _personalSectorAngle;
        private float _weavePhase;
        private Vector3 _extendEscapeDir;
        private Vector3 _smoothedDesiredDir;
        private Vector3 _currentBankedUp = Vector3.up;

        private float _nextBurstTime;
        private int _burstShotsRemaining;
        private float _nextShotInBurstTime;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.useGravity = false;
                _rb.isKinematic = true;
                _rb.interpolation = RigidbodyInterpolation.Interpolate;
            }

            _baseSpeed = Random.Range(minSpeed, maxSpeed);
            _currentSpeed = _baseSpeed;
            _personalSide = Random.value < 0.5f ? -1f : 1f;
            _personalAltOffset = Random.Range(-28f, 28f);
            _personalSectorAngle = Random.Range(0f, 360f);
            _weavePhase = Random.Range(0f, Mathf.PI * 2f);
            _stateTimer = Random.Range(4.5f, 7.5f);
            _nextBurstTime = Time.time + Random.Range(2.4f, 4.2f);
            _smoothedDesiredDir = transform.forward;
            _currentBankedUp = Vector3.up;
        }

        private void Start()
        {
            ResolvePlayer();
        }

        private void Update()
        {
            if (!GameMenuController.IsPlaying) return;
            if (_player == null)
            {
                ResolvePlayer();
                if (_player == null) return;
            }
            if (!_player.gameObject.activeInHierarchy) return;

            UpdateLaserBurst();
        }

        private void FixedUpdate()
        {
            if (!GameMenuController.IsPlaying) return;
            if (_player == null) ResolvePlayer();

            UpdateDogfightState(Time.fixedDeltaTime);
            Vector3 rawDesiredDir = ComputeSteeringDirection();
            if (rawDesiredDir.sqrMagnitude > 0.001f)
            {
                _smoothedDesiredDir = Vector3.Slerp(_smoothedDesiredDir, rawDesiredDir, directionSmoothSpeed * Time.fixedDeltaTime).normalized;
            }

            // Kecepatan dinamis: ngebut saat memutar menjauh atau mengejar jauh
            float targetSpeed = _state == DogfightState.ExtendAndLoop ? maxSpeed * 1.06f : _baseSpeed;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, 10f * Time.fixedDeltaTime);

            if (_smoothedDesiredDir.sqrMagnitude > 0.001f)
            {
                // Hitung kemiringan sayap (bank) secara halus agar gerakan terasa natural
                Vector3 turnAxis = Vector3.Cross(transform.forward, _smoothedDesiredDir);
                Vector3 targetUp = (Vector3.up + transform.right * (Vector3.Dot(turnAxis, Vector3.up) * bankMultiplier * 1.8f)).normalized;
                if (targetUp.sqrMagnitude < 0.01f) targetUp = Vector3.up;
                _currentBankedUp = Vector3.Slerp(_currentBankedUp, targetUp, 3.5f * Time.fixedDeltaTime).normalized;

                Quaternion targetRot = Quaternion.LookRotation(_smoothedDesiredDir, _currentBankedUp);
                Quaternion nextRot = Quaternion.RotateTowards(
                    transform.rotation,
                    targetRot,
                    turnSpeedDegrees * Time.fixedDeltaTime
                );

                if (_rb != null) _rb.MoveRotation(nextRot);
                else transform.rotation = nextRot;
            }

            Vector3 nextPos = transform.position + transform.forward * (_currentSpeed * Time.fixedDeltaTime);
            if (_rb != null) _rb.MovePosition(nextPos);
            else transform.position = nextPos;
        }

        public void ConfigureWeapon(GameObject enemyLaserPrefab)
        {
            laserPrefab = enemyLaserPrefab;
        }

        public void ApplyArchetype(EnemyArchetype type)
        {
            archetype = type;
            switch (type)
            {
                case EnemyArchetype.Interceptor:
                    minSpeed = 25f;
                    maxSpeed = 32f;
                    turnSpeedDegrees = 68f;
                    directionSmoothSpeed = 2.6f;
                    bankMultiplier = 1.15f;
                    breakAwayDistance = 28f;
                    fireRange = 115f;
                    fireConeAngle = 17f;
                    burstCooldownMin = 2.8f;
                    burstCooldownMax = 4.2f;
                    shotsPerBurstMin = 2;
                    shotsPerBurstMax = 4;
                    shotIntervalInBurst = 0.13f;
                    laserDamage = 5f;
                    enemyLaserSpeed = 95f;
                    aimInaccuracyRadius = 5.2f;
                    enemyLaserColor = new Color(3.6f, 0.35f, 4.4f, 1f);
                    break;

                case EnemyArchetype.HeavyGunship:
                    minSpeed = 12f;
                    maxSpeed = 16f;
                    turnSpeedDegrees = 32f;
                    directionSmoothSpeed = 1.4f;
                    bankMultiplier = 0.55f;
                    breakAwayDistance = 46f;
                    fireRange = 165f;
                    fireConeAngle = 22f;
                    burstCooldownMin = 3.0f;
                    burstCooldownMax = 4.6f;
                    shotsPerBurstMin = 3;
                    shotsPerBurstMax = 5;
                    shotIntervalInBurst = 0.22f;
                    laserDamage = 10f;
                    enemyLaserSpeed = 76f;
                    aimInaccuracyRadius = 6.2f;
                    enemyLaserColor = new Color(4.6f, 1.05f, 0.15f, 1f);
                    break;

                default:
                    minSpeed = 17f;
                    maxSpeed = 23f;
                    turnSpeedDegrees = 48f;
                    directionSmoothSpeed = 2.0f;
                    bankMultiplier = 0.9f;
                    breakAwayDistance = 34f;
                    fireRange = 125f;
                    fireConeAngle = 15f;
                    burstCooldownMin = 3.6f;
                    burstCooldownMax = 5.6f;
                    shotsPerBurstMin = 1;
                    shotsPerBurstMax = 3;
                    shotIntervalInBurst = 0.18f;
                    laserDamage = 6f;
                    enemyLaserSpeed = 80f;
                    aimInaccuracyRadius = 5.8f;
                    enemyLaserColor = new Color(4.2f, 0.25f, 0.45f, 1f);
                    break;
            }

            _baseSpeed = Random.Range(minSpeed, maxSpeed);
            _currentSpeed = _baseSpeed;
        }

        public void NotifyDamaged()
        {
            // Geser jalur terbang secara halus saat terkena tembakan tanpa berbalik tiba-tiba
            _personalAltOffset = Mathf.Clamp(_personalAltOffset + Random.Range(-10f, 10f), -30f, 30f);
            if (_state != DogfightState.ExtendAndLoop && Random.value < 0.2f)
            {
                _personalSide = -_personalSide;
            }
        }

        private void UpdateDogfightState(float dt)
        {
            _stateTimer -= dt;
            if (_player == null || !_player.gameObject.activeInHierarchy) return;

            float dist = Vector3.Distance(transform.position, _player.position);

            // Jika terlalu dekat ke pemain, langsung belok melebar & menjauh (tidak berhenti/menumpuk)
            if (dist < breakAwayDistance && _state != DogfightState.ExtendAndLoop)
            {
                EnterExtendState();
                return;
            }

            switch (_state)
            {
                case DogfightState.FlankToRear:
                    // Jika sudah cukup berada di belakang pemain atau timer habis, mulai AttackRun
                    Vector3 toEnemy = (transform.position - _player.position).normalized;
                    bool behindPlayer = Vector3.Dot(toEnemy, -_player.forward) > 0.2f;
                    if ((behindPlayer && dist < 120f) || _stateTimer <= 0f)
                    {
                        _state = DogfightState.AttackRun;
                        _stateTimer = Random.Range(4.5f, 7.0f);
                    }
                    break;

                case DogfightState.AttackRun:
                    if (_stateTimer <= 0f)
                    {
                        EnterExtendState();
                    }
                    break;

                case DogfightState.ExtendAndLoop:
                    if (dist >= loopOutDistance || _stateTimer <= 0f)
                    {
                        _state = DogfightState.FlankToRear;
                        _stateTimer = Random.Range(5.0f, 8.0f);
                        _personalSide = -_personalSide; // Ganti sisi putaran agar tidak monoton
                        _personalAltOffset = Random.Range(-22f, 22f);
                    }
                    break;
            }
        }

        private void EnterExtendState()
        {
            _state = DogfightState.ExtendAndLoop;
            _stateTimer = Random.Range(3.2f, 4.8f);

            Vector3 awayFromPlayer = _player != null
                ? (transform.position - _player.position).normalized
                : transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, awayFromPlayer).normalized * _personalSide;
            float climb = Random.Range(-0.35f, 0.55f);

            _extendEscapeDir = (awayFromPlayer * 0.75f + side * 0.85f + Vector3.up * climb).normalized;
        }

        private Vector3 ComputeSteeringDirection()
        {
            Vector3 desired = transform.forward;

            if (_player != null && _player.gameObject.activeInHierarchy)
            {
                float weave = Mathf.Sin(Time.time * 1.3f + _weavePhase);

                switch (_state)
                {
                    case DogfightState.FlankToRear:
                    {
                        // Tiap musuh mengambil sektor sudut berbeda agar menyebar lebar saat mencoba ke belakang pemain
                        float dynamicAngle = _personalSectorAngle + weave * 25f;
                        Vector3 wideOrbitOffset = Quaternion.Euler(0f, dynamicAngle, 0f) * (-_player.forward * rearOffsetDistance);
                        Vector3 rearSlot = _player.position
                            + wideOrbitOffset
                            + Vector3.up * (_personalAltOffset + weave * 8f);
                        desired = (rearSlot - transform.position).normalized;
                        break;
                    }

                    case DogfightState.AttackRun:
                    {
                        // Mengejar & mengunci garis tembak di belakang/sisi pemain
                        Vector3 leadPoint = _player.position + _player.forward * 6f + Vector3.up * (weave * 3.5f);
                        desired = (leadPoint - transform.position).normalized;
                        break;
                    }

                    case DogfightState.ExtendAndLoop:
                    {
                        // Terbang melebar dalam busur besar sebelum memutar balik
                        Vector3 arcSide = Vector3.Cross(Vector3.up, _extendEscapeDir) * (_personalSide * 0.35f);
                        desired = (_extendEscapeDir + arcSide).normalized;
                        break;
                    }
                }
            }

            // Jaga agar tidak keluar terlalu jauh dari arena
            if (ArenaBoundary.Instance != null)
            {
                float maxSafe = ArenaBoundary.Instance.MapRadius * 0.82f;
                if (transform.position.magnitude > maxSafe)
                {
                    Vector3 toCenter = -transform.position.normalized;
                    desired = Vector3.Lerp(desired, toCenter, 0.65f).normalized;
                }
            }

            Vector3 separation = ComputeSeparationVector();
            return (desired + separation * separationStrength).normalized;
        }

        private Vector3 ComputeSeparationVector()
        {
            Vector3 push = Vector3.zero;
            List<HealthTarget> enemies = HealthTarget.ActiveEnemies;

            for (int i = 0; i < enemies.Count; i++)
            {
                HealthTarget other = enemies[i];
                if (other == null || other.gameObject == gameObject) continue;

                Vector3 diff = transform.position - other.transform.position;
                float dist = diff.magnitude;
                if (dist > 0.01f && dist < separationRadius)
                {
                    float weight = (separationRadius - dist) / separationRadius;
                    push += diff.normalized * (weight * weight * 1.5f);
                }
            }

            return push;
        }

        private void UpdateLaserBurst()
        {
            if (laserPrefab == null) return;

            if (_burstShotsRemaining > 0)
            {
                if (Time.time >= _nextShotInBurstTime)
                {
                    FireSingleLaser();
                    _burstShotsRemaining--;
                    _nextShotInBurstTime = Time.time + shotIntervalInBurst;
                }
                return;
            }

            if (Time.time < _nextBurstTime) return;

            Vector3 toPlayer = _player.position - transform.position;
            float dist = toPlayer.magnitude;
            if (dist > fireRange || dist < 14f) return;

            if (Vector3.Angle(transform.forward, toPlayer) > fireConeAngle) return;

            _burstShotsRemaining = Random.Range(shotsPerBurstMin, shotsPerBurstMax + 1);
            _nextShotInBurstTime = Time.time;
            _nextBurstTime = Time.time + Random.Range(burstCooldownMin, burstCooldownMax);
        }

        private void FireSingleLaser()
        {
            Vector3 spawnPos = transform.position + transform.forward * (archetype == EnemyArchetype.HeavyGunship ? 5.2f : 3.6f);
            // Sebaran bidikan lebih lebar agar pemain bisa menghindar dengan manuver/boost
            Vector3 aimPoint = _player.position + Random.insideUnitSphere * aimInaccuracyRadius;
            Vector3 shotDir = (aimPoint - spawnPos).normalized;

            GameObject projObj = Instantiate(laserPrefab, spawnPos, Quaternion.LookRotation(shotDir, Vector3.up));
            var laser = projObj.GetComponent<LaserProjectile>();
            if (laser != null)
            {
                laser.Initialize(
                    gameObject,
                    Faction.Enemy,
                    shotDir,
                    _currentSpeed * 0.5f,
                    laserDamage,
                    enemyLaserColor,
                    enemyLaserSpeed
                );
            }
            SoundManager.PlayEnemyLaser(spawnPos);
        }

        private void ResolvePlayer()
        {
            var playerCtrl = FindFirstObjectByType<PlayerFlightController>();
            if (playerCtrl != null)
            {
                _player = playerCtrl.transform;
            }
        }
    }
}
