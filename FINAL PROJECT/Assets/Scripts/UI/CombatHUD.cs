using System.Collections.Generic;
using Grafkom.SpaceShooter.Combat;
using Grafkom.SpaceShooter.Player;
using Grafkom.SpaceShooter.World;
using UnityEngine;

namespace Grafkom.SpaceShooter.UI
{
    /// <summary>
    /// Compact, resolution-scaled tactical HUD displaying crosshair, enemy HP bars, lock-on progress,
    /// player hull HP, weapon ammo & reload timers, simplified player-centered tactical map,
    /// out-of-bounds warning, and (when in Hangar mode) interaction prompts/feedback.
    /// </summary>
    public class CombatHUD : MonoBehaviour
    {
        [Header("Tactical Map")]
        [SerializeField] private float radarRange = 240f;

        private PlayerFlightController _flight;
        private FirstPersonWalker _walker;
        private PlayerWeaponController _weapons;
        private PlayerInteractor _interactor;
        private HealthTarget _playerHealth;
        private EnemySpawner _spawner;
        private Camera _mainCam;
        private PlayerCameraFollow _playerCameraFollow;
        private CameraShowcaseController _camShowcase;

        private GUIStyle _labelStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _valueStyle;
        private GUIStyle _rightStyle;
        private GUIStyle _centerStyle;
        private GUIStyle _warningStyle;
        private GUIStyle _waveBannerStyle;
        private float _lastUiScale = -1f;
        private Texture2D _whiteTex;
        private Texture2D _arrowTex;
        private Texture2D _circleTex;
        private Texture2D _ringTex;

        private float _hitMarkerTimer;
        private bool _hitMarkerIsKill;
        private float _damageFlashTimer;
        private Vector3 _lastDamageWorldPos;

        private void Awake()
        {
            _flight = GetComponent<PlayerFlightController>();
            _walker = GetComponent<FirstPersonWalker>();
            _weapons = GetComponent<PlayerWeaponController>();
            _interactor = GetComponent<PlayerInteractor>();
            _playerHealth = GetComponent<HealthTarget>();
            _spawner = FindFirstObjectByType<EnemySpawner>();
        }

        private void OnEnable()
        {
            HealthTarget.OnEnemyDamaged += HandleEnemyDamaged;
            HealthTarget.OnPlayerDamaged += HandlePlayerDamaged;
        }

        private void OnDisable()
        {
            HealthTarget.OnEnemyDamaged -= HandleEnemyDamaged;
            HealthTarget.OnPlayerDamaged -= HandlePlayerDamaged;
        }

        private void Update()
        {
            if (_hitMarkerTimer > 0f) _hitMarkerTimer = Mathf.Max(0f, _hitMarkerTimer - Time.deltaTime);
            if (_damageFlashTimer > 0f) _damageFlashTimer = Mathf.Max(0f, _damageFlashTimer - Time.deltaTime);
        }

        private void HandleEnemyDamaged(HealthTarget enemy, bool isKill)
        {
            _hitMarkerTimer = isKill ? 0.28f : 0.16f;
            _hitMarkerIsKill = isKill;
        }

        private void HandlePlayerDamaged(float amount, Vector3 hitPoint)
        {
            _damageFlashTimer = 0.65f;
            _lastDamageWorldPos = hitPoint;
        }

        private void OnGUI()
        {
            if (!GameMenuController.IsPlaying) return;

            float s = GetUiScale();
            EnsureGuiResources(s);

            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam != null)
            {
                if (_playerCameraFollow == null) _playerCameraFollow = _mainCam.GetComponent<PlayerCameraFollow>();
                if (_camShowcase == null) _camShowcase = _mainCam.GetComponent<CameraShowcaseController>();
            }

            bool isCombatMode = _flight != null || _spawner != null || ArenaBoundary.Instance != null;
            if (isCombatMode)
            {
                DrawDamageVignetteAndDirection(s);
                DrawCrosshairHorizonIfNoseCam(s);
                DrawCrosshair(s);
                DrawHitMarker(s);
                DrawEnemyIndicators(s);
                DrawTargetLeadReticle(s);
                DrawOutOfBoundsWarning(s);
                DrawTopLeftStatus(s);
                DrawBottomLeftWeapons(s);
                DrawSimpleTacticalMap(s);
                DrawCombatCameraToast(s);
                DrawWaveBanner(s);
            }
            else
            {
                if (_interactor == null) _interactor = GetComponent<PlayerInteractor>();
                DrawFpsDotCrosshair(s);
                DrawExploreModeMinimalHUD(s);
                DrawInteractionAndShowcaseHUD(s);
            }
        }

        private void DrawWaveBanner(float s)
        {
            if (_spawner == null || _spawner.WaveBannerTimeRemaining <= 0f) return;

            if (_waveBannerStyle == null)
            {
                _waveBannerStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = Mathf.RoundToInt(20f * s),
                    fontStyle = FontStyle.Bold
                };
                _waveBannerStyle.normal.textColor = Color.white;
            }
            else
            {
                _waveBannerStyle.fontSize = Mathf.RoundToInt(20f * s);
            }

            bool isBoss = !_spawner.IsWaveClear && _spawner.IsBossWave;
            float width = Mathf.Min((isBoss ? 420f : 300f) * s, Screen.width - 24f);
            float height = 46f * s;
            var panel = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.21f, width, height);
            float alpha = Mathf.Clamp01(_spawner.WaveBannerTimeRemaining / 0.35f);
            Color previousColor = GUI.color;
            GUI.color = new Color(0.025f, 0.07f, 0.11f, 0.92f * alpha);
            GUI.DrawTexture(panel, _whiteTex);

            Color accent = _spawner.IsWaveClear
                ? new Color(0.42f, 1f, 0.65f, alpha)
                : (isBoss ? new Color(1f, 0.65f, 0.18f, alpha) : new Color(0.25f, 0.95f, 1f, alpha));
            GUI.color = accent;
            GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 2.5f * s), _whiteTex);
            string bannerText = _spawner.IsWaveClear
                ? "WAVE CLEAR"
                : (isBoss ? $"ELITE WAVE {_spawner.WaveNumber}  //  HEAVY GUNSHIP" : $"WAVE {_spawner.WaveNumber}");
            GUI.Label(panel, bannerText, _waveBannerStyle);
            GUI.color = previousColor;
        }

        private static float GetUiScale()
        {
            return Mathf.Clamp(Mathf.Min(Screen.width / 1920f, Screen.height / 1080f), 0.7f, 1.5f);
        }

        private void DrawCrosshair(float s)
        {
            bool aiming = _flight != null && _flight.IsAiming;
            bool locked = _weapons != null && _weapons.IsTargetLocked;

            float arm = (aiming ? 9f : 13f) * s;
            float thickness = Mathf.Max(2f, 2.2f * s);
            float gap = (aiming ? 4f : 7f) * s;
            float dot = Mathf.Max(2.5f, 3.5f * s);
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;

            GUI.color = locked
                ? new Color(1f, 0.22f, 0.22f, 1f)
                : (aiming ? new Color(1f, 0.7f, 0.2f, 1f) : new Color(0.28f, 0.95f, 1f, 0.95f));

            GUI.DrawTexture(new Rect(cx - dot * 0.5f, cy - dot * 0.5f, dot, dot), _circleTex);
            GUI.DrawTexture(new Rect(cx - thickness * 0.5f, cy - gap - arm, thickness, arm), _whiteTex);
            GUI.DrawTexture(new Rect(cx - thickness * 0.5f, cy + gap, thickness, arm), _whiteTex);
            GUI.DrawTexture(new Rect(cx - gap - arm, cy - thickness * 0.5f, arm, thickness), _whiteTex);
            GUI.DrawTexture(new Rect(cx + gap, cy - thickness * 0.5f, arm, thickness), _whiteTex);
            GUI.color = Color.white;
        }

        private void DrawEnemyIndicators(float s)
        {
            if (_mainCam == null) return;

            List<HealthTarget> enemies = HealthTarget.ActiveEnemies;
            HealthTarget lockingTarget = _weapons != null ? _weapons.LockingTarget : null;

            for (int i = 0; i < enemies.Count; i++)
            {
                HealthTarget enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;

                Vector3 screenPos = _mainCam.WorldToScreenPoint(enemy.transform.position);
                float dist = Vector3.Distance(_mainCam.transform.position, enemy.transform.position);
                float x = screenPos.x;
                float y = Screen.height - screenPos.y;

                float edgeMargin = 28f * s;
                bool onScreen = screenPos.z > 0f
                                && x >= edgeMargin && x <= Screen.width - edgeMargin
                                && y >= edgeMargin && y <= Screen.height - edgeMargin;

                if (!onScreen)
                {
                    DrawOffscreenEnemyArrow(enemy, dist, s);
                    continue;
                }

                if (screenPos.z > 340f) continue;

                bool isBoss = enemy.IsEliteOrBoss;
                float barW = (isBoss ? 84f : 58f) * s;
                float barH = (isBoss ? 7f : 5.5f) * s;
                float barX = x - barW * 0.5f;
                float barY = y - (isBoss ? 40f : 32f) * s;

                GUI.color = new Color(0.02f, 0.05f, 0.1f, 0.84f);
                GUI.DrawTexture(new Rect(barX - 1f, barY - 1f, barW + 2f, barH + 2f), _whiteTex);
                GUI.color = isBoss ? new Color(1f, 0.58f, 0.16f, 0.98f) : new Color(1f, 0.24f, 0.24f, 0.95f);
                GUI.DrawTexture(new Rect(barX, barY, barW * enemy.HealthNormalized, barH), _whiteTex);

                string enemyTag = string.IsNullOrEmpty(enemy.DisplayName) ? $"{dist:0}m" : $"{enemy.DisplayName} • {dist:0}m";
                GUI.color = isBoss ? new Color(1f, 0.85f, 0.35f, 0.98f) : new Color(1f, 0.88f, 0.88f, 0.95f);
                GUI.Label(new Rect(x - 95f * s, barY - 18f * s, 190f * s, 18f * s), enemyTag, _centerStyle);

                if (_weapons != null && _weapons.ActiveWeapon == WeaponType.Missile && enemy == lockingTarget)
                {
                    float progress = _weapons.LockOnProgress;
                    bool locked = _weapons.IsTargetLocked;
                    float boxSize = Mathf.Lerp(72f, 46f, progress) * s;

                    GUI.color = locked ? new Color(1f, 0.2f, 0.2f, 1f) : new Color(1f, 0.84f, 0.18f, 0.96f);
                    DrawRectOutline(new Rect(x - boxSize * 0.5f, y - boxSize * 0.5f, boxSize, boxSize), locked ? 2.5f * s : 1.8f * s);

                    string lockLabel = locked ? "LOCKED!" : $"LOCK {progress * 100f:0}%";
                    GUI.Label(new Rect(x - 60f * s, y + boxSize * 0.5f + 4f * s, 120f * s, 18f * s), lockLabel, _centerStyle);

                    if (!locked)
                    {
                        float pw = 54f * s;
                        float py = y + boxSize * 0.5f + 22f * s;
                        GUI.color = new Color(0f, 0f, 0f, 0.78f);
                        GUI.DrawTexture(new Rect(x - pw * 0.5f, py, pw, 4f * s), _whiteTex);
                        GUI.color = new Color(1f, 0.86f, 0.18f, 1f);
                        GUI.DrawTexture(new Rect(x - pw * 0.5f, py, pw * progress, 4f * s), _whiteTex);
                    }
                }
            }

            GUI.color = Color.white;
        }

        private void DrawOffscreenEnemyArrow(HealthTarget enemy, float distance, float s)
        {
            Vector3 camLocal = _mainCam.transform.InverseTransformPoint(enemy.transform.position);
            Vector2 dir = new Vector2(camLocal.x, -camLocal.y);
            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = new Vector2(0f, 1f);
            }
            dir.Normalize();

            float margin = 52f * s;
            float maxHalfW = Screen.width * 0.5f - margin;
            float maxHalfH = Screen.height * 0.5f - margin;

            float tx = Mathf.Abs(dir.x) > 0.001f ? maxHalfW / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = Mathf.Abs(dir.y) > 0.001f ? maxHalfH / Mathf.Abs(dir.y) : float.MaxValue;
            float t = Mathf.Min(tx, ty);

            Vector2 pos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) + dir * t;
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;

            bool isLocked = _weapons != null && _weapons.LockingTarget == enemy;
            GUI.color = isLocked ? new Color(1f, 0.88f, 0.2f, 1f) : new Color(1f, 0.28f, 0.22f, 0.96f);

            float arrowSize = 18f * s;
            Matrix4x4 prevMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angleDeg, pos);
            GUI.DrawTexture(new Rect(pos.x - arrowSize * 0.5f, pos.y - arrowSize * 0.5f, arrowSize, arrowSize), _arrowTex);
            GUI.matrix = prevMatrix;

            GUI.Label(new Rect(pos.x - 30f * s, pos.y + arrowSize * 0.5f + 2f * s, 60f * s, 18f * s), $"{distance:0}m", _centerStyle);
            GUI.color = Color.white;
        }

        private void DrawOutOfBoundsWarning(float s)
        {
            ArenaBoundary boundary = ArenaBoundary.Instance;
            if (boundary == null || !boundary.IsOutOfBounds) return;

            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 10f);
            float w = 460f * s;
            float h = 54f * s;
            float x = (Screen.width - w) * 0.5f;
            float y = 18f * s;

            GUI.color = new Color(0.65f, 0.05f, 0.05f, 0.9f * pulse);
            GUI.DrawTexture(new Rect(x, y, w, h), _whiteTex);
            GUI.color = new Color(1f, 0.72f, 0.18f, 1f);
            DrawRectOutline(new Rect(x, y, w, h), 2f * s);

            GUI.color = Color.white;
            GUI.Label(
                new Rect(x + 8f * s, y + 4f * s, w - 16f * s, h - 8f * s),
                $"WARNING: LEAVING COMBAT ZONE!\nRETURN IN {boundary.TimeRemaining:0.0}s",
                _warningStyle
            );
        }

        private void DrawTopLeftStatus(float s)
        {
            float x = 18f * s;
            float y = 18f * s;
            float w = 276f * s;
            float h = 156f * s;
            float pad = 11f * s;

            DrawPanelFrame(new Rect(x, y, w, h), s);

            float hp = _playerHealth != null ? _playerHealth.CurrentHealth : 0f;
            float maxHp = _playerHealth != null ? _playerHealth.MaxHealth : 200f;
            float hpNorm = _playerHealth != null ? _playerHealth.HealthNormalized : 1f;

            GUI.color = new Color(0.55f, 0.92f, 1f);
            GUI.Label(new Rect(x + pad, y + 8f * s, w - pad * 2f, 18f * s), "HULL HP", _titleStyle);

            GUI.color = Color.white;
            GUI.Label(new Rect(x + pad, y + 8f * s, w - pad * 2f, 18f * s), $"{hp:0} / {maxHp:0}", _rightStyle);

            Color hpColor = hpNorm > 0.5f
                ? new Color(0.18f, 0.94f, 0.56f, 1f)
                : (hpNorm > 0.25f ? new Color(1f, 0.75f, 0.18f, 1f) : new Color(1f, 0.25f, 0.22f, 1f));
            DrawBar(x + pad, y + 28f * s, w - pad * 2f, 9f * s, hpNorm, hpColor);

            // Afterburner Boost Energy Gauge
            float boostNorm = _flight != null ? _flight.BoostEnergyNormalized : 1f;
            bool overheated = _flight != null && _flight.IsBoostOverheated;
            bool boosting = _flight != null && _flight.IsBoosting;
            GUI.color = overheated ? new Color(1f, 0.35f, 0.25f) : new Color(0.58f, 0.88f, 1f);
            GUI.Label(new Rect(x + pad, y + 42f * s, 140f * s, 16f * s), "AFTERBURNER", _smallStyle);
            GUI.color = overheated ? new Color(1f, 0.32f, 0.22f) : (boosting ? new Color(1f, 0.6f, 0.2f) : new Color(0.75f, 0.92f, 1f));
            string boostStatus = overheated ? "OVERHEAT" : $"{boostNorm * 100f:0}%";
            GUI.Label(new Rect(x + pad, y + 41f * s, w - pad * 2f, 16f * s), boostStatus, _rightStyle);
            Color boostBarCol = overheated
                ? new Color(1f, 0.26f, 0.2f, 0.95f)
                : (boosting ? new Color(1f, 0.45f, 0.16f, 1f) : new Color(0.22f, 0.85f, 1f, 0.95f));
            DrawBar(x + pad, y + 58f * s, w - pad * 2f, 6.5f * s, boostNorm, boostBarCol);

            GUI.color = new Color(1f, 0.86f, 0.32f);
            GUI.Label(new Rect(x + pad, y + 72f * s, 165f * s, 18f * s), $"SCORE {ScoreManager.CurrentScore:N0}", _valueStyle);
            GUI.color = new Color(0.95f, 0.98f, 1f);
            GUI.Label(new Rect(x + pad, y + 72f * s, w - pad * 2f, 18f * s), $"KILLS {ScoreManager.KillCount}", _rightStyle);

            // Realistic starfighter telemetry speed (m/s & Mach)
            float displaySpeed = _flight != null ? _flight.DisplaySpeedMps : 420f;
            float mach = displaySpeed / 343f;
            string modeTag = "CRUISE";
            Color tagColor = new Color(0.55f, 0.92f, 1f);
            if (boosting)
            {
                modeTag = "BOOST";
                tagColor = new Color(1f, 0.42f, 0.22f);
            }
            else if (_flight != null && _flight.IsBraking)
            {
                modeTag = "BRAKE";
                tagColor = new Color(1f, 0.8f, 0.25f);
            }
            else if (_flight != null && _flight.IsAiming)
            {
                modeTag = "AIM";
                tagColor = new Color(0.35f, 0.98f, 0.75f);
            }

            GUI.color = new Color(0.88f, 0.94f, 1f);
            GUI.Label(new Rect(x + pad, y + 98f * s, 195f * s, 18f * s), $"SPEED {displaySpeed:0} m/s  (M{mach:0.0})", _labelStyle);
            GUI.color = tagColor;
            GUI.Label(new Rect(x + pad, y + 98f * s, w - pad * 2f, 18f * s), $"[{modeTag}]", _rightStyle);

            if (_spawner == null) _spawner = FindFirstObjectByType<EnemySpawner>();
            string waveInfo = _spawner != null
                ? $"WAVE {Mathf.Max(1, _spawner.WaveNumber)}  •  HOSTILES {HealthTarget.ActiveEnemies.Count}  •  NEXT {_spawner.SecondsUntilNextSpawn:0.0}s"
                : $"HOSTILES: {HealthTarget.ActiveEnemies.Count}";
            GUI.color = new Color(0.76f, 0.88f, 0.98f);
            GUI.Label(new Rect(x + pad, y + 124f * s, w - pad * 2f, 18f * s), waveInfo, _smallStyle);
            GUI.color = Color.white;
        }

        private void DrawHitMarker(float s)
        {
            if (_hitMarkerTimer <= 0f) return;

            float alpha = Mathf.Clamp01(_hitMarkerTimer / (_hitMarkerIsKill ? 0.28f : 0.16f));
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float offset = (_hitMarkerIsKill ? 12f : 9f) * s;
            float len = (_hitMarkerIsKill ? 11f : 7.5f) * s;
            float thick = (_hitMarkerIsKill ? 2.8f : 2.2f) * s;

            GUI.color = _hitMarkerIsKill
                ? new Color(1f, 0.36f, 0.18f, alpha)
                : new Color(1f, 0.96f, 0.85f, alpha);

            Matrix4x4 prev = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(cx, cy));
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy - offset - len, thick, len), _whiteTex);
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy + offset, thick, len), _whiteTex);
            GUI.DrawTexture(new Rect(cx - offset - len, cy - thick * 0.5f, len, thick), _whiteTex);
            GUI.DrawTexture(new Rect(cx + offset, cy - thick * 0.5f, len, thick), _whiteTex);
            GUI.matrix = prev;
            GUI.color = Color.white;
        }

        private void DrawDamageVignetteAndDirection(float s)
        {
            if (_damageFlashTimer <= 0f || _mainCam == null) return;

            float t = Mathf.Clamp01(_damageFlashTimer / 0.65f);
            float border = 26f * s;
            GUI.color = new Color(0.95f, 0.08f, 0.08f, 0.32f * t);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, border), _whiteTex);
            GUI.DrawTexture(new Rect(0f, Screen.height - border, Screen.width, border), _whiteTex);
            GUI.DrawTexture(new Rect(0f, border, border, Screen.height - border * 2f), _whiteTex);
            GUI.DrawTexture(new Rect(Screen.width - border, border, border, Screen.height - border * 2f), _whiteTex);

            // Directional chevron pointing toward incoming damage source
            Vector3 localDir = _mainCam.transform.InverseTransformPoint(_lastDamageWorldPos);
            Vector2 dir = new Vector2(localDir.x, -localDir.y);
            if (dir.sqrMagnitude < 0.001f) dir = new Vector2(0f, 1f);
            dir.Normalize();

            float ringRadius = 112f * s;
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 indicatorPos = center + dir * ringRadius;
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
            float arrowSize = 24f * s;

            GUI.color = new Color(1f, 0.16f, 0.14f, 0.92f * t);
            Matrix4x4 prev = GUI.matrix;
            GUIUtility.RotateAroundPivot(angleDeg, indicatorPos);
            GUI.DrawTexture(new Rect(indicatorPos.x - arrowSize * 0.5f, indicatorPos.y - arrowSize * 0.5f, arrowSize, arrowSize), _arrowTex);
            GUI.matrix = prev;
            GUI.color = Color.white;
        }

        private void DrawTargetLeadReticle(float s)
        {
            if (_mainCam == null) return;

            HealthTarget target = FindPrimaryLeadTarget();
            if (target == null) return;

            Vector3 enemyPos = target.transform.position;
            Vector3 enemyVel = Vector3.zero;
            if (target.TryGetComponent(out EnemyShipAI ai))
            {
                enemyVel = ai.CurrentVelocity;
            }

            float laserSpeed = (_weapons != null ? _weapons.PrimaryLaserSpeed : 135f) + (_flight != null ? _flight.CurrentSpeed : 12f);
            float dist = Vector3.Distance(transform.position, enemyPos);
            float travelTime = Mathf.Clamp(dist / Mathf.Max(30f, laserSpeed), 0f, 2.2f);
            Vector3 leadWorldPos = enemyPos + enemyVel * travelTime;

            Vector3 leadScreen = _mainCam.WorldToScreenPoint(leadWorldPos);
            Vector3 targetScreen = _mainCam.WorldToScreenPoint(enemyPos);
            if (leadScreen.z <= 1f || targetScreen.z <= 1f) return;

            float lx = leadScreen.x;
            float ly = Screen.height - leadScreen.y;
            if (lx < 20f || lx > Screen.width - 20f || ly < 20f || ly > Screen.height - 20f) return;

            float tx = targetScreen.x;
            float ty = Screen.height - targetScreen.y;

            // Subtle dotted lead trail from ship to predicted intercept point
            GUI.color = new Color(0.32f, 0.95f, 1f, 0.45f);
            for (int step = 1; step <= 3; step++)
            {
                float frac = step / 4f;
                float dx = Mathf.Lerp(tx, lx, frac);
                float dy = Mathf.Lerp(ty, ly, frac);
                float dot = 3f * s;
                GUI.DrawTexture(new Rect(dx - dot * 0.5f, dy - dot * 0.5f, dot, dot), _circleTex);
            }

            // Highlight lead circle amber when crosshair is aligned close to the intercept pip
            float distFromCenter = Vector2.Distance(new Vector2(lx, ly), new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            bool aligned = distFromCenter <= 28f * s;
            Color leadColor = aligned ? new Color(1f, 0.78f, 0.2f, 0.96f) : new Color(0.32f, 0.96f, 1f, 0.85f);

            float ringRadius = (aligned ? 12f : 10f) * s;
            DrawCircleRing(lx, ly, ringRadius, leadColor);

            float pip = 3.2f * s;
            GUI.color = leadColor;
            GUI.DrawTexture(new Rect(lx - pip * 0.5f, ly - pip * 0.5f, pip, pip), _circleTex);
            GUI.color = Color.white;
        }

        private HealthTarget FindPrimaryLeadTarget()
        {
            if (_weapons != null && _weapons.LockingTarget != null && !_weapons.LockingTarget.IsDead)
            {
                return _weapons.LockingTarget;
            }

            HealthTarget best = null;
            float bestScore = float.MaxValue;
            List<HealthTarget> enemies = HealthTarget.ActiveEnemies;

            for (int i = 0; i < enemies.Count; i++)
            {
                HealthTarget enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;

                Vector3 toEnemy = enemy.transform.position - transform.position;
                float dist = toEnemy.magnitude;
                if (dist < 6f || dist > 260f) continue;

                float angle = Vector3.Angle(transform.forward, toEnemy);
                if (angle > 26f) continue;

                float score = angle + dist * 0.04f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = enemy;
                }
            }

            return best;
        }

        private void DrawCrosshairHorizonIfNoseCam(float s)
        {
            if (_playerCameraFollow == null || _playerCameraFollow.CurrentMode != FlightCameraMode.CrosshairOnly) return;
            if (_mainCam == null) return;

            Vector3 localWorldUp = _mainCam.transform.InverseTransformDirection(Vector3.up);
            Vector2 guiUp = new Vector2(localWorldUp.x, -localWorldUp.y);
            if (guiUp.sqrMagnitude < 0.02f) return;

            float rollAngleDeg = Mathf.Atan2(guiUp.x, -guiUp.y) * Mathf.Rad2Deg;
            float pitchDeg = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            float pitchOffsetY = Mathf.Clamp(pitchDeg * 2.4f * s, -95f * s, 95f * s);

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            Vector2 pivot = new Vector2(cx, cy);

            Matrix4x4 prev = GUI.matrix;
            GUIUtility.RotateAroundPivot(rollAngleDeg, pivot);

            float wingGap = 48f * s;
            float wingLen = 58f * s;
            float tickH = 8f * s;
            float thick = Mathf.Max(1.5f, 1.8f * s);
            float horizonY = cy + pitchOffsetY;

            // Main horizon wings
            GUI.color = new Color(0.28f, 0.94f, 1f, 0.48f);
            GUI.DrawTexture(new Rect(cx - wingGap - wingLen, horizonY - thick * 0.5f, wingLen, thick), _whiteTex);
            GUI.DrawTexture(new Rect(cx + wingGap, horizonY - thick * 0.5f, wingLen, thick), _whiteTex);
            // Downward inner horizon hooks
            GUI.DrawTexture(new Rect(cx - wingGap - thick, horizonY, thick, tickH), _whiteTex);
            GUI.DrawTexture(new Rect(cx + wingGap, horizonY, thick, tickH), _whiteTex);

            // Pitch ladder bars (+15 deg and -15 deg)
            GUI.color = new Color(0.28f, 0.94f, 1f, 0.28f);
            float ladderStep = 36f * s;
            float ladderLen = 28f * s;
            for (int step = -1; step <= 1; step += 2)
            {
                float ly = horizonY - step * ladderStep;
                GUI.DrawTexture(new Rect(cx - wingGap - ladderLen, ly, ladderLen, 1.4f), _whiteTex);
                GUI.DrawTexture(new Rect(cx + wingGap, ly, ladderLen, 1.4f), _whiteTex);
            }

            GUI.matrix = prev;

            // Minimal digital pitch & heading readout beneath center
            float heading = (transform.eulerAngles.y % 360f + 360f) % 360f;
            GUI.color = new Color(0.45f, 0.95f, 1f, 0.68f);
            GUI.Label(new Rect(cx - 80f * s, cy + 54f * s, 160f * s, 18f * s), $"HDG {heading:000}°   PIT {pitchDeg:+00;-00;00}°", _centerStyle);
            GUI.color = Color.white;
        }

        private void DrawBottomLeftWeapons(float s)
        {
            if (_weapons == null) return;

            float w = 272f * s;
            float h = 110f * s;
            float x = 18f * s;
            float y = Screen.height - h - 18f * s;
            float pad = 11f * s;

            DrawPanelFrame(new Rect(x, y, w, h), s);

            bool isLaser = _weapons.ActiveWeapon == WeaponType.Laser;

            DrawWeaponRow(
                rect: new Rect(x + pad, y + 9f * s, w - pad * 2f, 34f * s),
                s: s,
                selected: isLaser,
                title: "[1] LASER",
                status: _weapons.IsReloadingLaser ? $"RELOAD {_weapons.LaserReloadRemaining:0.0}s" : $"{_weapons.LaserAmmo}/{_weapons.LaserMaxAmmo}",
                fill01: _weapons.IsReloadingLaser ? _weapons.LaserReloadProgress : (_weapons.LaserMaxAmmo > 0 ? (float)_weapons.LaserAmmo / _weapons.LaserMaxAmmo : 0f),
                barColor: _weapons.IsReloadingLaser ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.56f, 0.16f),
                accentColor: new Color(1f, 0.72f, 0.22f)
            );

            DrawWeaponRow(
                rect: new Rect(x + pad, y + 48f * s, w - pad * 2f, 34f * s),
                s: s,
                selected: !isLaser,
                title: "[2] MISSILE",
                status: _weapons.IsReloadingMissile ? $"RELOAD {_weapons.MissileReloadRemaining:0.0}s" : $"{_weapons.MissileAmmo}/{_weapons.MissileMaxAmmo}",
                fill01: _weapons.IsReloadingMissile ? _weapons.MissileReloadProgress : (_weapons.MissileMaxAmmo > 0 ? (float)_weapons.MissileAmmo / _weapons.MissileMaxAmmo : 0f),
                barColor: _weapons.IsReloadingMissile ? new Color(1f, 0.85f, 0.25f) : new Color(0.25f, 0.9f, 1f),
                accentColor: new Color(0.28f, 0.94f, 1f)
            );

            GUI.color = new Color(0.68f, 0.82f, 0.94f);
            GUI.Label(new Rect(x + pad, y + 87f * s, w - pad * 2f, 16f * s), "[R] Reload  •  [V] Cam  •  [ESC] Pause", _smallStyle);
            GUI.color = Color.white;
        }

        private void DrawWeaponRow(Rect rect, float s, bool selected, string title, string status, float fill01, Color barColor, Color accentColor)
        {
            if (selected)
            {
                GUI.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.12f);
                GUI.DrawTexture(rect, _whiteTex);
                GUI.color = accentColor;
                GUI.DrawTexture(new Rect(rect.x, rect.y, 3f * s, rect.height), _whiteTex);
            }

            float innerX = rect.x + 8f * s;
            float innerW = rect.width - 12f * s;

            GUI.color = selected ? accentColor : new Color(0.55f, 0.64f, 0.74f);
            GUI.Label(new Rect(innerX, rect.y + 2f * s, innerW * 0.65f, 18f * s), title, _titleStyle);

            GUI.color = selected ? Color.white : new Color(0.62f, 0.7f, 0.8f);
            GUI.Label(new Rect(innerX, rect.y + 2f * s, innerW, 18f * s), status, _rightStyle);

            Color fill = selected ? barColor : new Color(barColor.r * 0.55f, barColor.g * 0.55f, barColor.b * 0.55f, 0.65f);
            DrawBar(innerX, rect.y + 21f * s, innerW, 6f * s, fill01, fill);
        }

        /// <summary>
        /// Simple, compact unified map centered on the player's position and heading:
        /// shows nearby enemies and the arena combat boundary relative to the player.
        /// </summary>
        private void DrawSimpleTacticalMap(float s)
        {
            float effectiveRange = Mathf.Max(140f, radarRange);
            float scopeSize = 156f * s;
            float pad = 8f * s;
            float headerH = 22f * s;
            float cardW = scopeSize + pad * 2f;
            float cardH = headerH + scopeSize + pad;
            float cardX = Screen.width - cardW - 18f * s;
            float cardY = 18f * s;

            DrawPanelFrame(new Rect(cardX, cardY, cardW, cardH), s);

            ArenaBoundary boundary = ArenaBoundary.Instance;
            bool outOfBounds = boundary != null && boundary.IsOutOfBounds;
            float mapRadius = boundary != null ? boundary.MapRadius : 320f;

            GUI.color = new Color(0.55f, 0.94f, 1f);
            GUI.Label(new Rect(cardX + pad, cardY + 4f * s, cardW - pad * 2f, 18f * s), "MAP", _titleStyle);
            GUI.color = outOfBounds ? new Color(1f, 0.35f, 0.3f) : new Color(0.35f, 0.98f, 0.65f);
            GUI.Label(new Rect(cardX + pad, cardY + 4f * s, cardW - pad * 2f, 18f * s), outOfBounds ? "OUT!" : "SAFE", _rightStyle);

            Rect scopeRect = new Rect(cardX + pad, cardY + headerH, scopeSize, scopeSize);
            GUI.color = new Color(0.02f, 0.06f, 0.11f, 0.9f);
            GUI.DrawTexture(scopeRect, _whiteTex);
            GUI.color = new Color(0.22f, 0.82f, 0.95f, 0.35f);
            DrawRectOutline(scopeRect, 1f);

            float half = scopeSize * 0.5f - 6f * s;
            float worldToMap = half / effectiveRange;

            GUI.BeginGroup(scopeRect);
            float cx = scopeSize * 0.5f;
            float cy = scopeSize * 0.5f;

            // Subtle crosshairs
            GUI.color = new Color(0.22f, 0.85f, 0.95f, 0.14f);
            GUI.DrawTexture(new Rect(cx - 0.5f, 4f * s, 1f, scopeSize - 8f * s), _whiteTex);
            GUI.DrawTexture(new Rect(4f * s, cy - 0.5f, scopeSize - 8f * s, 1f), _whiteTex);

            // Arena safe-zone boundary relative to player XZ position & yaw heading
            Vector2 arenaMapOffset = WorldToPlayerYawXZ(Vector3.zero) * worldToMap;
            float ax = cx + arenaMapOffset.x;
            float ay = cy - arenaMapOffset.y;
            Color zoneColor = outOfBounds ? new Color(1f, 0.28f, 0.22f, 0.8f) : new Color(0.25f, 0.88f, 1f, 0.42f);
            DrawCircleRing(ax, ay, mapRadius * worldToMap, zoneColor);

            // Enemies relative to player XZ position & yaw heading
            List<HealthTarget> enemies = HealthTarget.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                HealthTarget enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;

                Vector2 norm = WorldToPlayerYawXZ(enemy.transform.position) / effectiveRange;
                bool clamped = norm.magnitude > 1f;
                if (clamped) norm = norm.normalized * 0.95f;

                float bx = cx + norm.x * half;
                float by = cy - norm.y * half;
                bool isLocked = _weapons != null && (enemy == _weapons.LockedTarget || enemy == _weapons.LockingTarget);

                float blipSize = (isLocked ? 8f : (clamped ? 5f : 6.5f)) * s;
                GUI.color = isLocked
                    ? new Color(1f, 0.9f, 0.2f, 1f)
                    : (clamped ? new Color(1f, 0.45f, 0.2f, 0.8f) : new Color(1f, 0.24f, 0.24f, 1f));
                GUI.DrawTexture(new Rect(bx - blipSize * 0.5f, by - blipSize * 0.5f, blipSize, blipSize), _circleTex);
            }

            // Player chevron at center facing up
            float playerSize = 11f * s;
            GUI.color = outOfBounds ? new Color(1f, 0.85f, 0.25f, 1f) : new Color(0.28f, 1f, 0.62f, 1f);
            GUI.DrawTexture(new Rect(cx - playerSize * 0.5f, cy - playerSize * 0.5f, playerSize, playerSize), _arrowTex);

            GUI.EndGroup();
            GUI.color = Color.white;
        }

        private Vector2 WorldToPlayerYawXZ(Vector3 worldPos)
        {
            Vector3 delta = worldPos - transform.position;
            Vector3 fwd = transform.forward;
            fwd.y = 0f;

            if (fwd.sqrMagnitude < 0.0001f)
            {
                float yawRad = transform.eulerAngles.y * Mathf.Deg2Rad;
                fwd = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));
            }
            else
            {
                fwd.Normalize();
            }

            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            return new Vector2(Vector3.Dot(delta, right), Vector3.Dot(delta, fwd));
        }

        private void DrawCombatCameraToast(float s)
        {
            string camToast = _playerCameraFollow != null ? _playerCameraFollow.ModeToastMessage : string.Empty;
            if (string.IsNullOrEmpty(camToast)) return;

            float tw = 340f * s;
            float th = 30f * s;
            float tx = (Screen.width - tw) * 0.5f;
            float ty = 18f * s;

            DrawPanelFrame(new Rect(tx, ty, tw, th), s);
            GUI.color = Color.white;
            GUI.Label(new Rect(tx + 8f * s, ty + 3f * s, tw - 16f * s, th - 6f * s), camToast, _centerStyle);
        }

        private void DrawFpsDotCrosshair(float s)
        {
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float d = 4.5f * s;
            GUI.color = new Color(0.35f, 0.95f, 1f, 0.9f);
            GUI.DrawTexture(new Rect(cx - d * 0.5f, cy - d * 0.5f, d, d), _circleTex);
            GUI.color = Color.white;
        }

        private void DrawExploreModeMinimalHUD(float s)
        {
            float x = 18f * s;
            float y = 18f * s;
            float w = 280f * s;
            float h = 58f * s;
            float pad = 12f * s;

            DrawPanelFrame(new Rect(x, y, w, h), s);

            GUI.color = new Color(0.45f, 0.94f, 1f);
            GUI.Label(new Rect(x + pad, y + 8f * s, w - pad * 2f, 18f * s), "CRYSTAL HANGAR // EXPLORE", _titleStyle);

            GUI.color = new Color(0.9f, 0.96f, 1f);
            string moveLabel = _walker != null
                ? (_walker.IsSprinting ? "SPRINT  |  [F] Interact  |  [ESC] Menu" : "WALK  |  [F] Interact  |  [ESC] Menu")
                : "FIRST-PERSON EXPLORE";
            GUI.Label(new Rect(x + pad, y + 30f * s, w - pad * 2f, 18f * s), moveLabel, _smallStyle);
            GUI.color = Color.white;
        }

        private void DrawInteractionAndShowcaseHUD(float s)
        {
            string camToast = _camShowcase != null ? _camShowcase.ToastMessage : string.Empty;
            if (!string.IsNullOrEmpty(camToast))
            {
                float tw = 340f * s;
                float th = 30f * s;
                float tx = (Screen.width - tw) * 0.5f;
                float ty = 18f * s;

                DrawPanelFrame(new Rect(tx, ty, tw, th), s);
                GUI.color = Color.white;
                GUI.Label(new Rect(tx + 8f * s, ty + 3f * s, tw - 16f * s, th - 6f * s), camToast, _centerStyle);
            }

            if (_interactor == null || !_interactor.enabled) return;

            string prompt = _interactor.ActivePrompt;
            if (!string.IsNullOrEmpty(prompt))
            {
                float pw = 420f * s;
                float ph = 36f * s;
                float px = (Screen.width - pw) * 0.5f;
                float py = Screen.height - 88f * s;

                DrawPanelFrame(new Rect(px, py, pw, ph), s);
                GUI.color = new Color(0.95f, 0.98f, 1f);
                GUI.Label(new Rect(px + 10f * s, py + 4f * s, pw - 20f * s, ph - 8f * s), prompt, _centerStyle);
            }

            string feedback = _interactor.FeedbackMessage;
            if (!string.IsNullOrEmpty(feedback))
            {
                float fw = 380f * s;
                float fh = 32f * s;
                float fx = (Screen.width - fw) * 0.5f;
                float fy = Screen.height - 130f * s;

                GUI.color = new Color(0.06f, 0.22f, 0.16f, 0.92f);
                GUI.DrawTexture(new Rect(fx, fy, fw, fh), _whiteTex);
                GUI.color = new Color(0.3f, 1f, 0.62f, 0.95f);
                DrawRectOutline(new Rect(fx, fy, fw, fh), 1.5f);

                GUI.color = Color.white;
                GUI.Label(new Rect(fx + 8f * s, fy + 4f * s, fw - 16f * s, fh - 8f * s), feedback, _centerStyle);
            }

            InteractiveObject inspectObj = _interactor.ActiveInspectTarget;
            if (inspectObj != null && inspectObj.IsInspectPanelOpen)
            {
                float iw = 290f * s;
                float ih = 108f * s;
                float ix = Screen.width - iw - 18f * s;
                float iy = 18f * s;

                DrawPanelFrame(new Rect(ix, iy, iw, ih), s);

                GUI.color = new Color(0.42f, 0.95f, 1f);
                GUI.Label(new Rect(ix + 12f * s, iy + 8f * s, iw - 24f * s, 20f * s), $"SCAN: {inspectObj.ObjectTitle}", _titleStyle);
                GUI.color = new Color(0.92f, 0.96f, 1f);
                GUI.Label(new Rect(ix + 12f * s, iy + 30f * s, iw - 24f * s, ih - 38f * s), inspectObj.InspectDescription, _smallStyle);
            }

            GUI.color = Color.white;
        }

        private void DrawPanelFrame(Rect r, float s)
        {
            GUI.color = new Color(0.03f, 0.07f, 0.14f, 0.82f);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(0.24f, 0.86f, 1f, 0.48f);
            DrawRectOutline(r, 1.2f);
            GUI.color = new Color(0.28f, 0.92f, 1f, 0.85f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f * s), _whiteTex);
            GUI.color = Color.white;
        }

        private void DrawCircleRing(float cx, float cy, float radius, Color color)
        {
            if (radius <= 2f) return;
            GUI.color = color;
            GUI.DrawTexture(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), _ringTex);
            GUI.color = Color.white;
        }

        private void DrawBar(float x, float y, float w, float h, float fill01, Color fillColor)
        {
            GUI.color = new Color(0.01f, 0.02f, 0.05f, 0.85f);
            GUI.DrawTexture(new Rect(x, y, w, h), _whiteTex);
            GUI.color = new Color(0.25f, 0.7f, 0.9f, 0.25f);
            DrawRectOutline(new Rect(x, y, w, h), 1f);
            GUI.color = fillColor;
            GUI.DrawTexture(new Rect(x + 1f, y + 1f, Mathf.Max(0f, (w - 2f) * Mathf.Clamp01(fill01)), Mathf.Max(1f, h - 2f)), _whiteTex);
            GUI.color = Color.white;
        }

        private void DrawRectOutline(Rect r, float t)
        {
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), _whiteTex);
        }

        private void EnsureGuiResources(float s)
        {
            if (_whiteTex == null) _whiteTex = Texture2D.whiteTexture;
            if (_arrowTex == null) _arrowTex = CreateArrowTexture(32);
            if (_circleTex == null) _circleTex = CreateCircleTexture(32);
            if (_ringTex == null) _ringTex = CreateRingTexture(256, 2f);

            if (_labelStyle == null || Mathf.Abs(_lastUiScale - s) > 0.02f)
            {
                _lastUiScale = s;
                _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(12f * s), alignment = TextAnchor.UpperLeft, wordWrap = true };
                _smallStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(10.5f * s), alignment = TextAnchor.UpperLeft, wordWrap = true };
                _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(12.5f * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
                _valueStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(13f * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
                _rightStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(12.5f * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
                _centerStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(11.5f * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _warningStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15f * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
        }

        private static Texture2D CreateArrowTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                float halfWidth = (1f - ny) * (size * 0.44f);
                float cx = (size - 1) * 0.5f;

                for (int x = 0; x < size; x++)
                {
                    bool inside = Mathf.Abs(x - cx) <= halfWidth && ny >= 0.08f;
                    if (inside && ny < 0.28f && Mathf.Abs(x - cx) < size * 0.15f)
                    {
                        inside = false;
                    }
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateCircleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float c = (size - 1) * 0.5f;
            float r = size * 0.45f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float alpha = Mathf.Clamp01(r - d + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRingTexture(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float c = (size - 1) * 0.5f;
            float targetR = size * 0.5f - thickness - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float distFromRing = Mathf.Abs(d - targetR);
                    float alpha = Mathf.Clamp01(thickness * 0.5f + 0.8f - distFromRing);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
