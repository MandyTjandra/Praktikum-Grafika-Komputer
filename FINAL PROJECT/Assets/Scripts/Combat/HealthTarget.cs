using System.Collections.Generic;
using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.Player;
using UnityEngine;

namespace Grafkom.SpaceShooter.Combat
{
    public enum Faction
    {
        Player,
        Enemy
    }

    /// <summary>
    /// Tracks health, faction identity, and explosion feedback for ships and destructible targets.
    /// Maintains a static registry of active enemies for efficient missile lock-on queries.
    /// </summary>
    public class HealthTarget : MonoBehaviour
    {
        public static readonly List<HealthTarget> ActiveEnemies = new List<HealthTarget>();
        public static event System.Action<HealthTarget> OnEnemyDestroyed;
        public static event System.Action<HealthTarget, bool> OnEnemyDamaged;
        public static event System.Action<float, Vector3> OnPlayerDamaged;

        private static Texture2D _sharedGlowTex;
        private static Material _sharedBurstMat;

        [Header("Identity & Health")]
        [SerializeField] private Faction faction = Faction.Enemy;
        [SerializeField] private string displayName = string.Empty;
        [SerializeField] private bool isEliteOrBoss = false;
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private int scoreValue = 100;

        [Header("Audio")]
        [SerializeField] private AudioClip explosionClip;
        [SerializeField] [Range(0f, 1f)] private float explosionVolume = 0.85f;

        private float _currentHealth;
        private bool _isDead;

        public Faction Team => faction;
        public string DisplayName => displayName;
        public bool IsEliteOrBoss => isEliteOrBoss;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => maxHealth;
        public int ScoreValue => scoreValue;
        public float HealthNormalized => maxHealth > 0f ? Mathf.Clamp01(_currentHealth / maxHealth) : 0f;
        public bool IsDead => _isDead;

        private void Awake()
        {
            _currentHealth = maxHealth;
        }

        private void OnEnable()
        {
            if (faction == Faction.Enemy && !ActiveEnemies.Contains(this))
            {
                ActiveEnemies.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
        }

        public void Configure(
            Faction targetFaction,
            float health,
            AudioClip dieClip = null,
            int customScore = -1,
            string customName = null,
            bool elite = false)
        {
            faction = targetFaction;
            maxHealth = health;
            _currentHealth = health;
            if (dieClip != null) explosionClip = dieClip;
            if (customScore > 0) scoreValue = customScore;
            if (customName != null) displayName = customName;
            isEliteOrBoss = elite;
        }

        public void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (_isDead || amount <= 0f) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            bool fatal = _currentHealth <= 0f;
            SpawnImpactBurst(hitPoint, isFatal: fatal);

            if (faction == Faction.Player)
            {
                OnPlayerDamaged?.Invoke(amount, hitPoint);
                PlayerCameraFollow.TriggerShake(Mathf.Clamp(amount / 26f, 0.28f, 0.75f));
                if (!fatal)
                {
                    SoundManager.PlayHullImpact(Mathf.Clamp(amount / 18f, 0.55f, 1.15f));
                }
            }
            else
            {
                OnEnemyDamaged?.Invoke(this, fatal);
                if (!fatal)
                {
                    SoundManager.PlayHitConfirm();
                    if (TryGetComponent(out EnemyShipAI ai))
                    {
                        ai.NotifyDamaged();
                    }
                }
            }

            if (fatal)
            {
                Die();
            }
        }

        private void Die()
        {
            _isDead = true;
            ActiveEnemies.Remove(this);

            if (SoundManager.Instance != null)
            {
                SoundManager.PlayExplosion(transform.position, heavyWarhead: isEliteOrBoss);
            }
            else if (explosionClip != null)
            {
                AudioSource.PlayClipAtPoint(explosionClip, transform.position, explosionVolume);
            }

            PlayerCameraFollow.TriggerExplosionShake(transform.position, isEliteOrBoss ? 0.65f : 0.42f);

            if (faction == Faction.Enemy)
            {
                OnEnemyDestroyed?.Invoke(this);
                Destroy(gameObject);
            }
            else
            {
                // Nonaktifkan pesawat player saat hancur agar referensi kamera tidak error
                gameObject.SetActive(false);
            }
        }

        private static void SpawnImpactBurst(Vector3 position, bool isFatal)
        {
            var burstObj = new GameObject(isFatal ? "FX_ExplosionBurst" : "FX_HitSpark");
            burstObj.transform.position = position;

            var ps = burstObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = isFatal ? 0.65f : 0.25f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(isFatal ? 6f : 3f, isFatal ? 20f : 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(isFatal ? 0.4f : 0.15f, isFatal ? 1.4f : 0.35f);
            main.startColor = isFatal
                ? new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f, 1f), new Color(1f, 0.9f, 0.35f, 1f))
                : new ParticleSystem.MinMaxGradient(new Color(1f, 0.7f, 0.25f, 1f));
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(isFatal ? 38 : 12)) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = isFatal ? 0.8f : 0.2f;

            var renderer = burstObj.GetComponent<ParticleSystemRenderer>();
            Material sharedMat = GetOrCreateSharedBurstMaterial();
            if (sharedMat != null)
            {
                renderer.sharedMaterial = sharedMat;
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            ps.Play();
        }

        private static Material GetOrCreateSharedBurstMaterial()
        {
            if (_sharedBurstMat != null) return _sharedBurstMat;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return null;

            if (_sharedGlowTex == null)
            {
                _sharedGlowTex = PlayerThrusterVFX.CreateSoftGlowTexture(64);
            }

            _sharedBurstMat = new Material(shader);
            _sharedBurstMat.mainTexture = _sharedGlowTex;
            if (_sharedBurstMat.HasProperty("_BaseMap")) _sharedBurstMat.SetTexture("_BaseMap", _sharedGlowTex);
            if (_sharedBurstMat.HasProperty("_BaseColor")) _sharedBurstMat.SetColor("_BaseColor", new Color(2.5f, 1.2f, 0.3f, 1f));
            if (_sharedBurstMat.HasProperty("_Surface")) _sharedBurstMat.SetFloat("_Surface", 1f);
            _sharedBurstMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedBurstMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            _sharedBurstMat.SetInt("_ZWrite", 0);
            _sharedBurstMat.renderQueue = 3000;
            return _sharedBurstMat;
        }
    }
}
