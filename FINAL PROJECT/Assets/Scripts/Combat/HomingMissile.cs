using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.Player;
using UnityEngine;

namespace Grafkom.SpaceShooter.Combat
{
    /// <summary>
    /// Futuristic homing missile that flies forward briefly after launch, then steers toward a locked target.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class HomingMissile : MonoBehaviour
    {
        [Header("Flight & Guidance")]
        [SerializeField] private float startSpeed = 35f;
        [SerializeField] private float maxSpeed = 95f;
        [SerializeField] private float acceleration = 60f;
        [SerializeField] private float turnSpeedDegrees = 175f;
        [SerializeField] private float guidanceDelay = 0.14f;
        [SerializeField] private float lifetime = 6f;

        [Header("Warhead")]
        [SerializeField] private float damage = 75f;
        [SerializeField] private float splashRadius = 5f;
        [SerializeField] private AudioClip explosionClip;

        private static Texture2D _sharedGlowTex;
        private static Material _sharedExplosionMat;
        private static Material _sharedShockwaveMat;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Rigidbody _rb;
        private GameObject _owner;
        private Faction _ownerFaction;
        private Transform _target;
        private float _currentSpeed;
        private float _elapsed;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
        }

        public void Initialize(GameObject owner, Faction ownerFaction, Transform target, Vector3 launchDirection, float inheritedSpeed)
        {
            _owner = owner;
            _ownerFaction = ownerFaction;
            _target = target;
            _currentSpeed = startSpeed + Mathf.Max(0f, inheritedSpeed);
            _elapsed = 0f;

            transform.rotation = Quaternion.LookRotation(launchDirection.normalized, Vector3.up);
            _rb.linearVelocity = transform.forward * _currentSpeed;
            Destroy(gameObject, lifetime);
        }

        private void FixedUpdate()
        {
            _elapsed += Time.fixedDeltaTime;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, maxSpeed, acceleration * Time.fixedDeltaTime);

            if (_elapsed >= guidanceDelay && _target != null && _target.gameObject.activeInHierarchy)
            {
                Vector3 toTarget = (_target.position - transform.position).normalized;
                if (toTarget.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toTarget, transform.up);
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation,
                        targetRot,
                        turnSpeedDegrees * Time.fixedDeltaTime
                    );
                }
            }

            _rb.linearVelocity = transform.forward * _currentSpeed;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.isTrigger) return;
            if (_owner != null && other.transform.IsChildOf(_owner.transform)) return;
            if (other.GetComponentInParent<LaserProjectile>() != null) return;
            if (other.GetComponentInParent<HomingMissile>() != null) return;

            HealthTarget directHit = other.GetComponentInParent<HealthTarget>();
            if (directHit != null && directHit.Team == _ownerFaction) return;

            Detonate();
        }

        private void Detonate()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, splashRadius);
            foreach (Collider hit in hits)
            {
                HealthTarget target = hit.GetComponentInParent<HealthTarget>();
                if (target != null && target.Team != _ownerFaction)
                {
                    target.TakeDamage(damage, transform.position);
                }
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.PlayExplosion(transform.position, heavyWarhead: true);
            }
            else if (explosionClip != null)
            {
                AudioSource.PlayClipAtPoint(explosionClip, transform.position, 0.9f);
            }

            SpawnMissileExplosion(transform.position);
            PlayerCameraFollow.TriggerExplosionShake(transform.position, 0.52f);

            // Lepaskan TrailRenderer agar jejak asap memudar halus setelah hulu ledak meledak
            TrailRenderer trail = GetComponentInChildren<TrailRenderer>();
            if (trail != null)
            {
                trail.transform.SetParent(null, true);
                trail.autodestruct = true;
            }

            Destroy(gameObject);
        }

        private static Material GetOrCreateExplosionMaterial()
        {
            if (_sharedExplosionMat != null) return _sharedExplosionMat;

            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (particleShader == null) return null;

            if (_sharedGlowTex == null)
            {
                _sharedGlowTex = PlayerThrusterVFX.CreateSoftGlowTexture(64);
            }

            _sharedExplosionMat = new Material(particleShader);
            _sharedExplosionMat.mainTexture = _sharedGlowTex;
            if (_sharedExplosionMat.HasProperty("_BaseMap")) _sharedExplosionMat.SetTexture("_BaseMap", _sharedGlowTex);
            Color hdrFire = new Color(3.6f, 1.35f, 0.25f, 1f);
            if (_sharedExplosionMat.HasProperty("_BaseColor")) _sharedExplosionMat.SetColor("_BaseColor", hdrFire);
            if (_sharedExplosionMat.HasProperty("_Color")) _sharedExplosionMat.SetColor("_Color", hdrFire);
            if (_sharedExplosionMat.HasProperty("_Surface")) _sharedExplosionMat.SetFloat("_Surface", 1f);
            _sharedExplosionMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedExplosionMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            _sharedExplosionMat.SetInt("_ZWrite", 0);
            _sharedExplosionMat.renderQueue = 3000;
            return _sharedExplosionMat;
        }

        private static Material GetOrCreateShockwaveMaterial()
        {
            if (_sharedShockwaveMat != null) return _sharedShockwaveMat;

            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) return null;

            _sharedShockwaveMat = new Material(unlitShader);
            _sharedShockwaveMat.SetFloat("_Surface", 1f);
            _sharedShockwaveMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedShockwaveMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            _sharedShockwaveMat.SetInt("_ZWrite", 0);
            _sharedShockwaveMat.renderQueue = 3000;
            Color waveCol = new Color(1f, 0.72f, 0.25f, 0.75f);
            if (_sharedShockwaveMat.HasProperty("_BaseColor")) _sharedShockwaveMat.SetColor("_BaseColor", waveCol);
            return _sharedShockwaveMat;
        }

        private static void SpawnMissileExplosion(Vector3 position)
        {
            Material plasmaMat = GetOrCreateExplosionMaterial();

            // 1. Bola api & percikan besar
            var fxObj = new GameObject("FX_MissileExplosion");
            fxObj.transform.position = position;
            var ps = fxObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.8f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 26f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.1f, 1f), new Color(1f, 0.95f, 0.45f, 1f));
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 55) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.1f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var psRenderer = fxObj.GetComponent<ParticleSystemRenderer>();
            if (plasmaMat != null) psRenderer.sharedMaterial = plasmaMat;
            psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();

            // 2. Gelombang kejut (Shockwave sphere expanding with MaterialPropertyBlock — zero material leaks)
            var waveObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            waveObj.name = "FX_MissileShockwave";
            Destroy(waveObj.GetComponent<Collider>());
            waveObj.transform.position = position;
            waveObj.transform.localScale = Vector3.one * 0.6f;

            Material waveMat = GetOrCreateShockwaveMaterial();
            if (waveMat != null)
            {
                var waveRenderer = waveObj.GetComponent<Renderer>();
                waveRenderer.sharedMaterial = waveMat;
                waveRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            waveObj.AddComponent<ShockwaveExpand>();
        }

        private class ShockwaveExpand : MonoBehaviour
        {
            private float _elapsed;
            private const float Duration = 0.38f;
            private Renderer _renderer;
            private MaterialPropertyBlock _propBlock;

            private void Awake()
            {
                _renderer = GetComponent<Renderer>();
                _propBlock = new MaterialPropertyBlock();
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / Duration);
                float scale = Mathf.Lerp(0.8f, 12f, 1f - Mathf.Pow(1f - t, 3f));
                transform.localScale = Vector3.one * scale;

                if (_renderer != null)
                {
                    Color c = new Color(1f, 0.72f, 0.25f, Mathf.Lerp(0.75f, 0f, t));
                    _propBlock.SetColor(BaseColorId, c);
                    _renderer.SetPropertyBlock(_propBlock);
                }

                if (_elapsed >= Duration)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
