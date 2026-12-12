using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grafkom.SpaceShooter.Editor
{
    /// <summary>
    /// Editor utility to prepare aircraft (.glb) and bullet (Bullet.png) assets
    /// into ready-to-use URP materials and normalized prefabs.
    /// </summary>
    public static class SpaceShooterAssetSetup
    {
        private const string PlayerGlbPath = "Assets/Assets/Ship_Player.glb";
        private const string EnemyGlbPath = "Assets/Assets/Ship_Enemy.glb";
        private const string MissileGlbPath = "Assets/Assets/Missile_SciFi.glb";
        private const string BulletPngPath = "Assets/Assets/Bullet.png";

        private const string MaterialsFolder = "Assets/Materials";
        private const string PrefabsFolder = "Assets/Prefabs";
        private const string LaserSfxPath = "Assets/Sounds/Laser.wav";
        private const string DieSfxPath = "Assets/Sounds/Die.wav";

        private const float TargetShipSize = 6f;
        private const float TargetMissileLength = 1.6f;
        private const float PlayerSampleAnimationTime = 3.5f;

        [MenuItem("Grafkom/Setup Aircraft & Bullet Assets")]
        public static void SetupAll()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(PrefabsFolder);

            GameObject bulletPrefab = SetupBulletAssets();
            GameObject missilePrefab = SetupMissilePrefab();
            GameObject playerPrefab = SetupShipPrefab(PlayerGlbPath, "PlayerShip", addWeaponAnchors: true);
            GameObject enemyPrefab = SetupShipPrefab(EnemyGlbPath, "EnemyShip", addWeaponAnchors: false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string summary = "Setup selesai:\n";
            summary += bulletPrefab != null
                ? "- Bullet prefab dibuat: Assets/Prefabs/Bullet_Laser.prefab\n"
                : "- Bullet.png tidak ditemukan.\n";
            summary += missilePrefab != null
                ? "- Missile prefab dibuat: Assets/Prefabs/Missile.prefab\n"
                : "- Missile_SciFi.glb belum terbaca sebagai 3D Model (tunggu glTFast selesai import).\n";
            summary += playerPrefab != null
                ? "- Player prefab dibuat: Assets/Prefabs/PlayerShip.prefab\n"
                : "- Ship_Player.glb belum terbaca sebagai 3D Model (pastikan package glTFast sudah selesai ter-install).\n";
            summary += enemyPrefab != null
                ? "- Enemy prefab dibuat: Assets/Prefabs/EnemyShip.prefab\n"
                : "- Ship_Enemy.glb belum terbaca sebagai 3D Model (pastikan package glTFast sudah selesai ter-install).\n";

            EditorUtility.DisplayDialog("Grafkom Asset Setup", summary, "OK");
        }

        [MenuItem("Grafkom/Setup Missile Asset")]
        public static void SetupMissileMenu()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(PrefabsFolder);

            GameObject missilePrefab = SetupMissilePrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string msg = missilePrefab != null
                ? "Missile prefab dibuat: Assets/Prefabs/Missile.prefab"
                : "Missile_SciFi.glb belum terbaca sebagai 3D Model (tunggu glTFast selesai import).";
            EditorUtility.DisplayDialog("Grafkom Missile Setup", msg, "OK");
        }

        [MenuItem("Grafkom/3. Place Ships & Combat Assets in Scene")]
        public static void PlaceCombatAssetsInScene()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/PlayerShip.prefab");
            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/EnemyShip.prefab");
            GameObject bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Bullet_Laser.prefab");
            GameObject missilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Missile.prefab");

            if (playerPrefab == null || enemyPrefab == null || bulletPrefab == null || missilePrefab == null)
            {
                SetupAll();
                playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/PlayerShip.prefab");
                enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/EnemyShip.prefab");
                bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Bullet_Laser.prefab");
                missilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Missile.prefab");
            }

            // Hapus instance lama agar tidak duplikat saat menu dijalankan ulang
            RemoveExistingSceneObject("Ship_Player");
            RemoveExistingSceneObject("Ship_Enemy");
            RemoveExistingSceneObject("PlayerShip");
            RemoveExistingSceneObject("Enemies");
            RemoveExistingSceneObject("CombatPreview_Bullets");
            RemoveExistingSceneObject("Audio_SFX");

            // 1. PlayerShip di pusat arena menghadap +Z
            GameObject playerObj = null;
            if (playerPrefab != null)
            {
                playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                playerObj.name = "PlayerShip";
                playerObj.transform.position = Vector3.zero;
                playerObj.transform.rotation = Quaternion.identity;
                Undo.RegisterCreatedObjectUndo(playerObj, "Place PlayerShip");
            }

            // 2. Posisikan Main Camera di belakang PlayerShip agar menghadap pesawat & arena
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                Undo.RecordObject(mainCam.transform, "Position Main Camera");
                mainCam.transform.position = new Vector3(0f, 2.2f, -11f);
                mainCam.transform.rotation = Quaternion.Euler(6f, 0f, 0f);
            }

            // 3. Formasi 3 EnemyShip di depan pemain (area bebas asteroid)
            if (enemyPrefab != null)
            {
                var enemiesRoot = new GameObject("Enemies");
                Undo.RegisterCreatedObjectUndo(enemiesRoot, "Place Enemies");

                SpawnPrefabChild(enemyPrefab, "EnemyShip_Leader", enemiesRoot.transform, new Vector3(0f, 1.5f, 26f), Quaternion.Euler(0f, 180f, 0f));
                SpawnPrefabChild(enemyPrefab, "EnemyShip_Left", enemiesRoot.transform, new Vector3(-9.5f, 3.2f, 32f), Quaternion.Euler(0f, 172f, -8f));
                SpawnPrefabChild(enemyPrefab, "EnemyShip_Right", enemiesRoot.transform, new Vector3(9.5f, -0.5f, 32f), Quaternion.Euler(0f, -172f, 8f));
            }

            // 4. Contoh proyektil laser & missile di depan PlayerShip
            if (bulletPrefab != null || missilePrefab != null)
            {
                var bulletsRoot = new GameObject("CombatPreview_Bullets");
                Undo.RegisterCreatedObjectUndo(bulletsRoot, "Place Bullet Preview");

                if (bulletPrefab != null)
                {
                    SpawnPrefabChild(bulletPrefab, "Bullet_Laser_Left", bulletsRoot.transform, new Vector3(-0.6f, 0f, 6.5f), Quaternion.identity);
                    SpawnPrefabChild(bulletPrefab, "Bullet_Laser_Right", bulletsRoot.transform, new Vector3(0.6f, 0f, 9.0f), Quaternion.identity);
                }

                if (missilePrefab != null)
                {
                    SpawnPrefabChild(missilePrefab, "Missile_Left", bulletsRoot.transform, new Vector3(-0.37f, -0.05f, 3.2f), Quaternion.identity);
                    SpawnPrefabChild(missilePrefab, "Missile_Right", bulletsRoot.transform, new Vector3(0.37f, -0.05f, 4.8f), Quaternion.identity);
                }
            }

            // 5. Audio SFX (Laser & Die) siap pakai di scene
            var audioRoot = new GameObject("Audio_SFX");
            Undo.RegisterCreatedObjectUndo(audioRoot, "Place Audio SFX");
            CreateAudioSourceChild(audioRoot.transform, "SFX_Laser", LaserSfxPath);
            CreateAudioSourceChild(audioRoot.transform, "SFX_Explosion", DieSfxPath);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            if (playerObj != null)
            {
                Selection.activeGameObject = playerObj;
            }

            Debug.Log("[SpaceShooterAssetSetup] PlayerShip, EnemyShip squadron, Bullet_Laser preview, dan Audio_SFX berhasil dimasukkan ke scene.");
        }

        private static void RemoveExistingSceneObject(string objectName)
        {
            GameObject existing = GameObject.Find(objectName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }
        }

        private static void SpawnPrefabChild(GameObject prefab, string instanceName, Transform parent, Vector3 pos, Quaternion rot)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = instanceName;
            instance.transform.SetParent(parent, false);
            instance.transform.position = pos;
            instance.transform.rotation = rot;
        }

        private static void CreateAudioSourceChild(Transform parent, string childName, string clipPath)
        {
            var obj = new GameObject(childName);
            obj.transform.SetParent(parent, false);
            var src = obj.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            if (clip != null)
            {
                src.clip = clip;
            }
        }

        private static GameObject SetupBulletAssets()
        {
            var importer = AssetImporter.GetAtPath(BulletPngPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[SpaceShooterAssetSetup] Tidak menemukan {BulletPngPath}");
                return null;
            }

            bool reimportNeeded = importer.textureType != TextureImporterType.Sprite || !importer.alphaIsTransparency;
            if (reimportNeeded)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            Sprite bulletSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BulletPngPath);

            // Material 3D glowing untuk inti laser (agar terlihat dari segala sudut di 3D)
            Material laserMat = CreateOrLoadLaserMaterial();

            var root = new GameObject("Bullet_Laser");
            try
            {
                var rb = root.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                var col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.direction = 2; // Z-axis forward
                col.radius = 0.2f;
                col.height = 2.0f;

                // 3D Core (Capsule memanjang sepanjang Z)
                var core = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                core.name = "Laser_3DCore";
                Object.DestroyImmediate(core.GetComponent<Collider>());
                core.transform.SetParent(root.transform, false);
                core.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                core.transform.localScale = new Vector3(0.16f, 0.9f, 0.16f);
                if (laserMat != null)
                {
                    core.GetComponent<Renderer>().sharedMaterial = laserMat;
                }

                // 2D Glow Sprite (menggunakan Bullet.png yang selalu menghadap kamera)
                if (bulletSprite != null)
                {
                    var spriteObj = new GameObject("Bullet_GlowSprite");
                    spriteObj.transform.SetParent(root.transform, false);
                    spriteObj.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
                    var sr = spriteObj.AddComponent<SpriteRenderer>();
                    sr.sprite = bulletSprite;
                    sr.color = new Color(1f, 0.75f, 0.45f, 0.9f);
                    spriteObj.AddComponent<BillboardToCamera>();
                }

                // Jejak energi di belakang tembakan
                var trail = root.AddComponent<TrailRenderer>();
                trail.time = 0.12f;
                trail.startWidth = 0.18f;
                trail.endWidth = 0.0f;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                if (laserMat != null)
                {
                    trail.sharedMaterial = laserMat;
                }

                string prefabPath = $"{PrefabsFolder}/Bullet_Laser.prefab";
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject SetupMissilePrefab()
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MissileGlbPath);
            if (modelAsset == null)
            {
                Debug.LogWarning($"[SpaceShooterAssetSetup] {MissileGlbPath} belum ter-import sebagai GameObject. Tunggu glTFast selesai.");
                return null;
            }

            Material laserMat = CreateOrLoadLaserMaterial();
            Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BulletPngPath);

            var root = new GameObject("Missile");
            try
            {
                var model = Object.Instantiate(modelAsset);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);

                Bounds bounds = CalculateHierarchyBounds(model);
                float maxDim = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                float scale = maxDim > 0.0001f ? TargetMissileLength / maxDim : 1f;
                model.transform.localScale = Vector3.one * scale;
                model.transform.localPosition = -bounds.center * scale;

                Bounds normBounds = CalculateHierarchyBounds(root);

                var rb = root.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                var col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.direction = 2; // Z-axis forward
                col.radius = Mathf.Max(normBounds.extents.x, normBounds.extents.y) * 0.75f;
                col.height = normBounds.size.z;

                // Thruster exhaust anchor at rear nozzle
                var exhaustAnchor = new GameObject("Thruster_Exhaust");
                exhaustAnchor.transform.SetParent(root.transform, false);
                exhaustAnchor.transform.localPosition = new Vector3(0f, 0f, -normBounds.extents.z);

                if (glowSprite != null)
                {
                    var flare = new GameObject("Exhaust_GlowSprite");
                    flare.transform.SetParent(exhaustAnchor.transform, false);
                    flare.transform.localScale = Vector3.one * 0.55f;
                    var sr = flare.AddComponent<SpriteRenderer>();
                    sr.sprite = glowSprite;
                    sr.color = new Color(1f, 0.72f, 0.30f, 0.92f);
                    flare.AddComponent<BillboardToCamera>();
                }

                // Exhaust jet + smoke trail
                var trail = exhaustAnchor.AddComponent<TrailRenderer>();
                trail.time = 0.28f;
                trail.startWidth = 0.22f;
                trail.endWidth = 0.02f;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                if (laserMat != null)
                {
                    trail.sharedMaterial = laserMat;
                }

                var ps = exhaustAnchor.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = 2f;
                main.loop = true;
                main.startLifetime = 0.35f;
                main.startSpeed = 2.5f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1f, 0.75f, 0.25f, 0.9f),
                    new Color(1f, 0.35f, 0.10f, 0.7f)
                );
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = ps.emission;
                emission.rateOverTime = 45f;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 12f;
                shape.radius = 0.06f;
                shape.rotation = new Vector3(0f, 180f, 0f);

                var psRenderer = exhaustAnchor.GetComponent<ParticleSystemRenderer>();
                Material dustMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/World/Mat_SpaceDust.mat");
                if (dustMat != null)
                {
                    psRenderer.sharedMaterial = dustMat;
                }
                else if (laserMat != null)
                {
                    psRenderer.sharedMaterial = laserMat;
                }
                psRenderer.shadowCastingMode = ShadowCastingMode.Off;
                psRenderer.receiveShadows = false;

                string prefabPath = $"{PrefabsFolder}/Missile.prefab";
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Material CreateOrLoadLaserMaterial()
        {
            string matPath = $"{MaterialsFolder}/Mat_LaserCore.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null) return null;

            var mat = new Material(shader);
            // HDR orange-amber color agar menyala dengan URP Bloom
            Color hdrColor = new Color(3.5f, 1.1f, 0.2f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdrColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", hdrColor);

            AssetDatabase.CreateAsset(mat, matPath);
            return mat;
        }

        private static GameObject SetupShipPrefab(string glbPath, string prefabName, bool addWeaponAnchors)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (modelAsset == null)
            {
                Debug.LogWarning($"[SpaceShooterAssetSetup] {glbPath} belum ter-import sebagai GameObject. Tunggu glTFast selesai.");
                return null;
            }

            var root = new GameObject(prefabName);
            try
            {
                var modelInstance = Object.Instantiate(modelAsset);
                modelInstance.name = "Model";
                modelInstance.transform.SetParent(root.transform, false);

                // Jika model .glb memiliki animasi showcase (mis. bagian pesawat skala 1e-10 di frame 0),
                // sample pose saat pesawat terakit penuh lalu hapus komponen animasinya.
                BakeInitialPoseIfAnimated(glbPath, modelInstance, PlayerSampleAnimationTime);

                Bounds bounds = CalculateHierarchyBounds(modelInstance);
                float maxDimension = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                float scaleFactor = maxDimension > 0.0001f ? TargetShipSize / maxDimension : 1f;

                modelInstance.transform.localScale = Vector3.one * scaleFactor;
                // Geser agar titik tengah bounding box berada tepat di (0,0,0) root
                Vector3 scaledCenter = bounds.center * scaleFactor;
                modelInstance.transform.localPosition = -scaledCenter;

                // Hitung ulang bounds setelah normalisasi untuk ukuran Collider & titik senjata
                Bounds normalizedBounds = CalculateHierarchyBounds(root);

                var rb = root.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.linearDamping = 1.5f;
                rb.angularDamping = 3.0f;

                var box = root.AddComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = normalizedBounds.size;

                if (addWeaponAnchors)
                {
                    Vector3 ext = normalizedBounds.extents;
                    CreateAnchor(root.transform, "Muzzle_Left", new Vector3(-ext.x * 0.45f, 0f, ext.z * 0.9f));
                    CreateAnchor(root.transform, "Muzzle_Right", new Vector3(ext.x * 0.45f, 0f, ext.z * 0.9f));
                    CreateAnchor(root.transform, "MissileBay_Left", new Vector3(-ext.x * 0.3f, -ext.y * 0.3f, ext.z * 0.2f));
                    CreateAnchor(root.transform, "MissileBay_Right", new Vector3(ext.x * 0.3f, -ext.y * 0.3f, ext.z * 0.2f));
                    CreateAnchor(root.transform, "Thruster_Center", new Vector3(0f, 0f, -ext.z * 0.95f));
                }

                string prefabPath = $"{PrefabsFolder}/{prefabName}.prefab";
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BakeInitialPoseIfAnimated(string glbPath, GameObject modelInstance, float sampleTime)
        {
            AnimationClip clip = null;
            foreach (Object subAsset in AssetDatabase.LoadAllAssetsAtPath(glbPath))
            {
                if (subAsset is AnimationClip animClip && !animClip.name.StartsWith("__preview__"))
                {
                    clip = animClip;
                    break;
                }
            }

            if (clip != null)
            {
                float clampedTime = Mathf.Clamp(sampleTime, 0f, clip.length);
                clip.SampleAnimation(modelInstance, clampedTime);

                // Matikan renderer dari bagian yang masih berskala mikroskopis (< 0.01) pada timestamp tersebut
                foreach (Renderer r in modelInstance.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.transform.lossyScale.magnitude < 0.01f)
                    {
                        r.gameObject.SetActive(false);
                    }
                }
            }

            foreach (Animation anim in modelInstance.GetComponentsInChildren<Animation>(true))
            {
                Object.DestroyImmediate(anim);
            }

            foreach (Animator animator in modelInstance.GetComponentsInChildren<Animator>(true))
            {
                Object.DestroyImmediate(animator);
            }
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

        private static void CreateAnchor(Transform parent, string anchorName, Vector3 localPos)
        {
            var anchor = new GameObject(anchorName);
            anchor.transform.SetParent(parent, false);
            anchor.transform.localPosition = localPos;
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
