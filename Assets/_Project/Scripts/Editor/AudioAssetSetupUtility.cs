using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CluckOfTheColosseum.Editor
{
    public static class AudioAssetSetupUtility
    {
        private const string AudioRoot = "Assets/_Project/Audio";
        private const string BgmDir = AudioRoot + "/BGM";
        private const string SfxDir = AudioRoot + "/SFX";
        private const string AmbDir = AudioRoot + "/Ambience";

        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string ArenaScenePath = "Assets/_Project/Scenes/ArenaBattle.unity";

        [MenuItem("Cluck of the Colosseum/Wire All Audio Assets (BGM, Ambience, SFX)")]
        public static void WireAllAudioAssets()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureAudioImports();

            AudioClip bgmMainMenu = LoadClip($"{BgmDir}/BGM_MainMenu_ColosseumRock.wav");
            AudioClip bgmArena = LoadClip($"{BgmDir}/Ingame Ayam.mp3");
            AudioClip ambColosseum = LoadClip($"{AmbDir}/AMB_ColosseumArena_Loop.wav");

            AudioClip sfxPeckSwing = LoadClip($"{SfxDir}/SFX_PeckSwing.wav");
            AudioClip sfxJumpKickSwing = LoadClip($"{SfxDir}/SFX_JumpKickSwing.wav");
            AudioClip sfxAirKick = LoadClip($"{SfxDir}/SFX_AirKick.wav");
            AudioClip sfxHit = LoadClip($"{SfxDir}/SFX_HitLight.wav");
            AudioClip sfxHitHeavy = LoadClip($"{SfxDir}/SFX_HitHeavy.wav");
            AudioClip sfxBlock = LoadClip($"{SfxDir}/SFX_WingBlock.wav");
            AudioClip sfxGuardBreak = LoadClip($"{SfxDir}/SFX_GuardBreak.wav");
            AudioClip sfxDash = LoadClip($"{SfxDir}/SFX_FeatherDash.wav");
            AudioClip sfxJump = LoadClip($"{SfxDir}/SFX_Jump.wav");
            AudioClip sfxWingFlutter = LoadClip($"{SfxDir}/SFX_WingFlutter.wav");
            AudioClip sfxFootstepSand = LoadClip($"{SfxDir}/SFX_FootstepSand.wav");
            AudioClip sfxBossShockwave = LoadClip($"{SfxDir}/SFX_BossShockwave.wav");
            AudioClip sfxEggAimLock = LoadClip($"{SfxDir}/SFX_EggAimLock.wav");
            AudioClip sfxEggFire = LoadClip($"{SfxDir}/SFX_EggFire.wav");
            AudioClip sfxEggSplat = LoadClip($"{SfxDir}/SFX_EggSplat.wav");

            AudioClip sfxCountdown = LoadClip($"{SfxDir}/SFX_CountdownBeep.wav");
            AudioClip sfxFightHorn = LoadClip($"{SfxDir}/SFX_FightHorn.wav");
            AudioClip sfxUpgrade = LoadClip($"{SfxDir}/SFX_Upgrade.wav");
            AudioClip sfxLose = LoadClip($"{SfxDir}/SFX_Lose.wav");
            AudioClip sfxBossPhase2 = LoadClip($"{SfxDir}/SFX_BossPhase2.wav");
            AudioClip sfxVictory = LoadClip($"{SfxDir}/SFX_Victory.wav");
            AudioClip sfxButtonClick = LoadClip($"{SfxDir}/SFX_ButtonClick.wav");

            AudioClip sfxCrowdCheer = LoadClip($"{SfxDir}/SFX_CrowdCheer.wav");
            AudioClip sfxCrowdGasp = LoadClip($"{SfxDir}/SFX_CrowdGasp.wav");
            AudioClip[] clucks =
            {
                LoadClip($"{SfxDir}/SFX_ChickenCluck_01.wav"),
                LoadClip($"{SfxDir}/SFX_ChickenCluck_02.wav"),
                LoadClip($"{SfxDir}/SFX_ChickenCluck_03.wav")
            };

            string[] scenes = { MainMenuScenePath, ArenaScenePath };
            foreach (string scenePath in scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                AudioManager mgr = Object.FindAnyObjectByType<AudioManager>();
                if (mgr == null)
                {
                    GameObject go = new GameObject("AudioManager");
                    mgr = go.AddComponent<AudioManager>();
                }

                SerializedObject so = new SerializedObject(mgr);
                AssignClip(so, "bgmMainMenu", bgmMainMenu);
                AssignClip(so, "bgmArenaLoop", bgmArena);
                AssignClip(so, "ambienceColosseumLoop", ambColosseum);

                AssignClip(so, "sfxPeckSwing", sfxPeckSwing);
                AssignClip(so, "sfxJumpKickSwing", sfxJumpKickSwing);
                AssignClip(so, "sfxAirKick", sfxAirKick);
                AssignClip(so, "sfxHit", sfxHit);
                AssignClip(so, "sfxHitHeavy", sfxHitHeavy);
                AssignClip(so, "sfxBlock", sfxBlock);
                AssignClip(so, "sfxGuardBreak", sfxGuardBreak);
                AssignClip(so, "sfxDash", sfxDash);
                AssignClip(so, "sfxJump", sfxJump);
                AssignClip(so, "sfxWingFlutter", sfxWingFlutter);
                AssignClip(so, "sfxFootstepSand", sfxFootstepSand);
                AssignClip(so, "sfxBossShockwave", sfxBossShockwave);
                AssignClip(so, "sfxEggAimLock", sfxEggAimLock);
                AssignClip(so, "sfxEggFire", sfxEggFire);
                AssignClip(so, "sfxEggSplat", sfxEggSplat);

                AssignClip(so, "sfxCountdownBeep", sfxCountdown);
                AssignClip(so, "sfxFightHorn", sfxFightHorn);
                AssignClip(so, "sfxLevelUp", sfxUpgrade);
                AssignClip(so, "sfxPlayerKO", sfxLose);
                AssignClip(so, "sfxBossPhase2", sfxBossPhase2);
                AssignClip(so, "sfxVictory", sfxVictory);
                AssignClip(so, "sfxButtonClick", sfxButtonClick);

                AssignClip(so, "sfxCrowdCheer", sfxCrowdCheer);
                AssignClip(so, "sfxCrowdGasp", sfxCrowdGasp);

                SerializedProperty cluckProp = so.FindProperty("sfxChickenClucks");
                if (cluckProp != null)
                {
                    cluckProp.arraySize = clucks.Length;
                    for (int i = 0; i < clucks.Length; i++)
                    {
                        cluckProp.GetArrayElementAtIndex(i).objectReferenceValue = clucks[i];
                    }
                }

                SerializedProperty bgmVol = so.FindProperty("bgmVolume");
                if (bgmVol != null) bgmVol.floatValue = 0.42f;
                SerializedProperty ambVol = so.FindProperty("ambienceVolume");
                if (ambVol != null) ambVol.floatValue = 0.56f;
                SerializedProperty crowdVol = so.FindProperty("crowdVolume");
                if (crowdVol != null) crowdVol.floatValue = 0.78f;

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mgr);
                EditorSceneManager.SaveScene(scene, scenePath);
                Debug.Log($"[AudioAssetSetupUtility] Wired all 25 audio clips into AudioManager in {scenePath}.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void ConfigureAudioImports()
        {
            ConfigureFolderImports(BgmDir, AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.72f);
            ConfigureFolderImports(AmbDir, AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, 0.70f);
            ConfigureFolderImports(SfxDir, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM, 1.0f);
        }

        private static void ConfigureFolderImports(
            string folder,
            AudioClipLoadType loadType,
            AudioCompressionFormat compression,
            float quality)
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = loadType;
                settings.compressionFormat = compression;
                settings.quality = quality;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = loadType == AudioClipLoadType.Streaming;
                importer.SaveAndReimport();
            }
        }

        private static AudioClip LoadClip(string assetPath)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null)
            {
                Debug.LogError($"[AudioAssetSetupUtility] Missing AudioClip at {assetPath}");
            }
            return clip;
        }

        private static void AssignClip(SerializedObject so, string propName, AudioClip clip)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.objectReferenceValue = clip;
            }
            else
            {
                Debug.LogWarning($"[AudioAssetSetupUtility] Property '{propName}' not found on AudioManager.");
            }
        }
    }
}
