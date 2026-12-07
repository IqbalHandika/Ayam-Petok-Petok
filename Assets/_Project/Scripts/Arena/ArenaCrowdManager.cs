using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CluckOfTheColosseum
{
    public class ArenaCrowdManager : MonoBehaviour
    {
        private enum GibberishMood
        {
            Normal,
            Shout,
            Shock,
            Victory
        }

        private static readonly string[] NormalGibberish =
        {
            "PETOK!",
            "PETOK-PETOK!",
            "BOK BOK!",
            "PKOK PKOK!",
            "KOTOK!",
            "KWOK!",
            "PEK-PEK-PEK!",
            "KUKURUYUK!",
            "BOK-BOK-BOK!",
            "BRRROK!",
            "KROK-KROK!",
            "PTOK!",
            "KOKOKOK!",
            "KLUK KLUK!",
            "GOK-GOK!",
            "CHIRK-BOK!"
        };

        private static readonly string[] ShoutGibberish =
        {
            "PETOOOOK!!",
            "KUKURUYUUUK!!",
            "PKOK-PKOK-PKOK!!",
            "BWAAAK!!",
            "BOK-BOKAAAK!!",
            "KROOOK!!",
            "KWAAAK!!",
            "PTOOOOK!!",
            "PEK-PEK-PEK!!",
            "BRRROOOK!!"
        };

        private static readonly string[] ShockGibberish =
        {
            "BOK?!",
            "PETOK?!",
            "KWOK?!",
            "PKOK?!",
            "KUKURU-WOK?!",
            "BRROK?!",
            "KLOOOK?!",
            "BWOK-BWOK?!"
        };

        private static readonly string[] VictoryGibberish =
        {
            "KUKURUYUUUUK!!!",
            "PETOK-PETOK-PETOK!!!",
            "BOKAAAK!!!",
            "PKOK-PKOK!!!",
            "KWOK-KWOK-KWOK!!!",
            "KROOOK!!!"
        };

        private static bool bootstrapRegistered;

        [Header("Crowd Density")]
        [SerializeField] private int frontWallSpectators = 20;
        [SerializeField] private int lowerTierSpectators = 20;
        [SerializeField] private int upperTierSpectators = 22;

        [Header("Comic Bubble Settings")]
        [SerializeField] private int bubblePoolSize = 8;
        [SerializeField] private float minBubbleScreenDistance = 215f;

        private readonly List<SpectatorRooster> spectators = new List<SpectatorRooster>();
        private readonly List<ComicSpeechBubble> bubblePool = new List<ComicSpeechBubble>();
        private readonly List<CombatController> boundEnemyCombats = new List<CombatController>();

        private Canvas bubbleCanvas;
        private RectTransform bubbleCanvasRect;
        private GameManager boundGameManager;
        private CombatController boundPlayerCombat;
        private GameObject mainMenuControlsPanel;

        private float crowdHype = 0.25f;
        private float targetBaselineHype = 0.22f;
        private float bubbleSpawnTimer = 0.55f;
        private bool isCelebrating;

        // Stadium Mexican wave state
        private bool mexicanWaveActive;
        private float mexicanWaveAngleDeg;
        private float mexicanWaveTravelledDeg;
        private float mexicanWaveDirection = 1f;
        private float nextMexicanWaveTimer = 7.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterAutoBootstrap()
        {
            if (!bootstrapRegistered)
            {
                bootstrapRegistered = true;
                SceneManager.sceneLoaded += HandleSceneLoaded;
            }

            TrySpawnForCurrentScene();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TrySpawnForCurrentScene();
        }

        private static void TrySpawnForCurrentScene()
        {
            if (FindAnyObjectByType<ArenaCrowdManager>() != null)
            {
                return;
            }

            // Spawn automatically in any scene that has the Colosseum Arena (ArenaBattle & MainMenu)
            GameObject arenaObj = GameObject.Find("Arena");
            if (arenaObj == null)
            {
                GameObject floorObj = GameObject.Find("ColosseumFloor");
                if (floorObj != null)
                {
                    arenaObj = floorObj.transform.root.gameObject;
                }
            }

            if (arenaObj == null)
            {
                return;
            }

            GameObject crowdRoot = new GameObject("ArenaCrowdManager");
            crowdRoot.transform.SetPositionAndRotation(arenaObj.transform.position, arenaObj.transform.rotation);
            crowdRoot.AddComponent<ArenaCrowdManager>();
        }

        private void Start()
        {
            Transform arenaTransform = FindArenaTransform();
            if (arenaTransform != null)
            {
                transform.SetPositionAndRotation(arenaTransform.position, arenaTransform.rotation);
            }

            BuildBleacherStands(arenaTransform);
            SpawnAllSpectators();
            BuildComicBubbleCanvas();
            BindSceneEvents();

            // Main menu diorama starts gently upbeat
            if (boundGameManager == null)
            {
                targetBaselineHype = 0.30f;
                crowdHype = 0.35f;
                GameObject menuCanvas = GameObject.Find("MainMenuCanvas");
                if (menuCanvas != null)
                {
                    Transform ctrl = menuCanvas.transform.Find("ControlsPanel");
                    if (ctrl != null)
                    {
                        mainMenuControlsPanel = ctrl.gameObject;
                    }
                }
            }
        }

        private void OnDestroy()
        {
            UnbindSceneEvents();
        }

        private void Update()
        {
            if (boundGameManager == null && GameManager.Instance != null)
            {
                BindSceneEvents();
            }

            float dt = Time.deltaTime;
            float now = Time.time;

            // Smooth hype decay back to baseline
            float decayRate = isCelebrating ? 0.12f : 0.48f;
            crowdHype = Mathf.MoveTowards(crowdHype, targetBaselineHype, decayRate * dt);

            // Periodic stadium Mexican wave
            UpdateMexicanWave(dt);

            // Determine where all spectators should look (midpoint of active fighters or arena center)
            Vector3 focusPoint = ComputeFocusPoint();

            for (int i = 0; i < spectators.Count; i++)
            {
                SpectatorRooster rooster = spectators[i];
                if (rooster != null)
                {
                    rooster.TickAnimation(now, dt, crowdHype, focusPoint, isCelebrating);
                }
            }

            // Comic gibberish speech bubble cadence
            bool bubblesAllowed = AreBubblesAllowed();
            if (bubblesAllowed)
            {
                bubbleSpawnTimer -= dt;
                if (bubbleSpawnTimer <= 0f)
                {
                    int maxConcurrent = isCelebrating ? 6 : (crowdHype > 0.62f ? 5 : (crowdHype > 0.35f ? 4 : 3));
                    if (CountActiveBubbles() < maxConcurrent)
                    {
                        GibberishMood mood = PickCurrentMood();
                        TrySpawnBubbleOnVisibleSpectator(mood);
                    }

                    float minDelay = Mathf.Lerp(0.75f, 0.22f, crowdHype);
                    float maxDelay = Mathf.Lerp(1.45f, 0.52f, crowdHype);
                    bubbleSpawnTimer = Random.Range(minDelay, maxDelay);
                }
            }
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            float dt = Time.deltaTime;
            bool bubblesAllowed = AreBubblesAllowed();

            for (int i = 0; i < bubblePool.Count; i++)
            {
                bubblePool[i].Tick(dt, cam, bubblesAllowed);
            }
        }

        private Transform FindArenaTransform()
        {
            GameObject arenaObj = GameObject.Find("Arena");
            if (arenaObj != null)
            {
                return arenaObj.transform;
            }

            GameObject ringWall = GameObject.Find("RingWall");
            if (ringWall != null && ringWall.transform.parent != null)
            {
                return ringWall.transform.parent;
            }

            return null;
        }

        private void BuildBleacherStands(Transform arenaTransform)
        {
            Material stoneMat = null;
            Material bannerMat = null;
            Material goldMat = null;

            if (arenaTransform != null)
            {
                Transform wallSeg = arenaTransform.Find("RingWall/WallSegment_00");
                if (wallSeg != null)
                {
                    Renderer r = wallSeg.GetComponent<Renderer>();
                    if (r != null) stoneMat = r.sharedMaterial;
                }

                Transform bannerSeg = arenaTransform.Find("RingWall/Banner_00");
                if (bannerSeg != null)
                {
                    Renderer r = bannerSeg.GetComponent<Renderer>();
                    if (r != null) bannerMat = r.sharedMaterial;
                }

                Transform emblem = arenaTransform.Find("CenterEmblem");
                if (emblem != null)
                {
                    Renderer r = emblem.GetComponent<Renderer>();
                    if (r != null) goldMat = r.sharedMaterial;
                }
            }

            if (stoneMat == null) stoneMat = CreateFallbackLitMaterial("CrowdBleacherStone", new Color(0.72f, 0.66f, 0.56f), 0f, 0.2f);
            if (bannerMat == null) bannerMat = CreateFallbackLitMaterial("CrowdPennantRed", new Color(0.72f, 0.14f, 0.14f), 0f, 0.25f);
            if (goldMat == null) goldMat = CreateFallbackLitMaterial("CrowdTrimGold", new Color(0.88f, 0.68f, 0.22f), 0.7f, 0.55f);

            GameObject standsGroup = new GameObject("ColosseumBleachers");
            standsGroup.transform.SetParent(transform, false);

            // Tier 1 stone step ring (top at y = 4.25, radius 16.2..18.5)
            BuildStoneRing(standsGroup.transform, "BleacherTier1", 24, radius: 17.35f, topY: 4.25f, height: 4.25f, depth: 2.35f, stoneMat);

            // Tier 2 stone step ring (top at y = 5.45, radius 18.4..20.9)
            BuildStoneRing(standsGroup.transform, "BleacherTier2", 24, radius: 19.65f, topY: 5.45f, height: 5.45f, depth: 2.55f, stoneMat);

            // Outer Colosseum parapet wall behind upper stands (top at y = 6.90, radius 21.15)
            BuildStoneRing(standsGroup.transform, "OuterParapet", 24, radius: 21.15f, topY: 6.90f, height: 6.90f, depth: 0.95f, stoneMat);

            // Festive Colosseum banner poles crowning the outer rim
            const int poleCount = 12;
            for (int i = 0; i < poleCount; i++)
            {
                float angleDeg = i * (360f / poleCount) + 15f;
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector3 polePos = new Vector3(Mathf.Sin(rad) * 21.15f, 8.25f, Mathf.Cos(rad) * 21.15f);
                Quaternion rot = Quaternion.Euler(0f, angleDeg, 0f);

                CreateVisualBlock(standsGroup.transform, $"RimPole_{i:00}", PrimitiveType.Cylinder,
                    polePos, Quaternion.identity, new Vector3(0.18f, 1.55f, 0.18f), goldMat);

                Vector3 flagPos = new Vector3(Mathf.Sin(rad) * 20.65f, 8.75f, Mathf.Cos(rad) * 20.65f);
                CreateVisualBlock(standsGroup.transform, $"RimBanner_{i:00}", PrimitiveType.Cube,
                    flagPos, rot, new Vector3(0.08f, 1.35f, 1.05f), bannerMat);
            }
        }

        private static void BuildStoneRing(
            Transform parent,
            string groupName,
            int segments,
            float radius,
            float topY,
            float height,
            float depth,
            Material mat)
        {
            GameObject ringRoot = new GameObject(groupName);
            ringRoot.transform.SetParent(parent, false);

            float circumference = 2f * Mathf.PI * radius;
            float segWidth = circumference / segments + 0.45f;
            float centerY = topY - height * 0.5f;

            for (int i = 0; i < segments; i++)
            {
                float angleDeg = i * (360f / segments);
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(rad) * radius, centerY, Mathf.Cos(rad) * radius);
                Quaternion rot = Quaternion.Euler(0f, angleDeg, 0f);

                CreateVisualBlock(ringRoot.transform, $"{groupName}_{i:00}", PrimitiveType.Cube,
                    pos, rot, new Vector3(segWidth, height, depth), mat);
            }
        }

        private static void CreateVisualBlock(
            Transform parent,
            string objName,
            PrimitiveType primitive,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = objName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = mat;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = true;
            }
        }

        private static Material CreateFallbackLitMaterial(string matName, Color color, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.name = matName;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private void SpawnAllSpectators()
        {
            GameObject crowdHolder = new GameObject("SpectatorRoosters");
            crowdHolder.transform.SetParent(transform, false);

            int globalIndex = 0;

            // Tier 0: Perched right on top of the stone arena wall between the 12 pillars (angles 15, 45, 75, ...)
            const int pillarGaps = 12;
            int placedWall = 0;
            for (int gap = 0; gap < pillarGaps && placedWall < frontWallSpectators; gap++)
            {
                float gapCenterDeg = gap * 30f + 15f;
                int chickensInGap = (gap % 3 == 0 && frontWallSpectators < 24) ? 1 : 2;
                if (placedWall + chickensInGap > frontWallSpectators)
                {
                    chickensInGap = frontWallSpectators - placedWall;
                }

                for (int k = 0; k < chickensInGap; k++)
                {
                    float offsetDeg = chickensInGap == 1
                        ? Random.Range(-4f, 4f)
                        : (k == 0 ? -5.8f + Random.Range(-1.4f, 1.4f) : 5.8f + Random.Range(-1.4f, 1.4f));
                    float angleDeg = gapCenterDeg + offsetDeg;
                    SpawnSingleSpectator(crowdHolder.transform, globalIndex++, angleDeg, radius: 15.30f + Random.Range(-0.12f, 0.12f), yPos: 3.50f, castShadows: true);
                    placedWall++;
                }
            }

            // Tier 1: Lower stone bleacher ring
            for (int i = 0; i < lowerTierSpectators; i++)
            {
                float step = 360f / lowerTierSpectators;
                float angleDeg = i * step + Random.Range(-step * 0.24f, step * 0.24f);
                float r = 17.15f + Random.Range(-0.45f, 0.55f);
                SpawnSingleSpectator(crowdHolder.transform, globalIndex++, angleDeg, r, yPos: 4.25f, castShadows: false);
            }

            // Tier 2: Upper stone bleacher ring
            for (int i = 0; i < upperTierSpectators; i++)
            {
                float step = 360f / upperTierSpectators;
                float angleDeg = i * step + step * 0.5f + Random.Range(-step * 0.24f, step * 0.24f);
                float r = 19.35f + Random.Range(-0.50f, 0.55f);
                SpawnSingleSpectator(crowdHolder.transform, globalIndex++, angleDeg, r, yPos: 5.45f, castShadows: false);
            }
        }

        private void SpawnSingleSpectator(Transform parent, int index, float angleDeg, float radius, float yPos, bool castShadows)
        {
            float normalizedAngle = Mathf.Repeat(angleDeg, 360f);
            float rad = normalizedAngle * Mathf.Deg2Rad;
            Vector3 localPos = new Vector3(Mathf.Sin(rad) * radius, yPos, Mathf.Cos(rad) * radius);

            // Face inward toward arena center (+ slightly organic idle offset)
            float faceCenterYaw = normalizedAngle + 180f + Random.Range(-12f, 12f);

            int paletteIdx = (index * 3 + Random.Range(0, 8)) % 8;
            bool headband = Random.value < 0.34f;
            bool flag = Random.value < 0.18f;
            int romanColorIdx = Random.Range(0, 4);

            SpectatorRooster rooster = SpectatorRoosterMeshBuilder.BuildSpectatorInstance(
                parent,
                $"SpectatorRooster_{index:00}",
                paletteIdx,
                headband,
                flag,
                romanColorIdx,
                castShadows);

            rooster.transform.localPosition = localPos;
            rooster.transform.localRotation = Quaternion.Euler(0f, faceCenterYaw, 0f);

            // Subtle size & chubbiness variety so every spectator feels distinct
            float uniformScale = Random.Range(0.92f, 1.20f);
            float chubbiness = Random.Range(0.92f, 1.12f);
            rooster.transform.localScale = new Vector3(uniformScale * chubbiness, uniformScale, uniformScale * chubbiness);

            rooster.InitializePlacement(normalizedAngle, index * 0.6180339f + Random.value);
            spectators.Add(rooster);
        }

        private void BuildComicBubbleCanvas()
        {
            GameObject canvasObj = new GameObject("CrowdComicBubbleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);

            bubbleCanvas = canvasObj.GetComponent<Canvas>();
            bubbleCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Negative sortingOrder ensures comic bubbles ALWAYS render cleanly behind HUD & modal panels
            bubbleCanvas.sortingOrder = -10;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            bubbleCanvasRect = canvasObj.GetComponent<RectTransform>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            for (int i = 0; i < bubblePoolSize; i++)
            {
                bubblePool.Add(ComicSpeechBubble.Create(bubbleCanvasRect, font, i));
            }
        }

        private void BindSceneEvents()
        {
            boundGameManager = GameManager.Instance;
            if (boundGameManager == null)
            {
                return;
            }

            boundGameManager.OnMatchStateChanged += HandleMatchStateChanged;
            boundGameManager.OnWaveStarted += HandleWaveStarted;
            boundGameManager.OnCountdownTick += HandleCountdownTick;
            boundGameManager.OnBossPhase2Triggered += HandleBossPhase2Triggered;
            boundGameManager.OnEnemyDefeated += HandleEnemyDefeated;

            if (boundGameManager.Player != null)
            {
                BindPlayerCombat(boundGameManager.Player.Combat);
            }

            BindAllActiveEnemyCombats();
        }

        private void UnbindSceneEvents()
        {
            if (boundGameManager != null)
            {
                boundGameManager.OnMatchStateChanged -= HandleMatchStateChanged;
                boundGameManager.OnWaveStarted -= HandleWaveStarted;
                boundGameManager.OnCountdownTick -= HandleCountdownTick;
                boundGameManager.OnBossPhase2Triggered -= HandleBossPhase2Triggered;
                boundGameManager.OnEnemyDefeated -= HandleEnemyDefeated;
                boundGameManager = null;
            }

            UnbindPlayerCombat();
            UnbindAllEnemyCombats();
        }

        private void BindPlayerCombat(CombatController combat)
        {
            UnbindPlayerCombat();
            boundPlayerCombat = combat;
            if (boundPlayerCombat != null)
            {
                boundPlayerCombat.OnHitLanded += HandleHitLanded;
                boundPlayerCombat.OnBlockImpact += HandleBlockImpact;
            }
        }

        private void UnbindPlayerCombat()
        {
            if (boundPlayerCombat != null)
            {
                boundPlayerCombat.OnHitLanded -= HandleHitLanded;
                boundPlayerCombat.OnBlockImpact -= HandleBlockImpact;
                boundPlayerCombat = null;
            }
        }

        private void BindAllActiveEnemyCombats()
        {
            UnbindAllEnemyCombats();
            if (boundGameManager == null || boundGameManager.ActiveEnemies == null)
            {
                return;
            }

            IReadOnlyList<EnemyAIController> enemies = boundGameManager.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] == null || enemies[i].Combat == null) continue;
                CombatController c = enemies[i].Combat;
                c.OnHitLanded += HandleHitLanded;
                c.OnBlockImpact += HandleBlockImpact;
                boundEnemyCombats.Add(c);
            }
        }

        private void UnbindAllEnemyCombats()
        {
            for (int i = 0; i < boundEnemyCombats.Count; i++)
            {
                if (boundEnemyCombats[i] != null)
                {
                    boundEnemyCombats[i].OnHitLanded -= HandleHitLanded;
                    boundEnemyCombats[i].OnBlockImpact -= HandleBlockImpact;
                }
            }
            boundEnemyCombats.Clear();
        }

        private void HandleEnemyDefeated(EnemyAIController defeatedEnemy, int remainingAlive)
        {
            if (remainingAlive > 0)
            {
                crowdHype = Mathf.Clamp01(crowdHype + 0.55f);
                TriggerSectionCheer(0.62f, 0.38f);
                BurstComicBubbles(GibberishMood.Shout, 2);
                AudioManager.Instance?.PlayCrowdCheer(0.85f);
            }
        }

        private void HandleWaveStarted(int waveIndex, EnemyConfigSO config, FighterStats enemyStats)
        {
            isCelebrating = false;
            targetBaselineHype = config != null && config.isBoss ? 0.48f : (boundGameManager != null && boundGameManager.TotalWaveEnemyCount > 1 ? 0.34f : 0.25f);
            crowdHype = Mathf.Max(crowdHype, 0.55f);

            if (boundGameManager != null)
            {
                if (boundGameManager.Player != null)
                {
                    BindPlayerCombat(boundGameManager.Player.Combat);
                }

                BindAllActiveEnemyCombats();
            }

            TriggerSectionCheer(0.35f, 0.30f);
        }

        private void HandleCountdownTick(string tick)
        {
            if (string.IsNullOrEmpty(tick))
            {
                return;
            }

            if (tick == "3" || tick == "2" || tick == "1")
            {
                crowdHype = Mathf.Clamp01(crowdHype + 0.16f);
                TriggerSectionCheer(0.28f, 0.25f);
                TrySpawnBubbleOnVisibleSpectator(GibberishMood.Normal);
            }
            else if (tick == "FIGHT!")
            {
                crowdHype = 0.92f;
                StartMexicanWave();
                BurstComicBubbles(GibberishMood.Shout, 3);
                AudioManager.Instance?.PlayCrowdCheer(0.90f);
            }
            else if (tick == "K.O.!")
            {
                isCelebrating = true;
                targetBaselineHype = 0.95f;
                crowdHype = 1.0f;
                StartMexicanWave();
                BurstComicBubbles(GibberishMood.Victory, 4);
                AudioManager.Instance?.PlayCrowdCheer(1.0f);
            }
            else if (tick == "DEFEATED!")
            {
                isCelebrating = false;
                crowdHype = 0.85f;
                TriggerStadiumShock(1.1f);
                BurstComicBubbles(GibberishMood.Shock, 3);
                AudioManager.Instance?.PlayCrowdGasp(0.95f);
            }
        }

        private void HandleMatchStateChanged(MatchState state)
        {
            if (state == MatchState.Fighting)
            {
                isCelebrating = false;
            }
            else if (state == MatchState.Victory)
            {
                isCelebrating = true;
                targetBaselineHype = 0.95f;
                HideAllBubbles();
            }
            else if (state == MatchState.Upgrade || state == MatchState.Defeat)
            {
                isCelebrating = state == MatchState.Upgrade;
                HideAllBubbles();
            }
        }

        private void HandleBossPhase2Triggered()
        {
            targetBaselineHype = 0.65f;
            crowdHype = 1.0f;
            StartMexicanWave();
            TriggerStadiumShock(0.85f);
            BurstComicBubbles(GibberishMood.Shout, 3);
            TrySpawnBubbleOnVisibleSpectator(GibberishMood.Shock);
            AudioManager.Instance?.PlayCrowdGasp(0.95f);
        }

        private void HandleHitLanded(AttackType attackType, Vector3 hitPos, bool blocked)
        {
            if (blocked)
            {
                crowdHype = Mathf.Clamp01(crowdHype + 0.18f);
                TriggerSectionCheer(0.24f, 0.24f);
                if (Random.value < 0.65f)
                {
                    TrySpawnBubbleOnVisibleSpectator(GibberishMood.Shock);
                }
                if (Random.value < 0.45f)
                {
                    AudioManager.Instance?.PlayCrowdGasp(0.55f);
                }
                return;
            }

            bool isHeavy = attackType == AttackType.HeavyJumpKick ||
                           attackType == AttackType.BossShockwave ||
                           attackType == AttackType.AirKick;

            crowdHype = Mathf.Clamp01(crowdHype + (isHeavy ? 0.55f : 0.22f));
            TriggerSectionCheer(isHeavy ? 0.58f : 0.28f, isHeavy ? 0.36f : 0.25f);

            if (isHeavy)
            {
                BurstComicBubbles(GibberishMood.Shout, 2);
                AudioManager.Instance?.PlayCrowdCheer(0.75f);
            }
            else if (Random.value < 0.52f)
            {
                TrySpawnBubbleOnVisibleSpectator(crowdHype > 0.6f ? GibberishMood.Shout : GibberishMood.Normal);
            }
        }

        private void HandleBlockImpact()
        {
            crowdHype = Mathf.Clamp01(crowdHype + 0.14f);
            TriggerSectionCheer(0.22f, 0.22f);
            if (Random.value < 0.45f)
            {
                TrySpawnBubbleOnVisibleSpectator(GibberishMood.Shock);
            }
        }

        private void StartMexicanWave()
        {
            mexicanWaveActive = true;
            mexicanWaveAngleDeg = Random.Range(0f, 360f);
            mexicanWaveTravelledDeg = 0f;
            mexicanWaveDirection = Random.value > 0.5f ? 1f : -1f;
        }

        private void UpdateMexicanWave(float dt)
        {
            if (!mexicanWaveActive)
            {
                nextMexicanWaveTimer -= dt;
                if (nextMexicanWaveTimer <= 0f)
                {
                    StartMexicanWave();
                    nextMexicanWaveTimer = Random.Range(9.5f, 15.0f);
                }
                return;
            }

            float speedDeg = isCelebrating ? 280f : 230f;
            float prevAngle = mexicanWaveAngleDeg;
            float step = speedDeg * dt;
            mexicanWaveAngleDeg = Mathf.Repeat(mexicanWaveAngleDeg + step * mexicanWaveDirection, 360f);
            mexicanWaveTravelledDeg += step;

            for (int i = 0; i < spectators.Count; i++)
            {
                SpectatorRooster rooster = spectators[i];
                float delta = Mathf.Abs(Mathf.DeltaAngle(rooster.ArenaAngleDeg, mexicanWaveAngleDeg));
                float prevDelta = Mathf.Abs(Mathf.DeltaAngle(rooster.ArenaAngleDeg, prevAngle));
                if (delta < 16f && prevDelta >= 12f)
                {
                    rooster.TriggerJump(0.62f, 0.42f, 0.65f, isCelebrating && Random.value < 0.35f);
                }
            }

            if (mexicanWaveTravelledDeg >= 375f)
            {
                mexicanWaveActive = false;
            }
        }

        private void TriggerSectionCheer(float jumpHeight, float duration)
        {
            float chance = Mathf.Lerp(0.32f, 0.72f, crowdHype);
            for (int i = 0; i < spectators.Count; i++)
            {
                if (Random.value < chance)
                {
                    spectators[i].TriggerJump(jumpHeight * Random.Range(0.8f, 1.25f), duration, 0.55f);
                }
            }
        }

        private void TriggerStadiumShock(float duration)
        {
            for (int i = 0; i < spectators.Count; i++)
            {
                if (Random.value < 0.78f)
                {
                    spectators[i].TriggerShock(duration * Random.Range(0.75f, 1.2f));
                }
            }
        }

        private Vector3 ComputeFocusPoint()
        {
            if (boundGameManager != null && boundGameManager.Player != null)
            {
                Vector3 pPos = boundGameManager.Player.transform.position;
                if (boundGameManager.CurrentEnemy != null)
                {
                    return Vector3.Lerp(pPos, boundGameManager.CurrentEnemy.transform.position, 0.5f) + Vector3.up * 1.1f;
                }
                return pPos + Vector3.up * 1.1f;
            }

            return transform.position + Vector3.up * 1.2f;
        }

        private bool AreBubblesAllowed()
        {
            if (boundGameManager != null)
            {
                MatchState state = boundGameManager.CurrentState;
                if (state == MatchState.Upgrade || state == MatchState.Victory || state == MatchState.Defeat)
                {
                    return false;
                }
            }

            if (mainMenuControlsPanel != null && mainMenuControlsPanel.activeInHierarchy)
            {
                return false;
            }

            return Camera.main != null;
        }

        private GibberishMood PickCurrentMood()
        {
            if (isCelebrating)
            {
                return Random.value < 0.7f ? GibberishMood.Victory : GibberishMood.Shout;
            }

            if (crowdHype > 0.65f)
            {
                float r = Random.value;
                if (r < 0.65f) return GibberishMood.Shout;
                if (r < 0.85f) return GibberishMood.Shock;
                return GibberishMood.Normal;
            }

            if (crowdHype > 0.35f)
            {
                float r = Random.value;
                if (r < 0.35f) return GibberishMood.Shout;
                if (r < 0.48f) return GibberishMood.Shock;
                return GibberishMood.Normal;
            }

            return Random.value < 0.16f ? GibberishMood.Shout : GibberishMood.Normal;
        }

        private void BurstComicBubbles(GibberishMood mood, int count)
        {
            if (!AreBubblesAllowed())
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                TrySpawnBubbleOnVisibleSpectator(mood);
            }
        }

        private void TrySpawnBubbleOnVisibleSpectator(GibberishMood mood)
        {
            Camera cam = Camera.main;
            if (cam == null || bubbleCanvasRect == null || spectators.Count == 0)
            {
                return;
            }

            ComicSpeechBubble freeBubble = GetFreeBubble();
            if (freeBubble == null)
            {
                return;
            }

            // Pick a random spectator clearly visible in the camera's safe viewport zone
            SpectatorRooster chosen = null;
            int attempts = Mathf.Min(28, spectators.Count);
            float minDistSq = minBubbleScreenDistance * minBubbleScreenDistance;

            for (int a = 0; a < attempts; a++)
            {
                SpectatorRooster candidate = spectators[Random.Range(0, spectators.Count)];
                if (candidate == null || candidate.IsChattering || IsSpectatorAlreadyTalking(candidate))
                {
                    continue;
                }

                Vector3 vp = cam.WorldToViewportPoint(candidate.BubbleAnchor.position);
                if (vp.z < 5.5f || vp.z > 48f)
                {
                    continue;
                }

                // Keep bubbles inside readable frame away from top HUD bars & bottom skill strip
                if (vp.x < 0.08f || vp.x > 0.92f || vp.y < 0.22f || vp.y > 0.80f)
                {
                    continue;
                }

                Vector3 screenPos = cam.WorldToScreenPoint(candidate.BubbleAnchor.position);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(bubbleCanvasRect, screenPos, null, out Vector2 candidateCanvasPos))
                {
                    continue;
                }

                bool tooClose = false;
                for (int b = 0; b < bubblePool.Count; b++)
                {
                    if (!bubblePool[b].IsActive) continue;
                    if ((bubblePool[b].CurrentCanvasPosition - candidateCanvasPos).sqrMagnitude < minDistSq)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                {
                    chosen = candidate;
                    break;
                }
            }

            if (chosen == null)
            {
                return;
            }

            string text = PickGibberishLine(mood);
            bool isShout = mood == GibberishMood.Shout || mood == GibberishMood.Victory;
            float lifetime = isShout ? Random.Range(1.35f, 2.05f) : Random.Range(1.55f, 2.35f);

            freeBubble.Show(chosen, text, lifetime, isShout, cam);
            AudioManager.Instance?.PlayCrowdCluck(isShout);
        }

        private static string PickGibberishLine(GibberishMood mood)
        {
            string[] pool = mood switch
            {
                GibberishMood.Shout => ShoutGibberish,
                GibberishMood.Shock => ShockGibberish,
                GibberishMood.Victory => VictoryGibberish,
                _ => NormalGibberish
            };

            return pool[Random.Range(0, pool.Length)];
        }

        private ComicSpeechBubble GetFreeBubble()
        {
            for (int i = 0; i < bubblePool.Count; i++)
            {
                if (!bubblePool[i].IsActive)
                {
                    return bubblePool[i];
                }
            }
            return null;
        }

        private int CountActiveBubbles()
        {
            int count = 0;
            for (int i = 0; i < bubblePool.Count; i++)
            {
                if (bubblePool[i].IsActive) count++;
            }
            return count;
        }

        private bool IsSpectatorAlreadyTalking(SpectatorRooster rooster)
        {
            for (int i = 0; i < bubblePool.Count; i++)
            {
                if (bubblePool[i].IsActive && bubblePool[i].TargetSpectator == rooster)
                {
                    return true;
                }
            }
            return false;
        }

        private void HideAllBubbles()
        {
            for (int i = 0; i < bubblePool.Count; i++)
            {
                bubblePool[i].HideImmediate();
            }
        }
    }
}
