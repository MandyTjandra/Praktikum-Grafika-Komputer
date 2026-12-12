using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Grafkom.SpaceShooter.Editor
{
    /// <summary>
    /// Applies Shader Graph materials (SG_CrystalPulse & SG_EnergyBarrier) and 4 core URP optimizations:
    /// 1. GPU Instancing across materials
    /// 2. LODGroup culling on asteroid belt & world prop prefabs
    /// 3. Shadow-caster reduction on small debris/particles/barriers
    /// 4. Texture compression & mipmaps on PBR textures
    /// </summary>
    public static class SpaceOptimizationSetup
    {
        private const string CrystalShaderGraphPath = "Assets/Shaders/SG_CrystalPulse.shadergraph";
        private const string BarrierShaderGraphPath = "Assets/Shaders/SG_EnergyBarrier.shadergraph";
        private const string CrystalMatPath = "Assets/Materials/PBR/Mat_PBR_EnergyCrystal.mat";
        private const string BarrierMatPath = "Assets/Materials/PBR/Mat_PBR_HangarBarrier.mat";

        private static readonly string[] AsteroidAndPropPrefabs =
        {
            "Assets/Prefabs/World/Asteroid_Rocky.prefab",
            "Assets/Prefabs/World/Asteroid_Cratered.prefab",
            "Assets/Prefabs/World/Asteroid_Crystal.prefab",
            "Assets/Prefabs/World/Space_Debris_Hull.prefab",
            "Assets/Prefabs/World/Nav_Beacon.prefab"
        };

        [MenuItem("Grafkom/13. Apply ShaderGraph & Optimizations")]
        public static void ApplyAll()
        {
            AssetDatabase.Refresh();

            bool crystalBound = ApplyCrystalShaderGraph();
            bool barrierBound = ApplyBarrierShaderGraph();
            int instancedMats = EnableGpuInstancingOnAllMaterials();
            int lodPrefabs = ApplyLodGroupsToWorldPrefabs();
            int compressedTex = EnforcePbrTextureOptimization();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string msg = "Shader Graph & Optimizations Applied!\n\n";
            msg += crystalBound
                ? "- SG_CrystalPulse.shadergraph -> Mat_PBR_EnergyCrystal.mat\n"
                : "- SG_CrystalPulse.shadergraph not compiled yet (re-run after import).\n";
            msg += barrierBound
                ? "- SG_EnergyBarrier.shadergraph -> Mat_PBR_HangarBarrier.mat\n"
                : "- SG_EnergyBarrier.shadergraph not compiled yet (re-run after import).\n";
            msg += $"- GPU Instancing enabled on {instancedMats} material(s)\n";
            msg += $"- LODGroup culling added to {lodPrefabs} world prefab(s)\n";
            msg += $"- Mipmaps & Compression verified on {compressedTex} PBR texture(s)\n\n";
            msg += "Tip: Run 'Grafkom/14. Export Optimization Audit Report' to record scene stats for your evaluation.";

            EditorUtility.DisplayDialog("Aether Wing — Shader Graph & Optimization", msg, "OK");
        }

        [MenuItem("Grafkom/14. Export Optimization Audit Report")]
        public static void ExportOptimizationAudit()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== AETHER WING — OPTIMIZATION & SHADER GRAPH AUDIT ===");
            sb.AppendLine($"Active Scene: {SceneManager.GetActiveScene().path}");
            sb.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            int totalTris = 0;
            int totalVerts = 0;
            int shadowCasters = 0;
            int instancedRenderers = 0;

            foreach (Renderer r in renderers)
            {
                if (r.shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
                if (r.sharedMaterial != null && r.sharedMaterial.enableInstancing) instancedRenderers++;

                if (r.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null)
                {
                    totalVerts += mf.sharedMesh.vertexCount;
                    totalTris += mf.sharedMesh.triangles.Length / 3;
                }
            }

            LODGroup[] lods = UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
            ParticleSystem[] particles = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
            string[] sgGuids = AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Shaders" });

            sb.AppendLine($"Renderers in Scene: {renderers.Length}");
            sb.AppendLine($"Shadow-Casting Renderers: {shadowCasters}");
            sb.AppendLine($"GPU-Instanced Renderers: {instancedRenderers}");
            sb.AppendLine($"Total Scene Vertices (unbatched mesh sum): {totalVerts:N0}");
            sb.AppendLine($"Total Scene Triangles (unbatched mesh sum): {totalTris:N0}");
            sb.AppendLine($"LODGroup Count in Scene: {lods.Length}");
            sb.AppendLine($"ParticleSystems in Scene: {particles.Length}");
            sb.AppendLine($"Custom Shaders in Assets/Shaders: {sgGuids.Length}");

            string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Grafkom_OptimizationAudit.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            File.WriteAllText(reportPath, sb.ToString());
            Debug.Log(sb.ToString());
            EditorUtility.DisplayDialog("Optimization Audit Exported", $"Saved to:\n{reportPath}\n\nAlso printed to Console.", "OK");
        }

        private static bool ApplyCrystalShaderGraph()
        {
            Shader sg = AssetDatabase.LoadAssetAtPath<Shader>(CrystalShaderGraphPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CrystalMatPath);
            if (sg == null || mat == null) return false;

            mat.shader = sg;
            mat.enableInstancing = true;
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/Tex_Crystal_Albedo.png");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/Tex_Crystal_Normal.png");
            Texture2D emission = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/Tex_Crystal_Emission.png");
            if (albedo != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (normal != null && mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normal);
            if (emission != null && mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", emission);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.14f, 0.62f, 0.78f, 1f));
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.25f, 1.85f, 2.55f, 1f));
            if (mat.HasProperty("_PulseSpeed")) mat.SetFloat("_PulseSpeed", 2.4f);
            if (mat.HasProperty("_FresnelPower")) mat.SetFloat("_FresnelPower", 3.2f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.88f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.22f);
            EditorUtility.SetDirty(mat);
            return true;
        }

        private static bool ApplyBarrierShaderGraph()
        {
            Shader sg = AssetDatabase.LoadAssetAtPath<Shader>(BarrierShaderGraphPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(BarrierMatPath);
            if (sg == null || mat == null) return false;

            mat.shader = sg;
            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.18f, 1.25f, 2.20f, 1f));
            if (mat.HasProperty("_ScrollSpeed")) mat.SetFloat("_ScrollSpeed", 1.8f);
            if (mat.HasProperty("_ScanlineDensity")) mat.SetFloat("_ScanlineDensity", 28f);
            if (mat.HasProperty("_DissolveAmount")) mat.SetFloat("_DissolveAmount", 0f);
            if (mat.HasProperty("_FresnelPower")) mat.SetFloat("_FresnelPower", 2.2f);
            EditorUtility.SetDirty(mat);
            return true;
        }

        private static int EnableGpuInstancingOnAllMaterials()
        {
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" });
            int count = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("Mat_SpaceSkybox.mat", StringComparison.OrdinalIgnoreCase)) continue;
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;
                if (!mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                }
                count++;
            }
            return count;
        }

        private static int ApplyLodGroupsToWorldPrefabs()
        {
            int updated = 0;
            foreach (string prefabPath in AsteroidAndPropPrefabs)
            {
                if (!File.Exists(prefabPath)) continue;

                GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    Renderer[] renderers = contents.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length == 0) continue;

                    if (!contents.TryGetComponent(out LODGroup lodGroup))
                    {
                        lodGroup = contents.AddComponent<LODGroup>();
                    }

                    // Cull small distant props/asteroids below 2.5% screen height to save draw calls & vertex cost
                    bool isBeacon = prefabPath.Contains("Nav_Beacon");
                    float cullThreshold = isBeacon ? 0.015f : 0.025f;
                    lodGroup.SetLODs(new[] { new LOD(cullThreshold, renderers) });
                    lodGroup.RecalculateBounds();

                    // Disable shadow casting on small debris pieces to cut shadow-caster overhead
                    if (prefabPath.Contains("Debris"))
                    {
                        foreach (Renderer r in renderers)
                        {
                            r.shadowCastingMode = ShadowCastingMode.Off;
                        }
                    }

                    PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                    updated++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
            }
            return updated;
        }

        private static int EnforcePbrTextureOptimization()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures/PBR" });
            int count = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool dirty = false;
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
                if (importer.textureCompression != TextureImporterCompression.Compressed)
                {
                    importer.textureCompression = TextureImporterCompression.Compressed;
                    dirty = true;
                }
                if (importer.maxTextureSize > 1024) { importer.maxTextureSize = 1024; dirty = true; }

                if (dirty) importer.SaveAndReimport();
                count++;
            }
            return count;
        }
    }
}
