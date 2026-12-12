using Grafkom.SpaceShooter.UI;
using UnityEngine;

namespace Grafkom.SpaceShooter.Audio
{
    /// <summary>
    /// Centralized 2D/distance-safe SFX and flight audio manager ensuring boost afterburners,
    /// engine cruise hum, weapons, lock-on chimes, distant explosions, hangar interactions,
    /// and UI feedback are always rich, clear, and majestic.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [Header("Music & Primary Weapons")]
        [SerializeField] private AudioClip bgmClip;
        [SerializeField] private AudioClip laserClip;
        [SerializeField] private AudioClip enemyLaserClip;
        [SerializeField] private AudioClip missileClip;
        [SerializeField] private AudioClip explosionClip;
        [SerializeField] private AudioClip explosionSubClip;

        [Header("Flight & Afterburner Boost")]
        [SerializeField] private AudioClip engineCruiseClip;
        [SerializeField] private AudioClip boostIgnitionClip;
        [SerializeField] private AudioClip boostLoopClip;
        [SerializeField] private AudioClip brakeEngageClip;

        [Header("Combat Feedback & Reload")]
        [SerializeField] private AudioClip lockProgressClip;
        [SerializeField] private AudioClip lockCompleteClip;
        [SerializeField] private AudioClip reloadStartClip;
        [SerializeField] private AudioClip reloadReadyClip;
        [SerializeField] private AudioClip weaponSwitchClip;
        [SerializeField] private AudioClip hitConfirmClip;
        [SerializeField] private AudioClip hullImpactClip;
        [SerializeField] private AudioClip warningPulseClip;

        [Header("Hangar & UI")]
        [SerializeField] private AudioClip crystalResonanceClip;
        [SerializeField] private AudioClip doorHydraulicClip;
        [SerializeField] private AudioClip powerRelayClip;
        [SerializeField] private AudioClip shipLaunchClip;
        [SerializeField] private AudioClip footstepMetalClip;
        [SerializeField] private AudioClip uiClickClip;

        [Header("Volumes")]
        [SerializeField] [Range(0f, 1f)] private float laserVolume = 0.68f;
        [SerializeField] [Range(0f, 1f)] private float enemyLaserVolume = 0.24f;
        [SerializeField] [Range(0f, 1f)] private float missileVolume = 0.85f;
        [SerializeField] [Range(0f, 1f)] private float explosionVolume = 0.92f;
        [SerializeField] [Range(0f, 1f)] private float lockBeepVolume = 0.45f;
        [SerializeField] [Range(0f, 1f)] private float boostIgnitionVolume = 0.88f;
        [SerializeField] [Range(0f, 1f)] private float boostLoopVolume = 0.42f;
        [SerializeField] [Range(0f, 1f)] private float engineCruiseVolume = 0.22f;
        [SerializeField] [Range(0f, 1f)] private float brakeVolume = 0.48f;
        [SerializeField] [Range(0f, 1f)] private float combatFeedbackVolume = 0.58f;
        [SerializeField] [Range(0f, 1f)] private float hangarVolume = 0.72f;
        [SerializeField] [Range(0f, 1f)] private float footstepVolume = 0.28f;
        [SerializeField] [Range(0f, 1f)] private float uiVolume = 0.45f;

        private AudioSource _bgmSource;
        private AudioSource _sfxSource;
        private AudioSource _pitchedSource;
        private AudioSource _engineLoopSource;
        private AudioSource _boostLoopSource;
        private AudioSource _uiSource;

        private float _boostBlend;
        private float _flightPresence;
        private float _lastFlightHeartbeat = -10f;
        private float _lastBoostIgnitionTime = -10f;
        private float _lastBrakeTime = -10f;
        private float _lastHitConfirmTime = -10f;
        private float _lastHullImpactTime = -10f;
        private float _lastWarningTime = -10f;

        private static readonly float[] CrystalScalePitches = { 1.0f, 1.12246f, 1.25992f, 1.49831f };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _bgmSource = Create2DSource("2D_BGM", loop: true);
            _sfxSource = Create2DSource("2D_SFX");
            _pitchedSource = Create2DSource("2D_SFX_Pitched");
            _engineLoopSource = Create2DSource("2D_EngineCruiseLoop", loop: true);
            _boostLoopSource = Create2DSource("2D_BoostAfterburnerLoop", loop: true);
            _uiSource = Create2DSource("2D_UI", ignorePause: true);

            ResolveSceneAudioFallback();
            EnsureProceduralClips();
            PreloadAllClips();

            EnsureSingleAudioListener();
            ApplySettings();
            StartBGM();
            StartFlightLoops();
        }

        private void LateUpdate()
        {
            // Mute continuous engine/boost loops cleanly if flight controller stopped updating (paused, dead, hangar)
            if (Time.unscaledTime - _lastFlightHeartbeat > 0.12f)
            {
                _flightPresence = Mathf.MoveTowards(_flightPresence, 0f, Time.unscaledDeltaTime * 5f);
                _boostBlend = Mathf.MoveTowards(_boostBlend, 0f, Time.unscaledDeltaTime * 5f);
                ApplyFlightLoopParameters(0.5f, false);
            }
        }

        public void ApplySettings()
        {
            GameSettings.ApplyAudio();
            if (_bgmSource != null)
            {
                _bgmSource.volume = GameSettings.BgmVolume;
            }
        }

        public void Configure(AudioClip laser, AudioClip explosion, AudioClip bgm = null, AudioClip missile = null)
        {
            if (laser != null) laserClip = laser;
            if (explosion != null) explosionClip = explosion;
            if (bgm != null) bgmClip = bgm;
            if (missile != null) missileClip = missile;
        }

        // --- Flight & Boost Audio ---

        public static void UpdateFlightAudio(float speedNormalized, bool isBoosting, bool isBraking, bool isActive)
        {
            if (Instance == null) return;

            Instance._lastFlightHeartbeat = Time.unscaledTime;
            float dt = Time.deltaTime;

            float targetPresence = isActive ? 1f : 0f;
            Instance._flightPresence = Mathf.MoveTowards(Instance._flightPresence, targetPresence, dt * 6f);
            Instance._boostBlend = Mathf.MoveTowards(Instance._boostBlend, (isActive && isBoosting) ? 1f : 0f, dt * 4.5f);

            Instance.ApplyFlightLoopParameters(speedNormalized, isBraking);
        }

        public static void PlayBoostIgnition()
        {
            if (Instance == null) return;
            if (Time.unscaledTime - Instance._lastBoostIgnitionTime < 0.85f) return;

            Instance._lastBoostIgnitionTime = Time.unscaledTime;
            Instance.PlayPitched(Instance.boostIgnitionClip, Instance.boostIgnitionVolume, 0.97f, 1.03f);
        }

        public static void PlayBrakeEngage()
        {
            if (Instance == null) return;
            if (Time.unscaledTime - Instance._lastBrakeTime < 0.65f) return;

            Instance._lastBrakeTime = Time.unscaledTime;
            Instance.PlayPitched(Instance.brakeEngageClip, Instance.brakeVolume, 0.96f, 1.04f);
        }

        // --- Combat & Weapon SFX ---

        public static void PlayLaser()
        {
            if (Instance == null) return;
            Instance.PlayPitched(Instance.laserClip, Instance.laserVolume, 0.96f, 1.05f);
        }

        public static void PlayEnemyLaser(Vector3 worldPos)
        {
            if (Instance == null) return;
            float distScale = ComputeDistanceScale(worldPos, 180f, 0.12f);
            if (distScale <= 0.05f) return;
            Instance.PlayPitched(Instance.enemyLaserClip, Instance.enemyLaserVolume * distScale, 0.92f, 1.08f);
        }

        public static void PlayMissileLaunch()
        {
            if (Instance == null) return;
            Instance.PlayPitched(Instance.missileClip, Instance.missileVolume, 0.96f, 1.04f);
        }

        public static void PlayExplosion(Vector3 worldPos, bool heavyWarhead = false)
        {
            if (Instance == null) return;

            float distScale = ComputeDistanceScale(worldPos, 240f, 0.42f);
            float volScale = Instance.explosionVolume * distScale * GameSettings.SfxVolume;

            if (Instance.explosionClip != null)
            {
                Instance._sfxSource.PlayOneShot(Instance.explosionClip, volScale);
            }

            if (Instance.explosionSubClip != null)
            {
                float subMult = heavyWarhead ? 0.95f : 0.72f;
                Instance._pitchedSource.pitch = Random.Range(0.92f, 1.06f);
                Instance._pitchedSource.PlayOneShot(Instance.explosionSubClip, volScale * subMult);
            }
        }

        public static void PlayLockBeep(bool isFullyLocked)
        {
            if (Instance == null) return;

            if (isFullyLocked)
            {
                Instance.Play2D(Instance.lockCompleteClip, Instance.lockBeepVolume * 1.15f);
            }
            else
            {
                Instance.PlayPitched(Instance.lockProgressClip, Instance.lockBeepVolume * 0.85f, 0.98f, 1.04f);
            }
        }

        public static void PlayReloadStart(bool isMissile)
        {
            if (Instance == null) return;
            float pitch = isMissile ? 0.88f : 1.04f;
            Instance.PlayPitched(Instance.reloadStartClip, Instance.combatFeedbackVolume * 0.85f, pitch, pitch + 0.04f);
        }

        public static void PlayReloadReady(bool isMissile)
        {
            if (Instance == null) return;
            float pitch = isMissile ? 0.94f : 1.05f;
            Instance.PlayPitched(Instance.reloadReadyClip, Instance.combatFeedbackVolume, pitch, pitch + 0.02f);
        }

        public static void PlayWeaponSwitch(bool isMissile)
        {
            if (Instance == null) return;
            float pitch = isMissile ? 0.92f : 1.10f;
            Instance.PlayPitched(Instance.weaponSwitchClip, Instance.combatFeedbackVolume * 0.8f, pitch, pitch);
        }

        public static void PlayHitConfirm()
        {
            if (Instance == null) return;
            if (Time.unscaledTime - Instance._lastHitConfirmTime < 0.055f) return;

            Instance._lastHitConfirmTime = Time.unscaledTime;
            Instance.PlayPitched(Instance.hitConfirmClip, Instance.combatFeedbackVolume * 0.75f, 0.95f, 1.10f);
        }

        public static void PlayHullImpact(float intensity = 1f)
        {
            if (Instance == null) return;
            if (Time.unscaledTime - Instance._lastHullImpactTime < 0.14f) return;

            Instance._lastHullImpactTime = Time.unscaledTime;
            float scale = Mathf.Clamp(intensity, 0.4f, 1.2f);
            Instance.PlayPitched(Instance.hullImpactClip, Instance.explosionVolume * 0.85f * scale, 0.92f, 1.06f);
        }

        public static void PlayWarningPulse()
        {
            if (Instance == null) return;
            if (Time.unscaledTime - Instance._lastWarningTime < 1.1f) return;

            Instance._lastWarningTime = Time.unscaledTime;
            Instance.Play2D(Instance.warningPulseClip, Instance.combatFeedbackVolume * 0.75f);
        }

        // --- Hangar & UI SFX ---

        public static void PlayCrystalResonance(int presetIndex)
        {
            if (Instance == null) return;
            float pitch = CrystalScalePitches[Mathf.Abs(presetIndex) % CrystalScalePitches.Length];
            Instance.PlayPitched(Instance.crystalResonanceClip, Instance.hangarVolume * 0.9f, pitch, pitch);
        }

        public static void PlayDoorHydraulic(bool opening)
        {
            if (Instance == null) return;
            float pitch = opening ? 1.05f : 0.92f;
            Instance.PlayPitched(Instance.doorHydraulicClip, Instance.hangarVolume, pitch, pitch);
        }

        public static void PlayPowerRelay(bool turningOn)
        {
            if (Instance == null) return;
            float pitch = turningOn ? 1.08f : 0.86f;
            Instance.PlayPitched(Instance.powerRelayClip, Instance.hangarVolume * 0.85f, pitch, pitch);
        }

        public static void PlayShipLaunch()
        {
            AudioClip clip = Instance != null && Instance.shipLaunchClip != null
                ? Instance.shipLaunchClip
                : MajesticAudioSynth.CreateClip(MajesticSoundId.ShipLaunch);

            float vol = (Instance != null ? Instance.boostIgnitionVolume : 0.85f) * GameSettings.SfxVolume;
            PlayPersistingOneShot("SFX_ShipLaunch_Transition", clip, vol);
        }

        public static void PlayFootstep(bool sprinting)
        {
            if (Instance == null) return;
            float vol = Instance.footstepVolume * (sprinting ? 1.25f : 0.9f);
            float minPitch = sprinting ? 1.04f : 0.92f;
            float maxPitch = sprinting ? 1.16f : 1.03f;
            Instance.PlayPitched(Instance.footstepMetalClip, vol, minPitch, maxPitch);
        }

        public static void PlayUiClick(float pitch = 1f)
        {
            if (Instance == null || Instance._uiSource == null || Instance.uiClickClip == null) return;
            Instance._uiSource.pitch = pitch;
            Instance._uiSource.PlayOneShot(Instance.uiClickClip, Instance.uiVolume * GameSettings.SfxVolume);
        }

        // --- Internal Helpers ---

        private void ApplyFlightLoopParameters(float speedNormalized, bool isBraking)
        {
            float sfxMult = GameSettings.SfxVolume * _flightPresence;

            if (_engineLoopSource != null)
            {
                float brakeDip = isBraking ? 0.78f : 1f;
                float targetPitch = Mathf.Lerp(0.88f, 1.16f, Mathf.Clamp01(speedNormalized)) * brakeDip
                                  + _boostBlend * 0.18f;
                _engineLoopSource.pitch = targetPitch;
                _engineLoopSource.volume = engineCruiseVolume * Mathf.Lerp(0.75f, 1.2f, _boostBlend) * sfxMult;
            }

            if (_boostLoopSource != null)
            {
                _boostLoopSource.pitch = Mathf.Lerp(0.95f, 1.12f, _boostBlend);
                _boostLoopSource.volume = boostLoopVolume * _boostBlend * sfxMult;
            }
        }

        private void StartBGM()
        {
            if (bgmClip == null || _bgmSource == null) return;
            _bgmSource.clip = bgmClip;
            _bgmSource.volume = GameSettings.BgmVolume;
            if (!_bgmSource.isPlaying)
            {
                _bgmSource.Play();
            }
        }

        private void StartFlightLoops()
        {
            if (_engineLoopSource != null && engineCruiseClip != null)
            {
                _engineLoopSource.clip = engineCruiseClip;
                _engineLoopSource.volume = 0f;
                _engineLoopSource.Play();
            }

            if (_boostLoopSource != null && boostLoopClip != null)
            {
                _boostLoopSource.clip = boostLoopClip;
                _boostLoopSource.volume = 0f;
                _boostLoopSource.Play();
            }
        }

        private void Play2D(AudioClip clip, float volume)
        {
            if (clip == null || _sfxSource == null) return;
            _sfxSource.PlayOneShot(clip, volume * GameSettings.SfxVolume);
        }

        private void PlayPitched(AudioClip clip, float volume, float minPitch, float maxPitch)
        {
            if (clip == null || _pitchedSource == null) return;
            _pitchedSource.pitch = Mathf.Approximately(minPitch, maxPitch) ? minPitch : Random.Range(minPitch, maxPitch);
            _pitchedSource.PlayOneShot(clip, volume * GameSettings.SfxVolume);
        }

        private static float ComputeDistanceScale(Vector3 worldPos, float maxDist, float minScale)
        {
            Camera cam = Camera.main;
            if (cam == null) return 1f;
            float dist = Vector3.Distance(cam.transform.position, worldPos);
            return Mathf.Lerp(1f, minScale, Mathf.Clamp01(dist / Mathf.Max(1f, maxDist)));
        }

        private AudioSource Create2DSource(string childName, bool loop = false, bool ignorePause = false)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            var src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = loop;
            src.ignoreListenerPause = ignorePause;
            return src;
        }

        private static void PlayPersistingOneShot(string objectName, AudioClip clip, float volume)
        {
            if (clip == null) return;
            var obj = new GameObject(objectName);
            DontDestroyOnLoad(obj);
            var src = obj.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
            src.clip = clip;
            src.volume = volume;
            src.Play();
            Destroy(obj, clip.length + 0.2f);
        }

        private void ResolveSceneAudioFallback()
        {
            if (laserClip == null)
            {
                GameObject laserObj = GameObject.Find("SFX_Laser");
                if (laserObj != null && laserObj.TryGetComponent(out AudioSource src))
                {
                    laserClip = src.clip;
                }
            }

            if (explosionClip == null)
            {
                GameObject dieObj = GameObject.Find("SFX_Explosion");
                if (dieObj != null && dieObj.TryGetComponent(out AudioSource src))
                {
                    explosionClip = src.clip;
                }
            }
        }

        private void EnsureProceduralClips()
        {
            EnsureClip(ref enemyLaserClip, MajesticSoundId.EnemyLaser);
            EnsureClip(ref missileClip, MajesticSoundId.MissileLaunch);
            EnsureClip(ref explosionSubClip, MajesticSoundId.ExplosionSubBoom);
            EnsureClip(ref engineCruiseClip, MajesticSoundId.EngineCruise);
            EnsureClip(ref boostIgnitionClip, MajesticSoundId.BoostIgnition);
            EnsureClip(ref boostLoopClip, MajesticSoundId.BoostLoop);
            EnsureClip(ref brakeEngageClip, MajesticSoundId.BrakeEngage);
            EnsureClip(ref lockProgressClip, MajesticSoundId.LockProgress);
            EnsureClip(ref lockCompleteClip, MajesticSoundId.LockComplete);
            EnsureClip(ref reloadStartClip, MajesticSoundId.ReloadStart);
            EnsureClip(ref reloadReadyClip, MajesticSoundId.ReloadReady);
            EnsureClip(ref weaponSwitchClip, MajesticSoundId.WeaponSwitch);
            EnsureClip(ref hitConfirmClip, MajesticSoundId.HitConfirm);
            EnsureClip(ref hullImpactClip, MajesticSoundId.HullImpact);
            EnsureClip(ref warningPulseClip, MajesticSoundId.WarningPulse);
            EnsureClip(ref crystalResonanceClip, MajesticSoundId.CrystalResonance);
            EnsureClip(ref doorHydraulicClip, MajesticSoundId.DoorHydraulic);
            EnsureClip(ref powerRelayClip, MajesticSoundId.PowerRelay);
            EnsureClip(ref shipLaunchClip, MajesticSoundId.ShipLaunch);
            EnsureClip(ref footstepMetalClip, MajesticSoundId.FootstepMetal);
            EnsureClip(ref uiClickClip, MajesticSoundId.UiClick);
        }

        private static void EnsureClip(ref AudioClip slot, MajesticSoundId id)
        {
            if (slot == null)
            {
                slot = MajesticAudioSynth.CreateClip(id);
            }
        }

        private void PreloadAllClips()
        {
            AudioClip[] clips =
            {
                bgmClip, laserClip, enemyLaserClip, missileClip, explosionClip, explosionSubClip,
                engineCruiseClip, boostIgnitionClip, boostLoopClip, brakeEngageClip,
                lockProgressClip, lockCompleteClip, reloadStartClip, reloadReadyClip,
                weaponSwitchClip, hitConfirmClip, hullImpactClip, warningPulseClip,
                crystalResonanceClip, doorHydraulicClip, powerRelayClip, shipLaunchClip,
                footstepMetalClip, uiClickClip
            };

            foreach (AudioClip clip in clips)
            {
                if (clip != null && clip.loadState != AudioDataLoadState.Loaded)
                {
                    clip.LoadAudioData();
                }
            }
        }

        private static void EnsureSingleAudioListener()
        {
            AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            if (listeners.Length == 0 && Camera.main != null)
            {
                Camera.main.gameObject.AddComponent<AudioListener>();
                return;
            }

            bool foundMain = false;
            foreach (AudioListener listener in listeners)
            {
                if (!foundMain && listener.enabled)
                {
                    foundMain = true;
                }
                else
                {
                    listener.enabled = false;
                }
            }
        }
    }
}
