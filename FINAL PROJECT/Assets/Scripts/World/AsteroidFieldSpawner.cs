using UnityEngine;

namespace Grafkom.SpaceShooter.World
{
    /// <summary>
    /// Procedurally scatters asteroid and space debris prefabs into a belt or volume.
    /// Useful for building obstacle zones or scenic background belts around the playfield.
    /// </summary>
    public class AsteroidFieldSpawner : MonoBehaviour
    {
        [Header("Assets")]
        [SerializeField] private GameObject[] asteroidPrefabs;

        [Header("Belt Layout")]
        [SerializeField] private int count = 65;
        [SerializeField] private float innerRadius = 35f;
        [SerializeField] private float outerRadius = 110f;
        [SerializeField] private float verticalSpread = 18f;

        [Header("Variation")]
        [SerializeField] private Vector2 scaleRange = new Vector2(0.8f, 3.6f);
        [SerializeField] private float maxSpinSpeed = 12f;
        [SerializeField] private int seed = 42;
        [SerializeField] private bool spawnOnStart = true;

        private void Start()
        {
            if (spawnOnStart && transform.childCount == 0)
            {
                GenerateField();
            }
        }

        [ContextMenu("Generate Asteroid Field")]
        public void GenerateField()
        {
            ClearChildren();

            if (asteroidPrefabs == null || asteroidPrefabs.Length == 0)
            {
                Debug.LogWarning("[AsteroidFieldSpawner] No asteroidPrefabs assigned.");
                return;
            }

            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                GameObject prefab = asteroidPrefabs[rng.Next(asteroidPrefabs.Length)];
                if (prefab == null) continue;

                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float radius = Mathf.Lerp(innerRadius, outerRadius, Mathf.Sqrt((float)rng.NextDouble()));
                float y = ((float)rng.NextDouble() * 2f - 1f) * verticalSpread;

                Vector3 localPos = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                Quaternion rot = Quaternion.Euler(
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 360f
                );

                GameObject instance = Instantiate(prefab, transform);
                instance.name = $"{prefab.name}_{i:00}";
                instance.transform.localPosition = localPos;
                instance.transform.localRotation = rot;

                float scale = Mathf.Lerp(scaleRange.x, scaleRange.y, (float)rng.NextDouble());
                instance.transform.localScale = Vector3.one * scale;

                var rotator = instance.GetComponent<SlowRotator>();
                if (rotator == null) rotator = instance.AddComponent<SlowRotator>();
                rotator.SetAngularVelocity(new Vector3(
                    ((float)rng.NextDouble() * 2f - 1f) * maxSpinSpeed,
                    ((float)rng.NextDouble() * 2f - 1f) * maxSpinSpeed,
                    ((float)rng.NextDouble() * 2f - 1f) * maxSpinSpeed
                ));
            }
        }

        [ContextMenu("Clear Asteroid Field")]
        public void ClearChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }

        public void Configure(GameObject[] prefabs, int itemCount, float minRadius, float maxRadius, float heightSpread)
        {
            asteroidPrefabs = prefabs;
            count = itemCount;
            innerRadius = minRadius;
            outerRadius = maxRadius;
            verticalSpread = heightSpread;
        }
    }
}
