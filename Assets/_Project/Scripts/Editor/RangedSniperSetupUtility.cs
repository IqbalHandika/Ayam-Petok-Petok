using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CluckOfTheColosseum.Editor
{
    public static class RangedSniperSetupUtility
    {
        private const string RangedFbxPath = "Assets/_Project/Art/Models/RangedRooster.fbx";
        private const string EggFbxPath = "Assets/_Project/Art/Models/EggProjectile.fbx";

        private const string RangedMaterialsDir = "Assets/_Project/Art/Materials/RangedRooster";
        private const string EggMaterialsDir = "Assets/_Project/Art/Materials/EggProjectile";
        private const string RangedControllerPath = "Assets/_Project/Art/Models/RangedAnimator.controller";

        private const string EnemyBasePrefabPath = "Assets/_Project/Prefabs/EnemyRooster.prefab";
        private const string RangedPrefabPath = "Assets/_Project/Prefabs/RangedRooster.prefab";
        private const string EggPrefabPath = "Assets/_Project/Prefabs/EggProjectile.prefab";
        private const string ArenaScenePath = "Assets/_Project/Scenes/ArenaBattle.unity";

        private static readonly HashSet<string> LoopingClips = new HashSet<string>
        {
            "Idle", "Run", "Block", "Float", "EggAim"
        };

        private static readonly string[] ExpectedStates =
        {
            "Idle", "Run", "Peck1", "Peck2", "Peck3",
            "JumpKick", "Dash", "Block", "Jump", "Float",
            "AirKick", "Stagger", "Death", "Shockwave",
            "EggAim", "EggFire"
        };

        [MenuItem("Cluck of the Colosseum/Setup Ranged Egg Sniper & Projectile")]
        public static void SetupRangedSniperAndWireAll()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            EnsureFolder("Assets/_Project/Art/Materials", "RangedRooster");
            EnsureFolder("Assets/_Project/Art/Materials", "EggProjectile");

            ConfigureAndExtractRiggedFbx(RangedFbxPath, RangedMaterialsDir);
            ConfigureStaticEggFbx(EggFbxPath, EggMaterialsDir);

            AnimatorController rangedCtrl = BuildRangedAnimatorController(RangedFbxPath, RangedControllerPath);
            GameObject eggPrefab = BuildEggProjectilePrefab(EggFbxPath, EggPrefabPath);
            GameObject rangedPrefab = BuildRangedRoosterPrefab(EnemyBasePrefabPath, RangedFbxPath, rangedCtrl, RangedPrefabPath);

            WireIntoArenaScene(rangedPrefab, eggPrefab);
            AudioAssetSetupUtility.WireAllAudioAssets();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RangedSniperSetupUtility] Built RangedRooster.prefab (16 clips), EggProjectile.prefab, wired ArenaBattle.unity & all 28 audio clips.");
        }

        private static void EnsureFolder(string parent, string name)
        {
            string full = $"{parent}/{name}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void ConfigureAndExtractRiggedFbx(string fbxPath, string materialsDir)
        {
            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[RangedSniperSetupUtility] Missing ModelImporter for {fbxPath}");
                return;
            }

            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.SaveAndReimport();

            // Extract URP Lit materials cleanly & enable _EMISSION for hit-flash + glowing sniper scope lens
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (Object sub in subAssets)
            {
                if (sub is Material embeddedMat)
                {
                    string matPath = $"{materialsDir}/{embeddedMat.name}.mat";
                    Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (existing == null)
                    {
                        AssetDatabase.ExtractAsset(embeddedMat, matPath);
                    }
                }
            }
            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);

            string[] matFiles = Directory.GetFiles(materialsDir, "*.mat");
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (string mf in matFiles)
            {
                string assetPath = mf.Replace('\\', '/');
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                if (mat == null) continue;

                if (urpLit != null && mat.shader != urpLit)
                {
                    Color c = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                    mat.shader = urpLit;
                    mat.SetColor("_BaseColor", c);
                }

                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

                if (mat.name.Contains("ScopeLens"))
                {
                    mat.SetColor("_EmissionColor", new Color(1.0f, 0.56f, 0.08f) * 2.1f);
                }
                else if (mat.name.Contains("GoggleGlass"))
                {
                    mat.SetColor("_EmissionColor", new Color(0.16f, 0.78f, 0.94f) * 0.95f);
                }
                else
                {
                    mat.SetColor("_EmissionColor", Color.black);
                }

                EditorUtility.SetDirty(mat);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), mat);
            }

            importer.SaveAndReimport();

            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                List<ModelImporterClipAnimation> cleaned = new List<ModelImporterClipAnimation>();
                HashSet<string> used = new HashSet<string>();

                foreach (ModelImporterClipAnimation clip in defaults)
                {
                    string cleanName = CleanClipName(clip.takeName);
                    if (string.IsNullOrEmpty(cleanName) || !used.Add(cleanName)) continue;

                    clip.name = cleanName;
                    clip.loopTime = LoopingClips.Contains(cleanName);
                    clip.lockRootRotation = true;
                    clip.lockRootHeightY = false;
                    clip.lockRootPositionXZ = true;
                    cleaned.Add(clip);
                }

                importer.clipAnimations = cleaned.ToArray();
                importer.SaveAndReimport();
                Debug.Log($"[RangedSniperSetupUtility] Configured {cleaned.Count} clips on RangedRooster.fbx: {string.Join(", ", used)}");
            }
        }

        private static void ConfigureStaticEggFbx(string fbxPath, string materialsDir)
        {
            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;

            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.SaveAndReimport();

            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (Object sub in subAssets)
            {
                if (sub is Material embeddedMat)
                {
                    string matPath = $"{materialsDir}/{embeddedMat.name}.mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(matPath) == null)
                    {
                        AssetDatabase.ExtractAsset(embeddedMat, matPath);
                    }
                }
            }
            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);

            string[] matFiles = Directory.GetFiles(materialsDir, "*.mat");
            foreach (string mf in matFiles)
            {
                string assetPath = mf.Replace('\\', '/');
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                if (mat == null) continue;

                if (mat.name.Contains("DangerStripe"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(0.95f, 0.20f, 0.06f) * 1.15f);
                    EditorUtility.SetDirty(mat);
                }
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), mat);
            }
            importer.SaveAndReimport();
        }

        private static AnimatorController BuildRangedAnimatorController(string fbxPath, string controllerPath)
        {
            Dictionary<string, AnimationClip> clipsByName = new Dictionary<string, AnimationClip>();
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (Object sub in subAssets)
            {
                if (sub is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    clipsByName[clip.name] = clip;
                }
            }

            if (File.Exists(controllerPath))
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState idleState = null;
            int added = 0;

            for (int i = 0; i < ExpectedStates.Length; i++)
            {
                string stateName = ExpectedStates[i];
                if (!clipsByName.TryGetValue(stateName, out AnimationClip clip))
                {
                    Debug.LogWarning($"[RangedSniperSetupUtility] Missing clip '{stateName}' in {fbxPath}");
                    continue;
                }

                int col = i % 4;
                int row = i / 4;
                AnimatorState st = sm.AddState(stateName, new Vector3(260f + col * 220f, 60f + row * 75f, 0f));
                st.motion = clip;

                if (stateName == "Run") st.speed = 1.25f;
                else if (stateName == "Float" || stateName == "EggAim") st.speed = 1.65f;
                else if (stateName == "EggFire") st.speed = 1.25f;

                if (stateName == "Idle") idleState = st;
                added++;
            }

            if (idleState != null) sm.defaultState = idleState;
            EditorUtility.SetDirty(controller);
            Debug.Log($"[RangedSniperSetupUtility] Built RangedAnimator.controller with {added} states.");
            return controller;
        }

        private static GameObject BuildEggProjectilePrefab(string eggFbxPath, string prefabPath)
        {
            GameObject eggFbx = AssetDatabase.LoadAssetAtPath<GameObject>(eggFbxPath);
            if (eggFbx == null)
            {
                Debug.LogError($"[RangedSniperSetupUtility] Missing EggProjectile FBX at {eggFbxPath}");
                return null;
            }

            GameObject root = new GameObject("EggProjectile");
            root.AddComponent<EggProjectile>();

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(eggFbx, root.transform);
            visual.name = "WarEggMesh";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * 1.15f;

            // Add fiery subtle ribbon trail so fast incoming eggs read super clearly in the air!
            TrailRenderer trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.startWidth = 0.26f;
            trail.endWidth = 0.02f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                Material trailMat = new Material(spriteShader);
                string trailMatPath = $"{EggMaterialsDir}/Mat_WarEgg_Trail.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(trailMatPath) != null)
                {
                    AssetDatabase.DeleteAsset(trailMatPath);
                }
                AssetDatabase.CreateAsset(trailMat, trailMatPath);
                trail.sharedMaterial = trailMat;
            }
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.72f, 0.16f), 0f), new GradientColorKey(new Color(1f, 0.24f, 0.08f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildRangedRoosterPrefab(
            string basePrefabPath,
            string rangedFbxPath,
            AnimatorController controller,
            string targetPrefabPath)
        {
            GameObject rangedFbx = AssetDatabase.LoadAssetAtPath<GameObject>(rangedFbxPath);
            if (rangedFbx == null)
            {
                Debug.LogError($"[RangedSniperSetupUtility] Missing RangedRooster FBX at {rangedFbxPath}");
                return null;
            }

            if (File.Exists(targetPrefabPath))
            {
                AssetDatabase.DeleteAsset(targetPrefabPath);
            }
            AssetDatabase.CopyAsset(basePrefabPath, targetPrefabPath);

            GameObject root = PrefabUtility.LoadPrefabContents(targetPrefabPath);
            try
            {
                root.name = "RangedRooster";
                Transform visualRoot = root.transform.Find("VisualRoot");
                if (visualRoot == null)
                {
                    GameObject vr = new GameObject("VisualRoot");
                    vr.transform.SetParent(root.transform, false);
                    visualRoot = vr.transform;
                }

                for (int i = visualRoot.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(visualRoot.GetChild(i).gameObject);
                }

                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(rangedFbx, visualRoot);
                model.name = "RangedRooster_3D";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;

                Animator anim = model.GetComponent<Animator>();
                if (anim == null) anim = model.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                RoosterAnimatorDriver driver = root.GetComponent<RoosterAnimatorDriver>();
                if (driver == null) driver = root.AddComponent<RoosterAnimatorDriver>();
                SerializedObject driverSo = new SerializedObject(driver);
                driverSo.FindProperty("targetAnimator").objectReferenceValue = anim;
                driverSo.ApplyModifiedPropertiesWithoutUndo();

                CombatController combat = root.GetComponent<CombatController>();
                if (combat != null)
                {
                    SerializedObject combatSo = new SerializedObject(combat);
                    combatSo.FindProperty("visualRoot").objectReferenceValue = visualRoot;
                    combatSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // Color-match feather burst VFX to Sniper's Storm-Teal & Cream plumage
                Transform vfx = root.transform.Find("FeatherBurstVFX");
                if (vfx != null)
                {
                    ParticleSystem ps = vfx.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        var main = ps.main;
                        main.startColor = new ParticleSystem.MinMaxGradient(
                            new Color(0.18f, 0.56f, 0.66f, 1f),
                            new Color(0.92f, 0.86f, 0.70f, 1f));
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(targetPrefabPath);
        }

        private static void WireIntoArenaScene(GameObject rangedPrefab, GameObject eggPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                SerializedObject so = new SerializedObject(gm);
                so.FindProperty("rangedEnemyPrefab").objectReferenceValue = rangedPrefab;
                so.FindProperty("eggProjectilePrefab").objectReferenceValue = eggPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gm);
                EditorSceneManager.SaveScene(scene, ArenaScenePath);
                Debug.Log("[RangedSniperSetupUtility] Wired RangedRooster.prefab & EggProjectile.prefab into GameManager in ArenaBattle.unity.");
            }
            else
            {
                Debug.LogError("[RangedSniperSetupUtility] GameManager not found in ArenaBattle.unity!");
            }
        }

        private static string CleanClipName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName)) return string.Empty;
            int pipe = rawName.LastIndexOf('|');
            return (pipe >= 0 ? rawName.Substring(pipe + 1) : rawName).Trim();
        }
    }
}
