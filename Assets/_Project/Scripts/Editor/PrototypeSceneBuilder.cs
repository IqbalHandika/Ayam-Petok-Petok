using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CluckOfTheColosseum.Editor
{
    public static class PrototypeSceneBuilder
    {
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string ConfigsDir = "Assets/_Project/ScriptableObjects";
        private const string ScenesDir = "Assets/_Project/Scenes";

        private const string PlayerPrefabPath = PrefabsDir + "/PlayerRooster.prefab";
        private const string EnemyPrefabPath = PrefabsDir + "/EnemyRooster.prefab";
        private const string BossPrefabPath = PrefabsDir + "/BossRooster.prefab";
        private const string ArenaPrefabPath = PrefabsDir + "/Arena.prefab";
        private const string ArenaScenePath = ScenesDir + "/ArenaBattle.unity";

        [MenuItem("Cluck of the Colosseum/Build Prototype Assets & Scene")]
        public static void BuildAll()
        {
            EnsureDirectories();

            Material matPlayerBody = CreateOrUpdateMaterial("Mat_PlayerBody", new Color(0.95f, 0.92f, 0.84f), 0.1f, 0.35f, true);
            Material matEnemyBody = CreateOrUpdateMaterial("Mat_EnemyBody", new Color(0.78f, 0.22f, 0.18f), 0.1f, 0.35f, true);
            Material matBossBody = CreateOrUpdateMaterial("Mat_BossBody", new Color(0.16f, 0.15f, 0.18f), 0.2f, 0.45f, true);
            Material matBeak = CreateOrUpdateMaterial("Mat_Beak", new Color(0.98f, 0.65f, 0.12f), 0.05f, 0.45f, true);
            Material matCrest = CreateOrUpdateMaterial("Mat_Crest", new Color(0.9f, 0.12f, 0.14f), 0.05f, 0.3f, true);
            Material matGold = CreateOrUpdateMaterial("Mat_GoldArmor", new Color(0.92f, 0.74f, 0.22f), 0.85f, 0.65f, true);
            Material matBronze = CreateOrUpdateMaterial("Mat_BronzeArmor", new Color(0.62f, 0.42f, 0.24f), 0.7f, 0.5f, true);

            Material matArenaSand = CreateOrUpdateMaterial("Mat_ArenaSand", new Color(0.84f, 0.73f, 0.52f), 0f, 0.15f, false);
            Material matArenaRing = CreateOrUpdateMaterial("Mat_ArenaRing", new Color(0.74f, 0.58f, 0.38f), 0f, 0.12f, false);
            Material matArenaStone = CreateOrUpdateMaterial("Mat_ArenaStone", new Color(0.76f, 0.72f, 0.65f), 0f, 0.2f, false);
            Material matBanner = CreateOrUpdateMaterial("Mat_ArenaBanner", new Color(0.68f, 0.12f, 0.14f), 0f, 0.25f, false);

            GameObject playerPrefab = BuildRoosterPrefab(
                PlayerPrefabPath,
                "PlayerRooster",
                isPlayer: true,
                isBoss: false,
                bodyMat: matPlayerBody,
                beakMat: matBeak,
                crestMat: matCrest,
                armorMat: matGold);

            GameObject enemyPrefab = BuildRoosterPrefab(
                EnemyPrefabPath,
                "EnemyRooster",
                isPlayer: false,
                isBoss: false,
                bodyMat: matEnemyBody,
                beakMat: matBeak,
                crestMat: matCrest,
                armorMat: matBronze);

            GameObject bossPrefab = BuildRoosterPrefab(
                BossPrefabPath,
                "BossRooster",
                isPlayer: false,
                isBoss: true,
                bodyMat: matBossBody,
                beakMat: matBeak,
                crestMat: matCrest,
                armorMat: matGold);

            GameObject arenaPrefab = BuildArenaPrefab(
                ArenaPrefabPath,
                matArenaSand,
                matArenaRing,
                matArenaStone,
                matGold,
                matBanner);

            EnemyConfigSO wave1 = CreateOrUpdateEnemyConfig(
                ConfigsDir + "/Wave1_RookieRooster.asset",
                enemyName: "Rookie Rooster",
                subtitle: "Colosseum Initiate",
                prefab: enemyPrefab,
                isBoss: false,
                maxHP: 80f,
                lightDamage: 8f,
                heavyDamage: 18f,
                moveSpeed: 5.0f,
                scale: Vector3.one,
                tint: new Color(0.84f, 0.32f, 0.22f, 1f),
                applyTint: true,
                goldReward: 50,
                aggression: 0.45f,
                attackCooldown: 1.7f,
                preferredRange: 2.35f,
                telegraphDuration: 0.42f,
                recoverDuration: 0.72f,
                heavyChance: 0.28f,
                blockChance: 0.15f);

            EnemyConfigSO wave2 = CreateOrUpdateEnemyConfig(
                ConfigsDir + "/Wave2_ArmoredRooster.asset",
                enemyName: "Armored Rooster",
                subtitle: "Iron Feather Centurion",
                prefab: enemyPrefab,
                isBoss: false,
                maxHP: 135f,
                lightDamage: 12f,
                heavyDamage: 25f,
                moveSpeed: 5.4f,
                scale: new Vector3(1.15f, 1.15f, 1.15f),
                tint: new Color(0.35f, 0.42f, 0.52f, 1f),
                applyTint: true,
                goldReward: 85,
                aggression: 0.65f,
                attackCooldown: 1.35f,
                preferredRange: 2.5f,
                telegraphDuration: 0.40f,
                recoverDuration: 0.58f,
                heavyChance: 0.42f,
                blockChance: 0.32f);

            EnemyConfigSO wave3 = CreateOrUpdateEnemyConfig(
                ConfigsDir + "/Wave3_BossChampion.asset",
                enemyName: "Emperor Cluckius",
                subtitle: "Grand Champion of the Colosseum",
                prefab: bossPrefab,
                isBoss: true,
                maxHP: 220f,
                lightDamage: 16f,
                heavyDamage: 32f,
                moveSpeed: 5.8f,
                scale: new Vector3(1.35f, 1.35f, 1.35f),
                tint: new Color(0.16f, 0.15f, 0.18f, 1f),
                applyTint: false,
                goldReward: 150,
                aggression: 0.82f,
                attackCooldown: 1.15f,
                preferredRange: 2.85f,
                telegraphDuration: 0.40f,
                recoverDuration: 0.52f,
                heavyChance: 0.48f,
                blockChance: 0.35f);

            BuildArenaBattleScene(
                arenaPrefab,
                playerPrefab,
                enemyPrefab,
                new List<EnemyConfigSO> { wave1, wave2, wave3 });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PrototypeSceneBuilder] Built all Phase 1 & Phase 2 prefabs, ScriptableObjects, materials, and ArenaBattle.unity successfully.");
        }

        public static void BuildPrototypeFromBatchmode()
        {
            BuildAll();
        }

        private static void EnsureDirectories()
        {
            string[] dirs =
            {
                "Assets/_Project",
                "Assets/_Project/Art",
                MaterialsDir,
                PrefabsDir,
                ConfigsDir,
                ScenesDir
            };

            foreach (string dir in dirs)
            {
                if (!AssetDatabase.IsValidFolder(dir))
                {
                    int idx = dir.LastIndexOf('/');
                    string parent = dir.Substring(0, idx);
                    string folderName = dir.Substring(idx + 1);
                    AssetDatabase.CreateFolder(parent, folderName);
                }
            }
        }

        private static Material CreateOrUpdateMaterial(
            string matName,
            Color baseColor,
            float metallic,
            float smoothness,
            bool enableEmission)
        {
            string path = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                urpLit = Shader.Find("Standard");
            }

            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (enableEmission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildRoosterPrefab(
            string prefabPath,
            string rootName,
            bool isPlayer,
            bool isBoss,
            Material bodyMat,
            Material beakMat,
            Material crestMat,
            Material armorMat)
        {
            GameObject root = new GameObject(rootName);

            CharacterController cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.radius = isBoss ? 0.56f : 0.48f;
            cc.height = isBoss ? 1.9f : 1.75f;
            cc.minMoveDistance = 0.001f;

            FighterStats stats = root.AddComponent<FighterStats>();
            SerializedObject statsSo = new SerializedObject(stats);
            statsSo.FindProperty("team").enumValueIndex = isPlayer ? (int)FighterTeam.Player : (int)FighterTeam.Enemy;
            statsSo.FindProperty("fighterName").stringValue = isPlayer
                ? "Gladiator Cluck"
                : (isBoss ? "Emperor Cluckius" : "Arena Rooster");
            statsSo.FindProperty("maxHP").floatValue = isPlayer ? 100f : (isBoss ? 220f : 90f);
            statsSo.FindProperty("currentHP").floatValue = isPlayer ? 100f : (isBoss ? 220f : 90f);
            statsSo.FindProperty("maxStamina").floatValue = 100f;
            statsSo.FindProperty("currentStamina").floatValue = 100f;
            statsSo.FindProperty("staminaRegenRate").floatValue = isPlayer ? 24f : 28f;
            statsSo.FindProperty("staminaRegenDelay").floatValue = 0.8f;
            statsSo.FindProperty("lightDamage").floatValue = isPlayer ? 14f : (isBoss ? 16f : 10f);
            statsSo.FindProperty("heavyDamage").floatValue = isPlayer ? 30f : (isBoss ? 32f : 22f);
            statsSo.FindProperty("blockDamageReduction").floatValue = 0.7f;
            statsSo.FindProperty("moveSpeed").floatValue = isPlayer ? 6.8f : 5.2f;
            statsSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject hitboxOrigin = new GameObject("HitboxOrigin");
            hitboxOrigin.transform.SetParent(root.transform, false);
            hitboxOrigin.transform.localPosition = new Vector3(0f, 0.95f, isBoss ? 1.15f : 0.95f);

            Hitbox hitbox = root.AddComponent<Hitbox>();
            SerializedObject hitboxSo = new SerializedObject(hitbox);
            hitboxSo.FindProperty("hitboxOrigin").objectReferenceValue = hitboxOrigin.transform;
            hitboxSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;

            // Body capsule
            CreateVisualPrimitive(
                visualRoot.transform, "Body", PrimitiveType.Capsule,
                new Vector3(0f, 0.85f, 0f), Quaternion.Euler(8f, 0f, 0f), new Vector3(0.76f, 0.62f, 0.86f), bodyMat);

            // Head sphere
            CreateVisualPrimitive(
                visualRoot.transform, "Head", PrimitiveType.Sphere,
                new Vector3(0f, 1.48f, 0.24f), Quaternion.identity, new Vector3(0.48f, 0.48f, 0.48f), bodyMat);

            // Directional Beak pointing +Z
            CreateVisualPrimitive(
                visualRoot.transform, "Beak", PrimitiveType.Cube,
                new Vector3(0f, 1.45f, 0.58f), Quaternion.Euler(12f, 45f, 0f), new Vector3(0.2f, 0.16f, 0.34f), beakMat);

            // Rooster Comb / Crest on top of head
            CreateVisualPrimitive(
                visualRoot.transform, "CrestFront", PrimitiveType.Cube,
                new Vector3(0f, 1.77f, 0.32f), Quaternion.Euler(10f, 0f, 0f), new Vector3(0.1f, 0.22f, 0.16f), crestMat);
            CreateVisualPrimitive(
                visualRoot.transform, "CrestMid", PrimitiveType.Cube,
                new Vector3(0f, 1.82f, 0.18f), Quaternion.Euler(-5f, 0f, 0f), new Vector3(0.1f, 0.28f, 0.18f), crestMat);
            CreateVisualPrimitive(
                visualRoot.transform, "CrestBack", PrimitiveType.Cube,
                new Vector3(0f, 1.74f, 0.04f), Quaternion.Euler(-18f, 0f, 0f), new Vector3(0.1f, 0.2f, 0.16f), crestMat);

            // Wings
            CreateVisualPrimitive(
                visualRoot.transform, "LeftWing", PrimitiveType.Capsule,
                new Vector3(-0.46f, 0.92f, -0.02f), Quaternion.Euler(12f, 0f, 16f), new Vector3(0.18f, 0.36f, 0.48f), bodyMat);
            CreateVisualPrimitive(
                visualRoot.transform, "RightWing", PrimitiveType.Capsule,
                new Vector3(0.46f, 0.92f, -0.02f), Quaternion.Euler(12f, 0f, -16f), new Vector3(0.18f, 0.36f, 0.48f), bodyMat);

            // Tail Plumes (-Z)
            CreateVisualPrimitive(
                visualRoot.transform, "TailPlumeMain", PrimitiveType.Capsule,
                new Vector3(0f, 1.15f, -0.56f), Quaternion.Euler(-38f, 0f, 0f), new Vector3(0.24f, 0.46f, 0.24f), crestMat);

            // Legs
            CreateVisualPrimitive(
                visualRoot.transform, "LeftLeg", PrimitiveType.Cylinder,
                new Vector3(-0.18f, 0.26f, 0.02f), Quaternion.identity, new Vector3(0.12f, 0.26f, 0.12f), beakMat);
            CreateVisualPrimitive(
                visualRoot.transform, "RightLeg", PrimitiveType.Cylinder,
                new Vector3(0.18f, 0.26f, 0.02f), Quaternion.identity, new Vector3(0.12f, 0.26f, 0.12f), beakMat);

            // Gladiator Armor Accents
            CreateVisualPrimitive(
                visualRoot.transform, "GladiatorBelt", PrimitiveType.Cylinder,
                new Vector3(0f, 0.65f, 0f), Quaternion.identity, new Vector3(0.84f, 0.12f, 0.92f), armorMat);

            if (!isPlayer)
            {
                // Enemy/Boss Shoulder Pauldrons
                CreateVisualPrimitive(
                    visualRoot.transform, "LeftPauldron", PrimitiveType.Sphere,
                    new Vector3(-0.48f, 1.18f, 0.08f), Quaternion.identity, new Vector3(0.32f, 0.24f, 0.36f), armorMat);
                CreateVisualPrimitive(
                    visualRoot.transform, "RightPauldron", PrimitiveType.Sphere,
                    new Vector3(0.48f, 1.18f, 0.08f), Quaternion.identity, new Vector3(0.32f, 0.24f, 0.36f), armorMat);
            }

            if (isBoss)
            {
                // Boss Champion Crown / Horns & Cape
                CreateVisualPrimitive(
                    visualRoot.transform, "BossCrown", PrimitiveType.Cylinder,
                    new Vector3(0f, 1.72f, 0.22f), Quaternion.identity, new Vector3(0.54f, 0.09f, 0.54f), armorMat);
                CreateVisualPrimitive(
                    visualRoot.transform, "LeftHorn", PrimitiveType.Cube,
                    new Vector3(-0.34f, 1.86f, 0.24f), Quaternion.Euler(0f, 0f, 32f), new Vector3(0.1f, 0.34f, 0.1f), armorMat);
                CreateVisualPrimitive(
                    visualRoot.transform, "RightHorn", PrimitiveType.Cube,
                    new Vector3(0.34f, 1.86f, 0.24f), Quaternion.Euler(0f, 0f, -32f), new Vector3(0.1f, 0.34f, 0.1f), armorMat);
                CreateVisualPrimitive(
                    visualRoot.transform, "BossCape", PrimitiveType.Cube,
                    new Vector3(0f, 0.95f, -0.58f), Quaternion.Euler(14f, 0f, 0f), new Vector3(0.75f, 0.95f, 0.08f), crestMat);
            }

            CombatController combat = root.AddComponent<CombatController>();
            SerializedObject combatSo = new SerializedObject(combat);
            combatSo.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
            combatSo.FindProperty("hitbox").objectReferenceValue = hitbox;
            combatSo.ApplyModifiedPropertiesWithoutUndo();

            if (isPlayer)
            {
                root.AddComponent<PlayerController>();
            }
            else
            {
                root.AddComponent<EnemyAIController>();
            }

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static GameObject BuildArenaPrefab(
            string prefabPath,
            Material sandMat,
            Material ringMat,
            Material stoneMat,
            Material goldMat,
            Material bannerMat)
        {
            GameObject root = new GameObject("Arena");

            // Main circular Colosseum floor (radius 15m, top at y = 0)
            // Replace default CapsuleCollider (which inflates into a 15m-tall sphere when scaled to 30x0.5x30) with MeshCollider
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "ColosseumFloor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(30f, 0.5f, 30f);
            Collider defaultFloorCol = floor.GetComponent<Collider>();
            if (defaultFloorCol != null)
            {
                Object.DestroyImmediate(defaultFloorCol);
            }
            floor.AddComponent<MeshCollider>();
            floor.GetComponent<Renderer>().sharedMaterial = sandMat;

            // Inner ring guide visual
            CreateVisualPrimitive(
                root.transform, "InnerRingMark", PrimitiveType.Cylinder,
                new Vector3(0f, 0.01f, 0f), Quaternion.identity, new Vector3(23.5f, 0.01f, 23.5f), ringMat);
            CreateVisualPrimitive(
                root.transform, "InnerSandDisc", PrimitiveType.Cylinder,
                new Vector3(0f, 0.016f, 0f), Quaternion.identity, new Vector3(21.5f, 0.01f, 21.5f), sandMat);
            CreateVisualPrimitive(
                root.transform, "CenterEmblem", PrimitiveType.Cylinder,
                new Vector3(0f, 0.02f, 0f), Quaternion.identity, new Vector3(4.2f, 0.012f, 4.2f), goldMat);

            // Circular Colosseum wall ring with solid colliders
            GameObject wallGroup = new GameObject("RingWall");
            wallGroup.transform.SetParent(root.transform, false);

            const int segments = 24;
            const float wallRadius = 15.35f;
            float circumference = 2f * Mathf.PI * wallRadius;
            float segmentWidth = circumference / segments + 0.35f;

            for (int i = 0; i < segments; i++)
            {
                float angleDeg = i * (360f / segments);
                float angleRad = angleDeg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(angleRad) * wallRadius, 1.7f, Mathf.Cos(angleRad) * wallRadius);
                Quaternion rot = Quaternion.Euler(0f, angleDeg, 0f);

                GameObject wallSeg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wallSeg.name = $"WallSegment_{i:00}";
                wallSeg.transform.SetParent(wallGroup.transform, false);
                wallSeg.transform.localPosition = pos;
                wallSeg.transform.localRotation = rot;
                wallSeg.transform.localScale = new Vector3(segmentWidth, 3.6f, 1.1f);
                wallSeg.GetComponent<Renderer>().sharedMaterial = stoneMat;

                // Decorative Colosseum pillars & crimson banners every 2 segments
                if (i % 2 == 0)
                {
                    Vector3 pillarPos = new Vector3(Mathf.Sin(angleRad) * (wallRadius + 0.3f), 3.1f, Mathf.Cos(angleRad) * (wallRadius + 0.3f));
                    CreateVisualPrimitive(
                        wallGroup.transform, $"Pillar_{i:00}", PrimitiveType.Cylinder,
                        pillarPos, Quaternion.identity, new Vector3(1.1f, 3.1f, 1.1f), stoneMat);

                    Vector3 bannerPos = new Vector3(Mathf.Sin(angleRad) * (wallRadius - 0.62f), 2.1f, Mathf.Cos(angleRad) * (wallRadius - 0.62f));
                    CreateVisualPrimitive(
                        wallGroup.transform, $"Banner_{i:00}", PrimitiveType.Cube,
                        bannerPos, rot, new Vector3(1.15f, 1.9f, 0.08f), bannerMat);
                }
            }

            // Spawn markers
            GameObject playerSpawn = new GameObject("PlayerSpawn");
            playerSpawn.transform.SetParent(root.transform, false);
            playerSpawn.transform.localPosition = new Vector3(0f, 0.05f, -5.5f);
            playerSpawn.transform.localRotation = Quaternion.identity;

            GameObject enemySpawn = new GameObject("EnemySpawn");
            enemySpawn.transform.SetParent(root.transform, false);
            enemySpawn.transform.localPosition = new Vector3(0f, 0.05f, 5.5f);
            enemySpawn.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static EnemyConfigSO CreateOrUpdateEnemyConfig(
            string assetPath,
            string enemyName,
            string subtitle,
            GameObject prefab,
            bool isBoss,
            float maxHP,
            float lightDamage,
            float heavyDamage,
            float moveSpeed,
            Vector3 scale,
            Color tint,
            bool applyTint,
            int goldReward,
            float aggression,
            float attackCooldown,
            float preferredRange,
            float telegraphDuration,
            float recoverDuration,
            float heavyChance,
            float blockChance)
        {
            EnemyConfigSO asset = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<EnemyConfigSO>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            asset.enemyName = enemyName;
            asset.subtitle = subtitle;
            asset.enemyPrefab = prefab;
            asset.isBoss = isBoss;
            asset.maxHP = maxHP;
            asset.lightDamage = lightDamage;
            asset.heavyDamage = heavyDamage;
            asset.moveSpeed = moveSpeed;
            asset.scale = scale;
            asset.bodyTint = tint;
            asset.applyBodyTint = applyTint;
            asset.goldReward = goldReward;
            asset.aggression = aggression;
            asset.attackCooldown = attackCooldown;
            asset.preferredCombatRange = preferredRange;
            asset.telegraphDuration = telegraphDuration;
            asset.recoverDuration = recoverDuration;
            asset.heavyAttackChance = heavyChance;
            asset.blockReactionChance = blockChance;

            asset.phase2HealthThreshold = 0.5f;
            asset.phase2CooldownMultiplier = 0.62f;
            asset.phase2SpeedMultiplier = 1.22f;
            asset.phase2RecoverMultiplier = 0.72f;
            asset.shockwaveDamage = 34f;
            asset.shockwaveRadius = 5.0f;
            asset.shockwaveCooldown = 6.0f;
            asset.shockwaveTelegraphDuration = 0.55f;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void BuildArenaBattleScene(
            GameObject arenaPrefab,
            GameObject playerPrefab,
            GameObject defaultEnemyPrefab,
            List<EnemyConfigSO> waveConfigs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Warm Colosseum lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.65f, 0.58f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.31f, 0.22f);

            GameObject sunObj = new GameObject("Directional Light");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.82f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(50f, -32f, 0f);
            sunObj.AddComponent<UniversalAdditionalLightData>();

            // Arena instance
            GameObject arenaInstance = (GameObject)PrefabUtility.InstantiatePrefab(arenaPrefab, scene);
            arenaInstance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Transform playerSpawn = arenaInstance.transform.Find("PlayerSpawn");
            Transform enemySpawn = arenaInstance.transform.Find("EnemySpawn");

            // Player instance
            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            if (playerSpawn != null)
            {
                playerInstance.transform.SetPositionAndRotation(playerSpawn.position, playerSpawn.rotation);
            }
            else
            {
                playerInstance.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -5.5f), Quaternion.identity);
            }

            PlayerController playerController = playerInstance.GetComponent<PlayerController>();

            // Main Camera with ArenaCameraController
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 150f;
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>();
            camObj.transform.SetPositionAndRotation(new Vector3(0f, 7.5f, -14f), Quaternion.Euler(26f, 0f, 0f));

            ArenaCameraController arenaCam = camObj.AddComponent<ArenaCameraController>();
            SerializedObject camSo = new SerializedObject(arenaCam);
            camSo.FindProperty("playerTarget").objectReferenceValue = playerInstance.transform;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            // GameManager + UpgradeManager + PrototypeDebugOverlay
            GameObject gmObj = new GameObject("GameManager");
            UpgradeManager upgradeMgr = gmObj.AddComponent<UpgradeManager>();
            GameManager gm = gmObj.AddComponent<GameManager>();
            gmObj.AddComponent<PrototypeDebugOverlay>();

            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("playerController").objectReferenceValue = playerController;
            gmSo.FindProperty("arenaCamera").objectReferenceValue = arenaCam;
            gmSo.FindProperty("upgradeManager").objectReferenceValue = upgradeMgr;
            gmSo.FindProperty("playerSpawnPoint").objectReferenceValue = playerSpawn;
            gmSo.FindProperty("enemySpawnPoint").objectReferenceValue = enemySpawn;
            gmSo.FindProperty("defaultEnemyPrefab").objectReferenceValue = defaultEnemyPrefab;
            gmSo.FindProperty("autoStartOnSceneLoad").boolValue = true;

            SerializedProperty wavesProp = gmSo.FindProperty("waveConfigs");
            wavesProp.arraySize = waveConfigs.Count;
            for (int i = 0; i < waveConfigs.Count; i++)
            {
                wavesProp.GetArrayElementAtIndex(i).objectReferenceValue = waveConfigs[i];
            }
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ArenaScenePath);
            AddSceneToBuildSettings(ArenaScenePath);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool exists = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    scenes[i].enabled = true;
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject CreateVisualPrimitive(
            Transform parent,
            string objName,
            PrimitiveType type,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = objName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && mat != null)
            {
                rend.sharedMaterial = mat;
            }

            return go;
        }
    }
}
