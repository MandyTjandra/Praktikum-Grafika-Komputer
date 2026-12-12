using System.Collections.Generic;
using System.IO;
using Grafkom.SpaceShooter.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grafkom.SpaceShooter.Editor
{
    /// <summary>
    /// Editor utility to configure all outer space world assets (skybox, planets,
    /// asteroids, space structures, custom URP materials, and particles) into ready-to-use prefabs
    /// and populate the active scene.
    /// </summary>
    public static class SpaceWorldSetup
    {
        private const string WorldAssetsFolder = "Assets/Assets/World";
        private const string MaterialsFolder = "Assets/Materials/World";
        private const string PrefabsFolder = "Assets/Prefabs/World";

        private const string SkyboxTexPath = WorldAssetsFolder + "/Skybox_DeepSpaceNebula.png";
        private const string DustTexPath = WorldAssetsFolder + "/Particle_StarDust.png";

        private const string GasGiantGlb = WorldAssetsFolder + "/Planet_GasGiant.glb";
        private const string PlanetRingGlb = WorldAssetsFolder + "/Planet_Ring.glb";
        private const string TerrestrialGlb = WorldAssetsFolder + "/Planet_Terrestrial.glb";
        private const string VolcanicGlb = WorldAssetsFolder + "/Planet_Volcanic.glb";

        private const string AsteroidRockyGlb = WorldAssetsFolder + "/Asteroid_Rocky.glb";
        private const string AsteroidCrateredGlb = WorldAssetsFolder + "/Asteroid_Cratered.glb";
        private const string AsteroidCrystalGlb = WorldAssetsFolder + "/Asteroid_Crystal.glb";

        private const string SpaceGateGlb = WorldAssetsFolder + "/Space_Gate.glb";
        private const string SpaceStationGlb = WorldAssetsFolder + "/Space_Station_Hub.glb";
        private const string SpaceDebrisGlb = WorldAssetsFolder + "/Space_Debris_Hull.glb";

        [MenuItem("Grafkom/1. Setup Space World Assets")]
        public static void SetupWorldAssets()
        {
            EnsureFolder("Assets/Materials");
            EnsureFolder(MaterialsFolder);
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(PrefabsFolder);

            Material skyboxMat = CreateOrUpdateSkyboxMaterial();
            Material atmoCyan = CreateAtmosphereMaterial("Mat_Atmosphere_GasGiant", new Color(0.28f, 0.72f, 1.45f, 1f), 3.1f, 1.25f);
            Material atmoBlue = CreateAtmosphereMaterial("Mat_Atmosphere_Terrestrial", new Color(0.22f, 0.68f, 1.55f, 1f), 3.4f, 1.35f);
            Material atmoLava = CreateAtmosphereMaterial("Mat_Atmosphere_Volcanic", new Color(1.65f, 0.42f, 0.12f, 1f), 2.8f, 1.15f);
            Material warpMat = CreateWarpPortalMaterial();
            Material dustMat = CreateDustParticleMaterial();

            var created = new List<string>();
            var missing = new List<string>();

            if (skyboxMat != null) created.Add("Mat_SpaceSkybox.mat");
            else missing.Add(SkyboxTexPath);

            // Hero Planets
            TrackResult(BuildPlanetPrefab("Planet_GasGiant", GasGiantGlb, 60f, atmoCyan, 1.05f, new Vector3(0f, 1.2f, 0f), PlanetRingGlb), created, missing);
            TrackResult(BuildPlanetPrefab("Planet_Terrestrial", TerrestrialGlb, 36f, atmoBlue, 1.05f, new Vector3(0f, 2.0f, 0f), null), created, missing);
            TrackResult(BuildPlanetPrefab("Planet_Volcanic", VolcanicGlb, 28f, atmoLava, 1.045f, new Vector3(0f, 1.6f, 0f), null), created, missing);

            // Asteroids & Debris
            TrackResult(BuildAsteroidPrefab("Asteroid_Rocky", AsteroidRockyGlb, 4.5f), created, missing);
            TrackResult(BuildAsteroidPrefab("Asteroid_Cratered", AsteroidCrateredGlb, 5.0f), created, missing);
            TrackResult(BuildAsteroidPrefab("Asteroid_Crystal", AsteroidCrystalGlb, 4.8f), created, missing);
            TrackResult(BuildAsteroidPrefab("Space_Debris_Hull", SpaceDebrisGlb, 5.5f), created, missing);

            // Sci-Fi Structures
            TrackResult(BuildSpaceGatePrefab(warpMat), created, missing);
            TrackResult(BuildSpaceStationPrefab(), created, missing);

            // Space Dust Particle Prefab
            GameObject dustPrefab = BuildSpaceDustPrefab(dustMat);
            if (dustPrefab != null) created.Add(dustPrefab.name);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string msg = $"Space World Asset Setup selesai!\n\nPrefab/Material dibuat ({created.Count}):\n- " + string.Join("\n- ", created);
            if (missing.Count > 0)
            {
                msg += $"\n\nBelum terbaca ({missing.Count}) — tunggu glTFast import selesai lalu jalankan ulang:\n- " + string.Join("\n- ", missing);
            }
            EditorUtility.DisplayDialog("Grafkom Space World Setup", msg, "OK");
        }

        [MenuItem("Grafkom/2. Populate Space World in Active Scene")]
        public static void PopulateScene()
        {
            Material skyboxMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/Mat_SpaceSkybox.mat");
            if (skyboxMat == null)
            {
                SetupWorldAssets();
                skyboxMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/Mat_SpaceSkybox.mat");
            }

            if (skyboxMat != null)
            {
                RenderSettings.skybox = skyboxMat;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.13f, 0.22f, 1f);
            RenderSettings.fog = false;

            // Tune main directional starlight
            Light dirLight = Object.FindFirstObjectByType<Light>();
            Vector3 sunDir = new Vector3(0.45f, 0.65f, -0.55f).normalized;
            if (dirLight != null && dirLight.type == LightType.Directional)
            {
                dirLight.transform.rotation = Quaternion.Euler(28f, -38f, 0f);
                dirLight.intensity = 2.2f;
                dirLight.useColorTemperature = true;
                dirLight.colorTemperature = 5800f;
                sunDir = -dirLight.transform.forward;
            }

            UpdateAtmosphereSunDirection(sunDir);
            DynamicGI.UpdateEnvironment();

            // Replace existing SpaceWorld root if already present
            GameObject existing = GameObject.Find("SpaceWorld");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            var worldRoot = new GameObject("SpaceWorld");
            Undo.RegisterCreatedObjectUndo(worldRoot, "Populate Space World");

            // Background Hero Planets (far away so expanded arena stays open)
            PlacePrefab("Planet_GasGiant", worldRoot.transform, new Vector3(-320f, 75f, 480f), Quaternion.Euler(8f, 35f, -14f));
            PlacePrefab("Planet_Terrestrial", worldRoot.transform, new Vector3(290f, -50f, 440f), Quaternion.Euler(-6f, -45f, 10f));
            PlacePrefab("Planet_Volcanic", worldRoot.transform, new Vector3(-170f, -110f, 620f), Quaternion.Euler(12f, 110f, 0f));

            // Midground Sci-Fi Structures
            PlacePrefab("Space_Station_Hub", worldRoot.transform, new Vector3(135f, 24f, 210f), Quaternion.Euler(10f, -28f, -8f));
            PlacePrefab("Space_Gate", worldRoot.transform, new Vector3(-120f, 14f, 185f), Quaternion.Euler(4f, 32f, 0f));

            // Space Dust Parallax Particles
            PlacePrefab("FX_SpaceDust", worldRoot.transform, new Vector3(0f, 0f, 40f), Quaternion.identity);

            // Procedural Asteroid Belt expanded around the wider arena
            var beltObj = new GameObject("AsteroidBelt");
            beltObj.transform.SetParent(worldRoot.transform, false);
            var spawner = beltObj.AddComponent<AsteroidFieldSpawner>();
            var asteroidPrefabs = new List<GameObject>();
            AddIfPresent(asteroidPrefabs, "Asteroid_Rocky");
            AddIfPresent(asteroidPrefabs, "Asteroid_Cratered");
            AddIfPresent(asteroidPrefabs, "Asteroid_Crystal");
            AddIfPresent(asteroidPrefabs, "Space_Debris_Hull");

            if (asteroidPrefabs.Count > 0)
            {
                spawner.Configure(asteroidPrefabs.ToArray(), 85, 95f, 290f, 45f);
                spawner.GenerateField();
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = worldRoot;
            Debug.Log("[SpaceWorldSetup] SpaceWorld berhasil dibangun di scene aktif.");
        }

        private static Material CreateOrUpdateSkyboxMaterial()
        {
            var importer = AssetImporter.GetAtPath(SkyboxTexPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SpaceWorldSetup] Skybox texture tidak ditemukan: {SkyboxTexPath}");
                return null;
            }

            bool dirty = importer.textureType != TextureImporterType.Default
                         || importer.textureShape != TextureImporterShape.Texture2D
                         || importer.wrapMode != TextureWrapMode.Clamp
                         || importer.mipmapEnabled
                         || importer.maxTextureSize < 4096;

            if (dirty)
            {
                importer.textureType = TextureImporterType.Default;
                importer.textureShape = TextureImporterShape.Texture2D;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 4096;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyboxTexPath);
            if (tex == null) return null;

            string matPath = $"{MaterialsFolder}/Mat_SpaceSkybox.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader panoramicShader = Shader.Find("Skybox/Panoramic");
            if (panoramicShader == null) return null;

            if (mat == null)
            {
                mat = new Material(panoramicShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = panoramicShader;
            }

            mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Tint")) mat.SetColor("_Tint", Color.white);
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1.15f);
            if (mat.HasProperty("_Rotation")) mat.SetFloat("_Rotation", 0f);
            if (mat.HasProperty("_Mapping")) mat.SetFloat("_Mapping", 1f);    // Latitude-Longitude Layout
            if (mat.HasProperty("_ImageType")) mat.SetFloat("_ImageType", 0f); // 360 Degrees
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateAtmosphereMaterial(string matName, Color color, float fresnelPower, float intensity)
        {
            string matPath = $"{MaterialsFolder}/{matName}.mat";
            Shader shader = Shader.Find("Grafkom/URP/PlanetAtmosphere");
            if (shader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_AtmosphereColor", color);
            mat.SetFloat("_FresnelPower", fresnelPower);
            mat.SetFloat("_Intensity", intensity);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateWarpPortalMaterial()
        {
            string matPath = $"{MaterialsFolder}/Mat_WarpPortal.mat";
            Shader shader = Shader.Find("Grafkom/URP/WarpPortal");
            if (shader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateDustParticleMaterial()
        {
            var importer = AssetImporter.GetAtPath(DustTexPath) as TextureImporter;
            if (importer != null && (importer.textureType != TextureImporterType.Default || !importer.alphaIsTransparency))
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(DustTexPath);
            string matPath = $"{MaterialsFolder}/Mat_SpaceDust.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }

            if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (tex != null && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);     // Additive
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.85f, 0.92f, 1f, 0.85f));
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildPlanetPrefab(
            string prefabName,
            string glbPath,
            float targetDiameter,
            Material atmosphereMat,
            float atmosphereScale,
            Vector3 spinVelocity,
            string optionalRingGlb)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (modelAsset == null) return null;

            var root = new GameObject(prefabName);
            try
            {
                var body = Object.Instantiate(modelAsset);
                body.name = "Surface";
                body.transform.SetParent(root.transform, false);
                NormalizeChildToSize(body, targetDiameter);

                if (atmosphereMat != null)
                {
                    var atmo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    atmo.name = "Atmosphere";
                    Object.DestroyImmediate(atmo.GetComponent<Collider>());
                    atmo.transform.SetParent(root.transform, false);
                    atmo.transform.localScale = Vector3.one * (targetDiameter * atmosphereScale);
                    var renderer = atmo.GetComponent<Renderer>();
                    renderer.sharedMaterial = atmosphereMat;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }

                if (!string.IsNullOrEmpty(optionalRingGlb))
                {
                    GameObject ringAsset = AssetDatabase.LoadAssetAtPath<GameObject>(optionalRingGlb);
                    if (ringAsset != null)
                    {
                        var ring = Object.Instantiate(ringAsset);
                        ring.name = "PlanetaryRing";
                        ring.transform.SetParent(root.transform, false);
                        // Ring GLB radius is 2.45 vs planet radius 1.0, so scale uniformly with planet radius
                        ring.transform.localScale = Vector3.one * (targetDiameter * 0.5f);
                        ring.transform.localRotation = Quaternion.Euler(16f, 0f, -12f);
                    }
                }

                var rotator = root.AddComponent<SlowRotator>();
                rotator.SetAngularVelocity(spinVelocity);

                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/{prefabName}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildAsteroidPrefab(string prefabName, string glbPath, float targetSize)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (modelAsset == null) return null;

            var root = new GameObject(prefabName);
            try
            {
                var model = Object.Instantiate(modelAsset);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                NormalizeChildToSize(model, targetSize);

                MeshFilter primaryFilter = model.GetComponentInChildren<MeshFilter>();
                if (primaryFilter != null && primaryFilter.sharedMesh != null)
                {
                    var col = root.AddComponent<MeshCollider>();
                    col.sharedMesh = primaryFilter.sharedMesh;
                    col.convex = true;
                }
                else
                {
                    var col = root.AddComponent<SphereCollider>();
                    col.radius = targetSize * 0.45f;
                }

                var rb = root.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.isKinematic = true;

                root.AddComponent<SlowRotator>();

                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/{prefabName}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildSpaceGatePrefab(Material warpMat)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SpaceGateGlb);
            if (modelAsset == null) return null;

            const float gateSize = 26f;
            var root = new GameObject("Space_Gate");
            try
            {
                var model = Object.Instantiate(modelAsset);
                model.name = "GateFrame";
                model.transform.SetParent(root.transform, false);
                NormalizeChildToSize(model, gateSize);

                if (warpMat != null)
                {
                    var portal = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    portal.name = "WarpPortalField";
                    Object.DestroyImmediate(portal.GetComponent<Collider>());
                    portal.transform.SetParent(root.transform, false);
                    portal.transform.localScale = Vector3.one * (gateSize * 0.66f);
                    var r = portal.GetComponent<Renderer>();
                    r.sharedMaterial = warpMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }

                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/Space_Gate.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildSpaceStationPrefab()
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SpaceStationGlb);
            if (modelAsset == null) return null;

            const float stationSize = 24f;
            var root = new GameObject("Space_Station_Hub");
            try
            {
                var model = Object.Instantiate(modelAsset);
                model.name = "StationModel";
                model.transform.SetParent(root.transform, false);
                NormalizeChildToSize(model, stationSize);

                var rotator = root.AddComponent<SlowRotator>();
                rotator.SetAngularVelocity(new Vector3(0f, 3.5f, 0f));

                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/Space_Station_Hub.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildSpaceDustPrefab(Material dustMat)
        {
            var root = new GameObject("FX_SpaceDust");
            try
            {
                var ps = root.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = 10f;
                main.loop = true;
                main.startLifetime = 8f;
                main.startSpeed = 0.8f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.70f, 0.88f, 1.0f, 0.55f),
                    new Color(1.0f, 0.88f, 0.72f, 0.75f)
                );
                main.maxParticles = 350;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.prewarm = true;

                var emission = ps.emission;
                emission.rateOverTime = 42f;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(85f, 45f, 95f);

                var colOverLife = ps.colorOverLifetime;
                colOverLife.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) }
                );
                colOverLife.color = grad;

                var renderer = root.GetComponent<ParticleSystemRenderer>();
                if (dustMat != null)
                {
                    renderer.sharedMaterial = dustMat;
                }
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/FX_SpaceDust.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void NormalizeChildToSize(GameObject target, float targetSize)
        {
            Bounds bounds = CalculateHierarchyBounds(target);
            float maxDim = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            float scale = maxDim > 0.0001f ? targetSize / maxDim : 1f;
            target.transform.localScale = Vector3.one * scale;
            target.transform.localPosition = -bounds.center * scale;
        }

        private static Bounds CalculateHierarchyBounds(GameObject target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length == 0)
            {
                return new Bounds(target.transform.position, Vector3.one);
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            return bounds;
        }

        private static void UpdateAtmosphereSunDirection(Vector3 sunDir)
        {
            string[] names = { "Mat_Atmosphere_GasGiant", "Mat_Atmosphere_Terrestrial", "Mat_Atmosphere_Volcanic" };
            foreach (string n in names)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{n}.mat");
                if (m != null && m.HasProperty("_SunDirection"))
                {
                    m.SetVector("_SunDirection", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
                    EditorUtility.SetDirty(m);
                }
            }
        }

        private static void PlacePrefab(string prefabName, Transform parent, Vector3 pos, Quaternion rot)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{prefabName}.prefab");
            if (prefab == null) return;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.localPosition = pos;
            inst.transform.localRotation = rot;
        }

        private static void AddIfPresent(List<GameObject> list, string prefabName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{prefabName}.prefab");
            if (prefab != null) list.Add(prefab);
        }

        private static void TrackResult(GameObject prefab, List<string> created, List<string> missing)
        {
            if (prefab != null) created.Add(prefab.name);
            else missing.Add("(GLB prefab belum ter-import)");
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;

            string parent = Path.GetDirectoryName(assetFolderPath)?.Replace("\\", "/");
            string folderName = Path.GetFileName(assetFolderPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folderName))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
