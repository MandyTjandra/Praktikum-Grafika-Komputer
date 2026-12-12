using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Grafkom.SpaceShooter.Combat;
using Grafkom.SpaceShooter.Player;
using Grafkom.SpaceShooter.UI;
using Grafkom.SpaceShooter.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Grafkom.SpaceShooter.Editor
{
    /// <summary>
    /// Comprehensive Editor setup separating pure Space Combat (SampleScene)
    /// from the peaceful Orbital Hangar Showcase (OrbitalHangar + OrbitalHangar_Night):
    /// 1. Assets, Colliders, Exploration Path & Clean Hierarchy
    /// 2. URP PBR Texture Maps & 4 Distinct Materials (Metal, Rock, Crystal, Emissive)
    /// 3. Directional + Local Point/Spot Lighting, Mixed/Baked GI, and Day/Night Scenes
    /// 4. Global Volume (Tonemapping, ColorAdjustments, Bloom, Vignette, DoF) + SSAO + Multi-Angle Camera Showcase
    /// 5. Player Hold-C Mouse Look + 3 Interactive Objects with Prompts & Feedback
    /// 6. Inspector-exposed [SerializeField], Material, Lighting & Post-Processing parameters
    /// </summary>
    public static class MilestoneProgressSetup
    {
        private const string PbrTexturesFolder = "Assets/Textures/PBR";
        private const string PbrMaterialsFolder = "Assets/Materials/PBR";
        private const string WorldPrefabsFolder = "Assets/Prefabs/World";
        private const string SettingsFolder = "Assets/Settings";
        private const string ScenesFolder = "Assets/Scenes";

        private const string CombatScenePath = ScenesFolder + "/SampleScene.unity";
        private const string HangarDayScenePath = ScenesFolder + "/OrbitalHangar.unity";
        private const string HangarNightScenePath = ScenesFolder + "/OrbitalHangar_Night.unity";
        private const string LegacyNightScenePath = ScenesFolder + "/SampleScene_NightEclipse.unity";
        private const string MainMenuScenePath = ScenesFolder + "/MainMenu.unity";

        private const string DayVolumeProfilePath = SettingsFolder + "/SampleSceneProfile.asset";
        private const string NightVolumeProfilePath = SettingsFolder + "/NightEclipseProfile.asset";
        private const string LightingSettingsPath = SettingsFolder + "/SpaceLightingSettings.asset";

        [MenuItem("Grafkom/6. Setup Weekly Progress Milestone (All 6 Points)")]
        public static void SetupCompleteMilestone()
        {
            EnsureFolderHierarchy();

            // Open SampleScene first as base scene
            if (SceneManager.GetActiveScene().path != CombatScenePath && File.Exists(CombatScenePath))
            {
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                EditorSceneManager.OpenScene(CombatScenePath, OpenSceneMode.Single);
            }

            // 1 & 2: Generate PBR Textures & Materials
            GenerateAllPbrTextures();
            var materials = CreateOrUpdatePbrMaterials();

            // Ensure World & Ship colliders and prefabs
            AddCollidersToExistingWorldPrefabs();
            GameObject beaconPrefab = BuildNavBeaconPrefab(materials);
            GameObject outpostPrefab = BuildOrbitalOutpostPrefab(materials);
            WirePlayerShipPrefab();

            // 3 & 4: LightingSettings, Volume Profiles & URP Renderer Tuning
            TuneUrpAssets();
            LightingSettings lightingSettings = CreateOrUpdateLightingSettings();
            VolumeProfile dayProfile = ConfigureVolumeProfile(DayVolumeProfilePath, isNight: false);
            VolumeProfile nightProfile = ConfigureVolumeProfile(NightVolumeProfilePath, isNight: true);

            // Restore SampleScene.unity as pure, uninterrupted Space Combat (Hangar placed off to flank)
            RestorePureCombatScene(outpostPrefab, dayProfile, lightingSettings);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), CombatScenePath);

            // Build peaceful OrbitalHangar.unity (Day) & OrbitalHangar_Night.unity (Night)
            BuildHangarScenes(
                outpostPrefab: outpostPrefab,
                beaconPrefab: beaconPrefab,
                dayProfile: dayProfile,
                nightProfile: nightProfile,
                lightingSettings: lightingSettings
            );

            // Wire MainMenu scene button navigation
            WireMainMenuHangarButton();

            // Remove legacy SampleScene_NightEclipse if present from previous run
            if (File.Exists(LegacyNightScenePath))
            {
                AssetDatabase.DeleteAsset(LegacyNightScenePath);
            }

            // Re-open SampleScene as active scene
            EditorSceneManager.OpenScene(CombatScenePath, OpenSceneMode.Single);
            RegisterAllBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Grafkom Weekly Progress Milestone",
                "Setup complete! Combat and Hangar Exploration modes are cleanly separated:\n\n" +
                "1. SampleScene.unity (START): Pure Space Combat with Hangar placed on the flank (-88, -6, 78) and 2 Camera Modes [V] (Third-Person / Crosshair View).\n" +
                "2. OrbitalHangar.unity (HANGAR / EXPLORE): First-Person walking Hangar (Day) with full-scale Starfighter [F], Blast Door [F], Floodlights [F], and Crystal [F].\n" +
                "3. OrbitalHangar_Night.unity: Night Eclipse lighting version of the same Hangar.\n" +
                "4. MainMenu.unity: START, HANGAR / EXPLORE, SETTINGS, and clean Pause Menu.\n\n" +
                "Tip: Open OrbitalHangar.unity and run 'Grafkom/8. Bake Outpost Mixed Lighting' to bake static GI.",
                "OK"
            );
        }

        [MenuItem("Grafkom/9. Open Orbital Hangar (Day)")]
        public static void OpenHangarDay()
        {
            if (File.Exists(HangarDayScenePath))
            {
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                EditorSceneManager.OpenScene(HangarDayScenePath, OpenSceneMode.Single);
            }
        }

        [MenuItem("Grafkom/10. Open Orbital Hangar (Night)")]
        public static void OpenHangarNight()
        {
            if (File.Exists(HangarNightScenePath))
            {
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                EditorSceneManager.OpenScene(HangarNightScenePath, OpenSceneMode.Single);
            }
        }

        [MenuItem("Grafkom/7. Inspect Assets & Scene Diagnostics")]
        public static void RunDiagnostics()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== GRAFKOM ASSET & SCENE DIAGNOSTIC REPORT ===");
            sb.AppendLine($"Active Scene: {SceneManager.GetActiveScene().path}");
            sb.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            string[] glbGuids = AssetDatabase.FindAssets("", new[] { "Assets/Assets" });
            sb.AppendLine("--- 3D MODELS (.glb) ---");
            foreach (string guid in glbGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".glb", StringComparison.OrdinalIgnoreCase)) continue;
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null)
                {
                    sb.AppendLine($"[WARN] {path}: Not imported as GameObject.");
                    continue;
                }

                MeshFilter[] filters = go.GetComponentsInChildren<MeshFilter>(true);
                int totalVerts = 0;
                int totalTris = 0;
                bool hasNormals = true;
                bool hasUV = true;
                Bounds b = new Bounds(Vector3.zero, Vector3.zero);
                bool firstBound = true;

                foreach (MeshFilter mf in filters)
                {
                    Mesh m = mf.sharedMesh;
                    if (m == null) continue;
                    totalVerts += m.vertexCount;
                    totalTris += m.triangles.Length / 3;
                    if (m.normals == null || m.normals.Length == 0) hasNormals = false;
                    if (m.uv == null || m.uv.Length == 0) hasUV = false;
                    if (firstBound)
                    {
                        b = m.bounds;
                        firstBound = false;
                    }
                    else
                    {
                        b.Encapsulate(m.bounds);
                    }
                }

                sb.AppendLine($"{Path.GetFileName(path)} | Meshes: {filters.Length} | Verts: {totalVerts} | Tris: {totalTris} | Normals: {hasNormals} | UV: {hasUV} | LocalBounds: {b.size:F2}");
            }

            sb.AppendLine();
            sb.AppendLine("--- ACTIVE SCENE LIGHTS ---");
            Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light l in lights)
            {
                sb.AppendLine($"{l.gameObject.name} | Type: {l.type} | Mode: {l.lightmapBakeType} | Intensity: {l.intensity} | Range: {l.range} | SpotAngle: {l.spotAngle} | Shadows: {l.shadows}");
            }

            sb.AppendLine();
            sb.AppendLine("--- INTERACTIVE OBJECTS & COLLIDERS ---");
            InteractiveObject[] interactives = UnityEngine.Object.FindObjectsByType<InteractiveObject>(FindObjectsSortMode.None);
            sb.AppendLine($"InteractiveObject count: {interactives.Length}");
            foreach (InteractiveObject io in interactives)
            {
                sb.AppendLine($"- {io.ObjectTitle} ({io.ActionType}) at {io.transform.position}");
            }

            Collider[] cols = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
            sb.AppendLine($"Total Colliders in Scene: {cols.Length}");

            string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Grafkom_DiagnosticReport.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            File.WriteAllText(reportPath, sb.ToString());
            Debug.Log(sb.ToString());
            EditorUtility.DisplayDialog("Diagnostics Complete", $"Laporan tersimpan di:\n{reportPath}\n\nLihat Console untuk detail lengkap.", "OK");
        }

        [MenuItem("Grafkom/8. Bake Outpost Mixed Lighting")]
        public static void BakeMixedLighting()
        {
            LightingSettings ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath);
            if (ls != null)
            {
                Lightmapping.lightingSettings = ls;
            }

            Debug.Log("[MilestoneProgressSetup] Memulai Lightmap Bake untuk bagian statis scene aktif...");
            bool started = Lightmapping.BakeAsync();
            if (!started)
            {
                Lightmapping.Bake();
            }
        }

        private struct PbrMaterialSet
        {
            public Material TitaniumMetal;
            public Material BasaltRock;
            public Material EnergyCrystal;
            public Material BeaconEmissive;
            public Material EnergyBarrier;
        }

        private static void EnsureFolderHierarchy()
        {
            EnsureFolder("Assets/Textures");
            EnsureFolder(PbrTexturesFolder);
            EnsureFolder("Assets/Materials");
            EnsureFolder(PbrMaterialsFolder);
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(WorldPrefabsFolder);
            EnsureFolder(SettingsFolder);
            EnsureFolder(ScenesFolder);
        }

        private static void GenerateAllPbrTextures()
        {
            // 1. Titanium Metal (Albedo, Normal, MetallicSmoothness)
            GenerateTitaniumTextures();

            // 2. Basalt Rock (Albedo, Normal)
            GenerateBasaltTextures();

            // 3. Energy Crystal (Albedo, Normal, Emission)
            GenerateCrystalTextures();

            // 4. Beacon Strip (Albedo, Emission)
            GenerateBeaconTextures();

            AssetDatabase.Refresh();
        }

        private static void GenerateTitaniumTextures()
        {
            const int size = 512;
            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var height = new float[size, size];
            var metallic = new Texture2D(size, size, TextureFormat.RGBA32, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;

                    // Panel grid seams (4x4 panels)
                    float gx = Mathf.Abs(((u * 4f) % 1f) - 0.5f);
                    float gy = Mathf.Abs(((v * 4f) % 1f) - 0.5f);
                    bool isSeam = gx > 0.475f || gy > 0.475f;

                    // Brushed directional grain
                    float brush = Mathf.PerlinNoise(u * 60f, v * 6f) * 0.12f;
                    float panelShade = Mathf.PerlinNoise(Mathf.Floor(u * 4f) * 3.7f, Mathf.Floor(v * 4f) * 5.1f) * 0.14f;

                    // Corner rivets inside each panel
                    float lx = (u * 4f) % 1f;
                    float ly = (v * 4f) % 1f;
                    bool isRivet = (Vector2.Distance(new Vector2(lx, ly), new Vector2(0.12f, 0.12f)) < 0.032f)
                                   || (Vector2.Distance(new Vector2(lx, ly), new Vector2(0.88f, 0.12f)) < 0.032f)
                                   || (Vector2.Distance(new Vector2(lx, ly), new Vector2(0.12f, 0.88f)) < 0.032f)
                                   || (Vector2.Distance(new Vector2(lx, ly), new Vector2(0.88f, 0.88f)) < 0.032f);

                    float baseVal = isSeam ? 0.22f : (0.56f + panelShade + brush + (isRivet ? 0.12f : 0f));
                    albedo.SetPixel(x, y, new Color(baseVal * 0.92f, baseVal * 0.96f, baseVal * 1.03f, 1f));

                    float h = isSeam ? 0.15f : (0.65f + brush * 0.5f + (isRivet ? 0.25f : 0f));
                    height[x, y] = h;

                    float m = isSeam ? 0.35f : 0.92f;
                    float sm = isSeam ? 0.25f : (0.74f + brush * 0.4f);
                    metallic.SetPixel(x, y, new Color(m, m, m, Mathf.Clamp01(sm)));
                }
            }

            albedo.Apply();
            metallic.Apply();
            Texture2D normal = HeightToNormalMap(height, size, 3.2f);

            SaveTexturePng(albedo, $"{PbrTexturesFolder}/Tex_Titanium_Albedo.png", isNormalMap: false, sRGB: true);
            SaveTexturePng(normal, $"{PbrTexturesFolder}/Tex_Titanium_Normal.png", isNormalMap: true, sRGB: false);
            SaveTexturePng(metallic, $"{PbrTexturesFolder}/Tex_Titanium_MetallicSmoothness.png", isNormalMap: false, sRGB: false);

            UnityEngine.Object.DestroyImmediate(albedo);
            UnityEngine.Object.DestroyImmediate(normal);
            UnityEngine.Object.DestroyImmediate(metallic);
        }

        private static void GenerateBasaltTextures()
        {
            const int size = 512;
            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var height = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;

                    float n1 = Mathf.PerlinNoise(u * 5f + 1.3f, v * 5f + 2.7f);
                    float n2 = Mathf.PerlinNoise(u * 14f + 7.1f, v * 14f + 4.9f) * 0.5f;
                    float n3 = Mathf.PerlinNoise(u * 38f + 12.2f, v * 38f + 9.4f) * 0.25f;
                    float crack = Mathf.Abs(Mathf.PerlinNoise(u * 9f + 20f, v * 9f + 20f) - 0.5f);
                    float crackMask = crack < 0.045f ? 0.35f : 1f;

                    float h = ((n1 + n2 + n3) / 1.75f) * crackMask;
                    height[x, y] = h;

                    float shade = Mathf.Lerp(0.14f, 0.42f, h);
                    albedo.SetPixel(x, y, new Color(shade * 1.05f, shade * 0.98f, shade * 0.93f, 1f));
                }
            }

            albedo.Apply();
            Texture2D normal = HeightToNormalMap(height, size, 5.5f);

            SaveTexturePng(albedo, $"{PbrTexturesFolder}/Tex_Basalt_Albedo.png", isNormalMap: false, sRGB: true);
            SaveTexturePng(normal, $"{PbrTexturesFolder}/Tex_Basalt_Normal.png", isNormalMap: true, sRGB: false);

            UnityEngine.Object.DestroyImmediate(albedo);
            UnityEngine.Object.DestroyImmediate(normal);
        }

        private static void GenerateCrystalTextures()
        {
            const int size = 512;
            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var emission = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var height = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;

                    float facet1 = Mathf.Abs(Mathf.Sin((u * 6f + v * 4f) * Mathf.PI));
                    float facet2 = Mathf.PerlinNoise(u * 12f + 5f, v * 12f + 3f);
                    float vein = Mathf.Pow(1f - Mathf.Clamp01(Mathf.Abs(Mathf.PerlinNoise(u * 8f, v * 8f) - 0.5f) * 5f), 2.2f);

                    float h = Mathf.Clamp01(facet1 * 0.55f + facet2 * 0.45f);
                    height[x, y] = h;

                    Color baseCol = Color.Lerp(new Color(0.08f, 0.35f, 0.48f, 1f), new Color(0.28f, 0.85f, 0.96f, 1f), h * 0.7f + vein * 0.3f);
                    albedo.SetPixel(x, y, baseCol);

                    float glow = Mathf.Clamp01(vein * 0.9f + 0.12f);
                    emission.SetPixel(x, y, new Color(glow, glow, glow, 1f));
                }
            }

            albedo.Apply();
            emission.Apply();
            Texture2D normal = HeightToNormalMap(height, size, 4.0f);

            SaveTexturePng(albedo, $"{PbrTexturesFolder}/Tex_Crystal_Albedo.png", isNormalMap: false, sRGB: true);
            SaveTexturePng(normal, $"{PbrTexturesFolder}/Tex_Crystal_Normal.png", isNormalMap: true, sRGB: false);
            SaveTexturePng(emission, $"{PbrTexturesFolder}/Tex_Crystal_Emission.png", isNormalMap: false, sRGB: true);

            UnityEngine.Object.DestroyImmediate(albedo);
            UnityEngine.Object.DestroyImmediate(normal);
            UnityEngine.Object.DestroyImmediate(emission);
        }

        private static void GenerateBeaconTextures()
        {
            const int size = 256;
            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var emission = new Texture2D(size, size, TextureFormat.RGBA32, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;

                    bool centerBand = v > 0.34f && v < 0.66f;
                    bool stripe = ((u * 8f + v * 4f) % 1f) < 0.5f;

                    Color baseCol = centerBand
                        ? new Color(0.85f, 0.96f, 1f, 1f)
                        : (stripe ? new Color(0.18f, 0.22f, 0.28f, 1f) : new Color(0.10f, 0.12f, 0.16f, 1f));
                    albedo.SetPixel(x, y, baseCol);

                    float glow = centerBand ? 1f : 0f;
                    emission.SetPixel(x, y, new Color(glow, glow, glow, 1f));
                }
            }

            albedo.Apply();
            emission.Apply();

            SaveTexturePng(albedo, $"{PbrTexturesFolder}/Tex_Beacon_Albedo.png", isNormalMap: false, sRGB: true);
            SaveTexturePng(emission, $"{PbrTexturesFolder}/Tex_Beacon_Emission.png", isNormalMap: false, sRGB: true);

            UnityEngine.Object.DestroyImmediate(albedo);
            UnityEngine.Object.DestroyImmediate(emission);
        }

        private static Texture2D HeightToNormalMap(float[,] height, int size, float strength)
        {
            var normal = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;

                    float dx = (height[xp, y] - height[xm, y]) * strength;
                    float dy = (height[x, yp] - height[x, ym]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    normal.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }
            normal.Apply();
            return normal;
        }

        private static void SaveTexturePng(Texture2D tex, string assetPath, bool isNormalMap, bool sRGB)
        {
            byte[] png = tex.EncodeToPNG();
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllBytes(fullPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = sRGB;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }
        }

        private static PbrMaterialSet CreateOrUpdatePbrMaterials()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            var set = new PbrMaterialSet();

            // 1. Titanium Metal
            Material metal = LoadOrCreateMat($"{PbrMaterialsFolder}/Mat_PBR_TitaniumMetal.mat", litShader);
            metal.SetColor("_BaseColor", new Color(0.76f, 0.80f, 0.86f, 1f));
            metal.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesFolder}/Tex_Titanium_Albedo.png"));
            metal.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesFolder}/Tex_Titanium_Normal.png"));
            metal.SetFloat("_BumpScale", 0.9f);
            metal.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesFolder}/Tex_Titanium_MetallicSmoothness.png"));
            metal.SetFloat("_Metallic", 0.88f);
            metal.SetFloat("_Smoothness", 0.72f);
            metal.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
            metal.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
            metal.SetTextureScale("_MetallicGlossMap", new Vector2(2f, 2f));
            metal.EnableKeyword("_NORMALMAP");
            metal.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(metal);
            set.TitaniumMetal = metal;

            // 2. Basalt Rock
            Material rock = LoadOrCreateMat($"{PbrMaterialsFolder}/Mat_PBR_BasaltRock.mat", litShader);
            rock.SetColor("_BaseColor", new Color(0.68f, 0.65f, 0.62f, 1f));
            rock.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesFolder}/Tex_Basalt_Albedo.png"));
            rock.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesFolder}/Tex_Basalt_Normal.png"));
            rock.SetFloat("_BumpScale", 1.45f);
            rock.SetFloat("_Metallic", 0.04f);
            rock.SetFloat("_Smoothness", 0.18f);
            rock.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
            rock.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
            rock.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(rock);
            set.BasaltRock = rock;

            // 3. Energy Crystal (High smoothness + Normal + Emissive Veins)
            Material crystal = LoadOrCreateMat($"{PbrMaterialsFolder}/Mat_PBR_EnergyCrystal.mat", litShader);
            crystal.SetColor("_BaseColor", new Color(0.16f, 0.68f, 0.82f, 1f));
            crystal.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesFolder}/Tex_Crystal_Albedo.png"));
            crystal.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesFolder}/Tex_Crystal_Normal.png"));
            crystal.SetFloat("_BumpScale", 0.95f);
            crystal.SetFloat("_Metallic", 0.22f);
            crystal.SetFloat("_Smoothness", 0.88f);
            crystal.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesFolder}/Tex_Crystal_Emission.png"));
            crystal.SetColor("_EmissionColor", new Color(0.25f, 1.85f, 2.55f, 1f));
            crystal.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            crystal.EnableKeyword("_NORMALMAP");
            crystal.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(crystal);
            set.EnergyCrystal = crystal;

            // 4. Beacon Emissive Trim
            Material beacon = LoadOrCreateMat($"{PbrMaterialsFolder}/Mat_PBR_BeaconEmissive.mat", litShader);
            beacon.SetColor("_BaseColor", new Color(0.85f, 0.92f, 1f, 1f));
            beacon.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesFolder}/Tex_Beacon_Albedo.png"));
            beacon.SetFloat("_Metallic", 0.45f);
            beacon.SetFloat("_Smoothness", 0.62f);
            beacon.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesFolder}/Tex_Beacon_Emission.png"));
            beacon.SetColor("_EmissionColor", new Color(0.35f, 1.95f, 2.85f, 1f));
            beacon.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            beacon.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(beacon);
            set.BeaconEmissive = beacon;

            // 5. Transparent Hangar Forcefield
            Material barrier = LoadOrCreateMat($"{PbrMaterialsFolder}/Mat_PBR_HangarBarrier.mat", litShader);
            barrier.SetFloat("_Surface", 1f); // Transparent
            barrier.SetFloat("_Blend", 0f);
            barrier.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            barrier.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            barrier.SetInt("_ZWrite", 0);
            barrier.renderQueue = (int)RenderQueue.Transparent;
            barrier.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            barrier.SetColor("_BaseColor", new Color(0.15f, 0.78f, 1f, 0.26f));
            barrier.SetFloat("_Smoothness", 0.9f);
            barrier.SetColor("_EmissionColor", new Color(0.15f, 1.1f, 1.8f, 1f));
            barrier.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(barrier);
            set.EnergyBarrier = barrier;

            return set;
        }

        private static Material LoadOrCreateMat(string matPath, Shader shader)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }
            return mat;
        }

        private static void AddCollidersToExistingWorldPrefabs()
        {
            // Ensure Space_Station_Hub has colliders
            string stationPath = $"{WorldPrefabsFolder}/Space_Station_Hub.prefab";
            if (File.Exists(stationPath))
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(stationPath);
                try
                {
                    if (contents.GetComponentInChildren<Collider>() == null)
                    {
                        var col = contents.AddComponent<SphereCollider>();
                        col.radius = 10.5f;
                    }
                    PrefabUtility.SaveAsPrefabAsset(contents, stationPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
            }

            // Ensure Space_Gate ring frame has colliders on left/right/top pylons so ship cannot clip the metal frame
            string gatePath = $"{WorldPrefabsFolder}/Space_Gate.prefab";
            if (File.Exists(gatePath))
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(gatePath);
                try
                {
                    if (contents.transform.Find("GateColliders") == null)
                    {
                        var colGroup = new GameObject("GateColliders");
                        colGroup.transform.SetParent(contents.transform, false);
                        CreateBoxObstacle(colGroup.transform, "Col_Left", new Vector3(-11f, 0f, 0f), new Vector3(3.5f, 22f, 5f));
                        CreateBoxObstacle(colGroup.transform, "Col_Right", new Vector3(11f, 0f, 0f), new Vector3(3.5f, 22f, 5f));
                        CreateBoxObstacle(colGroup.transform, "Col_Top", new Vector3(0f, 11f, 0f), new Vector3(22f, 3.5f, 5f));
                        CreateBoxObstacle(colGroup.transform, "Col_Bottom", new Vector3(0f, -11f, 0f), new Vector3(22f, 3.5f, 5f));
                    }
                    PrefabUtility.SaveAsPrefabAsset(contents, gatePath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
            }
        }

        private static void CreateBoxObstacle(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private static GameObject BuildNavBeaconPrefab(PbrMaterialSet mats)
        {
            var root = new GameObject("Nav_Beacon");
            try
            {
                var baseBody = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                baseBody.name = "Beacon_Body";
                baseBody.transform.SetParent(root.transform, false);
                baseBody.transform.localScale = new Vector3(1.6f, 2.4f, 1.6f);
                baseBody.GetComponent<Renderer>().sharedMaterial = mats.TitaniumMetal;
                MarkStaticForGI(baseBody);

                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "Beacon_EmissiveCore";
                ring.transform.SetParent(root.transform, false);
                ring.transform.localPosition = new Vector3(0f, 2.7f, 0f);
                ring.transform.localScale = new Vector3(1.9f, 0.65f, 1.9f);
                ring.GetComponent<Renderer>().sharedMaterial = mats.BeaconEmissive;

                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cap.name = "Beacon_RockAnchor";
                cap.transform.SetParent(root.transform, false);
                cap.transform.localPosition = new Vector3(0f, -2.5f, 0f);
                cap.transform.localScale = new Vector3(2.8f, 1.1f, 2.8f);
                cap.GetComponent<Renderer>().sharedMaterial = mats.BasaltRock;
                MarkStaticForGI(cap);

                var pointLightObj = new GameObject("Beacon_PointLight");
                pointLightObj.transform.SetParent(root.transform, false);
                pointLightObj.transform.localPosition = new Vector3(0f, 3.3f, 0f);
                var pl = pointLightObj.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.color = new Color(0.32f, 0.85f, 1f, 1f);
                pl.intensity = 18f;
                pl.range = 32f;
                pl.lightmapBakeType = LightmapBakeType.Realtime;

                return PrefabUtility.SaveAsPrefabAsset(root, $"{WorldPrefabsFolder}/Nav_Beacon.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildOrbitalOutpostPrefab(PbrMaterialSet mats)
        {
            var root = new GameObject("Orbital_Outpost_Dock");
            try
            {
                // 1. Static Basalt Rock Foundation (Asteroid Anchor with Colliders & GI)
                var rockBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rockBase.name = "Foundation_BasaltRock";
                rockBase.transform.SetParent(root.transform, false);
                rockBase.transform.localPosition = new Vector3(0f, -3.5f, 0f);
                rockBase.transform.localScale = new Vector3(46f, 4f, 38f);
                rockBase.GetComponent<Renderer>().sharedMaterial = mats.BasaltRock;
                MarkStaticForGI(rockBase);

                // 2. Static Titanium Landing Deck (Walkable Floor with BoxCollider, top at y = -0.4)
                var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
                deck.name = "LandingDeck_TitaniumFloor";
                deck.transform.SetParent(root.transform, false);
                deck.transform.localPosition = new Vector3(0f, -1f, 0f);
                deck.transform.localScale = new Vector3(42f, 1.2f, 34f);
                deck.GetComponent<Renderer>().sharedMaterial = mats.TitaniumMetal;
                MarkStaticForGI(deck);

                // 3. Structural Titanium Hangar Walls, Roof & Back Bulkhead (Colliders + GI)
                CreateStructuralPart(root.transform, "Wall_Left", new Vector3(-20f, 5.5f, 0f), new Vector3(2f, 12f, 32f), mats.TitaniumMetal, true);
                CreateStructuralPart(root.transform, "Wall_Right", new Vector3(20f, 5.5f, 0f), new Vector3(2f, 12f, 32f), mats.TitaniumMetal, true);
                CreateStructuralPart(root.transform, "Wall_Back", new Vector3(0f, 5.5f, 16f), new Vector3(42f, 12f, 1.5f), mats.TitaniumMetal, true);
                CreateStructuralPart(root.transform, "Roof_Bridge", new Vector3(0f, 11.8f, 0f), new Vector3(42f, 1.6f, 32f), mats.TitaniumMetal, true);
                CreateStructuralPart(root.transform, "GateFrame_Left", new Vector3(-13.5f, 5.5f, -14.5f), new Vector3(11f, 11f, 1.6f), mats.TitaniumMetal, true);
                CreateStructuralPart(root.transform, "GateFrame_Right", new Vector3(13.5f, 5.5f, -14.5f), new Vector3(11f, 11f, 1.6f), mats.TitaniumMetal, true);
                // Low safety curb at front observation edge so walking pilot doesn't fall off when door opens
                CreateStructuralPart(root.transform, "Front_SafetyCurb", new Vector3(0f, -0.05f, -15.6f), new Vector3(16f, 0.8f, 0.6f), mats.BeaconEmissive, false);

                // 4. Floodlight Control Console (inside Hangar) + Pylon Spot Lights (Interactive #1)
                var lightsCtrlObj = new GameObject("Interactive_FloodlightArray");
                lightsCtrlObj.transform.SetParent(root.transform, false);
                lightsCtrlObj.transform.localPosition = new Vector3(-14.5f, 0.4f, -7.0f);

                CreateStructuralPart(lightsCtrlObj.transform, "Floodlight_ConsoleBase", new Vector3(0f, 0.2f, 0f), new Vector3(1.2f, 1.6f, 1.0f), mats.TitaniumMetal, false);
                var consoleScreen = CreateStructuralPart(lightsCtrlObj.transform, "Floodlight_ConsoleScreen", new Vector3(0.3f, 0.9f, 0f), new Vector3(0.8f, 0.45f, 0.7f), mats.BeaconEmissive, false);

                var lightPylonL = CreateStructuralPart(lightsCtrlObj.transform, "Pylon_Left", new Vector3(-2.5f, 4.5f, -8.5f), new Vector3(1.2f, 9f, 1.2f), mats.TitaniumMetal, false);
                var lightPylonR = CreateStructuralPart(lightsCtrlObj.transform, "Pylon_Right", new Vector3(31.5f, 4.5f, -8.5f), new Vector3(1.2f, 9f, 1.2f), mats.TitaniumMetal, false);

                var lampL = CreateStructuralPart(lightPylonL.transform, "LampHead_Left", new Vector3(0f, 0.56f, 0f), new Vector3(1.3f, 0.25f, 1.3f), mats.BeaconEmissive, false);
                var lampR = CreateStructuralPart(lightPylonR.transform, "LampHead_Right", new Vector3(0f, 0.56f, 0f), new Vector3(1.3f, 0.25f, 1.3f), mats.BeaconEmissive, false);

                Light spotL = CreateSpotLight(lightsCtrlObj.transform, "Outpost_SpotLight_Left", new Vector3(-1.5f, 7.5f, -6.5f), Quaternion.Euler(28f, 24f, 0f), new Color(1f, 0.88f, 0.70f), 50f, 75f, 60f);
                Light spotR = CreateSpotLight(lightsCtrlObj.transform, "Outpost_SpotLight_Right", new Vector3(30.5f, 7.5f, -6.5f), Quaternion.Euler(28f, -24f, 0f), new Color(0.55f, 0.90f, 1f), 50f, 75f, 60f);

                var lightsInteract = lightsCtrlObj.AddComponent<InteractiveObject>();
                lightsInteract.ConfigureLightToggle(
                    "Outpost Floodlights",
                    "Toggle",
                    new[] { spotL, spotR },
                    new[] { lampL.GetComponent<Renderer>(), lampR.GetComponent<Renderer>(), consoleScreen.GetComponent<Renderer>() },
                    new Color(0.35f, 1.95f, 2.85f, 1f)
                );

                // 5. Hangar Blast Door & Eye-Level Door Console (Interactive #2: Open/Close Door)
                var doorRoot = new GameObject("Interactive_HangarBlastDoor");
                doorRoot.transform.SetParent(root.transform, false);
                doorRoot.transform.localPosition = new Vector3(-6.2f, 0.4f, -12.0f);

                CreateStructuralPart(doorRoot.transform, "Door_ConsoleBase", new Vector3(0f, 0.2f, 0f), new Vector3(1.1f, 1.5f, 0.9f), mats.TitaniumMetal, false);
                CreateStructuralPart(doorRoot.transform, "Door_ConsolePanel", new Vector3(0f, 0.9f, -0.15f), new Vector3(0.8f, 0.4f, 0.6f), mats.BeaconEmissive, false);

                var doorLeft = CreateStructuralPart(doorRoot.transform, "BlastDoor_Left", new Vector3(2.2f, 4.6f, -2.5f), new Vector3(8f, 10f, 0.9f), mats.TitaniumMetal, false);
                var doorRight = CreateStructuralPart(doorRoot.transform, "BlastDoor_Right", new Vector3(10.2f, 4.6f, -2.5f), new Vector3(8f, 10f, 0.9f), mats.TitaniumMetal, false);

                var barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
                barrier.name = "Hangar_EnergyBarrier";
                UnityEngine.Object.DestroyImmediate(barrier.GetComponent<Collider>());
                barrier.transform.SetParent(doorRoot.transform, false);
                barrier.transform.localPosition = new Vector3(6.2f, 4.6f, -1.8f);
                barrier.transform.localScale = new Vector3(16f, 10f, 0.15f);
                barrier.GetComponent<Renderer>().sharedMaterial = mats.EnergyBarrier;

                var gatePointObj = new GameObject("Hangar_DoorPointLight");
                gatePointObj.transform.SetParent(doorRoot.transform, false);
                gatePointObj.transform.localPosition = new Vector3(6.2f, 4.5f, -4.5f);
                var doorPointLight = gatePointObj.AddComponent<Light>();
                doorPointLight.type = LightType.Point;
                doorPointLight.color = new Color(0.3f, 0.95f, 1f);
                doorPointLight.intensity = 22f;
                doorPointLight.range = 32f;
                doorPointLight.enabled = false;

                var doorInteract = doorRoot.AddComponent<InteractiveObject>();
                doorInteract.ConfigureDoorToggle(
                    "Hangar Blast Door",
                    doorLeft.transform,
                    doorRight.transform,
                    barrier,
                    new[] { doorPointLight }
                );

                // 6. Energy Crystal Resonator & Containment Pedestal (Interactive #3: Inspect + Cycle Color)
                var crystalRoot = new GameObject("Interactive_CrystalResonator");
                crystalRoot.transform.SetParent(root.transform, false);
                crystalRoot.transform.localPosition = new Vector3(-4.5f, 0.4f, 3.0f);

                CreateStructuralPart(crystalRoot.transform, "Crystal_RockPedestal", new Vector3(0f, -0.1f, 0f), new Vector3(4.2f, 1.4f, 4.2f), mats.BasaltRock, true);

                var crystalMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crystalMesh.name = "Crystal_Core";
                crystalMesh.transform.SetParent(crystalRoot.transform, false);
                crystalMesh.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                crystalMesh.transform.localRotation = Quaternion.Euler(32f, 45f, 24f);
                crystalMesh.transform.localScale = new Vector3(2.1f, 3.3f, 2.1f);
                crystalMesh.GetComponent<Renderer>().sharedMaterial = mats.EnergyCrystal;
                crystalMesh.AddComponent<SlowRotator>().SetAngularVelocity(new Vector3(0f, 22f, 0f));

                var crystalLightObj = new GameObject("Crystal_PointLight");
                crystalLightObj.transform.SetParent(crystalRoot.transform, false);
                crystalLightObj.transform.localPosition = new Vector3(0f, 2.8f, 0f);
                var crystalLight = crystalLightObj.AddComponent<Light>();
                crystalLight.type = LightType.Point;
                crystalLight.color = new Color(0.22f, 0.88f, 1f);
                crystalLight.intensity = 24f;
                crystalLight.range = 36f;

                var crystalInteract = crystalRoot.AddComponent<InteractiveObject>();
                crystalInteract.ConfigureColorAndInfo(
                    "Aether Energy Crystal",
                    "Primary Aether energy source discovered in Sector 09. This hangar stabilizes the crystal while our squadron defends it from enemy forces. Press [F] to cycle material & light resonance.",
                    new[] { crystalMesh.GetComponent<Renderer>() },
                    new[] { crystalLight }
                );

                return PrefabUtility.SaveAsPrefabAsset(root, $"{WorldPrefabsFolder}/Orbital_Outpost_Dock.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateStructuralPart(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool isStatic)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (isStatic) MarkStaticForGI(go);
            return go;
        }

        private static Light CreateSpotLight(Transform parent, string name, Vector3 pos, Quaternion rot, Color color, float intensity, float range, float spotAngle)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localRotation = rot;
            var l = obj.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = spotAngle;
            l.innerSpotAngle = spotAngle * 0.65f;
            l.shadows = LightShadows.Soft;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            return l;
        }

        private static void MarkStaticForGI(GameObject go)
        {
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
        }

        private static void WirePlayerShipPrefab()
        {
            const string cockpitPrefabPath = "Assets/Prefabs/Cockpit_Interior.prefab";
            if (File.Exists(cockpitPrefabPath))
            {
                AssetDatabase.DeleteAsset(cockpitPrefabPath);
            }

            const string playerPrefabPath = "Assets/Prefabs/PlayerShip.prefab";
            if (!File.Exists(playerPrefabPath)) return;

            GameObject contents = PrefabUtility.LoadPrefabContents(playerPrefabPath);
            try
            {
                StripComponent<PlayerInteractor>(contents);

                Transform existingCockpit = contents.transform.Find("Cockpit_Interior");
                if (existingCockpit != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingCockpit.gameObject);
                }

                PrefabUtility.SaveAsPrefabAsset(contents, playerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void TuneUrpAssets()
        {
            var pcRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"{SettingsFolder}/PC_RPAsset.asset");
            if (pcRp != null)
            {
                var so = new SerializedObject(pcRp);
                SerializedProperty shadowDist = so.FindProperty("m_ShadowDistance");
                if (shadowDist != null && shadowDist.floatValue < 120f)
                {
                    shadowDist.floatValue = 120f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(pcRp);
                }
            }
        }

        private static LightingSettings CreateOrUpdateLightingSettings()
        {
            LightingSettings ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath);
            if (ls == null)
            {
                ls = new LightingSettings();
                AssetDatabase.CreateAsset(ls, LightingSettingsPath);
            }

            ls.bakedGI = true;
            ls.realtimeGI = false;
            ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
            ls.lightmapResolution = 20f;
            ls.lightmapMaxSize = 1024;
            ls.ao = true;
            EditorUtility.SetDirty(ls);
            return ls;
        }

        private static VolumeProfile ConfigureVolumeProfile(string profilePath, bool isNight)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            // Remove any broken null component entries before configuring
            profile.components.RemoveAll(c => c == null);

            // Tonemapping
            Tonemapping tonemap = GetOrAddVolumeComponent<Tonemapping>(profile, true);
            tonemap.active = true;
            tonemap.mode.Override(TonemappingMode.ACES);

            // Color Adjustments
            ColorAdjustments colorAdj = GetOrAddVolumeComponent<ColorAdjustments>(profile, true);
            colorAdj.active = true;
            colorAdj.postExposure.Override(isNight ? 0.24f : 0.34f);
            colorAdj.contrast.Override(isNight ? 15f : 10f);
            colorAdj.saturation.Override(isNight ? 14f : 10f);
            colorAdj.colorFilter.Override(isNight ? new Color(0.90f, 0.94f, 1.04f, 1f) : Color.white);

            // Bloom (balanced so detail remains readable)
            Bloom bloom = GetOrAddVolumeComponent<Bloom>(profile, true);
            bloom.active = true;
            bloom.threshold.Override(isNight ? 0.95f : 1.05f);
            bloom.intensity.Override(isNight ? 0.40f : 0.28f);
            bloom.scatter.Override(isNight ? 0.56f : 0.50f);
            bloom.highQualityFiltering.Override(true);

            // Vignette
            Vignette vignette = GetOrAddVolumeComponent<Vignette>(profile, true);
            vignette.active = true;
            vignette.intensity.Override(isNight ? 0.26f : 0.18f);

            // Depth of Field (enabled cleanly on Close-Up Showcase camera via CameraShowcaseController)
            DepthOfField dof = GetOrAddVolumeComponent<DepthOfField>(profile, false);
            dof.active = false;
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(18f);
            dof.gaussianEnd.Override(75f);
            dof.gaussianMaxRadius.Override(0.45f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T GetOrAddVolumeComponent<T>(VolumeProfile profile, bool overrides) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing) && existing != null) return existing;
            T added = profile.Add<T>(overrides);
            if (!EditorUtility.IsPersistent(added) && EditorUtility.IsPersistent(profile))
            {
                AssetDatabase.AddObjectToAsset(added, profile);
            }
            return added;
        }

        private static void RestorePureCombatScene(GameObject outpostPrefab, VolumeProfile dayProfile, LightingSettings lightingSettings)
        {
            Lightmapping.lightingSettings = lightingSettings;

            Material skyboxMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/World/Mat_SpaceSkybox.mat");
            if (skyboxMat != null)
            {
                RenderSettings.skybox = skyboxMat;
                if (skyboxMat.HasProperty("_Exposure")) skyboxMat.SetFloat("_Exposure", 1.15f);
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.13f, 0.22f, 1f);
            RenderSettings.fog = false;

            Light dirLight = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (dirLight != null && dirLight.type == LightType.Directional)
            {
                dirLight.lightmapBakeType = LightmapBakeType.Realtime;
                dirLight.shadows = LightShadows.Soft;
                dirLight.transform.rotation = Quaternion.Euler(28f, -38f, 0f);
                dirLight.useColorTemperature = true;
                dirLight.colorTemperature = 5800f;
                dirLight.color = Color.white;
                dirLight.intensity = 2.2f;
            }

            Volume vol = UnityEngine.Object.FindFirstObjectByType<Volume>();
            if (vol != null)
            {
                vol.isGlobal = true;
                vol.sharedProfile = dayProfile;
                vol.profile = dayProfile;
            }

            // Remove clutter from front of spawn; place Hangar safely on the left flank to defend
            DestroyIfExists("Outpost_Sector");
            DestroyIfExists("Navigation_Path");
            DestroyIfExists("Outpost_Lighting_Extras");
            DestroyIfExists("03_Camera_Showcase_Spots");
            DestroyIfExists("FirstPersonPlayer");

            GameObject spaceWorld = GameObject.Find("SpaceWorld");
            Transform envParent = spaceWorld != null ? spaceWorld.transform : null;
            if (outpostPrefab != null)
            {
                GameObject hangar = (GameObject)PrefabUtility.InstantiatePrefab(outpostPrefab, envParent);
                hangar.name = "Outpost_Sector";
                // Placed off the center +Z flight lane so player ship spawn is 100% unobstructed
                hangar.transform.position = new Vector3(-88f, -6f, 78f);
                hangar.transform.rotation = Quaternion.Euler(0f, 95f, 0f);
            }

            GameObject previewBullets = GameObject.Find("CombatPreview_Bullets");
            if (previewBullets != null) previewBullets.SetActive(false);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                var camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
                if (camData != null) camData.renderPostProcessing = true;

                // Remove Hangar showcase camera from Combat plane scene
                StripComponent<CameraShowcaseController>(mainCam.gameObject);
            }

            OrganizeHierarchyGroups(dirLight, vol, null);
            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        private static void BuildHangarScenes(
            GameObject outpostPrefab,
            GameObject beaconPrefab,
            VolumeProfile dayProfile,
            VolumeProfile nightProfile,
            LightingSettings lightingSettings)
        {
            // Create Day Hangar Scene from Combat Scene base
            AssetDatabase.CopyAsset(CombatScenePath, HangarDayScenePath);
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(HangarDayScenePath, OpenSceneMode.Single);
            ConfigureHangarScene(
                isNight: false,
                outpostPrefab: outpostPrefab,
                beaconPrefab: beaconPrefab,
                volumeProfile: dayProfile,
                lightingSettings: lightingSettings
            );
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), HangarDayScenePath);

            // Create Night Eclipse Hangar Scene from Day Hangar Scene
            AssetDatabase.CopyAsset(HangarDayScenePath, HangarNightScenePath);
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(HangarNightScenePath, OpenSceneMode.Single);
            ConfigureHangarScene(
                isNight: true,
                outpostPrefab: outpostPrefab,
                beaconPrefab: beaconPrefab,
                volumeProfile: nightProfile,
                lightingSettings: lightingSettings
            );
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), HangarNightScenePath);
        }

        private static void ConfigureHangarScene(
            bool isNight,
            GameObject outpostPrefab,
            GameObject beaconPrefab,
            VolumeProfile volumeProfile,
            LightingSettings lightingSettings)
        {
            Lightmapping.lightingSettings = lightingSettings;

            Material skyboxMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/World/Mat_SpaceSkybox.mat");
            if (skyboxMat != null)
            {
                RenderSettings.skybox = skyboxMat;
                if (skyboxMat.HasProperty("_Exposure"))
                {
                    skyboxMat.SetFloat("_Exposure", isNight ? 0.52f : 1.15f);
                }
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = isNight ? new Color(0.18f, 0.22f, 0.34f, 1f) : new Color(0.36f, 0.42f, 0.52f, 1f);
            RenderSettings.fog = isNight;
            if (isNight)
            {
                RenderSettings.fogColor = new Color(0.03f, 0.035f, 0.08f, 1f);
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0.0012f;
            }

            // Directional Light (Mixed mode so static Hangar gets baked bounce + crisp real-time shadows)
            Light dirLight = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (dirLight != null && dirLight.type == LightType.Directional)
            {
                dirLight.lightmapBakeType = LightmapBakeType.Mixed;
                dirLight.shadows = LightShadows.Soft;
                if (isNight)
                {
                    dirLight.transform.rotation = Quaternion.Euler(22f, 138f, 0f);
                    dirLight.useColorTemperature = true;
                    dirLight.colorTemperature = 8200f;
                    dirLight.color = new Color(0.58f, 0.72f, 1f, 1f);
                    dirLight.intensity = 0.55f;
                }
                else
                {
                    dirLight.transform.rotation = Quaternion.Euler(28f, -38f, 0f);
                    dirLight.useColorTemperature = true;
                    dirLight.colorTemperature = 5800f;
                    dirLight.color = Color.white;
                    dirLight.intensity = 2.2f;
                }
            }

            Volume vol = UnityEngine.Object.FindFirstObjectByType<Volume>();
            if (vol != null)
            {
                vol.isGlobal = true;
                vol.sharedProfile = volumeProfile;
                vol.profile = volumeProfile;
            }

            // Strip combat-only spawner & arena death boundary so exploration is peaceful
            GameObject managers = GameObject.Find("GameManagers");
            if (managers != null)
            {
                EnemySpawner spawner = managers.GetComponent<EnemySpawner>();
                if (spawner != null) UnityEngine.Object.DestroyImmediate(spawner);

                ArenaBoundary boundary = managers.GetComponent<ArenaBoundary>();
                if (boundary != null) UnityEngine.Object.DestroyImmediate(boundary);
            }

            GameObject spaceWorld = GameObject.Find("SpaceWorld");
            Transform envParent = spaceWorld != null ? spaceWorld.transform : null;

            // Preserve Main Camera before recreating FirstPersonPlayer so Night Hangar never loses its camera
            Camera existingMainCam = Camera.main;
            if (existingMainCam != null)
            {
                existingMainCam.transform.SetParent(null, true);
            }

            DestroyIfExists("Outpost_Sector");
            DestroyIfExists("Navigation_Path");
            DestroyIfExists("03_Camera_Showcase_Spots");
            DestroyIfExists("Outpost_Lighting_Extras");
            DestroyIfExists("FirstPersonPlayer");

            // Place Orbital_Outpost_Dock (Hangar) at (0, -6, 44)
            Vector3 hangarPos = new Vector3(0f, -6f, 44f);
            if (outpostPrefab != null)
            {
                GameObject outpost = (GameObject)PrefabUtility.InstantiatePrefab(outpostPrefab, envParent);
                outpost.name = "Outpost_Sector";
                outpost.transform.position = hangarPos;
                outpost.transform.rotation = Quaternion.identity;

                if (isNight)
                {
                    foreach (Light l in outpost.GetComponentsInChildren<Light>(true))
                    {
                        l.intensity *= 1.5f;
                    }
                }
            }

            // Park PlayerShip statically at realistic full-fighter scale (~13m) on the right landing pad
            GameObject playerShip = GameObject.Find("PlayerShip");
            if (playerShip != null)
            {
                playerShip.name = "Parked_PlayerShip";
                playerShip.transform.localScale = Vector3.one * 2.15f;
                playerShip.transform.rotation = Quaternion.Euler(0f, -155f, 0f);
                playerShip.transform.position = hangarPos + new Vector3(9.5f, 0f, -1.0f);

                StripComponent<PlayerFlightController>(playerShip);
                StripComponent<PlayerWeaponController>(playerShip);
                StripComponent<PlayerThrusterVFX>(playerShip);
                StripComponent<CombatHUD>(playerShip);
                StripComponent<HealthTarget>(playerShip);
                StripComponent<PlayerInteractor>(playerShip);

                Transform parkedCockpit = playerShip.transform.Find("Cockpit_Interior");
                if (parkedCockpit != null) parkedCockpit.gameObject.SetActive(false);

                // Snap bottom of scaled fighter flush onto LandingDeck_TitaniumFloor (top at hangarPos.y - 0.4f)
                Renderer[] shipRenderers = playerShip.GetComponentsInChildren<Renderer>(false);
                if (shipRenderers.Length > 0)
                {
                    Bounds shipBounds = shipRenderers[0].bounds;
                    for (int i = 1; i < shipRenderers.Length; i++) shipBounds.Encapsulate(shipRenderers[i].bounds);
                    float deckTopY = hangarPos.y - 0.4f;
                    float yAdjust = deckTopY - shipBounds.min.y;
                    playerShip.transform.position += new Vector3(0f, yAdjust, 0f);
                }

                Rigidbody shipRb = playerShip.GetComponent<Rigidbody>();
                if (shipRb != null)
                {
                    shipRb.isKinematic = true;
                    shipRb.useGravity = false;
                }

                var launchInteract = playerShip.GetComponent<InteractiveObject>() ?? playerShip.AddComponent<InteractiveObject>();
                launchInteract.ConfigureMissionLaunch("Starfighter", "SampleScene");
            }

            // Create First-Person Walking Player inside the Hangar facing the Crystal & Blast Door (-Z)
            var fpsPlayer = new GameObject("FirstPersonPlayer");
            fpsPlayer.transform.position = hangarPos + new Vector3(-4.5f, -0.35f, 12.0f);
            fpsPlayer.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var cc = fpsPlayer.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 0.925f, 0f);

            var walker = fpsPlayer.AddComponent<FirstPersonWalker>();
            var interactor = fpsPlayer.AddComponent<PlayerInteractor>();
            interactor.ConfigureRange(4.0f);
            fpsPlayer.AddComponent<CombatHUD>();

            // Place Navigation Beacons outside the Hangar leading toward Space_Gate & Space_Station_Hub
            if (beaconPrefab != null)
            {
                var pathGroup = new GameObject("Navigation_Path");
                if (envParent != null) pathGroup.transform.SetParent(envParent, false);

                Vector3[] beaconPositions =
                {
                    new Vector3(-16f, -3f, 10f),
                    new Vector3(16f, -3f, 10f),
                    new Vector3(-52f, 5f, 122f),
                    new Vector3(64f, 12f, 132f)
                };

                for (int i = 0; i < beaconPositions.Length; i++)
                {
                    GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(beaconPrefab, pathGroup.transform);
                    b.name = $"Nav_Beacon_{i + 1:00}";
                    b.transform.position = beaconPositions[i];
                }
            }

            // Bright Mixed Overhead Hangar Bay Lights & Baked ReflectionProbe for Hangar GI
            var lightingExtras = new GameObject("Outpost_Lighting_Extras");
            var bakedFillObj = new GameObject("Outpost_Baked_FillLight");
            bakedFillObj.transform.SetParent(lightingExtras.transform, false);
            bakedFillObj.transform.position = hangarPos + new Vector3(0f, 8.6f, 0f);
            var bakedFill = bakedFillObj.AddComponent<Light>();
            bakedFill.type = LightType.Point;
            bakedFill.lightmapBakeType = LightmapBakeType.Mixed;
            bakedFill.color = isNight ? new Color(0.62f, 0.82f, 1f) : new Color(0.90f, 0.95f, 1f);
            bakedFill.intensity = isNight ? 42f : 56f;
            bakedFill.range = 64f;

            CreateHangarBayOverheadLight(
                lightingExtras.transform,
                "Hangar_BayOverheadLight_Ship",
                hangarPos + new Vector3(9.5f, 9.2f, -1.0f),
                isNight ? new Color(0.75f, 0.88f, 1f) : new Color(1f, 0.96f, 0.90f),
                isNight ? 34f : 48f,
                42f
            );
            CreateHangarBayOverheadLight(
                lightingExtras.transform,
                "Hangar_BayOverheadLight_Crystal",
                hangarPos + new Vector3(-7.5f, 9.2f, 4.5f),
                isNight ? new Color(0.55f, 0.88f, 1f) : new Color(0.86f, 0.95f, 1f),
                isNight ? 30f : 42f,
                42f
            );

            var probeObj = new GameObject("Outpost_ReflectionProbe");
            probeObj.transform.SetParent(lightingExtras.transform, false);
            probeObj.transform.position = hangarPos + new Vector3(0f, 4.5f, 0f);
            var probe = probeObj.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = new Vector3(60f, 40f, 60f);

            GameObject gateObj = GameObject.Find("Space_Gate");
            if (gateObj != null && gateObj.transform.Find("Gate_PortalLight") == null)
            {
                var gateLightObj = new GameObject("Gate_PortalLight");
                gateLightObj.transform.SetParent(gateObj.transform, false);
                var gl = gateLightObj.AddComponent<Light>();
                gl.type = LightType.Point;
                gl.color = new Color(0.3f, 0.85f, 1f);
                gl.intensity = isNight ? 32f : 18f;
                gl.range = 55f;
            }

            // 3 Showcase Camera Spots + CameraShowcaseController attached to First-Person Camera
            var camSpotsRoot = new GameObject("03_Camera_Showcase_Spots");
            Transform spotEstablishing = CreateCamSpot(camSpotsRoot.transform, "CamSpot_Outpost_Establishing", hangarPos + new Vector3(-24f, 10f, -26f), hangarPos + new Vector3(0f, 2f, 2f));
            Transform spotCloseUp = CreateCamSpot(camSpotsRoot.transform, "CamSpot_Materials_And_Crystal_CloseUp", hangarPos + new Vector3(2.0f, 2.5f, -3.5f), hangarPos + new Vector3(-4.5f, 2.4f, 3.0f));
            Transform spotOverview = CreateCamSpot(camSpotsRoot.transform, "CamSpot_Sector_Overview", hangarPos + new Vector3(38f, 28f, -48f), hangarPos + new Vector3(0f, 2f, 35f));

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                StripComponent<PlayerCameraFollow>(mainCam.gameObject);

                mainCam.transform.SetParent(fpsPlayer.transform, false);
                mainCam.transform.localPosition = new Vector3(0f, 1.65f, 0f);
                mainCam.transform.localRotation = Quaternion.identity;
                mainCam.nearClipPlane = 0.15f;
                walker.ConfigureCameraPivot(mainCam.transform);

                var camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
                if (camData != null) camData.renderPostProcessing = true;

                var showcase = mainCam.GetComponent<CameraShowcaseController>() ?? mainCam.gameObject.AddComponent<CameraShowcaseController>();
                showcase.Configure(
                    new[]
                    {
                        new CameraShowcaseAngle { label = "Hangar Wide", viewpoint = spotEstablishing, fieldOfView = 58f, enableDepthOfField = false },
                        new CameraShowcaseAngle { label = "Crystal Close-Up", viewpoint = spotCloseUp, fieldOfView = 45f, enableDepthOfField = true },
                        new CameraShowcaseAngle { label = "Sector Overview", viewpoint = spotOverview, fieldOfView = 62f, enableDepthOfField = false }
                    },
                    vol,
                    enableVKeyCycle: true
                );
                EditorUtility.SetDirty(showcase);
            }

            OrganizeHierarchyGroups(dirLight, vol, lightingExtras);
            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        private static void WireMainMenuHangarButton()
        {
            if (!File.Exists(MainMenuScenePath)) return;

            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            MainMenuController menuCtrl = UnityEngine.Object.FindFirstObjectByType<MainMenuController>();
            if (menuCtrl != null)
            {
                var so = new SerializedObject(menuCtrl);
                SerializedProperty hangarProp = so.FindProperty("hangarSceneName");
                if (hangarProp != null)
                {
                    hangarProp.stringValue = "OrbitalHangar";
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(menuCtrl);
                }
            }
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), MainMenuScenePath);
        }

        private static void OrganizeHierarchyGroups(Light dirLight, Volume vol, GameObject lightingExtras)
        {
            GameObject lightingRoot = GameObject.Find("01_Lighting_And_PostFX") ?? new GameObject("01_Lighting_And_PostFX");
            if (dirLight != null) dirLight.transform.SetParent(lightingRoot.transform, true);
            if (vol != null) vol.transform.SetParent(lightingRoot.transform, true);
            if (lightingExtras != null) lightingExtras.transform.SetParent(lightingRoot.transform, true);
        }

        private static Transform CreateCamSpot(Transform parent, string name, Vector3 pos, Vector3 lookAtTarget)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation((lookAtTarget - pos).normalized, Vector3.up);
            return go.transform;
        }

        private static void RegisterAllBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            if (File.Exists(MainMenuScenePath)) scenes.Add(new EditorBuildSettingsScene(MainMenuScenePath, true));
            if (File.Exists(CombatScenePath)) scenes.Add(new EditorBuildSettingsScene(CombatScenePath, true));
            if (File.Exists(HangarDayScenePath)) scenes.Add(new EditorBuildSettingsScene(HangarDayScenePath, true));
            if (File.Exists(HangarNightScenePath)) scenes.Add(new EditorBuildSettingsScene(HangarNightScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void StripComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp != null) UnityEngine.Object.DestroyImmediate(comp);
        }

        private static void CreateHangarBayOverheadLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.lightmapBakeType = LightmapBakeType.Mixed;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static void DestroyIfExists(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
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
