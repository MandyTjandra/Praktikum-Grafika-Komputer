using System.Collections.Generic;
using Grafkom.SpaceShooter.Player;
using Grafkom.SpaceShooter.UI;
using UnityEngine;

namespace Grafkom.SpaceShooter.Combat
{
    /// <summary>
    /// Spawns enemy ships gradually one-by-one at widely separated positions.
    /// Starts calm (few enemies) and scales both wave size and max concurrent enemies with score.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [Header("Spawner Setup")]
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private GameObject interceptorPrefab;
        [SerializeField] private GameObject heavyPrefab;
        [SerializeField] private Transform playerTransform;

        [Header("Regular Spawn Timing")]
        [SerializeField] private float firstSpawnDelay = 2.5f;
        [SerializeField] private float spawnInterval = 11f;
        [SerializeField] private float staggerInterval = 1.8f;

        [Header("Score-Based Scaling")]
        [SerializeField] private int baseSpawnCount = 1;
        [SerializeField] private int pointsPerExtraEnemy = 350;
        [SerializeField] private int maxSpawnPerTick = 5;
        [SerializeField] private int baseMaxAlive = 2;
        [SerializeField] private int pointsPerExtraAlive = 250;
        [SerializeField] private int maxAliveCap = 10;

        [Header("Wide Scattered Spawn Area")]
        [SerializeField] private float minSpawnDistance = 105f;
        [SerializeField] private float maxSpawnDistance = 175f;
        [SerializeField] private float verticalSpread = 42f;
        [SerializeField] private float minDistanceBetweenEnemies = 65f;

        private float _waveTimer;
        private float _staggerTimer;
        private int _pendingToSpawn;
        private float _lastSpawnYaw;
        private int _totalSpawned;
        private bool _announceNextSpawn;
        private bool _spawnBossInCurrentWave;

        public int WaveNumber { get; private set; }
        public bool IsWaveClear { get; private set; }
        public bool IsBossWave { get; private set; }
        public float WaveBannerTimeRemaining { get; private set; }

        public int CurrentSpawnCount
        {
            get
            {
                int bonus = ScoreManager.CurrentScore / Mathf.Max(1, pointsPerExtraEnemy);
                return Mathf.Clamp(baseSpawnCount + bonus, 1, maxSpawnPerTick);
            }
        }

        public int CurrentMaxAlive
        {
            get
            {
                int bonus = ScoreManager.CurrentScore / Mathf.Max(1, pointsPerExtraAlive);
                return Mathf.Clamp(baseMaxAlive + bonus, 1, maxAliveCap);
            }
        }

        public float SecondsUntilNextSpawn => Mathf.Max(0f, _waveTimer);

        private void Awake()
        {
            _waveTimer = firstSpawnDelay;
            _lastSpawnYaw = Random.Range(0f, 360f);
            ResolvePlayer();
        }

        private void Update()
        {
            if (enemyPrefab == null) return;
            if (!GameMenuController.IsPlaying) return;

            if (playerTransform == null) ResolvePlayer();
            if (playerTransform != null && !playerTransform.gameObject.activeInHierarchy) return;

            WaveBannerTimeRemaining = Mathf.Max(0f, WaveBannerTimeRemaining - Time.deltaTime);
            _waveTimer -= Time.deltaTime;
            if (_waveTimer <= 0f)
            {
                _waveTimer = spawnInterval;
                _pendingToSpawn = Mathf.Min(_pendingToSpawn + CurrentSpawnCount, CurrentMaxAlive);
                _announceNextSpawn = true;
            }

            if (_pendingToSpawn > 0)
            {
                _staggerTimer -= Time.deltaTime;
                if (_staggerTimer <= 0f)
                {
                    if (HealthTarget.ActiveEnemies.Count < CurrentMaxAlive)
                    {
                        if (_announceNextSpawn)
                        {
                            WaveNumber++;
                            IsWaveClear = false;
                            IsBossWave = WaveNumber >= 3 && WaveNumber % 3 == 0;
                            _spawnBossInCurrentWave = IsBossWave;
                            WaveBannerTimeRemaining = IsBossWave ? 2.85f : 2.25f;
                            _announceNextSpawn = false;
                            ScoreManager.RecordWave(WaveNumber);
                        }

                        EnemyArchetype chosen = PickArchetypeForNextSpawn();
                        SpawnSingleEnemy(chosen);
                    }
                    _pendingToSpawn--;
                    _staggerTimer = staggerInterval;
                }
            }

            if (WaveNumber > 0 && !IsWaveClear && _pendingToSpawn == 0 &&
                HealthTarget.ActiveEnemies.Count == 0)
            {
                IsWaveClear = true;
                IsBossWave = false;
                WaveBannerTimeRemaining = 2.25f;
            }
        }

        public void Configure(
            GameObject prefab,
            Transform player = null,
            GameObject interceptor = null,
            GameObject heavy = null)
        {
            enemyPrefab = prefab;
            if (player != null) playerTransform = player;
            if (interceptor != null) interceptorPrefab = interceptor;
            if (heavy != null) heavyPrefab = heavy;
        }

        private EnemyArchetype PickArchetypeForNextSpawn()
        {
            if (_spawnBossInCurrentWave)
            {
                _spawnBossInCurrentWave = false;
                return EnemyArchetype.HeavyGunship;
            }

            if (WaveNumber >= 2)
            {
                float interceptorChance = Mathf.Clamp(0.32f + WaveNumber * 0.04f, 0.32f, 0.58f);
                if (Random.value < interceptorChance)
                {
                    return EnemyArchetype.Interceptor;
                }
            }

            return EnemyArchetype.Fighter;
        }

        private void SpawnSingleEnemy(EnemyArchetype archetype)
        {
            Vector3 origin = playerTransform != null ? playerTransform.position : Vector3.zero;
            Vector3 forward = playerTransform != null ? playerTransform.forward : Vector3.forward;

            Vector3 spawnPos = origin + forward * minSpawnDistance;

            // Cari posisi yang benar-benar berjauhan dari musuh lain
            for (int attempt = 0; attempt < 8; attempt++)
            {
                _lastSpawnYaw = (_lastSpawnYaw + Random.Range(95f, 165f)) % 360f;
                float angle = _lastSpawnYaw;
                if (_totalSpawned == 0 && (angle < 30f || angle > 330f))
                {
                    angle = Random.value < 0.5f ? Random.Range(35f, 65f) : Random.Range(295f, 325f);
                }

                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * forward;
                float dist = Random.Range(minSpawnDistance, maxSpawnDistance);
                float yOffset = Random.Range(-verticalSpread, verticalSpread);
                Vector3 candidate = origin + dir * dist + Vector3.up * yOffset;

                if (ArenaBoundary.Instance != null)
                {
                    float maxSafe = ArenaBoundary.Instance.MapRadius * 0.85f;
                    if (candidate.magnitude > maxSafe)
                    {
                        candidate = candidate.normalized * maxSafe;
                    }
                }

                if (IsFarFromOtherEnemies(candidate))
                {
                    spawnPos = candidate;
                    break;
                }
                spawnPos = candidate;
            }

            GameObject prefabToSpawn = enemyPrefab;
            bool usingFallback = false;
            if (archetype == EnemyArchetype.Interceptor)
            {
                if (interceptorPrefab != null) prefabToSpawn = interceptorPrefab;
                else usingFallback = true;
            }
            else if (archetype == EnemyArchetype.HeavyGunship)
            {
                if (heavyPrefab != null) prefabToSpawn = heavyPrefab;
                else usingFallback = true;
            }

            Quaternion spawnRot = Quaternion.LookRotation((origin - spawnPos).normalized, Vector3.up);
            GameObject enemy = Instantiate(prefabToSpawn, spawnPos, spawnRot);
            enemy.name = $"{archetype}_{++_totalSpawned:00}";

            // Ensure archetype stats apply cleanly even if dedicated variant prefabs haven't been wired yet
            if (usingFallback)
            {
                if (enemy.TryGetComponent(out EnemyShipAI ai))
                {
                    ai.ApplyArchetype(archetype);
                }

                if (enemy.TryGetComponent(out HealthTarget health))
                {
                    if (archetype == EnemyArchetype.Interceptor)
                    {
                        health.Configure(Faction.Enemy, 65f, null, 150, "INTERCEPTOR", false);
                        enemy.transform.localScale *= 0.85f;
                    }
                    else if (archetype == EnemyArchetype.HeavyGunship)
                    {
                        health.Configure(Faction.Enemy, 260f, null, 350, "HEAVY GUNSHIP", true);
                        enemy.transform.localScale *= 1.55f;
                    }
                }
            }
        }

        private bool IsFarFromOtherEnemies(Vector3 pos)
        {
            List<HealthTarget> enemies = HealthTarget.ActiveEnemies;
            float minSq = minDistanceBetweenEnemies * minDistanceBetweenEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] == null) continue;
                if ((enemies[i].transform.position - pos).sqrMagnitude < minSq)
                {
                    return false;
                }
            }
            return true;
        }

        private void ResolvePlayer()
        {
            var found = FindFirstObjectByType<PlayerFlightController>();
            if (found != null)
            {
                playerTransform = found.transform;
            }
        }
    }
}
