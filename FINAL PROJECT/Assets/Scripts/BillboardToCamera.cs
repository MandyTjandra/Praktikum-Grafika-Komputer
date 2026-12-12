using UnityEngine;

namespace Grafkom.SpaceShooter
{
    /// <summary>
    /// Rotates this transform each frame to face the active main camera.
    /// Useful for 2D glow sprites (such as Bullet.png) inside a 3D scene.
    /// </summary>
    public class BillboardToCamera : MonoBehaviour
    {
        private Camera _mainCamera;

        private void LateUpdate()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
                if (_mainCamera == null) return;
            }

            transform.rotation = _mainCamera.transform.rotation;
        }
    }
}
