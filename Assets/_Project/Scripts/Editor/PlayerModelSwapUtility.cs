using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CluckOfTheColosseum.Editor
{
    public static class PlayerModelSwapUtility
    {
        private const string ModelFbxPath = "Assets/_Project/Art/Models/PlayerRooster.fbx";
        private const string BossModelFbxPath = "Assets/_Project/Art/Models/BossRooster.fbx";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/PlayerRooster.prefab";
        private const string EnemyPrefabPath = "Assets/_Project/Prefabs/EnemyRooster.prefab";
        private const string BossPrefabPath = "Assets/_Project/Prefabs/BossRooster.prefab";
        private const string ExtractedMaterialsDir = "Assets/_Project/Art/Materials/PlayerRooster";
        private const string EnemyMaterialsDir = "Assets/_Project/Art/Materials/EnemyRooster";
        private const string BossMaterialsDir = "Assets/_Project/Art/Materials/BossRooster";
        private const string Wave1ConfigPath = "Assets/_Project/ScriptableObjects/Wave1_RookieRooster.asset";
        private const string Wave2ConfigPath = "Assets/_Project/ScriptableObjects/Wave2_ArmoredRooster.asset";
        private const string Wave3ConfigPath = "Assets/_Project/ScriptableObjects/Wave3_BossChampion.asset";

        [MenuItem("Cluck of the Colosseum/Swap PlayerRooster Visual with 3D FBX")]
        public static void SwapPlayerRoosterVisual()
        {
            if (!File.Exists(ModelFbxPath))
            {
                Debug.LogError($"[PlayerModelSwapUtility] Missing FBX at {ModelFbxPath}");
                return;
            }

            EnsureFolder(ExtractedMaterialsDir);

            // Configure FBX importer cleanly for Unity URP
            AssetDatabase.ImportAsset(ModelFbxPath, ImportAssetOptions.ForceUpdate);
            ModelImporter importer = AssetImporter.GetAtPath(ModelFbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.globalScale = 1f;
                importer.useFileScale = true;
                importer.bakeAxisConversion = false;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.SaveAndReimport();
            }

            // Extract embedded materials to URP Lit assets with _EMISSION enabled for hit flash
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(ModelFbxPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            bool remappedAny = false;

            foreach (Object sub in subAssets)
            {
                if (sub is Material embeddedMat)
                {
                    string matPath = $"{ExtractedMaterialsDir}/{embeddedMat.name}.mat";
                    Material matAsset = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (matAsset == null)
                    {
                        matAsset = new Material(embeddedMat);
                        AssetDatabase.CreateAsset(matAsset, matPath);
                    }
                    else
                    {
                        matAsset.CopyPropertiesFromMaterial(embeddedMat);
                    }

                    if (urpLit != null && matAsset.shader != urpLit)
                    {
                        Color col = matAsset.HasProperty("_BaseColor")
                            ? matAsset.GetColor("_BaseColor")
                            : (matAsset.HasProperty("_Color") ? matAsset.GetColor("_Color") : Color.white);
                        float metallic = matAsset.HasProperty("_Metallic") ? matAsset.GetFloat("_Metallic") : 0f;
                        float smoothness = matAsset.HasProperty("_Smoothness") ? matAsset.GetFloat("_Smoothness") : 0.45f;
                        matAsset.shader = urpLit;
                        matAsset.SetColor("_BaseColor", col);
                        matAsset.SetFloat("_Metallic", metallic);
                        matAsset.SetFloat("_Smoothness", smoothness);
                    }

                    matAsset.EnableKeyword("_EMISSION");
                    matAsset.SetColor("_EmissionColor", Color.black);
                    matAsset.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    EditorUtility.SetDirty(matAsset);

                    if (importer != null)
                    {
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), matAsset);
                        remappedAny = true;
                    }
                }
            }

            if (remappedAny && importer != null)
            {
                importer.SaveAndReimport();
            }

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError("[PlayerModelSwapUtility] Failed to load PlayerRooster.fbx as GameObject.");
                return;
            }

            // Swap PlayerRooster.prefab -> VisualRoot contents cleanly without breaking any scripts!
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[PlayerModelSwapUtility] Failed to open prefab at {PlayerPrefabPath}");
                return;
            }

            try
            {
                Transform visualRoot = prefabRoot.transform.Find("VisualRoot");
                if (visualRoot == null)
                {
                    GameObject vrObj = new GameObject("VisualRoot");
                    vrObj.transform.SetParent(prefabRoot.transform, false);
                    visualRoot = vrObj.transform;
                }

                // Clear old primitive children inside VisualRoot
                for (int i = visualRoot.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(visualRoot.GetChild(i).gameObject);
                }

                // Instantiate the 3D FBX inside VisualRoot
                GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset, visualRoot);
                modelInstance.name = "PlayerRooster_3D";
                modelInstance.transform.localPosition = Vector3.zero;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one;

                // Ensure zero stray colliders on visual mesh
                foreach (Collider c in modelInstance.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(c);
                }

                // Auto-orient check: verify upright (+Y) and facing +Z (RightWing=+X, LeftWing=-X, tail behind at -Z)
                Renderer[] renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
                Transform headT = FindRecursive(modelInstance.transform, "Head");
                Transform leftWingT = FindRecursive(modelInstance.transform, "LeftWing");
                Transform rightWingT = FindRecursive(modelInstance.transform, "RightWing");

                // Fix Z-up lying flat if needed
                if (headT != null && headT.position.y < 0.8f && Mathf.Abs(headT.position.z) > 1.0f)
                {
                    float pitchFix = headT.position.z > 0f ? -90f : 90f;
                    modelInstance.transform.localRotation = Quaternion.Euler(pitchFix, 0f, 0f) * modelInstance.transform.localRotation;
                    Debug.Log($"[PlayerModelSwapUtility] Applied upright pitch fix ({pitchFix} deg X).");
                }

                // Ensure facing +Z: RightWing must be at +X, LeftWing at -X
                if (leftWingT != null && rightWingT != null && leftWingT.position.x > rightWingT.position.x)
                {
                    modelInstance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * modelInstance.transform.localRotation;
                    Debug.Log("[PlayerModelSwapUtility] Applied 180 deg Y facing fix so beak faces +Z, RightWing=+X, LeftWing=-X.");
                }

                // Recompute world bounds and ground feet cleanly at y = 0
                Bounds totalBounds = ComputeHierarchyBounds(renderers, out bool hasBounds);
                if (hasBounds && Mathf.Abs(totalBounds.min.y) > 0.002f)
                {
                    modelInstance.transform.localPosition += new Vector3(0f, -totalBounds.min.y, 0f);
                    totalBounds = ComputeHierarchyBounds(renderers, out hasBounds);
                }

                // Re-wire CombatController.visualRoot cleanly
                CombatController combat = prefabRoot.GetComponent<CombatController>();
                if (combat != null)
                {
                    SerializedObject combatSo = new SerializedObject(combat);
                    combatSo.FindProperty("visualRoot").objectReferenceValue = visualRoot;
                    combatSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // Log full diagnostic verification
                Debug.Log(
                    $"[PlayerModelSwapUtility] Swapped PlayerRooster VisualRoot successfully! " +
                    $"Bounds min={totalBounds.min:F3}, max={totalBounds.max:F3}, size={totalBounds.size:F3} | " +
                    $"LeftWing.x={(leftWingT != null ? leftWingT.position.x.ToString("F3") : "null")}, " +
                    $"RightWing.x={(rightWingT != null ? rightWingT.position.x.ToString("F3") : "null")}, " +
                    $"Head.pos={(headT != null ? headT.position.ToString("F3") : "null")}, " +
                    $"Renderers={renderers.Length}");

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Cluck of the Colosseum/Swap EnemyRooster Visual (Muted Recolor)")]
        public static void SwapEnemyRoosterRecolor()
        {
            if (!File.Exists(ModelFbxPath))
            {
                Debug.LogError($"[PlayerModelSwapUtility] Missing FBX at {ModelFbxPath}");
                return;
            }

            EnsureFolder(EnemyMaterialsDir);

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError("[PlayerModelSwapUtility] Failed to load PlayerRooster.fbx.");
                return;
            }

            // Create muted, desaturated grunt palette so minions look grounded and do not outshine MC
            Dictionary<string, Material> recolorMap = new Dictionary<string, Material>
            {
                ["Mat_Rooster_Maroon"]      = CreateOrUpdateUrpMat("Mat_Enemy_Body",        "#574F4B", 0.00f, 0.28f),
                ["Mat_Rooster_MaroonDark"]  = CreateOrUpdateUrpMat("Mat_Enemy_BodyDark",    "#3A3431", 0.00f, 0.25f),
                ["Mat_Rooster_Gold"]        = CreateOrUpdateUrpMat("Mat_Enemy_Neck",        "#8C7F6B", 0.00f, 0.30f),
                ["Mat_Rooster_GoldBright"]  = CreateOrUpdateUrpMat("Mat_Enemy_NeckLight",   "#9E927E", 0.00f, 0.32f),
                ["Mat_Rooster_Comb"]        = CreateOrUpdateUrpMat("Mat_Enemy_Comb",        "#873C3B", 0.00f, 0.35f),
                ["Mat_Rooster_Beak"]        = CreateOrUpdateUrpMat("Mat_Enemy_Beak",        "#9E7B4D", 0.00f, 0.38f),
                ["Mat_Rooster_EyeWhite"]    = CreateOrUpdateUrpMat("Mat_Enemy_EyeWhite",    "#E3DFD5", 0.00f, 0.55f),
                ["Mat_Rooster_EyePupil"]    = CreateOrUpdateUrpMat("Mat_Enemy_EyePupil",    "#181618", 0.00f, 0.80f),
                ["Mat_Rooster_Bronze"]      = CreateOrUpdateUrpMat("Mat_Enemy_IronHelmet",  "#5A5E63", 0.65f, 0.42f),
                ["Mat_Rooster_BronzeDark"]  = CreateOrUpdateUrpMat("Mat_Enemy_IronDark",    "#3E4145", 0.60f, 0.36f),
                ["Mat_Rooster_Leather"]     = CreateOrUpdateUrpMat("Mat_Enemy_Leather",     "#473B31", 0.02f, 0.26f),
                ["Mat_Rooster_LeatherDark"] = CreateOrUpdateUrpMat("Mat_Enemy_LeatherDark", "#302720", 0.02f, 0.22f),
                ["Mat_Rooster_Brass"]       = CreateOrUpdateUrpMat("Mat_Enemy_Pewter",      "#707375", 0.55f, 0.40f),
                ["Mat_Rooster_LegTan"]      = CreateOrUpdateUrpMat("Mat_Enemy_LegTan",      "#86725A", 0.00f, 0.32f),
                ["Mat_Rooster_Claw"]        = CreateOrUpdateUrpMat("Mat_Enemy_Claw",        "#2E2620", 0.00f, 0.45f),
                ["Mat_Rooster_Steel"]       = CreateOrUpdateUrpMat("Mat_Enemy_Spur",        "#6C7177", 0.75f, 0.50f),
            };

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[PlayerModelSwapUtility] Failed to open prefab at {EnemyPrefabPath}");
                return;
            }

            try
            {
                Transform visualRoot = prefabRoot.transform.Find("VisualRoot");
                if (visualRoot == null)
                {
                    GameObject vrObj = new GameObject("VisualRoot");
                    vrObj.transform.SetParent(prefabRoot.transform, false);
                    visualRoot = vrObj.transform;
                }

                for (int i = visualRoot.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(visualRoot.GetChild(i).gameObject);
                }

                GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset, visualRoot);
                modelInstance.name = "EnemyRooster_3D";
                modelInstance.transform.localPosition = Vector3.zero;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one;

                foreach (Collider c in modelInstance.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(c);
                }

                Renderer[] renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
                int swappedSlots = 0;

                foreach (Renderer r in renderers)
                {
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && recolorMap.TryGetValue(mats[i].name, out Material replacement))
                        {
                            mats[i] = replacement;
                            swappedSlots++;
                        }
                    }
                    r.sharedMaterials = mats;
                }

                // Orient check & ground feet at y = 0
                Transform headT = FindRecursive(modelInstance.transform, "Head");
                Transform leftWingT = FindRecursive(modelInstance.transform, "LeftWing");
                Transform rightWingT = FindRecursive(modelInstance.transform, "RightWing");

                if (headT != null && headT.position.y < 0.8f && Mathf.Abs(headT.position.z) > 1.0f)
                {
                    float pitchFix = headT.position.z > 0f ? -90f : 90f;
                    modelInstance.transform.localRotation = Quaternion.Euler(pitchFix, 0f, 0f) * modelInstance.transform.localRotation;
                }

                if (leftWingT != null && rightWingT != null && leftWingT.position.x > rightWingT.position.x)
                {
                    modelInstance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * modelInstance.transform.localRotation;
                }

                Bounds totalBounds = ComputeHierarchyBounds(renderers, out bool hasBounds);
                if (hasBounds && Mathf.Abs(totalBounds.min.y) > 0.002f)
                {
                    modelInstance.transform.localPosition += new Vector3(0f, -totalBounds.min.y, 0f);
                    totalBounds = ComputeHierarchyBounds(renderers, out hasBounds);
                }

                CombatController combat = prefabRoot.GetComponent<CombatController>();
                if (combat != null)
                {
                    SerializedObject combatSo = new SerializedObject(combat);
                    combatSo.FindProperty("visualRoot").objectReferenceValue = visualRoot;
                    combatSo.ApplyModifiedPropertiesWithoutUndo();
                }

                Debug.Log(
                    $"[PlayerModelSwapUtility] Swapped EnemyRooster VisualRoot with muted recolor! " +
                    $"RemappedSlots={swappedSlots}, Renderers={renderers.Length}, Bounds min={totalBounds.min:F3}, max={totalBounds.max:F3}");

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, EnemyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            // Disable flat bodyTint override on Wave 1 & Wave 2 so multi-material recolor stays crisp
            DisableBodyTint(Wave1ConfigPath);
            DisableBodyTint(Wave2ConfigPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Cluck of the Colosseum/Swap BossRooster Visual with 3D FBX")]
        public static void SwapBossRoosterVisual()
        {
            if (!File.Exists(BossModelFbxPath))
            {
                Debug.LogError($"[PlayerModelSwapUtility] Missing Boss FBX at {BossModelFbxPath}");
                return;
            }

            EnsureFolder(BossMaterialsDir);

            AssetDatabase.ImportAsset(BossModelFbxPath, ImportAssetOptions.ForceUpdate);
            ModelImporter importer = AssetImporter.GetAtPath(BossModelFbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.globalScale = 1f;
                importer.useFileScale = true;
                importer.bakeAxisConversion = false;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.SaveAndReimport();
            }

            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(BossModelFbxPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            bool remappedAny = false;
            int extractedCount = 0;

            foreach (Object sub in subAssets)
            {
                if (sub is Material embeddedMat)
                {
                    string matPath = $"{BossMaterialsDir}/{embeddedMat.name}.mat";
                    Material matAsset = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (matAsset == null)
                    {
                        matAsset = new Material(embeddedMat);
                        AssetDatabase.CreateAsset(matAsset, matPath);
                    }
                    else
                    {
                        matAsset.CopyPropertiesFromMaterial(embeddedMat);
                    }

                    if (urpLit != null && matAsset.shader != urpLit)
                    {
                        Color col = matAsset.HasProperty("_BaseColor")
                            ? matAsset.GetColor("_BaseColor")
                            : (matAsset.HasProperty("_Color") ? matAsset.GetColor("_Color") : Color.white);
                        float metallic = matAsset.HasProperty("_Metallic") ? matAsset.GetFloat("_Metallic") : 0f;
                        float smoothness = matAsset.HasProperty("_Smoothness") ? matAsset.GetFloat("_Smoothness") : 0.45f;
                        matAsset.shader = urpLit;
                        matAsset.SetColor("_BaseColor", col);
                        matAsset.SetFloat("_Metallic", metallic);
                        matAsset.SetFloat("_Smoothness", smoothness);
                    }

                    matAsset.EnableKeyword("_EMISSION");
                    matAsset.SetColor("_EmissionColor", Color.black);
                    matAsset.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    EditorUtility.SetDirty(matAsset);

                    if (importer != null)
                    {
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), matAsset);
                        remappedAny = true;
                        extractedCount++;
                    }
                }
            }

            if (remappedAny && importer != null)
            {
                importer.SaveAndReimport();
            }

            GameObject bossFbx = AssetDatabase.LoadAssetAtPath<GameObject>(BossModelFbxPath);
            if (bossFbx == null)
            {
                Debug.LogError("[PlayerModelSwapUtility] Failed to load BossRooster.fbx as GameObject.");
                return;
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(BossPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[PlayerModelSwapUtility] Failed to open prefab at {BossPrefabPath}");
                return;
            }

            try
            {
                Transform visualRoot = prefabRoot.transform.Find("VisualRoot");
                if (visualRoot == null)
                {
                    GameObject vrObj = new GameObject("VisualRoot");
                    vrObj.transform.SetParent(prefabRoot.transform, false);
                    visualRoot = vrObj.transform;
                }

                for (int i = visualRoot.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(visualRoot.GetChild(i).gameObject);
                }

                GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(bossFbx, visualRoot);
                modelInstance.name = "BossRooster_3D";
                modelInstance.transform.localPosition = Vector3.zero;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one;

                foreach (Collider c in modelInstance.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(c);
                }

                Renderer[] renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
                Transform headT = FindRecursive(modelInstance.transform, "Head");
                Transform leftWingT = FindRecursive(modelInstance.transform, "LeftWing");
                Transform rightWingT = FindRecursive(modelInstance.transform, "RightWing");

                if (headT != null && headT.position.y < 0.8f && Mathf.Abs(headT.position.z) > 1.0f)
                {
                    float pitchFix = headT.position.z > 0f ? -90f : 90f;
                    modelInstance.transform.localRotation = Quaternion.Euler(pitchFix, 0f, 0f) * modelInstance.transform.localRotation;
                }

                if (leftWingT != null && rightWingT != null && leftWingT.position.x > rightWingT.position.x)
                {
                    modelInstance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * modelInstance.transform.localRotation;
                }

                Bounds totalBounds = ComputeHierarchyBounds(renderers, out bool hasBounds);
                if (hasBounds && Mathf.Abs(totalBounds.min.y) > 0.002f)
                {
                    modelInstance.transform.localPosition += new Vector3(0f, -totalBounds.min.y, 0f);
                    totalBounds = ComputeHierarchyBounds(renderers, out hasBounds);
                }

                CombatController combat = prefabRoot.GetComponent<CombatController>();
                if (combat != null)
                {
                    SerializedObject combatSo = new SerializedObject(combat);
                    combatSo.FindProperty("visualRoot").objectReferenceValue = visualRoot;
                    combatSo.ApplyModifiedPropertiesWithoutUndo();
                }

                Debug.Log(
                    $"[PlayerModelSwapUtility] Swapped BossRooster VisualRoot successfully! " +
                    $"Materials={extractedCount}, Renderers={renderers.Length}, Bounds min={totalBounds.min:F3}, max={totalBounds.max:F3}, " +
                    $"LeftWing.x={(leftWingT != null ? leftWingT.position.x.ToString("F3") : "null")}, " +
                    $"RightWing.x={(rightWingT != null ? rightWingT.position.x.ToString("F3") : "null")}, " +
                    $"Head.pos={(headT != null ? headT.position.ToString("F3") : "null")}");

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, BossPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            DisableBodyTint(Wave3ConfigPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Cluck of the Colosseum/Apply Colosseum Sand Texture")]
        public static void ApplyColosseumSandTexture()
        {
            const string sandTexPath = "Assets/_Project/Art/Textures/Tex_ColosseumSand_Albedo.png";
            const string sandMatPath = "Assets/_Project/Art/Materials/Mat_ArenaSand.mat";
            const string ringMatPath = "Assets/_Project/Art/Materials/Mat_ArenaRing.mat";

            if (!File.Exists(sandTexPath))
            {
                Debug.LogError($"[PlayerModelSwapUtility] Missing sand texture at {sandTexPath}");
                return;
            }

            AssetDatabase.ImportAsset(sandTexPath, ImportAssetOptions.ForceUpdate);
            TextureImporter texImporter = AssetImporter.GetAtPath(sandTexPath) as TextureImporter;
            if (texImporter != null)
            {
                texImporter.textureType = TextureImporterType.Default;
                texImporter.wrapMode = TextureWrapMode.Repeat;
                texImporter.anisoLevel = 8;
                texImporter.mipmapEnabled = true;
                texImporter.SaveAndReimport();
            }

            Texture2D sandTex = AssetDatabase.LoadAssetAtPath<Texture2D>(sandTexPath);
            if (sandTex == null)
            {
                Debug.LogError("[PlayerModelSwapUtility] Failed to load Tex_ColosseumSand_Albedo.png");
                return;
            }

            Material sandMat = AssetDatabase.LoadAssetAtPath<Material>(sandMatPath);
            if (sandMat != null)
            {
                sandMat.SetTexture("_BaseMap", sandTex);
                sandMat.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
                sandMat.SetColor("_BaseColor", Color.white);
                sandMat.SetFloat("_Smoothness", 0.12f);
                EditorUtility.SetDirty(sandMat);
            }

            Material ringMat = AssetDatabase.LoadAssetAtPath<Material>(ringMatPath);
            if (ringMat != null)
            {
                ringMat.SetTexture("_BaseMap", sandTex);
                ringMat.SetTextureScale("_BaseMap", new Vector2(2.5f, 2.5f));
                ringMat.SetColor("_BaseColor", new Color(0.84f, 0.72f, 0.58f, 1f));
                ringMat.SetFloat("_Smoothness", 0.10f);
                EditorUtility.SetDirty(ringMat);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PlayerModelSwapUtility] Applied seamless Tex_ColosseumSand_Albedo to Mat_ArenaSand & Mat_ArenaRing (Repeat, Tiling 3x3).");
        }

        [MenuItem("Cluck of the Colosseum/Apply Colosseum Stone Wall Texture")]
        public static void ApplyColosseumStoneWallTexture()
        {
            const string wallTexPath = "Assets/_Project/Art/Textures/Tex_ColosseumStoneWall_Albedo.png";
            const string stoneMatPath = "Assets/_Project/Art/Materials/Mat_ArenaStone.mat";

            if (!File.Exists(wallTexPath))
            {
                Debug.LogError($"[PlayerModelSwapUtility] Missing stone wall texture at {wallTexPath}");
                return;
            }

            AssetDatabase.ImportAsset(wallTexPath, ImportAssetOptions.ForceUpdate);
            TextureImporter texImporter = AssetImporter.GetAtPath(wallTexPath) as TextureImporter;
            if (texImporter != null)
            {
                texImporter.textureType = TextureImporterType.Default;
                texImporter.wrapMode = TextureWrapMode.Repeat;
                texImporter.anisoLevel = 8;
                texImporter.mipmapEnabled = true;
                texImporter.SaveAndReimport();
            }

            Texture2D wallTex = AssetDatabase.LoadAssetAtPath<Texture2D>(wallTexPath);
            if (wallTex == null)
            {
                Debug.LogError("[PlayerModelSwapUtility] Failed to load Tex_ColosseumStoneWall_Albedo.png");
                return;
            }

            Material stoneMat = AssetDatabase.LoadAssetAtPath<Material>(stoneMatPath);
            if (stoneMat != null)
            {
                stoneMat.SetTexture("_BaseMap", wallTex);
                stoneMat.SetTextureScale("_BaseMap", new Vector2(1.2f, 1.0f));
                stoneMat.SetColor("_BaseColor", Color.white);
                stoneMat.SetFloat("_Smoothness", 0.16f);
                EditorUtility.SetDirty(stoneMat);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PlayerModelSwapUtility] Applied seamless Tex_ColosseumStoneWall_Albedo to Mat_ArenaStone (Repeat, Tiling 1.2x1).");
        }

        private static Material CreateOrUpdateUrpMat(string matName, string hexColor, float metallic, float smoothness)
        {
            string path = $"{EnemyMaterialsDir}/{matName}.mat";
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = urpLit;
            }

            if (ColorUtility.TryParseHtmlString(hexColor, out Color col))
            {
                mat.SetColor("_BaseColor", col);
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void DisableBodyTint(string assetPath)
        {
            EnemyConfigSO cfg = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>(assetPath);
            if (cfg != null)
            {
                cfg.applyBodyTint = false;
                EditorUtility.SetDirty(cfg);
            }
        }

        private static Bounds ComputeHierarchyBounds(Renderer[] renderers, out bool hasBounds)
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

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            int idx = folderPath.LastIndexOf('/');
            string parent = folderPath.Substring(0, idx);
            string name = folderPath.Substring(idx + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
