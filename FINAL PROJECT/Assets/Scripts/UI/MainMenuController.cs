using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Grafkom.SpaceShooter.UI
{
    /// <summary>
    /// Controls the dedicated MainMenu scene (Start, Setting, Exit) built with Unity UI Toolkit,
    /// and gently animates the 3D showcase fighter jet in the background.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuController : MonoBehaviour
    {
        [Header("Navigation")]
        [SerializeField] private string gameplaySceneName = "SampleScene";
        [SerializeField] private string hangarSceneName = "OrbitalHangar";
        [SerializeField] private string hangarNightSceneName = "OrbitalHangar_Night";

        [Header("3D Background Showcase")]
        [SerializeField] private Transform showcaseShip;
        [SerializeField] private AudioSource menuBgmSource;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip launchClip;

        private UIDocument _uiDocument;
        private VisualElement _homeButtons;
        private VisualElement _settingsPanel;
        private AudioSource _uiAudioSource;

        private Slider _masterSlider;
        private Slider _bgmSlider;
        private Slider _sfxSlider;
        private Slider _sensSlider;
        private Toggle _invertPitchToggle;

        private Vector3 _shipBasePos;

        private void Awake()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            UnityEngine.Cursor.visible = true;
            UnityEngine.Cursor.lockState = CursorLockMode.None;

            GameSettings.ApplyAudio();

            _uiDocument = GetComponent<UIDocument>();
            if (showcaseShip != null)
            {
                _shipBasePos = showcaseShip.position;
            }

            BindUI();
            SyncMenuAudio();
        }

        private void Update()
        {
            if (showcaseShip != null)
            {
                showcaseShip.Rotate(Vector3.up, 12f * Time.deltaTime, Space.World);
                showcaseShip.position = _shipBasePos + Vector3.up * (Mathf.Sin(Time.time * 1.4f) * 0.28f);
            }
        }

        public void ConfigureShowcase(Transform ship, AudioSource bgmSource)
        {
            showcaseShip = ship;
            menuBgmSource = bgmSource;
        }

        private void BindUI()
        {
            if (_uiDocument == null) return;
            VisualElement root = _uiDocument.rootVisualElement;
            if (root == null) return;

            _homeButtons = root.Q<VisualElement>("home-buttons");
            _settingsPanel = root.Q<VisualElement>("settings-panel");

            Label bestRecordLabel = root.Q<Label>("best-record-label");
            if (bestRecordLabel != null)
            {
                int bestScore = ScoreManager.BestScore;
                int bestWave = ScoreManager.BestWave;
                if (bestScore > 0 || bestWave > 0)
                {
                    bestRecordLabel.text = $"RECORD  •  {bestScore:N0} PTS  •  WAVE {Mathf.Max(1, bestWave)}";
                    bestRecordLabel.style.display = DisplayStyle.Flex;
                }
                else
                {
                    bestRecordLabel.style.display = DisplayStyle.None;
                }
            }

            root.Q<Button>("btn-start")?.RegisterCallback<ClickEvent>(_ => StartMission());
            root.Q<Button>("btn-hangar")?.RegisterCallback<ClickEvent>(_ => OpenHangar());
            root.Q<Button>("btn-hangar-night")?.RegisterCallback<ClickEvent>(_ => OpenHangarNight());
            root.Q<Button>("btn-setting")?.RegisterCallback<ClickEvent>(_ =>
            {
                PlayMenuClick(1.05f);
                ShowSettings(true);
            });
            root.Q<Button>("btn-exit")?.RegisterCallback<ClickEvent>(_ =>
            {
                PlayMenuClick(0.88f);
                ExitGame();
            });
            root.Q<Button>("btn-settings-back")?.RegisterCallback<ClickEvent>(_ =>
            {
                PlayMenuClick(0.92f);
                ShowSettings(false);
            });

            _masterSlider = root.Q<Slider>("slider-master");
            _bgmSlider = root.Q<Slider>("slider-bgm");
            _sfxSlider = root.Q<Slider>("slider-sfx");
            _sensSlider = root.Q<Slider>("slider-sens");
            _invertPitchToggle = root.Q<Toggle>("toggle-invert-pitch");

            if (_masterSlider != null)
            {
                _masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
                _masterSlider.RegisterValueChangedCallback(evt =>
                {
                    GameSettings.MasterVolume = evt.newValue;
                    SyncMenuAudio();
                });
            }

            if (_bgmSlider != null)
            {
                _bgmSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
                _bgmSlider.RegisterValueChangedCallback(evt =>
                {
                    GameSettings.BgmVolume = evt.newValue;
                    SyncMenuAudio();
                });
            }

            if (_sfxSlider != null)
            {
                _sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
                _sfxSlider.RegisterValueChangedCallback(evt =>
                {
                    GameSettings.SfxVolume = evt.newValue;
                });
            }

            if (_sensSlider != null)
            {
                _sensSlider.SetValueWithoutNotify(GameSettings.MouseSensitivityMultiplier);
                _sensSlider.RegisterValueChangedCallback(evt =>
                {
                    GameSettings.MouseSensitivityMultiplier = evt.newValue;
                });
            }

            if (_invertPitchToggle != null)
            {
                _invertPitchToggle.SetValueWithoutNotify(GameSettings.InvertPitch);
                _invertPitchToggle.RegisterValueChangedCallback(evt =>
                {
                    GameSettings.InvertPitch = evt.newValue;
                });
            }
        }

        private void ShowSettings(bool open)
        {
            if (_homeButtons != null)
            {
                _homeButtons.style.display = open ? DisplayStyle.None : DisplayStyle.Flex;
            }
            if (_settingsPanel != null)
            {
                _settingsPanel.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void SyncMenuAudio()
        {
            if (menuBgmSource != null)
            {
                menuBgmSource.volume = GameSettings.BgmVolume;
            }
        }

        private void StartMission()
        {
            PlayerPrefs.Save();
            PlayPersistingMenuLaunch();
            SceneManager.LoadScene(gameplaySceneName);
        }

        private void OpenHangar()
        {
            PlayerPrefs.Save();
            PlayMenuClick(1.12f);
            SceneManager.LoadScene(hangarSceneName);
        }

        private void OpenHangarNight()
        {
            PlayerPrefs.Save();
            PlayMenuClick(0.95f);
            if (Application.CanStreamedLevelBeLoaded(hangarNightSceneName))
            {
                SceneManager.LoadScene(hangarNightSceneName);
            }
            else
            {
                SceneManager.LoadScene(hangarSceneName);
            }
        }

        private void PlayMenuClick(float pitch = 1f)
        {
            if (_uiAudioSource == null)
            {
                var obj = new GameObject("Menu_UI_SFX");
                obj.transform.SetParent(transform, false);
                _uiAudioSource = obj.AddComponent<AudioSource>();
                _uiAudioSource.playOnAwake = false;
                _uiAudioSource.spatialBlend = 0f;
            }
            if (uiClickClip == null)
            {
                uiClickClip = MajesticAudioSynth.CreateClip(MajesticSoundId.UiClick);
            }
            _uiAudioSource.pitch = pitch;
            _uiAudioSource.PlayOneShot(uiClickClip, 0.48f * GameSettings.SfxVolume);
        }

        private void PlayPersistingMenuLaunch()
        {
            if (launchClip == null)
            {
                launchClip = MajesticAudioSynth.CreateClip(MajesticSoundId.ShipLaunch);
            }
            if (launchClip == null) return;
            var obj = new GameObject("Menu_Launch_Transition_SFX");
            DontDestroyOnLoad(obj);
            var src = obj.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.clip = launchClip;
            src.volume = 0.78f * GameSettings.SfxVolume;
            src.Play();
            Destroy(obj, launchClip.length + 0.2f);
        }

        private static void ExitGame()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
