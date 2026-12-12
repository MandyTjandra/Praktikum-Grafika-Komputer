using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.Player;
using Grafkom.SpaceShooter.UI;
using UnityEngine;

namespace Grafkom.SpaceShooter.Combat
{
    /// <summary>
    /// Enforces the playable arena map boundary. Leaving the warning radius triggers a
    /// countdown warning; staying outside too long or crossing the hard radius triggers defeat.
    /// </summary>
    public class ArenaBoundary : MonoBehaviour
    {
        public static ArenaBoundary Instance { get; private set; }

        [Header("Arena Bounds (XZ & 3D Radius from Origin)")]
        [SerializeField] private float mapRadius = 320f;
        [SerializeField] private float hardKillRadius = 400f;
        [SerializeField] private float outOfBoundsGraceTime = 12f;

        [Header("Target")]
        [SerializeField] private Transform playerTransform;

        private float _outTimer;
        private bool _defeatTriggered;

        public float MapRadius => mapRadius;
        public float HardKillRadius => hardKillRadius;
        public float PlayerDistanceFromCenter { get; private set; }
        public bool IsOutOfBounds { get; private set; }
        public float TimeRemaining => Mathf.Max(0f, outOfBoundsGraceTime - _outTimer);

        private void Awake()
        {
            Instance = this;
            ResolvePlayer();
        }

        private void Update()
        {
            if (_defeatTriggered) return;
            if (!GameMenuController.IsPlaying) return;

            if (playerTransform == null)
            {
                ResolvePlayer();
                if (playerTransform == null) return;
            }

            if (!playerTransform.gameObject.activeInHierarchy) return;

            Vector3 pos = playerTransform.position;
            PlayerDistanceFromCenter = new Vector2(pos.x, pos.z).magnitude;

            if (PlayerDistanceFromCenter >= hardKillRadius)
            {
                TriggerOutOfBoundsDefeat();
                return;
            }

            if (PlayerDistanceFromCenter > mapRadius)
            {
                IsOutOfBounds = true;
                SoundManager.PlayWarningPulse();
                _outTimer += Time.deltaTime;
                if (_outTimer >= outOfBoundsGraceTime)
                {
                    TriggerOutOfBoundsDefeat();
                }
            }
            else
            {
                IsOutOfBounds = false;
                _outTimer = Mathf.Max(0f, _outTimer - Time.deltaTime * 2f);
            }
        }

        private void TriggerOutOfBoundsDefeat()
        {
            _defeatTriggered = true;
            IsOutOfBounds = true;
            GameMenuController.TriggerDefeat("YOU LEFT THE COMBAT ZONE!");
        }

        private void ResolvePlayer()
        {
            var player = FindFirstObjectByType<PlayerFlightController>();
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }
    }
}
