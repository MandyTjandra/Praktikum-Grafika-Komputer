using System.IO;
using Grafkom.SpaceShooter.Combat;
using Grafkom.SpaceShooter.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Grafkom.SpaceShooter.Editor
{
    /// <summary>
    /// Builds CC0 Enemy Variety prefabs (Interceptor & Heavy Gunship from Quaternius GLB assets),
    /// wires them into EnemySpawner in SampleScene, adds bright overhead bay lights to Hangar scenes,
    /// and repairs VolumeProfile sub-assets cleanly.
    /// </summary>
    public static class SpaceImprovementsSetup
    {
        private const string InterceptorGlbPath = "Assets/Assets/Ship_Enemy_Interceptor.glb";
        private const string HeavyGlbPath = "Assets/Assets/Ship_Enemy_Heavy.glb";

        private const string InterceptorPrefabPath = "Assets/Prefabs/EnemyShip_Interceptor.prefab";
        private const string HeavyPrefabPath = "Assets/Prefabs/EnemyShip_Heavy.prefab";
        private const string LaserPrefabPath = "Assets/Prefabs/Bullet_Laser.prefab";
        private const string DieSfxPath = "Assets/Sounds/Die.wav";

        private const string CombatScenePath = "Assets/Scenes/SampleScene.unity";
        private const string HangarDayScenePath = "Assets/Scenes/OrbitalHangar.unity";
        private const string HangarNightScenePath = "Assets/Scenes/OrbitalHangar_Night.unity";
        private const string DayProfilePath = "Assets/Settings/SampleSceneProfile.asset";
        private const string NightProfilePath = "Assets/Settings/NightEclipseProfile.asset";

        [MenuItem("Grafkom/12. Setup Enemy Variety & Bright Hangar")]
        public static void RunSetup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string originalScenePath = SceneManager.GetActiveScene().path;
            AssetDatabase.Refresh();

            GameObject laserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LaserPrefabPath);
            AudioClip dieClip = AssetDatabase.LoadAssetAtPath<AudioClip>(DieSfxPath);

            GameObject interceptorPrefab = BuildEnemyVariantPrefab(
                glbPath: InterceptorGlbPath,
                prefabPath: InterceptorPrefabPath,
                prefabName: "EnemyShip_Interceptor",
                targetSize: 5.2f,
                archetype: EnemyArchetype.Interceptor,
                maxHealth: 65f,
                scoreValue: 150,
                displayName: "INTERCEPTOR",
                isElite: false,
                laserPrefab: laserPrefab,
                dieClip: dieClip
            );

            GameObject heavyPrefab = BuildEnemyVariantPrefab(
                glbPath: HeavyGlbPath,
                prefabPath: HeavyPrefabPath,
                prefabName: "EnemyShip_Heavy",
                targetSize: 9.6f,
                archetype: EnemyArchetype.HeavyGunship,
                maxHealth: 260f,
                scoreValue: 350,
                displayName: "HEAVY GUNSHIP",
                isElite: true,
                laserPrefab: laserPrefab,
                dieClip: dieClip
            );

            RepairAndBrightenVolumeProfile(DayProfilePath, isNight: false);
            RepairAndBrightenVolumeProfile(NightProfilePath, isNight: true);

            WireCombatSceneEnemies(interceptorPrefab, heavyPrefab);
            BrightenHangarScene(HangarDayScenePath, isNight: false);
            BrightenHangarScene(HangarNightScenePath, isNight: true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            string summary = "Setup complete!\n\n";
            summary += interceptorPrefab != null
                ? "- Created EnemyShip_Interceptor.prefab (Quaternius CC0 Striker)\n"
                : "- Ship_Enemy_Interceptor.glb still importing — wait for glTFast then re-run.\n";
            summary += heavyPrefab != null
                ? "- Created EnemyShip_Heavy.prefab (Quaternius CC0 Executioner)\n"
                : "- Ship_Enemy_Heavy.glb still importing — wait for glTFast then re-run.\n";
            summary += "- Wired EnemySpawner in SampleScene.unity\n";
            summary += "- Upgraded OrbitalHangar (Day & Night) overhead bay lights and Volume profiles.";

            EditorUtility.DisplayDialog("Aether Wing — Improvements Setup", summary, "OK");
        }

        private static GameObject BuildEnemyVariantPrefab(
            string glbPath,
            string prefabPath,
            string prefabName,
            float targetSize,
            EnemyArchetype archetype,
            float maxHealth,
            int scoreValue,
            string displayName,
            bool isElite,
            GameObject laserPrefab,
            AudioClip dieClip)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (modelAsset == null)
            {
                Debug.LogWarning($"[SpaceImprovementsSetup] {glbPath} not yet imported as GameObject.");
                return null;
            }

            var root = new GameObject(prefabName);
            try
            {
                var modelInstance = Object.Instantiate(modelAsset);
                modelInstance.name = "Model";
                modelInstance.transform.SetParent(root.transform, false);

                Bounds bounds = CalculateHierarchyBounds(modelInstance);
                float maxDim = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                float scaleFactor = maxDim > 0.0001f ? targetSize / maxDim : 1f;
                modelInstance.transform.localScale = Vector3.one * scaleFactor;
                modelInstance.transform.localPosition = -bounds.center * scaleFactor;

                Bounds normBounds = CalculateHierarchyBounds(root);

                var rb = root.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.isKinematic = true;
                rb.interpolation = RigidbodyInterpolation.Interpolate;

                var box = root.AddComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = Vector3.Max(normBounds.size, Vector3.one * 1.5f);

                var health = root.AddComponent<HealthTarget>();
                health.Configure(Faction.Enemy, maxHealth, dieClip, scoreValue, displayName, isElite);

                var ai = root.AddComponent<EnemyShipAI>();
                ai.ConfigureWeapon(laserPrefab);
                ai.ApplyArchetype(archetype);

                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void WireCombatSceneEnemies(GameObject interceptorPrefab, GameObject heavyPrefab)
        {
            if (!File.Exists(CombatScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(CombatScenePath, OpenSceneMode.Single);
            EnemySpawner spawner = Object.FindFirstObjectByType<EnemySpawner>();
            if (spawner != null)
            {
                var so = new SerializedObject(spawner);
                if (interceptorPrefab != null)
                {
                    so.FindProperty("interceptorPrefab").objectReferenceValue = interceptorPrefab;
                }
                if (heavyPrefab != null)
                {
                    so.FindProperty("heavyPrefab").objectReferenceValue = heavyPrefab;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(spawner);
                EditorSceneManager.SaveScene(scene, CombatScenePath);
            }
        }

        private static void BrightenHangarScene(string scenePath, bool isNight)
        {
            if (!File.Exists(scenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = isNight
                ? new Color(0.18f, 0.22f, 0.34f, 1f)
                : new Color(0.36f, 0.42f, 0.52f, 1f);

            GameObject extras = GameObject.Find("Outpost_Lighting_Extras");
            Vector3 hangarPos = new Vector3(0f, -6f, 44f);
            GameObject outpost = GameObject.Find("Outpost_Sector");
            if (outpost != null) hangarPos = outpost.transform.position;

            if (extras != null)
            {
                Transform fill = extras.transform.Find("Outpost_Baked_FillLight");
                if (fill != null && fill.TryGetComponent(out Light fillLight))
                {
                    fill.position = hangarPos + new Vector3(0f, 8.6f, 0f);
                    fillLight.lightmapBakeType = LightmapBakeType.Mixed;
                    fillLight.color = isNight ? new Color(0.62f, 0.82f, 1f) : new Color(0.90f, 0.95f, 1f);
                    fillLight.intensity = isNight ? 42f : 56f;
                    fillLight.range = 64f;
                }

                EnsureOverheadLight(
                    extras.transform,
                    "Hangar_BayOverheadLight_Ship",
                    hangarPos + new Vector3(9.5f, 9.2f, -1.0f),
                    isNight ? new Color(0.75f, 0.88f, 1f) : new Color(1f, 0.96f, 0.90f),
                    isNight ? 34f : 48f,
                    44f
                );

                EnsureOverheadLight(
                    extras.transform,
                    "Hangar_BayOverheadLight_Crystal",
                    hangarPos + new Vector3(-7.5f, 9.2f, 4.5f),
                    isNight ? new Color(0.55f, 0.88f, 1f) : new Color(0.86f, 0.95f, 1f),
                    isNight ? 30f : 42f,
                    44f
                );
            }

            EnsureHangarCameraPresent();
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void EnsureHangarCameraPresent()
        {
            if (Camera.main != null) return;

            FirstPersonWalker walker = Object.FindFirstObjectByType<FirstPersonWalker>();
            if (walker == null) return;

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(walker.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            camObj.transform.localRotation = Quaternion.identity;

            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 2000f;
            cam.fieldOfView = 60f;
            camObj.AddComponent<AudioListener>();

            var camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            walker.ConfigureCameraPivot(camObj.transform);
            EditorUtility.SetDirty(walker);

            var showcase = camObj.AddComponent<CameraShowcaseController>();
            Volume vol = Object.FindFirstObjectByType<Volume>();
            GameObject spotsRoot = GameObject.Find("03_Camera_Showcase_Spots");
            if (spotsRoot != null)
            {
                showcase.Configure(
                    new[]
                    {
                        new CameraShowcaseAngle { label = "Hangar Wide", viewpoint = spotsRoot.transform.Find("CamSpot_Outpost_Establishing"), fieldOfView = 58f, enableDepthOfField = false },
                        new CameraShowcaseAngle { label = "Crystal Close-Up", viewpoint = spotsRoot.transform.Find("CamSpot_Materials_And_Crystal_CloseUp"), fieldOfView = 45f, enableDepthOfField = true },
                        new CameraShowcaseAngle { label = "Sector Overview", viewpoint = spotsRoot.transform.Find("CamSpot_Sector_Overview"), fieldOfView = 62f, enableDepthOfField = false }
                    },
                    vol,
                    enableVKeyCycle: true
                );
            }
            EditorUtility.SetDirty(showcase);
        }

        private static void EnsureOverheadLight(Transform parent, string objName, Vector3 pos, Color col, float intensity, float range)
        {
            Transform existing = parent.Find(objName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            if (!go.TryGetComponent(out Light l))
            {
                l = go.AddComponent<Light>();
            }
            l.type = LightType.Point;
            l.lightmapBakeType = LightmapBakeType.Mixed;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            EditorUtility.SetDirty(l);
        }

        private static void RepairAndBrightenVolumeProfile(string profilePath, bool isNight)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null) return;

            profile.components.RemoveAll(c => c == null);

            Tonemapping tm = GetOrAdd<Tonemapping>(profile, true);
            tm.active = true;
            tm.mode.Override(TonemappingMode.ACES);

            ColorAdjustments ca = GetOrAdd<ColorAdjustments>(profile, true);
            ca.active = true;
            ca.postExposure.Override(isNight ? 0.24f : 0.34f);
            ca.contrast.Override(isNight ? 15f : 10f);
            ca.saturation.Override(isNight ? 14f : 10f);
            ca.colorFilter.Override(isNight ? new Color(0.90f, 0.94f, 1.04f, 1f) : Color.white);

            Bloom bloom = GetOrAdd<Bloom>(profile, true);
            bloom.active = true;
            bloom.threshold.Override(isNight ? 0.95f : 1.05f);
            bloom.intensity.Override(isNight ? 0.40f : 0.28f);
            bloom.scatter.Override(isNight ? 0.56f : 0.50f);
            bloom.highQualityFiltering.Override(true);

            Vignette vig = GetOrAdd<Vignette>(profile, true);
            vig.active = true;
            vig.intensity.Override(isNight ? 0.26f : 0.18f);

            EditorUtility.SetDirty(profile);
        }

        private static T GetOrAdd<T>(VolumeProfile profile, bool overrides) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing) && existing != null) return existing;
            T comp = profile.Add<T>(overrides);
            if (!EditorUtility.IsPersistent(comp) && EditorUtility.IsPersistent(profile))
            {
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            return comp;
        }

        private static Bounds CalculateHierarchyBounds(GameObject target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length == 0) return new Bounds(target.transform.position, Vector3.one);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            return bounds;
        }
    }
}
