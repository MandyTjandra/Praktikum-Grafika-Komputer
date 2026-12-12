using UnityEngine;

namespace Grafkom.SpaceShooter.Combat
{
    /// <summary>
    /// Fast linear laser projectile that damages enemy HealthTarget colliders on impact.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class LaserProjectile : MonoBehaviour
    {
        [Header("Ballistics")]
        [SerializeField] private float speed = 135f;
        [SerializeField] private float damage = 20f;
        [SerializeField] private float lifetime = 3f;

        private Rigidbody _rb;
        private CapsuleCollider _capsule;
        private GameObject _owner;
        private Faction _ownerFaction;
        private float _totalSpeed;
        private Transform _magnetTarget;
        private float _magnetTurnSpeed;

        public float BaseSpeed => speed;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _capsule = GetComponent<CapsuleCollider>();
            _rb.useGravity = false;
            _totalSpeed = speed;
        }

        public void Initialize(
            GameObject owner,
            Faction ownerFaction,
            Vector3 direction,
            float inheritedForwardSpeed,
            float customDamage = -1f,
            Color? tintColor = null,
            float customSpeed = -1f,
            Transform magnetTarget = null,
            float magnetTurnSpeed = 0f,
            float colliderRadius = -1f)
        {
            _owner = owner;
            _ownerFaction = ownerFaction;
            _magnetTarget = magnetTarget;
            _magnetTurnSpeed = magnetTurnSpeed;

            if (customDamage > 0f) damage = customDamage;
            if (customSpeed > 0f) speed = customSpeed;
            if (colliderRadius > 0f && _capsule != null) _capsule.radius = colliderRadius;
            if (tintColor.HasValue) ApplyTint(tintColor.Value);

            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            _totalSpeed = speed + Mathf.Max(0f, inheritedForwardSpeed);
            _rb.linearVelocity = transform.forward * _totalSpeed;
            Destroy(gameObject, lifetime);
        }

        private void ApplyTint(Color hdrColor)
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (r is SpriteRenderer sr)
                {
                    sr.color = hdrColor;
                    continue;
                }
                Material mat = r.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdrColor);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", hdrColor);
            }
        }

        private void FixedUpdate()
        {
            if (_magnetTarget != null && _magnetTurnSpeed > 0f && _magnetTarget.gameObject.activeInHierarchy)
            {
                Vector3 toTarget = _magnetTarget.position - transform.position;
                if (toTarget.sqrMagnitude > 0.5f && Vector3.Dot(transform.forward, toTarget.normalized) > 0.55f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized, transform.up);
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation,
                        targetRot,
                        _magnetTurnSpeed * Time.fixedDeltaTime
                    );
                }
            }

            _rb.linearVelocity = transform.forward * _totalSpeed;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (ShouldIgnoreCollider(other)) return;

            HealthTarget target = other.GetComponentInParent<HealthTarget>();
            if (target != null)
            {
                if (target.Team == _ownerFaction) return;
                target.TakeDamage(damage, transform.position);
            }

            Destroy(gameObject);
        }

        private bool ShouldIgnoreCollider(Collider other)
        {
            if (other.isTrigger) return true;
            if (_owner != null && other.transform.IsChildOf(_owner.transform)) return true;
            if (other.GetComponentInParent<LaserProjectile>() != null) return true;
            if (other.GetComponentInParent<HomingMissile>() != null) return true;
            return false;
        }
    }
}
