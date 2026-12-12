using System;
using System.Collections.Generic;
using System.IO;
using Grafkom.SpaceShooter.Audio;
using Grafkom.SpaceShooter.Player;
using Grafkom.SpaceShooter.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Grafkom.SpaceShooter.Editor
{
    /// <summary>
    /// Editor utility to generate/export all 21 stereo SFX WAV assets into Assets/Sounds/SFX,
    /// tune AudioImporter settings, and wire every clip onto SoundManager, MainMenuController,
    /// and PlayerShip.prefab across all build scenes.
    /// </summary>
    public static class SpaceAudioSetup
    {
        private const string SfxFolder = "Assets/Sounds/SFX";
        private const string PlayerPrefabPath = "Assets/Prefabs/PlayerShip.prefab";

        private static readonly string[] ScenePaths =
        {
            "Assets/Scenes/SampleScene.unity",
            "Assets/Scenes/OrbitalHangar.unity",
            "Assets/Scenes/OrbitalHangar_Night.unity",
            "Assets/Scenes/MainMenu.unity"
        };

        private static readonly (string PropName, MajesticSoundId SoundId)[] SoundBindings =
        {
            ("enemyLaserClip", MajesticSoundId.EnemyLaser),
            ("missileClip", MajesticSoundId.MissileLaunch),
            ("explosionSubClip", MajesticSoundId.ExplosionSubBoom),
            ("engineCruiseClip", MajesticSoundId.EngineCruise),
            ("boostIgnitionClip", MajesticSoundId.BoostIgnition),
            ("boostLoopClip", MajesticSoundId.BoostLoop),
            ("brakeEngageClip", MajesticSoundId.BrakeEngage),
            ("lockProgressClip", MajesticSoundId.LockProgress),
            ("lockCompleteClip", MajesticSoundId.LockComplete),
            ("reloadStartClip", MajesticSoundId.ReloadStart),
            ("reloadReadyClip", MajesticSoundId.ReloadReady),
            ("weaponSwitchClip", MajesticSoundId.WeaponSwitch),
            ("hitConfirmClip", MajesticSoundId.HitConfirm),
            ("hullImpactClip", MajesticSoundId.HullImpact),
            ("warningPulseClip", MajesticSoundId.WarningPulse),
            ("crystalResonanceClip", MajesticSoundId.CrystalResonance),
            ("doorHydraulicClip", MajesticSoundId.DoorHydraulic),
            ("powerRelayClip", MajesticSoundId.PowerRelay),
            ("shipLaunchClip", MajesticSoundId.ShipLaunch),
            ("footstepMetalClip", MajesticSoundId.FootstepMetal),
            ("uiClickClip", MajesticSoundId.UiClick)
        };

        [MenuItem("Grafkom/11. Generate & Wire Majestic SFX")]
        public static void GenerateAndWireAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string originalScenePath = SceneManager.GetActiveScene().path;
            GenerateAllWavAssets();
            int wiredScenes = WireAllScenesInternal();
            WirePlayerPrefabMissileClip();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            EditorUtility.DisplayDialog(
                "Grafkom Majestic Audio Setup",
                $"Generated 21 stereo SFX WAV assets in {SfxFolder} and wired {wiredScenes} scene(s) + PlayerShip.prefab.\n\n" +
                "Includes: Boost Ignition & Loop, Cruise Engine Hum, Airbrake, Missile Launch, Sub-Bass Explosion Boom, " +
                "Lock-On Chimes, Reload/Switch, Hit/Hull Impacts, Crystal Resonance, Blast Door Hydraulics, Power Relay, Footsteps & UI Clicks.",
                "OK"
            );
        }

        public static void GenerateAllWavAssets()
        {
            EnsureFolder("Assets/Sounds");
            EnsureFolder(SfxFolder);

            var writtenPaths = new List<string>();
            foreach (MajesticSoundId id in Enum.GetValues(typeof(MajesticSoundId)))
            {
                string fileName = MajesticAudioSynth.GetRecommendedFileName(id);
                string assetPath = $"{SfxFolder}/{fileName}";
                string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));

                float[] stereo = MajesticAudioSynth.Synthesize(id, out _);
                byte[] wavBytes = MajesticAudioSynth.EncodeWavPcm16(stereo);
                File.WriteAllBytes(fullPath, wavBytes);
                writtenPaths.Add(assetPath);
            }

            AssetDatabase.Refresh();

            foreach (string assetPath in writtenPaths)
            {
                var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                if (importer == null) continue;

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.preloadAudioData = true;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        public static void WireSoundManagerClips(SoundManager soundManager)
        {
            if (soundManager == null) return;

            var so = new SerializedObject(soundManager);
            foreach (var binding in SoundBindings)
            {
                AudioClip clip = LoadSfxClip(binding.SoundId);
                SerializedProperty prop = so.FindProperty(binding.PropName);
                if (clip != null && prop != null)
                {
                    prop.objectReferenceValue = clip;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(soundManager);
        }

        public static void WireMainMenuClips(MainMenuController menuController)
        {
            if (menuController == null) return;

            var so = new SerializedObject(menuController);
            AudioClip click = LoadSfxClip(MajesticSoundId.UiClick);
            AudioClip launch = LoadSfxClip(MajesticSoundId.ShipLaunch);

            SerializedProperty clickProp = so.FindProperty("uiClickClip");
            SerializedProperty launchProp = so.FindProperty("launchClip");
            if (click != null && clickProp != null) clickProp.objectReferenceValue = click;
            if (launch != null && launchProp != null) launchProp.objectReferenceValue = launch;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(menuController);
        }

        private static int WireAllScenesInternal()
        {
            int count = 0;
            foreach (string scenePath in ScenePaths)
            {
                if (!File.Exists(scenePath)) continue;

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                bool modified = false;

                SoundManager sm = UnityEngine.Object.FindFirstObjectByType<SoundManager>();
                if (sm != null)
                {
                    WireSoundManagerClips(sm);
                    modified = true;
                }

                MainMenuController mm = UnityEngine.Object.FindFirstObjectByType<MainMenuController>();
                if (mm != null)
                {
                    WireMainMenuClips(mm);
                    modified = true;
                }

                if (modified)
                {
                    EditorSceneManager.SaveScene(scene, scenePath);
                    count++;
                }
            }
            return count;
        }

        private static void WirePlayerPrefabMissileClip()
        {
            if (!File.Exists(PlayerPrefabPath)) return;
            AudioClip missile = LoadSfxClip(MajesticSoundId.MissileLaunch);
            if (missile == null) return;

            GameObject contents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var weapons = contents.GetComponent<PlayerWeaponController>();
                if (weapons != null)
                {
                    var so = new SerializedObject(weapons);
                    SerializedProperty prop = so.FindProperty("missileClip");
                    if (prop != null)
                    {
                        prop.objectReferenceValue = missile;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    PrefabUtility.SaveAsPrefabAsset(contents, PlayerPrefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static AudioClip LoadSfxClip(MajesticSoundId id)
        {
            string fileName = MajesticAudioSynth.GetRecommendedFileName(id);
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxFolder}/{fileName}");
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
