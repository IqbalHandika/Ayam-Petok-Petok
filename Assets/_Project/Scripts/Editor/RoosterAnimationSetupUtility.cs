using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CluckOfTheColosseum.Editor
{
    public static class RoosterAnimationSetupUtility
    {
        private const string PlayerFbxPath = "Assets/_Project/Art/Models/PlayerRooster.fbx";
        private const string BossFbxPath = "Assets/_Project/Art/Models/BossRooster.fbx";

        private const string PlayerControllerPath = "Assets/_Project/Art/Models/RoosterAnimator.controller";
        private const string BossControllerPath = "Assets/_Project/Art/Models/BossAnimator.controller";

        private const string PlayerMaterialsDir = "Assets/_Project/Art/Materials/PlayerRooster";
        private const string EnemyMaterialsDir = "Assets/_Project/Art/Materials/EnemyRooster";
        private const string BossMaterialsDir = "Assets/_Project/Art/Materials/BossRooster";

        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/PlayerRooster.prefab";
        private const string EnemyPrefabPath = "Assets/_Project/Prefabs/EnemyRooster.prefab";
        private const string BossPrefabPath = "Assets/_Project/Prefabs/BossRooster.prefab";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        private static readonly HashSet<string> LoopingClips = new HashSet<string>
        {
            "Idle", "Run", "Block", "Float"
        };

        private static readonly string[] ExpectedStates =
        {
            "Idle", "Run", "Peck1", "Peck2", "Peck3",
            "JumpKick", "Dash", "Block", "Jump", "Float",
            "AirKick", "Stagger", "Death", "Shockwave"
        };

        [MenuItem("Cluck of the Colosseum/Setup Rigged 3D Animations (Player, Enemy, Boss)")]
        public static void SetupAllRiggedAnimations()
        {
            ConfigureRiggedFbx(PlayerFbxPath, PlayerMaterialsDir);
            ConfigureRiggedFbx(BossFbxPath, BossMaterialsDir);

            AnimatorController playerCtrl = BuildAnimatorController(PlayerFbxPath, PlayerControllerPath);
            AnimatorController bossCtrl = BuildAnimatorController(BossFbxPath, BossControllerPath);

            WireAnimatedPrefab(PlayerPrefabPath, PlayerFbxPath, playerCtrl, "PlayerRooster_3D", applyEnemyRecolor: false);
            WireAnimatedPrefab(EnemyPrefabPath, PlayerFbxPath, playerCtrl, "EnemyRooster_3D", applyEnemyRecolor: true);
            WireAnimatedPrefab(BossPrefabPath, BossFbxPath, bossCtrl, "BossRooster_3D", applyEnemyRecolor: false);

            EnableMainMenuDioramaIdle();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RoosterAnimationSetupUtility] Rigged Generic FBXs, AnimatorControllers, and RoosterAnimatorDrivers wired on Player, Enemy, and Boss prefabs.");
        }

        private static void ConfigureRiggedFbx(string fbxPath, string materialsDir)
        {
            if (!File.Exists(fbxPath))
            {
                Debug.LogError($"[RoosterAnimationSetupUtility] Missing FBX: {fbxPath}");
                return;
            }

            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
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

            // Remap existing URP Lit materials (with _EMISSION enabled)
            if (Directory.Exists(materialsDir))
            {
                string[] matFiles = Directory.GetFiles(materialsDir, "*.mat");
                foreach (string mf in matFiles)
                {
                    string assetPath = mf.Replace('\\', '/');
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                    if (mat != null)
                    {
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), mat);
                    }
                }
            }

            // First reimport so Unity discovers all defaultClipAnimations from FBX
            importer.SaveAndReimport();

            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                List<ModelImporterClipAnimation> cleaned = new List<ModelImporterClipAnimation>();
                HashSet<string> usedNames = new HashSet<string>();

                foreach (ModelImporterClipAnimation clip in defaults)
                {
                    string cleanName = CleanClipName(clip.takeName);
                    if (string.IsNullOrEmpty(cleanName) || !usedNames.Add(cleanName))
                    {
                        continue;
                    }

                    clip.name = cleanName;
                    clip.loopTime = LoopingClips.Contains(cleanName);
                    clip.lockRootRotation = true;
                    clip.lockRootHeightY = false;
                    clip.lockRootPositionXZ = true;
                    cleaned.Add(clip);
                }

                importer.clipAnimations = cleaned.ToArray();
                importer.SaveAndReimport();
                Debug.Log($"[RoosterAnimationSetupUtility] Configured {cleaned.Count} clips on {Path.GetFileName(fbxPath)}: {string.Join(", ", usedNames)}");
            }
            else
            {
                Debug.LogWarning($"[RoosterAnimationSetupUtility] No defaultClipAnimations found on {fbxPath}");
            }
        }

        private static string CleanClipName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return string.Empty;
            }

            int pipe = rawName.LastIndexOf('|');
            string trimmed = pipe >= 0 ? rawName.Substring(pipe + 1) : rawName;
            return trimmed.Trim();
        }

        private static AnimatorController BuildAnimatorController(string fbxPath, string controllerPath)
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
                    Debug.LogWarning($"[RoosterAnimationSetupUtility] Missing clip '{stateName}' in {fbxPath}");
                    continue;
                }

                int col = i % 4;
                int row = i / 4;
                AnimatorState st = sm.AddState(stateName, new Vector3(260f + col * 220f, 60f + row * 75f, 0f));
                st.motion = clip;

                // Snappy playback speeds matching CombatController timings
                if (stateName == "Run") st.speed = 1.25f;
                else if (stateName == "Peck1" || stateName == "Peck2") st.speed = 1.25f;
                else if (stateName == "Peck3") st.speed = 1.15f;
                else if (stateName == "JumpKick") st.speed = 1.15f;
                else if (stateName == "Dash") st.speed = 1.25f;
                else if (stateName == "Float") st.speed = 1.55f;
                else if (stateName == "AirKick") st.speed = 1.45f;

                if (stateName == "Idle")
                {
                    idleState = st;
                }
                added++;
            }

            if (idleState != null)
            {
                sm.defaultState = idleState;
            }

            EditorUtility.SetDirty(controller);
            Debug.Log($"[RoosterAnimationSetupUtility] Built {Path.GetFileName(controllerPath)} with {added} states.");
            return controller;
        }

        private static void WireAnimatedPrefab(
            string prefabPath,
            string fbxPath,
            AnimatorController controller,
            string visualChildName,
            bool applyEnemyRecolor)
        {
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError($"[RoosterAnimationSetupUtility] Cannot load FBX: {fbxPath}");
                return;
            }

            Dictionary<string, Material> enemyRecolorMap = applyEnemyRecolor ? LoadEnemyRecolorMap() : null;

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[RoosterAnimationSetupUtility] Cannot load prefab: {prefabPath}");
                return;
            }

            try
            {
                Transform visualRoot = prefabRoot.transform.Find("VisualRoot");
                if (visualRoot == null)
                {
                    GameObject vr = new GameObject("VisualRoot");
                    vr.transform.SetParent(prefabRoot.transform, false);
                    visualRoot = vr.transform;
                }

                for (int i = visualRoot.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(visualRoot.GetChild(i).gameObject);
                }

                GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset, visualRoot);
                modelInstance.name = visualChildName;
                modelInstance.transform.localPosition = Vector3.zero;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one;

                foreach (Collider c in modelInstance.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(c);
                }

                // Apply muted Enemy recolor if requested
                int remappedEnemySlots = 0;
                Renderer[] renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
                if (applyEnemyRecolor && enemyRecolorMap != null)
                {
                    foreach (Renderer r in renderers)
                    {
                        Material[] mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] != null && enemyRecolorMap.TryGetValue(mats[i].name, out Material repl))
                            {
                                mats[i] = repl;
                                remappedEnemySlots++;
                            }
                        }
                        r.sharedMaterials = mats;
                    }
                }

                // Verify upright & +Z facing via Wing_L (-X) / Wing_R (+X) bones
                Transform wingL = FindRecursive(modelInstance.transform, "Wing_L");
                Transform wingR = FindRecursive(modelInstance.transform, "Wing_R");
                Transform headBone = FindRecursive(modelInstance.transform, "Head");

                if (wingL != null && wingR != null && wingL.position.x > wingR.position.x)
                {
                    modelInstance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                }

                Bounds b = ComputeBounds(renderers, out bool hasBounds);
                if (hasBounds && Mathf.Abs(b.min.y) > 0.002f)
                {
                    modelInstance.transform.localPosition += new Vector3(0f, -b.min.y, 0f);
                    b = ComputeBounds(renderers, out hasBounds);
                }

                // Wire Animator on model root
                Animator anim = modelInstance.GetComponent<Animator>();
                if (anim == null)
                {
                    anim = modelInstance.AddComponent<Animator>();
                }
                anim.runtimeAnimatorController = controller;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                // Wire CombatController & RoosterAnimatorDriver
                CombatController combat = prefabRoot.GetComponent<CombatController>();
                if (combat != null)
                {
                    SerializedObject cSo = new SerializedObject(combat);
                    cSo.FindProperty("visualRoot").objectReferenceValue = visualRoot;
                    cSo.ApplyModifiedPropertiesWithoutUndo();
                }

                RoosterAnimatorDriver driver = prefabRoot.GetComponent<RoosterAnimatorDriver>();
                if (driver == null)
                {
                    driver = prefabRoot.AddComponent<RoosterAnimatorDriver>();
                }
                SerializedObject dSo = new SerializedObject(driver);
                dSo.FindProperty("targetAnimator").objectReferenceValue = anim;
                dSo.ApplyModifiedPropertiesWithoutUndo();

                Debug.Log(
                    $"[RoosterAnimationSetupUtility] Wired {Path.GetFileName(prefabPath)}: " +
                    $"Bounds min={b.min:F3}, max={b.max:F3} | " +
                    $"Wing_L.x={(wingL != null ? wingL.position.x.ToString("F3") : "null")}, " +
                    $"Wing_R.x={(wingR != null ? wingR.position.x.ToString("F3") : "null")}, " +
                    $"Head.pos={(headBone != null ? headBone.position.ToString("F3") : "null")}, " +
                    $"EnemySlots={remappedEnemySlots}, SkinnedRenderers={renderers.Length}");

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void EnableMainMenuDioramaIdle()
        {
            if (!File.Exists(MainMenuScenePath))
            {
                return;
            }

            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name.StartsWith("MenuDiorama_"))
                {
                    foreach (Animator anim in root.GetComponentsInChildren<Animator>(true))
                    {
                        anim.enabled = true;
                    }
                }
            }
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static Dictionary<string, Material> LoadEnemyRecolorMap()
        {
            string[,] pairs =
            {
                { "Mat_Rooster_Maroon",      "Mat_Enemy_Body" },
                { "Mat_Rooster_MaroonDark",  "Mat_Enemy_BodyDark" },
                { "Mat_Rooster_Gold",        "Mat_Enemy_Neck" },
                { "Mat_Rooster_GoldBright",  "Mat_Enemy_NeckLight" },
                { "Mat_Rooster_Comb",        "Mat_Enemy_Comb" },
                { "Mat_Rooster_Beak",        "Mat_Enemy_Beak" },
                { "Mat_Rooster_EyeWhite",    "Mat_Enemy_EyeWhite" },
                { "Mat_Rooster_EyePupil",    "Mat_Enemy_EyePupil" },
                { "Mat_Rooster_Bronze",      "Mat_Enemy_IronHelmet" },
                { "Mat_Rooster_BronzeDark",  "Mat_Enemy_IronDark" },
                { "Mat_Rooster_Leather",     "Mat_Enemy_Leather" },
                { "Mat_Rooster_LeatherDark", "Mat_Enemy_LeatherDark" },
                { "Mat_Rooster_Brass",       "Mat_Enemy_Pewter" },
                { "Mat_Rooster_LegTan",      "Mat_Enemy_LegTan" },
                { "Mat_Rooster_Claw",        "Mat_Enemy_Claw" },
                { "Mat_Rooster_Steel",       "Mat_Enemy_Spur" },
            };

            Dictionary<string, Material> map = new Dictionary<string, Material>();
            for (int i = 0; i < pairs.GetLength(0); i++)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>($"{EnemyMaterialsDir}/{pairs[i, 1]}.mat");
                if (m != null)
                {
                    map[pairs[i, 0]] = m;
                }
            }
            return map;
        }

        private static Bounds ComputeBounds(Renderer[] renderers, out bool hasBounds)
        {
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            hasBounds = false;
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                if (!hasBounds)
                {
                    b = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    b.Encapsulate(r.bounds);
                }
            }
            return b;
        }

        private static Transform FindRecursive(Transform root, string targetName)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c.name == targetName) return c;
                Transform n = FindRecursive(c, targetName);
                if (n != null) return n;
            }
            return null;
        }
    }
}
