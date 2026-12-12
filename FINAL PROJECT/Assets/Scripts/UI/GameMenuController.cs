using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.Combat;
using Grafkom.SpaceShooter.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Grafkom.SpaceShooter.UI
{
    public enum GameState
    {
        StartMenu,
        Playing,
        Paused,
        GameOver
    }

    /// <summary>
    /// Manages Pause Menu (Esc/P), Settings, Controls, Camera Switch/Reset, Post-Processing toggle,
    /// and Game Over screen using Unity UI Toolkit.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class GameMenuController : MonoBehaviour
    {
        private static GameMenuController _instance;

        [Header("Scene Navigation")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private string hangarDaySceneName = "OrbitalHangar";
        [SerializeField] private string hangarNightSceneName = "OrbitalHangar_Night";

        private UIDocument _uiDocument;
        private VisualElement _startMenu;
        private VisualElement _pauseMenu;
        private VisualElement _pauseMain;
        private VisualElement _pauseSettings;
        private VisualElement _pauseControls;
        private VisualElement _gameOverMenu;
        private Label _gameOverReason;
        private Label _gameOverStats;
        private Label _gameOverBest;
        private Button _cameraCycleButton;
        private Button _postFxToggleButton;
        private Button _hangarTimeToggleButton;

        private Slider _masterSlider;
        private Slider _bgmSlider;
        private Slider _sfxSlider;
        private Slider _sensSlider;
        private Toggle _invertPitchToggle;

        private HealthTarget _playerHealth;
        private PlayerCameraFollow _playerCameraFollow;
        private CameraShowcaseController _cameraShowcase;
        private UniversalAdditionalCameraData _camData;
        private Volume _globalVolume;
        private bool _postProcessingEnabled = true;
        private bool _isFirstPersonHangar;

        public static GameState CurrentState { get; private set; } = GameState.Playing;
        public static bool IsPlaying => CurrentState == GameState.Playing;

        private void Awake()
        {
            _instance = this;
            _uiDocument = GetComponent<UIDocument>();
            _isFirstPersonHangar = FindFirstObjectByType<FirstPersonWalker>() != null;
            EnsureCameraReferences();
            BindUI();
            SetState(GameState.Playing);
        }

        private void Start()
        {
            var player = FindFirstObjectByType<Player.PlayerFlightController>();
            if (player != null)
            {
                _playerHealth = player.GetComponent<HealthTarget>();
            }
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;

            if (CurrentState == GameState.Playing && _playerHealth != null && _playerHealth.IsDead)
            {
                TriggerDefeat("YOUR SHIP WAS DESTROYED!");
                return;
            }

            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
            {
                if (CurrentState == GameState.Playing)
                {
                    SoundManager.PlayUiClick(0.92f);
                    SetState(GameState.Paused);
                }
                else if (CurrentState == GameState.Paused)
                {
                    SoundManager.PlayUiClick(1.08f);
                    SetState(GameState.Playing);
                }
            }

            if (CurrentState == GameState.Playing && !_isFirstPersonHangar && _cameraShowcase == null && kb.bKey.wasPressedThisFrame)
            {
                TogglePostProcessingState();
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        public static void TriggerDefeat(string reason)
        {
            if (_instance == null || CurrentState == GameState.GameOver) return;

            ScoreManager.SaveRecords();

            if (_instance._gameOverReason != null)
            {
                _instance._gameOverReason.text = reason;
            }
            if (_instance._gameOverStats != null)
            {
                _instance._gameOverStats.text = $"SCORE: {ScoreManager.CurrentScore:N0}   |   KILLS: {ScoreManager.KillCount}   |   WAVE: {Mathf.Max(1, ScoreManager.CurrentWave)}";
            }
            if (_instance._gameOverBest != null)
            {
                _instance._gameOverBest.text = ScoreManager.IsNewHighScore
                    ? $"NEW HIGH SCORE!   (BEST WAVE: {Mathf.Max(1, ScoreManager.BestWave)})"
                    : $"BEST SCORE: {ScoreManager.BestScore:N0}   |   BEST WAVE: {Mathf.Max(1, ScoreManager.BestWave)}";
            }

            _instance.SetState(GameState.GameOver);
        }

        private void BindUI()
        {
            if (_uiDocument == null) return;
            VisualElement root = _uiDocument.rootVisualElement;
            if (root == null) return;

            _startMenu = root.Q<VisualElement>("start-menu");
            _pauseMenu = root.Q<VisualElement>("pause-menu");
            _pauseMain = root.Q<VisualElement>("pause-main");
            _pauseSettings = root.Q<VisualElement>("pause-settings");
            _pauseControls = root.Q<VisualElement>("pause-controls");
            _gameOverMenu = root.Q<VisualElement>("gameover-menu");
            _gameOverReason = root.Q<Label>("gameover-reason");
            _gameOverStats = root.Q<Label>("gameover-stats");
            _gameOverBest = root.Q<Label>("gameover-best");

            SetPanelVisible(_startMenu, false);

            _cameraCycleButton = root.Q<Button>("btn-cycle-camera");
            _postFxToggleButton = root.Q<Button>("btn-toggle-postfx");
            _hangarTimeToggleButton = root.Q<Button>("btn-toggle-hangar-time");

            if (_hangarTimeToggleButton != null)
            {
                SetPanelVisible(_hangarTimeToggleButton, _isFirstPersonHangar);
                bool isNightScene = SceneManager.GetActiveScene().name == hangarNightSceneName;
                _hangarTimeToggleButton.text = isNightScene ? "SWITCH TO DAY HANGAR" : "SWITCH TO NIGHT HANGAR";
                _hangarTimeToggleButton.RegisterCallback<ClickEvent>(_ =>
                {
                    SoundManager.PlayUiClick(isNightScene ? 1.12f : 0.92f);
                    SwitchHangarLightingScene();
                });
            }

            _cameraCycleButton?.RegisterCallback<ClickEvent>(_ =>
            {
                EnsureCameraReferences();
                if (!_isFirstPersonHangar && _playerCameraFollow != null)
                {
                    _playerCameraFollow.CycleCameraMode();
                }
                else if (_isFirstPersonHangar && _cameraShowcase != null)
                {
                    _cameraShowcase.CycleCameraAngle();
                }
                RefreshPauseVisualButtons();
            });

            root.Q<Button>("btn-reset-camera")?.RegisterCallback<ClickEvent>(_ =>
            {
                EnsureCameraReferences();
                if (!_isFirstPersonHangar && _playerCameraFollow != null)
                {
                    _playerCameraFollow.ResetCamera();
                }
                else if (_isFirstPersonHangar && _cameraShowcase != null)
                {
                    _cameraShowcase.ResetToDefaultView();
                }
                RefreshPauseVisualButtons();
            });

            _postFxToggleButton?.RegisterCallback<ClickEvent>(_ =>
            {
                TogglePostProcessingState();
                RefreshPauseVisualButtons();
            });

            SetPanelVisible(root.Q<VisualElement>("controls-flight-group"), !_isFirstPersonHangar);
            SetPanelVisible(root.Q<VisualElement>("controls-hangar-group"), _isFirstPersonHangar);

            root.Q<Button>("btn-pause-settings")?.RegisterCallback<ClickEvent>(_ =>
            {
                SoundManager.PlayUiClick();
                ShowPauseSection(showSettings: true, showControls: false);
            });
            root.Q<Button>("btn-pause-controls")?.RegisterCallback<ClickEvent>(_ =>
            {
                SoundManager.PlayUiClick();
                ShowPauseSection(showSettings: false, showControls: true);
            });
            root.Q<Button>("btn-pause-settings-back")?.RegisterCallback<ClickEvent>(_ =>
            {
                SoundManager.PlayUiClick(0.92f);
                PlayerPrefs.Save();
                ShowPauseSection(showSettings: false, showControls: false);
            });
            root.Q<Button>("btn-pause-controls-back")?.RegisterCallback<ClickEvent>(_ =>
            {
                SoundManager.PlayUiClick(0.92f);
                ShowPauseSection(showSettings: false, showControls: false);
            });

            BindSettingsControls(root);

            root.Q<Button>("btn-resume")?.RegisterCallback<ClickEvent>(_ =>
            {
                SoundManager.PlayUiClick(1.08f);
                SetState(GameState.Playing);
            });
            root.Q<Button>("btn-restart")?.RegisterCallback<ClickEvent>(_ =>
            {
                SoundManager.PlayUiClick(1.05f);
                ReloadMission();
            });
            root.Q<Button>("btn-main-menu")?.RegisterCallback<ClickEvent>(_ =>
            {
                SoundManager.PlayUiClick(0.92f);
                LoadMainMenu();
            });
            root.Q<Button>("btn-retry")?.RegisterCallback<ClickEvent>(_ =>
            {
                SoundManager.PlayUiClick(1.05f);
                ReloadMission();
            });
            root.Q<Button>("btn-gameover-menu")?.RegisterCallback<ClickEvent>(_ =>
            {
                SoundManager.PlayUiClick(0.92f);
                LoadMainMenu();
            });
        }

        private void BindSettingsControls(VisualElement root)
        {
            _masterSlider = root.Q<Slider>("pause-slider-master");
            _bgmSlider = root.Q<Slider>("pause-slider-bgm");
            _sfxSlider = root.Q<Slider>("pause-slider-sfx");
            _sensSlider = root.Q<Slider>("pause-slider-sens");
            _invertPitchToggle = root.Q<Toggle>("pause-toggle-invert");

            if (_masterSlider != null)
            {
                _masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
                _masterSlider.RegisterValueChangedCallback(evt =>
                {
                    GameSettings.MasterVolume = evt.newValue;
                    SoundManager.Instance?.ApplySettings();
                });
            }

            if (_bgmSlider != null)
            {
                _bgmSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
                _bgmSlider.RegisterValueChangedCallback(evt =>
                {
                    GameSettings.BgmVolume = evt.newValue;
                    SoundManager.Instance?.ApplySettings();
                });
            }

            if (_sfxSlider != null)
            {
                _sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
                _sfxSlider.RegisterValueChangedCallback(evt => GameSettings.SfxVolume = evt.newValue);
            }

            if (_sensSlider != null)
            {
                _sensSlider.SetValueWithoutNotify(GameSettings.MouseSensitivityMultiplier);
                _sensSlider.RegisterValueChangedCallback(evt => GameSettings.MouseSensitivityMultiplier = evt.newValue);
            }

            if (_invertPitchToggle != null)
            {
                _invertPitchToggle.SetValueWithoutNotify(GameSettings.InvertPitch);
                _invertPitchToggle.RegisterValueChangedCallback(evt => GameSettings.InvertPitch = evt.newValue);
            }
        }

        private void ShowPauseSection(bool showSettings, bool showControls)
        {
            SetPanelVisible(_pauseMain, !showSettings && !showControls);
            SetPanelVisible(_pauseSettings, showSettings);
            SetPanelVisible(_pauseControls, showControls);

            if (showSettings)
            {
                _masterSlider?.SetValueWithoutNotify(GameSettings.MasterVolume);
                _bgmSlider?.SetValueWithoutNotify(GameSettings.BgmVolume);
                _sfxSlider?.SetValueWithoutNotify(GameSettings.SfxVolume);
                _sensSlider?.SetValueWithoutNotify(GameSettings.MouseSensitivityMultiplier);
                _invertPitchToggle?.SetValueWithoutNotify(GameSettings.InvertPitch);
            }
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;

            SetPanelVisible(_startMenu, false);
            SetPanelVisible(_pauseMenu, newState == GameState.Paused);
            SetPanelVisible(_gameOverMenu, newState == GameState.GameOver);

            if (newState == GameState.Paused)
            {
                ShowPauseSection(showSettings: false, showControls: false);
                RefreshPauseVisualButtons();
            }

            bool playing = newState == GameState.Playing;
            Time.timeScale = playing ? 1f : 0f;
            AudioListener.pause = (newState == GameState.Paused);

            UnityEngine.Cursor.visible = !playing;
            UnityEngine.Cursor.lockState = playing
                ? (_isFirstPersonHangar ? CursorLockMode.Locked : CursorLockMode.Confined)
                : CursorLockMode.None;
        }

        private void EnsureCameraReferences()
        {
            if (Camera.main != null)
            {
                if (_playerCameraFollow == null) _playerCameraFollow = Camera.main.GetComponent<PlayerCameraFollow>();
                if (_camData == null) _camData = Camera.main.GetComponent<UniversalAdditionalCameraData>();
                if (_isFirstPersonHangar && _cameraShowcase == null)
                {
                    _cameraShowcase = Camera.main.GetComponent<CameraShowcaseController>();
                }
            }

            if (_globalVolume == null) _globalVolume = FindFirstObjectByType<Volume>();

            if (_cameraShowcase != null)
            {
                _postProcessingEnabled = _cameraShowcase.PostProcessingEnabled;
            }
            else if (_camData != null)
            {
                _postProcessingEnabled = _camData.renderPostProcessing;
            }
        }

        private void TogglePostProcessingState()
        {
            EnsureCameraReferences();
            if (_cameraShowcase != null)
            {
                _cameraShowcase.TogglePostProcessing();
                _postProcessingEnabled = _cameraShowcase.PostProcessingEnabled;
                return;
            }

            _postProcessingEnabled = !_postProcessingEnabled;
            if (_camData != null) _camData.renderPostProcessing = _postProcessingEnabled;
            if (_globalVolume != null) _globalVolume.enabled = _postProcessingEnabled;
        }

        private void RefreshPauseVisualButtons()
        {
            EnsureCameraReferences();
            if (_cameraCycleButton != null)
            {
                if (!_isFirstPersonHangar && _playerCameraFollow != null)
                {
                    _cameraCycleButton.text = $"CAMERA: {_playerCameraFollow.CurrentModeLabel}";
                }
                else if (_isFirstPersonHangar && _cameraShowcase != null)
                {
                    _cameraCycleButton.text = $"CAMERA: {_cameraShowcase.ActiveCameraLabel}";
                }
            }

            if (_postFxToggleButton != null)
            {
                bool enabled = _cameraShowcase != null ? _cameraShowcase.PostProcessingEnabled : _postProcessingEnabled;
                _postFxToggleButton.text = $"POST-PROCESSING: {(enabled ? "ON" : "OFF")}";
            }
        }

        private static void SetPanelVisible(VisualElement panel, bool visible)
        {
            if (panel == null) return;
            panel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static void ReloadMission()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void LoadMainMenu()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
                ReloadMission();
            }
        }

        private void SwitchHangarLightingScene()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            string activeName = SceneManager.GetActiveScene().name;
            string target = activeName == hangarNightSceneName ? hangarDaySceneName : hangarNightSceneName;
            if (Application.CanStreamedLevelBeLoaded(target))
            {
                SceneManager.LoadScene(target);
            }
        }
    }
}
