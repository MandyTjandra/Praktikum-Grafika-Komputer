using System.Collections.Generic;
using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.Combat;
using Grafkom.SpaceShooter.Player;
using Grafkom.SpaceShooter.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Grafkom.SpaceShooter.Editor
{
    /// <summary>
    /// Editor utility to create the Homing Missile prefab, configure gameplay prefabs,
    /// expand the arena world, create the dedicated MainMenu scene, and wire Build Settings.
    /// </summary>
    public static class SpaceCombatSetup
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/PlayerShip.prefab";
        private const string EnemyPrefabPath = "Assets/Prefabs/EnemyShip.prefab";
        private const string LaserPrefabPath = "Assets/Prefabs/Bullet_Laser.prefab";
        private const string MissilePrefabPath = "Assets/Prefabs/Missile_Homing.prefab";

        private const string LaserSfxPath = "Assets/Sounds/Laser.wav";
        private const string DieSfxPath = "Assets/Sounds/Die.wav";
        private const string BgmPath = "Assets/Sounds/BGM.mp3";

        private const string GameplayScenePath = "Assets/Scenes/SampleScene.unity";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

        private const string MenuUxmlPath = "Assets/UI/GameMenus.uxml";
        private const string MainMenuUxmlPath = "Assets/UI/MainMenu.uxml";
        private const string PanelSettingsPath = "Assets/UI/DefaultPanelSettings.asset";
        private const string SkyboxMatPath = "Assets/Materials/World/Mat_SpaceSkybox.mat";

        [MenuItem("Grafkom/4. Setup Flight & Combat Scripts")]
        public static void SetupCombat()
        {
            // Pastikan SampleScene terbuka saat mengonfigurasi gameplay
            if (SceneManager.GetActiveScene().path != GameplayScenePath && System.IO.File.Exists(GameplayScenePath))
            {
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            }

            AudioClip laserClip = AssetDatabase.LoadAssetAtPath<AudioClip>(LaserSfxPath);
            AudioClip dieClip = AssetDatabase.LoadAssetAtPath<AudioClip>(DieSfxPath);
            AudioClip bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmPath);

            GameObject missilePrefab = CreateOrUpdateMissilePrefab(dieClip);
            WireLaserPrefab();
            WireEnemyPrefab(dieClip);
            WirePlayerPrefab(missilePrefab, laserClip, dieClip);
            WireActiveSceneCamera();
            WireGameManagers(laserClip, dieClip, bgmClip);
            WireUIMenus();

            // Perluas SpaceWorld agar skala map terasa luas untuk pesawat
            if (GameObject.Find("SpaceWorld") != null)
            {
                SpaceWorldSetup.PopulateScene();
            }

            // Hapus grup musuh awal yang menumpuk di depan player
            GameObject clumpedEnemies = GameObject.Find("Enemies");
            if (clumpedEnemies != null)
            {
                Undo.DestroyObjectImmediate(clumpedEnemies);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

            // Buat scene MainMenu terpisah dan daftarkan kedua scene di Build Settings
            CreateMainMenuSceneInternal(bgmClip);
            RegisterBuildSettings();

            // Buka kembali SampleScene agar user bisa melihat hasilnya, atau beritahu kedua scene siap
            EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            EditorUtility.DisplayDialog(
                "Grafkom Combat Setup",
                "Setup complete!\n\n" +
                "1. MainMenu.unity (Start, Settings, Exit) created and added to Build Settings.\n" +
                "2. SampleScene.unity configured with expanded Arena Map (320m), smoother Enemy AI, Laser Aim Magnet, and English UI.\n\n" +
                "Open Assets/Scenes/MainMenu.unity and press Play to start!",
                "OK"
            );
        }

        [MenuItem("Grafkom/5. Open MainMenu Scene")]
        public static void OpenMainMenuScene()
        {
            if (!System.IO.File.Exists(MainMenuScenePath))
            {
                SetupCombat();
                return;
            }

            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
        }

        private static void CreateMainMenuSceneInternal(AudioClip bgmClip)
        {
            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Material skybox = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
            if (skybox != null)
            {
                RenderSettings.skybox = skybox;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.16f, 0.26f, 1f);

            Light dirLight = Object.FindFirstObjectByType<Light>();
            if (dirLight != null)
            {
                dirLight.transform.rotation = Quaternion.Euler(24f, -35f, 0f);
                dirLight.intensity = 2.4f;
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(-2.1f, 0.9f, -9.2f);
                cam.transform.rotation = Quaternion.Euler(2f, 6f, 0f);
                cam.farClipPlane = 2000f;
            }

            // Pesawat 3D showcase diposisikan tepat di tengah area kanan Main Menu
            Transform shipTransform = null;
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab != null)
            {
                GameObject showcaseRoot = new GameObject("Showcase_PlayerShip");
                GameObject modelChild = playerPrefab.transform.Find("Model")?.gameObject;
                if (modelChild != null)
                {
                    GameObject modelCopy = Object.Instantiate(modelChild, showcaseRoot.transform);
                    modelCopy.name = "Model";
                }
                showcaseRoot.transform.position = new Vector3(1.15f, 0.55f, 0f);
                showcaseRoot.transform.rotation = Quaternion.Euler(8f, -142f, -10f);
                shipTransform = showcaseRoot.transform;
            }

            // Planet di kejauhan sebagai latar
            GameObject planetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Planet_GasGiant.prefab");
            if (planetPrefab != null)
            {
                GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(planetPrefab);
                p.transform.position = new Vector3(32f, 20f, 155f);
            }

            // BGM Menu
            var bgmObj = new GameObject("Menu_BGM");
            var bgmSrc = bgmObj.AddComponent<AudioSource>();
            bgmSrc.clip = bgmClip;
            bgmSrc.loop = true;
            bgmSrc.playOnAwake = true;
            bgmSrc.spatialBlend = 0f;
            bgmSrc.volume = 0.35f;

            // UI Toolkit Main Menu
            PanelSettings panelSettings = GetOrCreatePanelSettings();
            VisualTreeAsset uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(MainMenuUxmlPath);

            var uiObj = new GameObject("UI_MainMenu");
            var doc = uiObj.AddComponent<UIDocument>();
            doc.panelSettings = panelSettings;
            doc.visualTreeAsset = uxml;
            doc.sortingOrder = 100;

            var controller = uiObj.AddComponent<MainMenuController>();
            controller.ConfigureShowcase(shipTransform, bgmSrc);
            SpaceAudioSetup.WireMainMenuClips(controller);
            EditorUtility.SetDirty(controller);

            EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
        }

        private static void RegisterBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameplayScenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject CreateOrUpdateMissilePrefab(AudioClip dieClip)
        {
            Material bodyMat = CreateOrLoadMaterial("Assets/Materials/Mat_MissileBody.mat", "Universal Render Pipeline/Lit", new Color(0.75f, 0.8f, 0.88f, 1f));
            Material exhaustMat = CreateOrLoadMaterial("Assets/Materials/Mat_MissileExhaust.mat", "Universal Render Pipeline/Unlit", new Color(0.35f, 2.2f, 4.0f, 1f));

            var root = new GameObject("Missile_Homing");
            try
            {
                var rb = root.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                var col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.direction = 2;
                col.radius = 0.25f;
                col.height = 2.1f;

                var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                body.name = "Missile_Body";
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                body.transform.localScale = new Vector3(0.22f, 0.75f, 0.22f);
                if (bodyMat != null) body.GetComponent<Renderer>().sharedMaterial = bodyMat;

                var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                tip.name = "Missile_WarheadTip";
                Object.DestroyImmediate(tip.GetComponent<Collider>());
                tip.transform.SetParent(root.transform, false);
                tip.transform.localPosition = new Vector3(0f, 0f, 0.75f);
                tip.transform.localScale = new Vector3(0.21f, 0.21f, 0.35f);
                if (exhaustMat != null) tip.GetComponent<Renderer>().sharedMaterial = exhaustMat;

                var finH = GameObject.CreatePrimitive(PrimitiveType.Cube);
                finH.name = "Missile_Fins_H";
                Object.DestroyImmediate(finH.GetComponent<Collider>());
                finH.transform.SetParent(root.transform, false);
                finH.transform.localPosition = new Vector3(0f, 0f, -0.58f);
                finH.transform.localScale = new Vector3(0.65f, 0.04f, 0.28f);
                if (bodyMat != null) finH.GetComponent<Renderer>().sharedMaterial = bodyMat;

                var finV = GameObject.CreatePrimitive(PrimitiveType.Cube);
                finV.name = "Missile_Fins_V";
                Object.DestroyImmediate(finV.GetComponent<Collider>());
                finV.transform.SetParent(root.transform, false);
                finV.transform.localPosition = new Vector3(0f, 0f, -0.58f);
                finV.transform.localScale = new Vector3(0.04f, 0.65f, 0.28f);
                if (bodyMat != null) finV.GetComponent<Renderer>().sharedMaterial = bodyMat;

                var trailObj = new GameObject("Missile_Trail");
                trailObj.transform.SetParent(root.transform, false);
                trailObj.transform.localPosition = new Vector3(0f, 0f, -0.82f);
                var trail = trailObj.AddComponent<TrailRenderer>();
                trail.time = 0.6f;
                trail.startWidth = 0.25f;
                trail.endWidth = 0.02f;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                if (exhaustMat != null) trail.sharedMaterial = exhaustMat;

                var missileComp = root.AddComponent<HomingMissile>();
                if (dieClip != null)
                {
                    var so = new SerializedObject(missileComp);
                    so.FindProperty("explosionClip").objectReferenceValue = dieClip;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                return PrefabUtility.SaveAsPrefabAsset(root, MissilePrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void WireLaserPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(LaserPrefabPath) == null) return;

            GameObject contents = PrefabUtility.LoadPrefabContents(LaserPrefabPath);
            try
            {
                if (contents.GetComponent<LaserProjectile>() == null)
                {
                    contents.AddComponent<LaserProjectile>();
                }
                PrefabUtility.SaveAsPrefabAsset(contents, LaserPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void WireEnemyPrefab(AudioClip dieClip)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath) == null) return;

            GameObject laserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LaserPrefabPath);
            GameObject contents = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
            try
            {
                var rb = contents.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.useGravity = false;
                    rb.isKinematic = true;
                }

                var health = contents.GetComponent<HealthTarget>() ?? contents.AddComponent<HealthTarget>();
                health.Configure(Faction.Enemy, 100f, dieClip);

                var ai = contents.GetComponent<EnemyShipAI>() ?? contents.AddComponent<EnemyShipAI>();
                var soAi = new SerializedObject(ai);
                soAi.FindProperty("minSpeed").floatValue = 17f;
                soAi.FindProperty("maxSpeed").floatValue = 23f;
                soAi.FindProperty("turnSpeedDegrees").floatValue = 48f;
                soAi.FindProperty("directionSmoothSpeed").floatValue = 2.0f;
                soAi.FindProperty("bankMultiplier").floatValue = 0.9f;
                soAi.FindProperty("breakAwayDistance").floatValue = 34f;
                soAi.FindProperty("loopOutDistance").floatValue = 135f;
                soAi.FindProperty("rearOffsetDistance").floatValue = 58f;
                soAi.FindProperty("separationRadius").floatValue = 55f;
                soAi.FindProperty("separationStrength").floatValue = 3.6f;
                soAi.FindProperty("fireRange").floatValue = 125f;
                soAi.FindProperty("fireConeAngle").floatValue = 15f;
                soAi.FindProperty("burstCooldownMin").floatValue = 3.6f;
                soAi.FindProperty("burstCooldownMax").floatValue = 5.6f;
                soAi.FindProperty("laserDamage").floatValue = 6f;
                soAi.FindProperty("enemyLaserSpeed").floatValue = 80f;
                soAi.FindProperty("aimInaccuracyRadius").floatValue = 5.8f;
                soAi.FindProperty("laserPrefab").objectReferenceValue = laserPrefab;
                soAi.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, EnemyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void WirePlayerPrefab(GameObject missilePrefab, AudioClip laserClip, AudioClip dieClip)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) == null) return;

            GameObject laserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LaserPrefabPath);
            GameObject contents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var flight = contents.GetComponent<PlayerFlightController>() ?? contents.AddComponent<PlayerFlightController>();
                var soFlight = new SerializedObject(flight);
                soFlight.FindProperty("cruiseSpeed").floatValue = 12f;
                soFlight.FindProperty("brakeSpeed").floatValue = 4.5f;
                soFlight.FindProperty("boostSpeed").floatValue = 26f;
                soFlight.FindProperty("aimSpeedMultiplier").floatValue = 0.7f;
                soFlight.ApplyModifiedPropertiesWithoutUndo();

                if (contents.GetComponent<PlayerThrusterVFX>() == null)
                {
                    contents.AddComponent<PlayerThrusterVFX>();
                }

                var health = contents.GetComponent<HealthTarget>() ?? contents.AddComponent<HealthTarget>();
                health.Configure(Faction.Player, 200f, dieClip);

                var weapons = contents.GetComponent<PlayerWeaponController>() ?? contents.AddComponent<PlayerWeaponController>();

                var muzzles = new List<Transform>();
                Transform mLeft = contents.transform.Find("Muzzle_Left");
                Transform mRight = contents.transform.Find("Muzzle_Right");
                if (mLeft != null) muzzles.Add(mLeft);
                if (mRight != null) muzzles.Add(mRight);

                var bays = new List<Transform>();
                Transform bLeft = contents.transform.Find("MissileBay_Left");
                Transform bRight = contents.transform.Find("MissileBay_Right");
                if (bLeft != null) bays.Add(bLeft);
                if (bRight != null) bays.Add(bRight);

                weapons.Configure(laserPrefab, missilePrefab, muzzles.ToArray(), bays.ToArray(), laserClip);

                if (contents.GetComponent<CombatHUD>() == null)
                {
                    contents.AddComponent<CombatHUD>();
                }

                PrefabUtility.SaveAsPrefabAsset(contents, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void WireActiveSceneCamera()
        {
            Camera mainCam = Camera.main;
            if (mainCam == null) return;

            mainCam.farClipPlane = 2000f;

            var follow = mainCam.GetComponent<PlayerCameraFollow>();
            if (follow == null)
            {
                follow = Undo.AddComponent<PlayerCameraFollow>(mainCam.gameObject);
            }

            GameObject playerInScene = GameObject.Find("PlayerShip");
            if (playerInScene != null)
            {
                follow.SetTarget(playerInScene.transform);
                EditorUtility.SetDirty(follow);
            }
        }

        private static void WireGameManagers(AudioClip laserClip, AudioClip dieClip, AudioClip bgmClip)
        {
            GameObject existing = GameObject.Find("GameManagers");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            var managers = new GameObject("GameManagers");
            Undo.RegisterCreatedObjectUndo(managers, "Create GameManagers");

            var sound = managers.AddComponent<SoundManager>();
            sound.Configure(laserClip, dieClip, bgmClip);
            SpaceAudioSetup.WireSoundManagerClips(sound);
            EditorUtility.SetDirty(sound);

            managers.AddComponent<ScoreManager>();

            var boundary = managers.AddComponent<ArenaBoundary>();
            var soBoundary = new SerializedObject(boundary);
            soBoundary.FindProperty("mapRadius").floatValue = 320f;
            soBoundary.FindProperty("hardKillRadius").floatValue = 400f;
            soBoundary.FindProperty("outOfBoundsGraceTime").floatValue = 12f;

            GameObject playerInScene = GameObject.Find("PlayerShip");
            if (playerInScene != null)
            {
                soBoundary.FindProperty("playerTransform").objectReferenceValue = playerInScene.transform;
            }
            soBoundary.ApplyModifiedPropertiesWithoutUndo();

            var spawner = managers.AddComponent<EnemySpawner>();
            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
            GameObject interceptorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyShip_Interceptor.prefab");
            GameObject heavyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyShip_Heavy.prefab");
            spawner.Configure(enemyPrefab, playerInScene != null ? playerInScene.transform : null, interceptorPrefab, heavyPrefab);
            var soSpawner = new SerializedObject(spawner);
            soSpawner.FindProperty("firstSpawnDelay").floatValue = 2.5f;
            soSpawner.FindProperty("spawnInterval").floatValue = 11f;
            soSpawner.FindProperty("staggerInterval").floatValue = 1.8f;
            soSpawner.FindProperty("baseSpawnCount").floatValue = 1;
            soSpawner.FindProperty("pointsPerExtraEnemy").floatValue = 350;
            soSpawner.FindProperty("baseMaxAlive").floatValue = 2;
            soSpawner.FindProperty("pointsPerExtraAlive").floatValue = 250;
            soSpawner.FindProperty("maxAliveCap").floatValue = 10;
            soSpawner.FindProperty("minSpawnDistance").floatValue = 105f;
            soSpawner.FindProperty("maxSpawnDistance").floatValue = 175f;
            soSpawner.FindProperty("verticalSpread").floatValue = 42f;
            soSpawner.FindProperty("minDistanceBetweenEnemies").floatValue = 65f;
            soSpawner.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(spawner);
        }

        private static void WireUIMenus()
        {
            GameObject existing = GameObject.Find("UI_Menus");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            PanelSettings panelSettings = GetOrCreatePanelSettings();
            VisualTreeAsset uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(MenuUxmlPath);
            var uiObj = new GameObject("UI_Menus");
            Undo.RegisterCreatedObjectUndo(uiObj, "Create UI_Menus");

            var doc = uiObj.AddComponent<UIDocument>();
            doc.panelSettings = panelSettings;
            doc.visualTreeAsset = uxml;
            doc.sortingOrder = 100;

            uiObj.AddComponent<GameMenuController>();
        }

        private static PanelSettings GetOrCreatePanelSettings()
        {
            PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (panelSettings == null)
            {
                panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panelSettings.referenceResolution = new Vector2Int(1920, 1080);
                panelSettings.match = 0.5f;

                string[] themeGuids = AssetDatabase.FindAssets("t:ThemeStyleSheet");
                if (themeGuids.Length > 0)
                {
                    string themePath = AssetDatabase.GUIDToAssetPath(themeGuids[0]);
                    panelSettings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);
                }

                AssetDatabase.CreateAsset(panelSettings, PanelSettingsPath);
            }
            return panelSettings;
        }

        private static Material CreateOrLoadMaterial(string matPath, string shaderName, Color color)
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing != null) return existing;

            Shader shader = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return null;

            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            AssetDatabase.CreateAsset(mat, matPath);
            return mat;
        }
    }
}
