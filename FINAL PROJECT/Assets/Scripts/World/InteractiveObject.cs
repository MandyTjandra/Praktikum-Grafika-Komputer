using System.Collections.Generic;
using Grafkom.SpaceShooter.Combat;
using Grafkom.SpaceShooter.Player;
using Grafkom.SpaceShooter.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Grafkom.SpaceShooter.World
{
    public enum InteractionActionType
    {
        ToggleLights,
        ToggleDoor,
        InspectAndCycleColor,
        LaunchCombatMission
    }

    /// <summary>
    /// Represents an interactive object in the 3D space environment (floodlights, hangar blast doors,
    /// energy crystal scanner, or parked starfighter) that responds to player interaction.
    /// </summary>
    public class InteractiveObject : MonoBehaviour
    {
        public static readonly List<InteractiveObject> ActiveInteractives = new List<InteractiveObject>();

        [Header("Interaction Info")]
        [SerializeField] private string objectTitle = "Orbital Device";
        [SerializeField] private InteractionActionType actionType = InteractionActionType.ToggleLights;
        [SerializeField] private string actionVerb = "Toggle";
        [TextArea(2, 4)]
        [SerializeField] private string inspectDescription = "Sci-fi orbital structure with URP PBR materials.";

        [Header("Mission Launch")]
        [SerializeField] private string targetSceneName = "SampleScene";

        [Header("1. Lights & Emissive Targets")]
        [SerializeField] private Light[] targetLights;
        [SerializeField] private Renderer[] emissiveRenderers;
        [SerializeField] private Color activeEmissionColor = new Color(0.25f, 1.8f, 2.6f, 1f);
        [SerializeField] private Color inactiveEmissionColor = new Color(0.05f, 0.08f, 0.12f, 1f);
        [SerializeField] private bool startLightsOn = true;

        [Header("2. Blast Door / Gate Targets")]
        [SerializeField] private Transform leftDoorPanel;
        [SerializeField] private Transform rightDoorPanel;
        [SerializeField] private Vector3 leftOpenOffset = new Vector3(-7.5f, 0f, 0f);
        [SerializeField] private Vector3 rightOpenOffset = new Vector3(7.5f, 0f, 0f);
        [SerializeField] private float doorSlideSpeed = 4.5f;
        [SerializeField] private GameObject doorEnergyField;
        [SerializeField] private bool startDoorOpen = false;

        [Header("3. Material Color Cycle Targets")]
        [SerializeField] private Renderer[] colorCycleRenderers;
        [SerializeField] private Light[] colorCycleLights;
        [SerializeField] private Color[] baseColorPresets = new[]
        {
            new Color(0.12f, 0.58f, 0.72f, 1f),
            new Color(0.15f, 0.72f, 0.36f, 1f),
            new Color(0.68f, 0.18f, 0.72f, 1f),
            new Color(0.85f, 0.48f, 0.12f, 1f)
        };
        [SerializeField] [ColorUsage(true, true)] private Color[] emissionPresets = new[]
        {
            new Color(0.2f, 1.9f, 2.6f, 1f),
            new Color(0.25f, 2.3f, 0.85f, 1f),
            new Color(2.2f, 0.35f, 2.4f, 1f),
            new Color(2.5f, 1.15f, 0.2f, 1f)
        };
        [SerializeField] private string[] presetNames = { "Cyan Plasma", "Emerald Ion", "Nebula Violet", "Solar Amber" };

        private bool _lightsOn;
        private bool _doorOpen;
        private int _colorIndex;
        private Vector3 _leftClosedPos;
        private Vector3 _rightClosedPos;
        private bool _initializedDoors;
        private float _barrierDissolve;
        private Material _barrierMatInstance;
        private static Material _sharedBurstVfxMat;
        private static readonly float[] CrystalPulseSpeeds = { 2.0f, 3.2f, 4.4f, 5.8f };
        private static readonly int DissolveId = Shader.PropertyToID("_DissolveAmount");
        private static readonly int PulseSpeedId = Shader.PropertyToID("_PulseSpeed");

        public string ObjectTitle => objectTitle;
        public InteractionActionType ActionType => actionType;
        public string InspectDescription => inspectDescription;
        public bool IsInspectPanelOpen { get; private set; }

        public string PromptLabel
        {
            get
            {
                switch (actionType)
                {
                    case InteractionActionType.ToggleLights:
                        return $"[F] {actionVerb} {objectTitle} ({(_lightsOn ? "ON -> OFF" : "OFF -> ON")})";
                    case InteractionActionType.ToggleDoor:
                        return $"[F] {actionVerb} {objectTitle} ({(_doorOpen ? "CLOSE" : "OPEN")})";
                    case InteractionActionType.InspectAndCycleColor:
                        string preset = presetNames != null && presetNames.Length > 0
                            ? presetNames[_colorIndex % presetNames.Length]
                            : $"Mode {_colorIndex + 1}";
                        return $"[F] Scan & Cycle {objectTitle} ({preset})";
                    case InteractionActionType.LaunchCombatMission:
                        return $"[F] Board {objectTitle} & Launch Mission";
                    default:
                        return $"[F] Interact with {objectTitle}";
                }
            }
        }

        private void OnEnable()
        {
            if (!ActiveInteractives.Contains(this))
            {
                ActiveInteractives.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveInteractives.Remove(this);
        }

        private void Awake()
        {
            bool planeCombatMode = IsPlaneCombatMode();
            _lightsOn = startLightsOn;
            _doorOpen = !planeCombatMode && startDoorOpen;

            if (leftDoorPanel != null && rightDoorPanel != null)
            {
                _leftClosedPos = leftDoorPanel.localPosition;
                _rightClosedPos = rightDoorPanel.localPosition;
                _initializedDoors = true;
                ApplyDoorInstant();
            }

            if (actionType == InteractionActionType.ToggleLights)
            {
                ApplyLightsState();
            }
            else if (actionType == InteractionActionType.InspectAndCycleColor)
            {
                ApplyColorPreset();
            }

            if (planeCombatMode)
            {
                SealHangarForPlaneCombat();
                enabled = false;
            }
        }

        private void SealHangarForPlaneCombat()
        {
            if (actionType != InteractionActionType.ToggleDoor) return;

            _doorOpen = false;
            ApplyDoorInstant();

            if (doorEnergyField != null)
            {
                doorEnergyField.SetActive(true);
                BoxCollider barrierCol = doorEnergyField.GetComponent<BoxCollider>();
                if (barrierCol == null)
                {
                    barrierCol = doorEnergyField.AddComponent<BoxCollider>();
                }
                barrierCol.isTrigger = false;
                barrierCol.enabled = true;
                barrierCol.size = new Vector3(1f, 1.15f, 4f);
            }
        }

        private static bool IsPlaneCombatMode()
        {
            return FindFirstObjectByType<PlayerFlightController>() != null
                || FindFirstObjectByType<EnemySpawner>() != null
                || FindFirstObjectByType<ArenaBoundary>() != null;
        }

        private void Update()
        {
            if (actionType != InteractionActionType.ToggleDoor || !_initializedDoors) return;

            Vector3 targetLeft = _doorOpen ? _leftClosedPos + leftOpenOffset : _leftClosedPos;
            Vector3 targetRight = _doorOpen ? _rightClosedPos + rightOpenOffset : _rightClosedPos;

            leftDoorPanel.localPosition = Vector3.MoveTowards(leftDoorPanel.localPosition, targetLeft, doorSlideSpeed * Time.deltaTime);
            rightDoorPanel.localPosition = Vector3.MoveTowards(rightDoorPanel.localPosition, targetRight, doorSlideSpeed * Time.deltaTime);

            // Smoothly animate SG_EnergyBarrier _DissolveAmount when opening/closing the Blast Door
            if (doorEnergyField != null)
            {
                float targetDissolve = _doorOpen ? 1f : 0f;
                if (!Mathf.Approximately(_barrierDissolve, targetDissolve))
                {
                    _barrierDissolve = Mathf.MoveTowards(_barrierDissolve, targetDissolve, 2.4f * Time.deltaTime);
                    ApplyBarrierDissolve(_barrierDissolve);
                }
            }
        }

        public string TriggerInteraction()
        {
            if (IsPlaneCombatMode()) return string.Empty;

            switch (actionType)
            {
                case InteractionActionType.ToggleLights:
                    _lightsOn = !_lightsOn;
                    ApplyLightsState();
                    SoundManager.PlayPowerRelay(_lightsOn);
                    return $"{objectTitle}: {(_lightsOn ? "LIGHTS ON" : "LIGHTS OFF")}";

                case InteractionActionType.ToggleDoor:
                    _doorOpen = !_doorOpen;
                    if (doorEnergyField != null)
                    {
                        doorEnergyField.SetActive(true);
                        SpawnInteractionBurst(doorEnergyField.transform.position, new Color(0.25f, 0.92f, 1f, 1f), 26);
                    }
                    ApplyLightsState();
                    SoundManager.PlayDoorHydraulic(_doorOpen);
                    return $"{objectTitle}: {(_doorOpen ? "OPENED" : "CLOSED")}";

                case InteractionActionType.InspectAndCycleColor:
                    int count = Mathf.Max(1, baseColorPresets.Length);
                    _colorIndex = (_colorIndex + 1) % count;
                    IsInspectPanelOpen = true;
                    ApplyColorPreset();
                    SoundManager.PlayCrystalResonance(_colorIndex);
                    Color burstCol = baseColorPresets[_colorIndex % baseColorPresets.Length];
                    Vector3 burstPos = colorCycleRenderers != null && colorCycleRenderers.Length > 0 && colorCycleRenderers[0] != null
                        ? colorCycleRenderers[0].transform.position
                        : transform.position + Vector3.up * 2f;
                    SpawnInteractionBurst(burstPos, burstCol, 30);
                    string presetName = presetNames != null && _colorIndex < presetNames.Length
                        ? presetNames[_colorIndex]
                        : $"Preset {_colorIndex + 1}";
                    return $"{objectTitle} Resonance: {presetName}";

                case InteractionActionType.LaunchCombatMission:
                    Time.timeScale = 1f;
                    AudioListener.pause = false;
                    SoundManager.PlayShipLaunch();
                    SceneManager.LoadScene(targetSceneName);
                    return $"Launching {targetSceneName}...";

                default:
                    return $"Interacted with {objectTitle}";
            }
        }

        public void CloseInspectPanel()
        {
            IsInspectPanelOpen = false;
        }

        private void ApplyLightsState()
        {
            bool enabledState = actionType == InteractionActionType.ToggleDoor ? _doorOpen : _lightsOn;

            if (targetLights != null)
            {
                foreach (Light l in targetLights)
                {
                    if (l != null) l.enabled = enabledState;
                }
            }

            if (emissiveRenderers != null)
            {
                Color targetEmissive = enabledState ? activeEmissionColor : inactiveEmissionColor;
                foreach (Renderer r in emissiveRenderers)
                {
                    if (r == null) continue;
                    Material mat = r.material;
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", targetEmissive);
                    }
                }
            }
        }

        private void ApplyDoorInstant()
        {
            if (!_initializedDoors) return;
            leftDoorPanel.localPosition = _doorOpen ? _leftClosedPos + leftOpenOffset : _leftClosedPos;
            rightDoorPanel.localPosition = _doorOpen ? _rightClosedPos + rightOpenOffset : _rightClosedPos;
            _barrierDissolve = _doorOpen ? 1f : 0f;
            ApplyBarrierDissolve(_barrierDissolve);
        }

        private void ApplyBarrierDissolve(float dissolve01)
        {
            if (doorEnergyField == null) return;
            if (_barrierMatInstance == null && doorEnergyField.TryGetComponent(out Renderer r))
            {
                _barrierMatInstance = r.material;
            }
            if (_barrierMatInstance != null && _barrierMatInstance.HasProperty(DissolveId))
            {
                _barrierMatInstance.SetFloat(DissolveId, dissolve01);
            }
            doorEnergyField.SetActive(dissolve01 < 0.99f);
        }

        private void ApplyColorPreset()
        {
            if (baseColorPresets == null || baseColorPresets.Length == 0) return;

            Color baseCol = baseColorPresets[_colorIndex % baseColorPresets.Length];
            Color emissiveCol = emissionPresets != null && emissionPresets.Length > 0
                ? emissionPresets[_colorIndex % emissionPresets.Length]
                : baseCol * 2f;
            float pulseSpeed = CrystalPulseSpeeds[_colorIndex % CrystalPulseSpeeds.Length];

            if (colorCycleRenderers != null)
            {
                foreach (Renderer r in colorCycleRenderers)
                {
                    if (r == null) continue;
                    Material mat = r.material;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", emissiveCol);
                    }
                    if (mat.HasProperty(PulseSpeedId))
                    {
                        mat.SetFloat(PulseSpeedId, pulseSpeed);
                    }
                }
            }

            if (colorCycleLights != null)
            {
                Color lightCol = new Color(
                    Mathf.Clamp01(baseCol.r * 1.25f),
                    Mathf.Clamp01(baseCol.g * 1.25f),
                    Mathf.Clamp01(baseCol.b * 1.25f),
                    1f
                );
                foreach (Light l in colorCycleLights)
                {
                    if (l != null) l.color = lightCol;
                }
            }
        }

        public void ConfigureLightToggle(string title, string verb, Light[] lights, Renderer[] renderers, Color activeGlow)
        {
            objectTitle = title;
            actionType = InteractionActionType.ToggleLights;
            actionVerb = verb;
            targetLights = lights;
            emissiveRenderers = renderers;
            activeEmissionColor = activeGlow;
            startLightsOn = true;
        }

        public void ConfigureDoorToggle(string title, Transform leftPanel, Transform rightPanel, GameObject energyField, Light[] indicatorLights)
        {
            objectTitle = title;
            actionType = InteractionActionType.ToggleDoor;
            actionVerb = "Toggle";
            leftDoorPanel = leftPanel;
            rightDoorPanel = rightPanel;
            doorEnergyField = energyField;
            targetLights = indicatorLights;
            startDoorOpen = false;
        }

        public void ConfigureColorAndInfo(string title, string description, Renderer[] renderers, Light[] lights)
        {
            objectTitle = title;
            actionType = InteractionActionType.InspectAndCycleColor;
            actionVerb = "Scan";
            inspectDescription = description;
            colorCycleRenderers = renderers;
            colorCycleLights = lights;
        }

        public void ConfigureMissionLaunch(string title, string sceneName)
        {
            objectTitle = title;
            actionType = InteractionActionType.LaunchCombatMission;
            actionVerb = "Board";
            targetSceneName = sceneName;
        }

        private static void SpawnInteractionBurst(Vector3 position, Color color, short particleCount)
        {
            var go = new GameObject("FX_InteractionBurst");
            go.transform.position = position;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.65f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.36f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, particleCount) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.6f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var psRenderer = go.GetComponent<ParticleSystemRenderer>();
            if (_sharedBurstVfxMat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (shader != null)
                {
                    Texture2D glowTex = PlayerThrusterVFX.CreateSoftGlowTexture(64);
                    _sharedBurstVfxMat = new Material(shader);
                    _sharedBurstVfxMat.mainTexture = glowTex;
                    if (_sharedBurstVfxMat.HasProperty("_BaseMap")) _sharedBurstVfxMat.SetTexture("_BaseMap", glowTex);
                    if (_sharedBurstVfxMat.HasProperty("_BaseColor")) _sharedBurstVfxMat.SetColor("_BaseColor", new Color(2.2f, 2.2f, 2.2f, 1f));
                    if (_sharedBurstVfxMat.HasProperty("_Surface")) _sharedBurstVfxMat.SetFloat("_Surface", 1f);
                    _sharedBurstVfxMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    _sharedBurstVfxMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    _sharedBurstVfxMat.SetInt("_ZWrite", 0);
                    _sharedBurstVfxMat.renderQueue = 3000;
                }
            }
            if (_sharedBurstVfxMat != null) psRenderer.sharedMaterial = _sharedBurstVfxMat;
            psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            ps.Play();
        }
    }
}
