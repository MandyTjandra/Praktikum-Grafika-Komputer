using UnityEngine;
using UnityEngine.Rendering;

namespace Grafkom.SpaceShooter.Player
{
    /// <summary>
    /// Controls twin afterburner thruster cores, smooth plasma particles, and wingtip trails.
    /// Switches smoothly from cyan cruise flame to fiery red when Boost (Left Shift) is held.
    /// </summary>
    public class PlayerThrusterVFX : MonoBehaviour
    {
        [Header("Twin Nozzle Local Offsets")]
        [SerializeField] private Vector3 leftNozzleOffset = new Vector3(-0.42f, -0.22f, -2.25f);
        [SerializeField] private Vector3 rightNozzleOffset = new Vector3(0.42f, -0.22f, -2.25f);

        [Header("Cruise vs Boost")]
        [SerializeField] private float cruiseEmission = 22f;
        [SerializeField] private float boostEmission = 85f;
        [SerializeField] private float cruiseSpeed = 5f;
        [SerializeField] private float boostParticleSpeed = 16f;
        [SerializeField] private float cruiseSize = 0.28f;
        [SerializeField] private float boostSize = 0.56f;

        private PlayerFlightController _flight;
        private readonly ParticleSystem[] _particles = new ParticleSystem[2];
        private readonly Transform[] _cores = new Transform[2];
        private TrailRenderer[] _wingTrails;

        private Material _coreMat;
        private Material _particleMat;
        private float _boostBlend;

        private static readonly Color CruiseCoreHdr = new Color(0.35f, 2.2f, 4.2f, 1f);
        private static readonly Color BoostCoreHdr = new Color(4.6f, 0.35f, 0.15f, 1f);
        private static readonly Color CruiseParticleColor = new Color(0.3f, 0.82f, 1f, 0.85f);
        private static readonly Color BoostParticleColor = new Color(1f, 0.22f, 0.12f, 1f);

        private void Awake()
        {
            _flight = GetComponent<PlayerFlightController>();
            BuildVFX();
        }

        private void Update()
        {
            bool boosting = _flight != null && _flight.IsBoosting;
            bool braking = _flight != null && _flight.IsBraking;
            _boostBlend = Mathf.MoveTowards(_boostBlend, boosting ? 1f : 0f, Time.deltaTime * 8f);
            float throttleScale = braking ? 0.4f : 1f;

            Color coreHdr = Color.Lerp(CruiseCoreHdr, BoostCoreHdr, _boostBlend) * throttleScale;
            if (_coreMat != null)
            {
                if (_coreMat.HasProperty("_BaseColor")) _coreMat.SetColor("_BaseColor", coreHdr);
                if (_coreMat.HasProperty("_Color")) _coreMat.SetColor("_Color", coreHdr);
            }

            Color pCol = Color.Lerp(CruiseParticleColor, BoostParticleColor, _boostBlend);
            float emitRate = Mathf.Lerp(cruiseEmission * throttleScale, boostEmission, _boostBlend);
            float pSpeed = Mathf.Lerp(cruiseSpeed * throttleScale, boostParticleSpeed, _boostBlend);
            float pSize = Mathf.Lerp(cruiseSize * throttleScale, boostSize, _boostBlend);

            for (int i = 0; i < _particles.Length; i++)
            {
                if (_particles[i] == null) continue;
                var main = _particles[i].main;
                var emission = _particles[i].emission;
                emission.rateOverTime = emitRate;
                main.startSpeed = pSpeed;
                main.startSize = pSize;
                main.startColor = pCol;
            }

            Vector3 coreScale = Vector3.Lerp(new Vector3(0.22f, 0.22f, 0.55f), new Vector3(0.36f, 0.36f, 1.35f), _boostBlend);
            for (int i = 0; i < _cores.Length; i++)
            {
                if (_cores[i] != null) _cores[i].localScale = coreScale;
            }

            if (_wingTrails != null)
            {
                foreach (TrailRenderer tr in _wingTrails)
                {
                    if (tr == null) continue;
                    tr.time = Mathf.Lerp(0.14f, 0.5f, _boostBlend);
                    tr.startWidth = Mathf.Lerp(0.05f, 0.14f, _boostBlend);
                }
            }
        }

        private void BuildVFX()
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader != null)
            {
                _coreMat = new Material(unlitShader);
                if (_coreMat.HasProperty("_BaseColor")) _coreMat.SetColor("_BaseColor", CruiseCoreHdr);
                if (_coreMat.HasProperty("_Color")) _coreMat.SetColor("_Color", CruiseCoreHdr);
            }

            Texture2D softCircle = CreateSoftGlowTexture(64);
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? unlitShader;
            if (particleShader != null)
            {
                _particleMat = new Material(particleShader);
                _particleMat.mainTexture = softCircle;
                if (_particleMat.HasProperty("_BaseMap")) _particleMat.SetTexture("_BaseMap", softCircle);
                if (_particleMat.HasProperty("_BaseColor")) _particleMat.SetColor("_BaseColor", Color.white);
                if (_particleMat.HasProperty("_Surface")) _particleMat.SetFloat("_Surface", 1f);
                if (_particleMat.HasProperty("_Blend")) _particleMat.SetFloat("_Blend", 2f); // Additive
                _particleMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                _particleMat.SetInt("_DstBlend", (int)BlendMode.One);
                _particleMat.SetInt("_ZWrite", 0);
                _particleMat.renderQueue = 3000;
            }

            Vector3[] offsets = { leftNozzleOffset, rightNozzleOffset };
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                _cores[i] = CreateThrusterCore($"FX_ThrusterCore_{side}", offsets[i]);
                _particles[i] = CreateThrusterParticles($"FX_BoostParticles_{side}", offsets[i]);
            }

            _wingTrails = new[]
            {
                CreateWingTrail("FX_WingTrail_Left", new Vector3(-2.55f, -0.05f, -1.2f)),
                CreateWingTrail("FX_WingTrail_Right", new Vector3(2.55f, -0.05f, -1.2f))
            };
        }

        private Transform CreateThrusterCore(string objName, Vector3 localPos)
        {
            var coreObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coreObj.name = objName;
            Destroy(coreObj.GetComponent<Collider>());
            coreObj.transform.SetParent(transform, false);
            coreObj.transform.localPosition = localPos;
            coreObj.transform.localScale = new Vector3(0.22f, 0.22f, 0.55f);

            var mr = coreObj.GetComponent<Renderer>();
            if (_coreMat != null) mr.sharedMaterial = _coreMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return coreObj.transform;
        }

        private ParticleSystem CreateThrusterParticles(string objName, Vector3 localPos)
        {
            var psObj = new GameObject(objName);
            psObj.transform.SetParent(transform, false);
            psObj.transform.localPosition = localPos;
            psObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var ps = psObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = 0.22f;
            main.startSpeed = cruiseSpeed;
            main.startSize = cruiseSize;
            main.startColor = CruiseParticleColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;

            var emission = ps.emission;
            emission.rateOverTime = cruiseEmission;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.1f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var psRenderer = psObj.GetComponent<ParticleSystemRenderer>();
            if (_particleMat != null) psRenderer.sharedMaterial = _particleMat;
            psRenderer.shadowCastingMode = ShadowCastingMode.Off;

            ps.Play();
            return ps;
        }

        private TrailRenderer CreateWingTrail(string trailName, Vector3 localPos)
        {
            var obj = new GameObject(trailName);
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = localPos;

            var tr = obj.AddComponent<TrailRenderer>();
            tr.time = 0.14f;
            tr.startWidth = 0.05f;
            tr.endWidth = 0f;
            tr.shadowCastingMode = ShadowCastingMode.Off;
            tr.receiveShadows = false;
            if (_coreMat != null) tr.sharedMaterial = _coreMat;
            return tr;
        }

        public static Texture2D CreateSoftGlowTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
