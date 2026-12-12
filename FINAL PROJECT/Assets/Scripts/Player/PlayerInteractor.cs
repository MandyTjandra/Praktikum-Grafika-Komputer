using System.Collections.Generic;
using Grafkom.SpaceShooter.Combat;
using Grafkom.SpaceShooter.UI;
using Grafkom.SpaceShooter.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Grafkom.SpaceShooter.Player
{
    /// <summary>
    /// Detects nearby InteractiveObject targets within interactionRange and lets the player
    /// trigger interactions with [F], providing prompt and feedback state for the HUD.
    /// Disabled automatically when piloting a ship in combat mode.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] private float interactionRange = 36f;
        [SerializeField] private float feedbackDuration = 3.2f;

        private InteractiveObject _currentTarget;
        private InteractiveObject _activeInspectTarget;
        private string _feedbackMessage;
        private float _feedbackClearTime;

        public float InteractionRange => interactionRange;
        public InteractiveObject CurrentTarget => _currentTarget;
        public InteractiveObject ActiveInspectTarget => _activeInspectTarget;
        public string ActivePrompt => _currentTarget != null ? _currentTarget.PromptLabel : string.Empty;
        public string FeedbackMessage => Time.time < _feedbackClearTime ? _feedbackMessage : string.Empty;

        public void ConfigureRange(float range)
        {
            interactionRange = range;
        }

        private void Awake()
        {
            if (IsInPlaneCombatState())
            {
                _currentTarget = null;
                _activeInspectTarget = null;
                enabled = false;
            }
        }

        private void Update()
        {
            if (!GameMenuController.IsPlaying) return;

            FindNearestInteractive();

            if (_activeInspectTarget != null)
            {
                float dist = GetDistanceToInteractive(_activeInspectTarget);
                if (dist > interactionRange * 1.35f)
                {
                    _activeInspectTarget.CloseInspectPanel();
                    _activeInspectTarget = null;
                }
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.fKey.wasPressedThisFrame && _currentTarget != null)
            {
                string result = _currentTarget.TriggerInteraction();
                _feedbackMessage = result;
                _feedbackClearTime = Time.time + feedbackDuration;

                if (_currentTarget.ActionType == InteractionActionType.InspectAndCycleColor)
                {
                    _activeInspectTarget = _currentTarget;
                }
            }
        }

        private void FindNearestInteractive()
        {
            List<InteractiveObject> all = InteractiveObject.ActiveInteractives;
            InteractiveObject best = null;
            float bestDist = interactionRange;

            for (int i = 0; i < all.Count; i++)
            {
                InteractiveObject obj = all[i];
                if (obj == null || !obj.gameObject.activeInHierarchy) continue;

                float dist = GetDistanceToInteractive(obj);
                if (dist <= bestDist)
                {
                    bestDist = dist;
                    best = obj;
                }
            }

            _currentTarget = best;
        }

        private float GetDistanceToInteractive(InteractiveObject obj)
        {
            Collider[] cols = obj.GetComponentsInChildren<Collider>(false);
            if (cols.Length == 0)
            {
                return Vector3.Distance(transform.position, obj.transform.position);
            }

            float minDist = float.MaxValue;
            for (int i = 0; i < cols.Length; i++)
            {
                Collider col = cols[i];
                if (col == null || !col.enabled) continue;
                Vector3 closest = col.ClosestPoint(transform.position);
                float d = Vector3.Distance(transform.position, closest);
                if (d < minDist) minDist = d;
            }

            return minDist < float.MaxValue
                ? minDist
                : Vector3.Distance(transform.position, obj.transform.position);
        }

        private bool IsInPlaneCombatState()
        {
            return GetComponent<PlayerFlightController>() != null
                || FindFirstObjectByType<PlayerFlightController>() != null
                || FindFirstObjectByType<EnemySpawner>() != null
                || ArenaBoundary.Instance != null;
        }
    }
}
