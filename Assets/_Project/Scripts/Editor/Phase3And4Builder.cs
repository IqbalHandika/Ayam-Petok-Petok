using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CluckOfTheColosseum.Editor
{
    public static class Phase3And4Builder
    {
        private const string UiDir = "Assets/_Project/Art/UI";
        private const string FeatherTexPath = "Assets/_Project/Art/Textures/Tex_FeatherParticle.png";
        private const string FeatherMatPath = "Assets/_Project/Art/Materials/Mat_FeatherParticle.mat";

        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/PlayerRooster.prefab";
        private const string EnemyPrefabPath = "Assets/_Project/Prefabs/EnemyRooster.prefab";
        private const string BossPrefabPath = "Assets/_Project/Prefabs/BossRooster.prefab";
        private const string ArenaPrefabPath = "Assets/_Project/Prefabs/Arena.prefab";

        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string ArenaScenePath = "Assets/_Project/Scenes/ArenaBattle.unity";

        private static Font cachedFont;
        private static Sprite cachedWhiteSprite;

        [MenuItem("Cluck of the Colosseum/Build Phase 3 & 4 (UI, MainMenu, Audio, Feather VFX)")]
        public static void BuildPhase3And4()
        {
            ConfigureUiSprites();
            Material featherMat = BuildFeatherParticleMaterial();

            AttachFeatherVfxToPrefab(
                PlayerPrefabPath,
                new Color(0.76f, 0.16f, 0.19f, 1f),
                new Color(0.95f, 0.72f, 0.24f, 1f),
                burstCount: 18);

            AttachFeatherVfxToPrefab(
                EnemyPrefabPath,
                new Color(0.42f, 0.38f, 0.35f, 1f),
                new Color(0.68f, 0.62f, 0.52f, 1f),
                burstCount: 16);

            AttachFeatherVfxToPrefab(
                BossPrefabPath,
                new Color(0.14f, 0.16f, 0.20f, 1f),
                new Color(0.80f, 0.84f, 0.90f, 1f),
                burstCount: 24);

            BuildArenaHudAndAudio();
            BuildMainMenuScene();
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            VerifyIntegrity();
            Debug.Log("[Phase3And4Builder] Phase 3 & Phase 4 build complete: FeatherBurstVFX, ArenaBattle HUD, AudioManager, MainMenu.unity all wired and verified.");
        }

        private static void ConfigureUiSprites()
        {
            if (!Directory.Exists(UiDir))
            {
                return;
            }

            string[] files = Directory.GetFiles(UiDir, "*.png");
            foreach (string file in files)
            {
                string assetPath = file.Replace('\\', '/');
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.SaveAndReimport();
                }
            }
        }

        private static Material BuildFeatherParticleMaterial()
        {
            if (File.Exists(FeatherTexPath))
            {
                AssetDatabase.ImportAsset(FeatherTexPath, ImportAssetOptions.ForceUpdate);
                TextureImporter ti = AssetImporter.GetAtPath(FeatherTexPath) as TextureImporter;
                if (ti != null)
                {
                    ti.textureType = TextureImporterType.Default;
                    ti.alphaIsTransparency = true;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.SaveAndReimport();
                }
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Particles/Standard Unlit");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(FeatherMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, FeatherMatPath);
            }
            else
            {
                mat.shader = shader;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(FeatherTexPath);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex"))
                {
                    mat.SetTexture("_MainTex", tex);
                }
            }

            // Configure URP Particles Unlit for crisp alpha-blended transparency
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);     // Alpha
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Off);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void AttachFeatherVfxToPrefab(string prefabPath, Color primaryFeather, Color secondaryFeather, short burstCount)
        {
            Material featherMat = AssetDatabase.LoadAssetAtPath<Material>(FeatherMatPath);
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
            {
                Debug.LogError($"[Phase3And4Builder] Missing prefab: {prefabPath}");
                return;
            }

            try
            {
                Transform existing = root.transform.Find("FeatherBurstVFX");
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }

                GameObject vfxObj = new GameObject("FeatherBurstVFX");
                vfxObj.transform.SetParent(root.transform, false);
                vfxObj.transform.localPosition = new Vector3(0f, 0.95f, 0f);

                ParticleSystem ps = vfxObj.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.5f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 6.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.38f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(primaryFeather, secondaryFeather);
                main.gravityModifier = 0.42f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 80;

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, burstCount) });

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.42f;

                var limitVel = ps.limitVelocityOverLifetime;
                limitVel.enabled = true;
                limitVel.limit = 2.6f;
                limitVel.dampen = 0.16f;

                var rotOverLife = ps.rotationOverLifetime;
                rotOverLife.enabled = true;
                rotOverLife.z = new ParticleSystem.MinMaxCurve(-240f * Mathf.Deg2Rad, 240f * Mathf.Deg2Rad);

                var colOverLife = ps.colorOverLifetime;
                colOverLife.enabled = true;
                Gradient fadeGrad = new Gradient();
                fadeGrad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[]
                    {
                        new GradientAlphaKey(1f, 0f),
                        new GradientAlphaKey(1f, 0.62f),
                        new GradientAlphaKey(0f, 1f)
                    });
                colOverLife.color = new ParticleSystem.MinMaxGradient(fadeGrad);

                var sizeOverLife = ps.sizeOverLifetime;
                sizeOverLife.enabled = true;
                AnimationCurve sizeCurve = new AnimationCurve(
                    new Keyframe(0f, 0.7f),
                    new Keyframe(0.18f, 1.05f),
                    new Keyframe(1f, 0.45f));
                sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

                ParticleSystemRenderer psr = vfxObj.GetComponent<ParticleSystemRenderer>();
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.sharedMaterial = featherMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;

                CombatController combat = root.GetComponent<CombatController>();
                if (combat != null)
                {
                    SerializedObject so = new SerializedObject(combat);
                    so.FindProperty("featherBurstVfx").objectReferenceValue = ps;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildArenaHudAndAudio()
        {
            Scene scene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);

            // Clean old Phase 3 objects for idempotent rebuild
            DestroyIfFound("HUDCanvas");
            DestroyIfFound("EventSystem");
            DestroyIfFound("AudioManager");

            // Disable temporary Phase 2 OnGUI overlay on GameManager
            GameObject gmObj = GameObject.Find("GameManager");
            if (gmObj != null)
            {
                PrototypeDebugOverlay debugOverlay = gmObj.GetComponent<PrototypeDebugOverlay>();
                if (debugOverlay != null)
                {
                    SerializedObject dbgSo = new SerializedObject(debugOverlay);
                    dbgSo.FindProperty("showOverlay").boolValue = false;
                    dbgSo.ApplyModifiedPropertiesWithoutUndo();
                    debugOverlay.enabled = false;
                }
            }

            // Create AudioManager
            GameObject audioObj = new GameObject("AudioManager");
            audioObj.AddComponent<AudioManager>();

            // Create Unity 6 InputSystem EventSystem
            CreateInputSystemEventSystem();

            // Load sliced Gladiator HUD sprites
            Sprite sprHealthBar = LoadSprite("UI_HealthBar");
            Sprite sprStaminaBar = LoadSprite("UI_StaminaBar");
            Sprite sprPeck = LoadSprite("UI_Icon_Peck");
            Sprite sprJumpKick = LoadSprite("UI_Icon_JumpKick");
            Sprite sprBlock = LoadSprite("UI_Icon_Block");
            Sprite sprDash = LoadSprite("UI_Icon_Dash");
            Sprite sprPlayerFrame = LoadSprite("UI_PortraitFrame_Player");
            Sprite sprEnemyFrame = LoadSprite("UI_PortraitFrame_Enemy");
            Sprite sprPlayerPortrait = LoadSprite("UI_Portrait_Player");
            Sprite sprEnemyPortrait = LoadSprite("UI_Portrait_Enemy");
            Sprite sprBossPortrait = LoadSprite("UI_Portrait_Boss");

            // Main Canvas
            GameObject canvasObj = CreateCanvas("HUDCanvas");
            HUDController hud = canvasObj.AddComponent<HUDController>();

            // --- TOP-LEFT: PLAYER HUD ---
            RectTransform playerPanel = CreateRect("PlayerHUD", canvasObj.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(560f, 175f));

            // Player Portrait + Ornate Frame
            RectTransform pPortRoot = CreateRect("PlayerPortraitRoot", playerPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 6f), new Vector2(128f, 128f));
            Image pPortImg = CreateImage("PortraitImage", pPortRoot, sprPlayerPortrait, Color.white, Vector2.zero, Vector2.one, new Vector2(14f, 14f), new Vector2(-14f, -14f));
            pPortImg.preserveAspect = true;
            Image pFrameImg = CreateImage("PortraitFrame", pPortRoot, sprPlayerFrame, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pFrameImg.preserveAspect = true;

            // Player Name
            CreateText("PlayerName", playerPanel, "GLADIATOR CLUCK", 22, TextAnchor.MiddleLeft, new Color(1f, 0.90f, 0.55f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(140f, -6f), new Vector2(360f, 30f));

            // Player Health Bar (Bronze Frame + Smooth Inner Crimson Fill)
            Image playerHpFill = CreateFramedBar(
                "PlayerHealthBar", playerPanel, sprHealthBar,
                new Color(0.84f, 0.14f, 0.18f, 1f), new Color(0.16f, 0.06f, 0.06f, 0.96f),
                new Vector2(134f, -38f), new Vector2(390f, 62f),
                out Text playerHpText, "100 / 100");

            // Player Stamina Bar (Iron Frame + Smooth Inner Gold Fill)
            Image playerStamFill = CreateFramedBar(
                "PlayerStaminaBar", playerPanel, sprStaminaBar,
                new Color(0.96f, 0.75f, 0.14f, 1f), new Color(0.14f, 0.12f, 0.06f, 0.96f),
                new Vector2(134f, -98f), new Vector2(345f, 48f),
                out Text playerStamText, "100 / 100");

            // Arena Gold Counter
            Text goldText = CreateText("GoldText", playerPanel, "GOLD: 0", 20, TextAnchor.MiddleLeft, new Color(1f, 0.84f, 0.25f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(142f, -148f), new Vector2(260f, 28f));

            // --- TOP-RIGHT: ENEMY HUD ---
            RectTransform enemyPanel = CreateRect("EnemyHUD", canvasObj.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(560f, 175f));

            // Enemy Portrait + Iron-Crimson Frame
            RectTransform ePortRoot = CreateRect("EnemyPortraitRoot", enemyPanel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 6f), new Vector2(128f, 128f));
            Image ePortImg = CreateImage("PortraitImage", ePortRoot, sprEnemyPortrait, Color.white, Vector2.zero, Vector2.one, new Vector2(14f, 14f), new Vector2(-14f, -14f));
            ePortImg.preserveAspect = true;
            Image eFrameImg = CreateImage("PortraitFrame", ePortRoot, sprEnemyFrame, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            eFrameImg.preserveAspect = true;

            Text enemyNameText = CreateText("EnemyName", enemyPanel, "ROOKIE ROOSTER", 23, TextAnchor.MiddleRight, new Color(1f, 0.84f, 0.78f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-140f, -6f), new Vector2(390f, 30f));

            Image enemyHpFill = CreateFramedBar(
                "EnemyHealthBar", enemyPanel, sprHealthBar,
                new Color(0.86f, 0.16f, 0.14f, 1f), new Color(0.16f, 0.06f, 0.06f, 0.96f),
                new Vector2(-524f, -38f), new Vector2(390f, 62f),
                out Text enemyHpText, "80 / 80", anchorTopRight: true);

            Text enemySubText = CreateText("EnemySubtitle", enemyPanel, "Colosseum Initiate", 17, TextAnchor.MiddleRight, new Color(0.86f, 0.80f, 0.70f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-140f, -104f), new Vector2(380f, 26f));

            // Boss Phase 2 Enraged Pill
            RectTransform phase2Obj = CreateRect("BossPhase2Badge", enemyPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-140f, -134f), new Vector2(240f, 30f));
            CreateSolidBg(phase2Obj, new Color(0.75f, 0.12f, 0.08f, 0.92f));
            CreateText("Phase2Label", phase2Obj, "PHASE 2: ENRAGED!", 16, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.30f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            phase2Obj.gameObject.SetActive(false);

            // --- TOP-CENTER: WAVE BANNER ---
            RectTransform waveBox = CreateRect("WaveBanner", canvasObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(360f, 48f));
            CreateSolidBg(waveBox, new Color(0.14f, 0.09f, 0.06f, 0.82f));
            AddOutline(waveBox.gameObject, new Color(0.76f, 0.58f, 0.24f, 1f), new Vector2(2f, -2f));
            Text waveText = CreateText("WaveText", waveBox, "WAVE 1 / 3", 24, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.45f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // --- CENTER COUNTDOWN / KO BANNER ---
            Text centerBannerText = CreateText("CenterBannerText", canvasObj.transform, string.Empty, 74, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.25f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 145f), new Vector2(1100f, 120f));
            centerBannerText.enabled = false;

            // --- BOTTOM-CENTER: 4 SKILL COOLDOWN ICONS + AIR STATUS ---
            RectTransform skillBar = CreateRect("SkillBar", canvasObj.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(520f, 150f));

            Text airStatusText = CreateText("AirStatusText", skillBar, "HOLD SPACE TO FLOAT", 19, TextAnchor.MiddleCenter, new Color(0.95f, 0.90f, 0.45f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 6f), new Vector2(480f, 28f));
            airStatusText.enabled = false;

            Image peckCd = CreateSkillSlot("Skill_Peck", skillBar, sprPeck, "LMB / J", "PECK", -180f, isToggleHighlight: false);
            Image kickCd = CreateSkillSlot("Skill_JumpKick", skillBar, sprJumpKick, "RMB / K", "JUMP KICK", -60f, isToggleHighlight: false);
            Image blockHl = CreateSkillSlot("Skill_Block", skillBar, sprBlock, "Q / L", "BLOCK", 60f, isToggleHighlight: true);
            Image dashCd = CreateSkillSlot("Skill_Dash", skillBar, sprDash, "SHIFT", "DASH", 180f, isToggleHighlight: false);

            CreateText("JumpHintText", skillBar, "SPACE: Jump / Hold Wing Float (Click to Air Kick)", 15, TextAnchor.MiddleCenter, new Color(0.92f, 0.88f, 0.78f, 0.92f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -14f), new Vector2(560f, 24f));

            // --- MODAL: UPGRADE PANEL ---
            UpgradeUIController upgradeUI = BuildUpgradePanel(canvasObj.transform);

            // --- MODAL: VICTORY / KO PANEL ---
            RectTransform endOverlay = CreateRect("EndMatchPanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            CreateSolidBg(endOverlay, new Color(0.04f, 0.03f, 0.03f, 0.72f));

            RectTransform endCard = CreateRect("Card", endOverlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 380f));
            CreateSolidBg(endCard, new Color(0.16f, 0.10f, 0.07f, 0.96f));
            AddOutline(endCard.gameObject, new Color(0.84f, 0.64f, 0.25f, 1f), new Vector2(3f, -3f));

            Text endTitle = CreateText("EndTitle", endCard, "COLOSSEUM CHAMPION!", 46, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.28f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(600f, 58f));
            Text endSub = CreateText("EndSubtitle", endCard, "Glory in the Colosseum!", 22, TextAnchor.MiddleCenter, new Color(0.94f, 0.89f, 0.80f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(580f, 48f));

            Button retryBtn = CreateStyledButton("RetryWaveButton", endCard, "RETRY WAVE", new Vector2(0f, -152f), new Vector2(300f, 52f), new Color(0.70f, 0.22f, 0.14f), out _);
            Button playAgainBtn = CreateStyledButton("PlayAgainButton", endCard, "NEW RUN", new Vector2(0f, -216f), new Vector2(300f, 52f), new Color(0.58f, 0.42f, 0.16f), out _);
            Button menuBtn = CreateStyledButton("MainMenuButton", endCard, "MAIN MENU", new Vector2(0f, -280f), new Vector2(300f, 48f), new Color(0.28f, 0.24f, 0.22f), out _);
            endOverlay.gameObject.SetActive(false);

            // Wire HUDController serialized fields
            SerializedObject hudSo = new SerializedObject(hud);
            hudSo.FindProperty("playerHealthFill").objectReferenceValue = playerHpFill;
            hudSo.FindProperty("playerHealthText").objectReferenceValue = playerHpText;
            hudSo.FindProperty("playerStaminaFill").objectReferenceValue = playerStamFill;
            hudSo.FindProperty("playerStaminaText").objectReferenceValue = playerStamText;
            hudSo.FindProperty("goldText").objectReferenceValue = goldText;
            hudSo.FindProperty("playerPortraitImage").objectReferenceValue = pPortImg;

            hudSo.FindProperty("enemyHudGroup").objectReferenceValue = enemyPanel.gameObject;
            hudSo.FindProperty("enemyHealthFill").objectReferenceValue = enemyHpFill;
            hudSo.FindProperty("enemyHealthText").objectReferenceValue = enemyHpText;
            hudSo.FindProperty("enemyNameText").objectReferenceValue = enemyNameText;
            hudSo.FindProperty("enemySubtitleText").objectReferenceValue = enemySubText;
            hudSo.FindProperty("enemyPortraitImage").objectReferenceValue = ePortImg;
            hudSo.FindProperty("regularEnemyPortrait").objectReferenceValue = sprEnemyPortrait;
            hudSo.FindProperty("bossEnemyPortrait").objectReferenceValue = sprBossPortrait;
            hudSo.FindProperty("bossPhase2Badge").objectReferenceValue = phase2Obj.gameObject;

            hudSo.FindProperty("peckCooldownOverlay").objectReferenceValue = peckCd;
            hudSo.FindProperty("jumpKickCooldownOverlay").objectReferenceValue = kickCd;
            hudSo.FindProperty("blockActiveHighlight").objectReferenceValue = blockHl;
            hudSo.FindProperty("dashCooldownOverlay").objectReferenceValue = dashCd;
            hudSo.FindProperty("airStatusText").objectReferenceValue = airStatusText;

            hudSo.FindProperty("waveIndicatorText").objectReferenceValue = waveText;
            hudSo.FindProperty("centerBannerText").objectReferenceValue = centerBannerText;

            hudSo.FindProperty("upgradeUI").objectReferenceValue = upgradeUI;
            hudSo.FindProperty("endMatchPanel").objectReferenceValue = endOverlay.gameObject;
            hudSo.FindProperty("endMatchTitleText").objectReferenceValue = endTitle;
            hudSo.FindProperty("endMatchSubtitleText").objectReferenceValue = endSub;
            hudSo.FindProperty("retryWaveButton").objectReferenceValue = retryBtn;
            hudSo.FindProperty("playAgainButton").objectReferenceValue = playAgainBtn;
            hudSo.FindProperty("mainMenuButton").objectReferenceValue = menuBtn;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ArenaScenePath);
        }

        private static UpgradeUIController BuildUpgradePanel(Transform canvasRoot)
        {
            RectTransform overlay = CreateRect("UpgradePanel", canvasRoot, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            CreateSolidBg(overlay, new Color(0.04f, 0.03f, 0.03f, 0.74f));

            RectTransform card = CreateRect("UpgradeCard", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 520f));
            CreateSolidBg(card, new Color(0.16f, 0.10f, 0.07f, 0.97f));
            AddOutline(card.gameObject, new Color(0.84f, 0.64f, 0.25f, 1f), new Vector2(3f, -3f));

            Text title = CreateText("TitleText", card, "ROUND CLEARED — UPGRADE YOUR GLADIATOR", 32, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.34f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(900f, 44f));
            Text gold = CreateText("GoldText", card, "ARENA GOLD: 50", 26, TextAnchor.MiddleCenter, new Color(1f, 0.80f, 0.22f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(460f, 36f));

            Button hpBtn = CreateStyledButton("HpUpgradeButton", card, "VITALITY\n+25 Max HP\nCOST: 40 GOLD", new Vector2(-290f, -126f), new Vector2(265f, 165f), new Color(0.54f, 0.16f, 0.15f), out Text hpLabel, fontSize: 21);
            Button dmgBtn = CreateStyledButton("DamageUpgradeButton", card, "SPUR POWER\n+5 Damage\nCOST: 40 GOLD", new Vector2(0f, -126f), new Vector2(265f, 165f), new Color(0.58f, 0.36f, 0.12f), out Text dmgLabel, fontSize: 21);
            Button stamBtn = CreateStyledButton("StaminaUpgradeButton", card, "WING ENDURANCE\n+6/s Stamina\nCOST: 40 GOLD", new Vector2(290f, -126f), new Vector2(265f, 165f), new Color(0.22f, 0.42f, 0.24f), out Text stamLabel, fontSize: 21);

            Text statsSummary = CreateText("StatsSummaryText", card, "MAX HP: 100 | PECK: 14 | HEAVY: 30 | STAMINA REGEN: 24/s", 19, TextAnchor.MiddleCenter, new Color(0.92f, 0.88f, 0.78f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -312f), new Vector2(900f, 36f));

            Button nextBtn = CreateStyledButton("NextChallengerButton", card, "NEXT CHALLENGER", new Vector2(0f, -372f), new Vector2(420f, 64f), new Color(0.74f, 0.50f, 0.14f), out Text nextLabel, fontSize: 24);

            UpgradeUIController ctrl = canvasRoot.gameObject.AddComponent<UpgradeUIController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("panelRoot").objectReferenceValue = overlay.gameObject;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("goldText").objectReferenceValue = gold;
            so.FindProperty("statsSummaryText").objectReferenceValue = statsSummary;
            so.FindProperty("hpUpgradeButton").objectReferenceValue = hpBtn;
            so.FindProperty("hpUpgradeLabel").objectReferenceValue = hpLabel;
            so.FindProperty("damageUpgradeButton").objectReferenceValue = dmgBtn;
            so.FindProperty("damageUpgradeLabel").objectReferenceValue = dmgLabel;
            so.FindProperty("staminaUpgradeButton").objectReferenceValue = stamBtn;
            so.FindProperty("staminaUpgradeLabel").objectReferenceValue = stamLabel;
            so.FindProperty("nextChallengerButton").objectReferenceValue = nextBtn;
            so.FindProperty("nextChallengerLabel").objectReferenceValue = nextLabel;
            so.ApplyModifiedPropertiesWithoutUndo();

            overlay.gameObject.SetActive(false);
            return ctrl;
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Warm sunlit Colosseum lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.76f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.60f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.30f, 0.22f);

            GameObject sunObj = new GameObject("Directional Light");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.80f);
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(46f, -35f, 0f);
            sunObj.AddComponent<UniversalAdditionalLightData>();

            // Live 3D Colosseum Diorama: Arena + PlayerRooster vs BossRooster face-off!
            GameObject arenaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPrefabPath);
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);

            if (arenaPrefab != null)
            {
                GameObject arena = (GameObject)PrefabUtility.InstantiatePrefab(arenaPrefab, scene);
                arena.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }

            if (playerPrefab != null)
            {
                GameObject hero = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                hero.name = "MenuDiorama_PlayerRooster";
                hero.transform.SetPositionAndRotation(new Vector3(-2.3f, 0.02f, 0f), Quaternion.Euler(0f, 90f, 0f));
                DisableGameplayBehaviours(hero);
            }

            if (bossPrefab != null)
            {
                GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, scene);
                boss.name = "MenuDiorama_BossRooster";
                boss.transform.SetPositionAndRotation(new Vector3(2.3f, 0.02f, 0f), Quaternion.Euler(0f, -90f, 0f));
                boss.transform.localScale = Vector3.one * 1.3f;
                DisableGameplayBehaviours(boss);
            }

            // Orbiting Diorama Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 48f;
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>();
            camObj.transform.SetPositionAndRotation(new Vector3(-6.5f, 4.2f, -9.5f), Quaternion.Euler(18f, 34f, 0f));

            // AudioManager + EventSystem
            GameObject audioObj = new GameObject("AudioManager");
            audioObj.AddComponent<AudioManager>();
            CreateInputSystemEventSystem();

            // Main Menu Canvas
            GameObject canvasObj = CreateCanvas("MainMenuCanvas");
            MenuUIController menuCtrl = canvasObj.AddComponent<MenuUIController>();

            // Title Header
            RectTransform titleBanner = CreateRect("TitleBanner", canvasObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(1040f, 165f));
            CreateSolidBg(titleBanner, new Color(0.14f, 0.08f, 0.05f, 0.78f));
            AddOutline(titleBanner.gameObject, new Color(0.88f, 0.68f, 0.25f, 1f), new Vector2(3f, -3f));

            CreateText("GameTitle", titleBanner, "CLUCK OF THE COLOSSEUM", 64, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.28f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(980f, 84f));
            CreateText("GameSubtitle", titleBanner, "3D GLADIATOR ROOSTER ARENA", 24, TextAnchor.MiddleCenter, new Color(0.95f, 0.88f, 0.74f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(820f, 42f));

            // Menu Buttons Stack
            RectTransform btnGroup = CreateRect("MenuButtons", canvasObj.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(440f, 240f));
            Button startBtn = CreateStyledButton("StartMatchButton", btnGroup, "ENTER THE COLOSSEUM", new Vector2(0f, -12f), new Vector2(400f, 68f), new Color(0.76f, 0.20f, 0.14f), out _, fontSize: 26);
            Button controlsBtn = CreateStyledButton("ControlsButton", btnGroup, "CONTROLS", new Vector2(0f, -96f), new Vector2(340f, 54f), new Color(0.46f, 0.34f, 0.16f), out _, fontSize: 22);
            Button quitBtn = CreateStyledButton("QuitButton", btnGroup, "QUIT", new Vector2(0f, -166f), new Vector2(280f, 48f), new Color(0.24f, 0.20f, 0.18f), out _, fontSize: 20);

            // Controls Modal
            RectTransform ctrlOverlay = CreateRect("ControlsPanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            CreateSolidBg(ctrlOverlay, new Color(0.03f, 0.02f, 0.02f, 0.76f));
            RectTransform ctrlCard = CreateRect("ControlsCard", ctrlOverlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 460f));
            CreateSolidBg(ctrlCard, new Color(0.16f, 0.10f, 0.07f, 0.97f));
            AddOutline(ctrlCard.gameObject, new Color(0.84f, 0.64f, 0.25f, 1f), new Vector2(3f, -3f));

            CreateText("ControlsHeader", ctrlCard, "GLADIATOR CONTROLS", 36, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.32f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(680f, 50f));

            string controlsBody =
                "WASD / Arrows    —  Move Around Arena\n" +
                "LMB / J          —  Peck Attack (3-Hit Combo) / Rapid Air Kick\n" +
                "RMB / K          —  Jump Kick (Heavy) / Double-Spur Air Kick\n" +
                "SPACE (Tap)      —  Jump\n" +
                "SPACE (Hold Air) —  Wing Flutter Float (Kick While Floating!)\n" +
                "LEFT SHIFT       —  Feather Dash (0.25s i-frames)\n" +
                "Q / L (Hold)     —  Wing Block (70% Damage Reduction)";
            CreateText("ControlsList", ctrlCard, controlsBody, 21, TextAnchor.MiddleLeft, new Color(0.95f, 0.91f, 0.82f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(680f, 265f));

            Button closeCtrlBtn = CreateStyledButton("CloseControlsButton", ctrlCard, "BACK", new Vector2(0f, -384f), new Vector2(220f, 50f), new Color(0.62f, 0.44f, 0.16f), out _);
            ctrlOverlay.gameObject.SetActive(false);

            SerializedObject menuSo = new SerializedObject(menuCtrl);
            menuSo.FindProperty("arenaSceneName").stringValue = "ArenaBattle";
            menuSo.FindProperty("startMatchButton").objectReferenceValue = startBtn;
            menuSo.FindProperty("controlsButton").objectReferenceValue = controlsBtn;
            menuSo.FindProperty("closeControlsButton").objectReferenceValue = closeCtrlBtn;
            menuSo.FindProperty("quitButton").objectReferenceValue = quitBtn;
            menuSo.FindProperty("controlsPanel").objectReferenceValue = ctrlOverlay.gameObject;
            menuSo.FindProperty("dioramaCamera").objectReferenceValue = camObj.transform;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(ArenaScenePath, true)
            };
        }

        private static void VerifyIntegrity()
        {
            int missingScripts = 0;

            // Check prefabs
            string[] prefabs = { PlayerPrefabPath, EnemyPrefabPath, BossPrefabPath, ArenaPrefabPath };
            foreach (string pPath in prefabs)
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(pPath);
                if (p == null)
                {
                    Debug.LogError($"[Verify] Missing prefab: {pPath}");
                    continue;
                }
                missingScripts += CountMissingScripts(p);

                CombatController c = p.GetComponent<CombatController>();
                if (c != null)
                {
                    SerializedObject cSo = new SerializedObject(c);
                    bool hasVfx = cSo.FindProperty("featherBurstVfx").objectReferenceValue != null;
                    bool hasVisual = cSo.FindProperty("visualRoot").objectReferenceValue != null;
                    Debug.Log($"[Verify] Prefab {Path.GetFileName(pPath)}: VisualRoot={hasVisual}, FeatherVFX={hasVfx}");
                }
            }

            // Check both scenes
            string[] scenes = { MainMenuScenePath, ArenaScenePath };
            foreach (string sPath in scenes)
            {
                Scene s = EditorSceneManager.OpenScene(sPath, OpenSceneMode.Single);
                int sceneMissing = 0;
                bool hasInputSystemUi = false;
                bool hasAudioMgr = false;

                foreach (GameObject root in s.GetRootGameObjects())
                {
                    sceneMissing += CountMissingScripts(root);
                    if (root.GetComponentInChildren<InputSystemUIInputModule>(true) != null) hasInputSystemUi = true;
                    if (root.GetComponentInChildren<AudioManager>(true) != null) hasAudioMgr = true;
                }

                missingScripts += sceneMissing;
                Debug.Log($"[Verify] Scene {Path.GetFileName(sPath)}: MissingScripts={sceneMissing}, InputSystemUI={hasInputSystemUi}, AudioManager={hasAudioMgr}");
            }

            // Re-open ArenaBattle as active scene for instant Play testing
            EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            Debug.Log($"[Verify] TOTAL_MISSING_SCRIPTS={missingScripts}, BUILD_SCENES={EditorBuildSettings.scenes.Length}");
        }

        private static int CountMissingScripts(GameObject go)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            for (int i = 0; i < go.transform.childCount; i++)
            {
                count += CountMissingScripts(go.transform.GetChild(i).gameObject);
            }
            return count;
        }

        private static void DisableGameplayBehaviours(GameObject go)
        {
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb != null) mb.enabled = false;
            }
            foreach (CharacterController cc in go.GetComponentsInChildren<CharacterController>(true))
            {
                if (cc != null) cc.enabled = false;
            }
        }

        private static void CreateInputSystemEventSystem()
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject CreateCanvas(string name)
        {
            GameObject canvasObj = new GameObject(name);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            return canvasObj;
        }

        private static Image CreateFramedBar(
            string name,
            Transform parent,
            Sprite frameSprite,
            Color fillColor,
            Color trackColor,
            Vector2 anchoredPos,
            Vector2 size,
            out Text valueText,
            string initialText,
            bool anchorTopRight = false)
        {
            Vector2 anchor = anchorTopRight ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            Vector2 pivot = new Vector2(0f, 1f);
            RectTransform barRoot = CreateRect(name, parent, anchor, anchor, pivot, anchoredPos, size);

            // Outer ornate Roman frame
            Image frameImg = CreateImage("Frame", barRoot, frameSprite, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            frameImg.preserveAspect = false;

            // Inner track background covering inner bar slot
            RectTransform trackRect = CreateRect("Track", barRoot, new Vector2(0.072f, 0.28f), new Vector2(0.928f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            CreateSolidBg(trackRect, trackColor);

            // Smooth fill image inside track
            Image fillImg = CreateImage("Fill", trackRect, GetWhiteSprite(), fillColor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = anchorTopRight ? (int)Image.OriginHorizontal.Right : (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;

            // Subtle glossy top highlight strip on fill
            RectTransform gloss = CreateRect("Gloss", fillImg.rectTransform, new Vector2(0f, 0.55f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            CreateSolidBg(gloss, new Color(1f, 1f, 1f, 0.16f));

            // Value readout centered
            valueText = CreateText("ValueText", barRoot, initialText, 19, TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            return fillImg;
        }

        private static Image CreateSkillSlot(
            string name,
            Transform parent,
            Sprite iconSprite,
            string keyLabel,
            string skillName,
            float xOffset,
            bool isToggleHighlight)
        {
            RectTransform slot = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xOffset, -6f), new Vector2(96f, 96f));

            Image iconImg = CreateImage("Icon", slot, iconSprite, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            iconImg.preserveAspect = true;

            Image overlayImg;
            if (isToggleHighlight)
            {
                overlayImg = CreateImage("BlockActiveBorder", slot, GetWhiteSprite(), new Color(0.35f, 0.85f, 1f, 0.38f), Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
                overlayImg.enabled = false;
            }
            else
            {
                overlayImg = CreateImage("CooldownOverlay", slot, GetWhiteSprite(), new Color(0.04f, 0.03f, 0.03f, 0.72f), Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
                overlayImg.type = Image.Type.Filled;
                overlayImg.fillMethod = Image.FillMethod.Radial360;
                overlayImg.fillOrigin = (int)Image.Origin360.Top;
                overlayImg.fillClockwise = true;
                overlayImg.fillAmount = 0f;
            }

            // Keybind badge below icon
            RectTransform badge = CreateRect("KeyBadge", slot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(94f, 22f));
            CreateSolidBg(badge, new Color(0.12f, 0.08f, 0.05f, 0.88f));
            CreateText("KeyText", badge, keyLabel, 13, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.45f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            CreateText("SkillName", slot, skillName, 12, TextAnchor.MiddleCenter, new Color(0.95f, 0.92f, 0.85f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(104f, 18f));

            return overlayImg;
        }

        private static Button CreateStyledButton(
            string name,
            Transform parent,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            Color baseColor,
            out Text buttonText,
            int fontSize = 22)
        {
            RectTransform rect = CreateRect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), anchoredPos, size);
            Image bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = GetWhiteSprite();
            bg.color = baseColor;
            AddOutline(rect.gameObject, new Color(0.92f, 0.74f, 0.30f, 1f), new Vector2(2.5f, -2.5f));

            Button btn = rect.gameObject.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.12f, 1.05f, 1f);
            colors.pressedColor = new Color(0.78f, 0.74f, 0.70f, 1f);
            colors.disabledColor = new Color(0.45f, 0.42f, 0.40f, 0.65f);
            btn.colors = colors;

            buttonText = CreateText("Label", rect, label, fontSize, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.86f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            return btn;
        }

        private static RectTransform CreateRect(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        private static Image CreateImage(
            string name,
            Transform parent,
            Sprite sprite,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateSolidBg(RectTransform target, Color color)
        {
            Image img = target.gameObject.AddComponent<Image>();
            img.sprite = GetWhiteSprite();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            TextAnchor alignment,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta);
            Text txt = rt.gameObject.AddComponent<Text>();
            txt.font = GetBuiltinFont();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = alignment;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            AddOutline(rt.gameObject, new Color(0.05f, 0.03f, 0.02f, 0.9f), new Vector2(1.6f, -1.6f));
            return txt;
        }

        private static void AddOutline(GameObject go, Color color, Vector2 distance)
        {
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
        }

        private static Sprite LoadSprite(string baseName)
        {
            string path = $"{UiDir}/{baseName}.png";
            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (spr == null)
            {
                Debug.LogWarning($"[Phase3And4Builder] Sprite not found at {path}");
            }
            return spr;
        }

        private static Font GetBuiltinFont()
        {
            if (cachedFont == null)
            {
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return cachedFont;
        }

        private static Sprite GetWhiteSprite()
        {
            if (cachedWhiteSprite == null)
            {
                cachedWhiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiDir}/UI_WhiteSquare.png");
            }
            return cachedWhiteSprite;
        }

        private static void DestroyIfFound(string objName)
        {
            GameObject go = GameObject.Find(objName);
            if (go != null)
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
