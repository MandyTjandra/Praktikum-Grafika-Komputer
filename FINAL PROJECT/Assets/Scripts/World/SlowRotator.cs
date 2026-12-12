using UnityEngine;

namespace Grafkom.SpaceShooter.World
{
    /// <summary>
    /// Continuously rotates a celestial body, asteroid, or orbital station.
    /// </summary>
    public class SlowRotator : MonoBehaviour
    {
        [SerializeField] private Vector3 angularVelocity = new Vector3(0f, 3f, 0f);
        [SerializeField] private Space rotationSpace = Space.Self;

        private void Update()
        {
            transform.Rotate(angularVelocity * Time.deltaTime, rotationSpace);
        }

        public void SetAngularVelocity(Vector3 velocity)
        {
            angularVelocity = velocity;
        }
    }
}
