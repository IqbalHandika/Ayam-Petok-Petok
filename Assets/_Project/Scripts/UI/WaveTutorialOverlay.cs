using UnityEngine;
using UnityEngine.UI;

namespace CluckOfTheColosseum
{
    public class WaveTutorialOverlay : MonoBehaviour
    {
        private const int StepCount = 6;

        private GameObject panelRoot;
        private Text[] stepTexts = new Text[StepCount];
        private Text progressText;
        private readonly bool[] stepDone = new bool[StepCount];

        private GameManager gm;
        private CombatController playerCombat;
        private Transform playerTransform;
        private Vector3 lastPlayerPos;
        private float movedDistance;
        private bool hasInitializedPos;
        private bool isVisible;

        private static readonly string[] StepLabels =
        {
            "WASD / Arrow — Gerak keliling arena",
            "Klik Kiri / J — Patuk cepat (Combo 3x)",
            "Klik Kanan / K — Tendangan lompat (Heavy)",
            "Tahan Q / L — Block sayap (-70% dmg)",
            "Left Shift — Dash bulu (kebal sesaat)",
            "Space (Tahan) + Klik — Terbang & Air Kick"
        };

        private static readonly Color PendingColor = new Color(0.95f, 0.91f, 0.82f, 1f);
        private static readonly Color DoneColor = new Color(0.42f, 0.94f, 0.52f, 1f);

        private void Awake()
        {
            BuildUI();
            SetVisible(false);
        }

        private void Start()
        {
            BindGameManager();
        }

        private void OnDestroy()
        {
            UnbindAll();
        }

        private void Update()
        {
            if (gm == null)
            {
                BindGameManager();
            }

            if (!isVisible || playerCombat == null)
            {
                return;
            }

            // Track movement step
            if (!stepDone[0] && playerTransform != null)
            {
                if (!hasInitializedPos)
                {
                    lastPlayerPos = playerTransform.position;
                    hasInitializedPos = true;
                }
                else
                {
                    Vector3 delta = playerTransform.position - lastPlayerPos;
                    delta.y = 0f;
                    movedDistance += delta.magnitude;
                    lastPlayerPos = playerTransform.position;
                    if (movedDistance >= 0.75f)
                    {
                        MarkStepDone(0);
                    }
                }
            }

            // Track wing block step
            if (!stepDone[3] && playerCombat.IsBlocking)
            {
                MarkStepDone(3);
            }

            // Track wing float / air kick step
            if (!stepDone[5] && (playerCombat.IsFluttering || playerCombat.IsAirKicking))
            {
                MarkStepDone(5);
            }
        }

        private void BindGameManager()
        {
            gm = GameManager.Instance;
            if (gm == null)
            {
                return;
            }

            gm.OnWaveStarted += HandleWaveStarted;
            gm.OnMatchStateChanged += HandleMatchStateChanged;

            if (gm.Player != null)
            {
                BindPlayer(gm.Player);
            }

            RefreshVisibility();
        }

        private void BindPlayer(PlayerController player)
        {
            UnbindPlayer();
            if (player == null)
            {
                return;
            }

            playerTransform = player.transform;
            playerCombat = player.Combat;
            if (playerCombat != null)
            {
                playerCombat.OnAttackStarted += HandlePlayerAttack;
                playerCombat.OnDashStarted += HandlePlayerDash;
            }
        }

        private void UnbindPlayer()
        {
            if (playerCombat != null)
            {
                playerCombat.OnAttackStarted -= HandlePlayerAttack;
                playerCombat.OnDashStarted -= HandlePlayerDash;
                playerCombat = null;
            }
            playerTransform = null;
        }

        private void UnbindAll()
        {
            if (gm != null)
            {
                gm.OnWaveStarted -= HandleWaveStarted;
                gm.OnMatchStateChanged -= HandleMatchStateChanged;
                gm = null;
            }
            UnbindPlayer();
        }

        private void HandleWaveStarted(int waveIndex, EnemyConfigSO config, FighterStats enemyStats)
        {
            if (gm != null && gm.Player != null && playerCombat == null)
            {
                BindPlayer(gm.Player);
            }

            if (config != null && config.isTutorialWave)
            {
                ResetSteps();
            }

            RefreshVisibility();
        }

        private void HandleMatchStateChanged(MatchState state)
        {
            RefreshVisibility();
        }

        private void HandlePlayerAttack(AttackType attackType)
        {
            if (!isVisible)
            {
                return;
            }

            if (attackType == AttackType.LightPeck)
            {
                MarkStepDone(1);
            }
            else if (attackType == AttackType.HeavyJumpKick)
            {
                MarkStepDone(2);
            }
            else if (attackType == AttackType.AirKick)
            {
                MarkStepDone(5);
            }
        }

        private void HandlePlayerDash()
        {
            if (!isVisible)
            {
                return;
            }

            MarkStepDone(4);
        }

        private void ResetSteps()
        {
            movedDistance = 0f;
            hasInitializedPos = false;
            for (int i = 0; i < StepCount; i++)
            {
                stepDone[i] = false;
            }
            RefreshStepTexts();
        }

        private void MarkStepDone(int index)
        {
            if (index < 0 || index >= StepCount || stepDone[index])
            {
                return;
            }

            stepDone[index] = true;
            RefreshStepTexts();
        }

        private void RefreshStepTexts()
        {
            int doneCount = 0;
            for (int i = 0; i < StepCount; i++)
            {
                bool done = stepDone[i];
                if (done) doneCount++;

                if (stepTexts[i] != null)
                {
                    stepTexts[i].text = (done ? "[OK] " : "[  ] ") + StepLabels[i];
                    stepTexts[i].color = done ? DoneColor : PendingColor;
                }
            }

            if (progressText != null)
            {
                if (doneCount >= StepCount)
                {
                    progressText.text = "SEMUA JURUS DIKUASAI! Kalahkan lawan!";
                    progressText.color = new Color(1f, 0.86f, 0.30f, 1f);
                }
                else
                {
                    progressText.text = $"Progres: {doneCount} / {StepCount} — Kalahkan lawan untuk lanjut";
                    progressText.color = new Color(0.88f, 0.80f, 0.64f, 1f);
                }
            }
        }

        private void RefreshVisibility()
        {
            bool show = gm != null &&
                        gm.IsTutorialWave &&
                        (gm.CurrentState == MatchState.Countdown || gm.CurrentState == MatchState.Fighting);
            SetVisible(show);
        }

        private void SetVisible(bool visible)
        {
            isVisible = visible;
            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }
        }

        private void BuildUI()
        {
            GameObject canvasObj = new GameObject("WaveTutorialCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);

            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Left-side compact Roman tutorial card (clears top Player HUD & bottom Skill bar)
            panelRoot = new GameObject("TutorialCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            panelRoot.transform.SetParent(canvasObj.transform, false);

            RectTransform cardRt = panelRoot.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0f, 0.5f);
            cardRt.anchorMax = new Vector2(0f, 0.5f);
            cardRt.pivot = new Vector2(0f, 0.5f);
            cardRt.anchoredPosition = new Vector2(26f, -12f);
            cardRt.sizeDelta = new Vector2(418f, 286f);

            Image bg = panelRoot.GetComponent<Image>();
            bg.color = new Color(0.11f, 0.07f, 0.05f, 0.84f);
            bg.raycastTarget = false;

            Outline border = panelRoot.GetComponent<Outline>();
            border.effectColor = new Color(0.86f, 0.66f, 0.24f, 0.95f);
            border.effectDistance = new Vector2(2.5f, -2.5f);

            // Header bar
            CreateText(panelRoot.transform, "Title", "TUTORIAL ARENA (WAVE 1)", font, 21, FontStyle.Bold,
                new Color(1f, 0.86f, 0.30f, 1f), new Vector2(18f, -14f), new Vector2(382f, 30f));

            // 6 interactive move checklist lines
            for (int i = 0; i < StepCount; i++)
            {
                float y = -52f - i * 31f;
                stepTexts[i] = CreateText(panelRoot.transform, $"Step_{i}", string.Empty, font, 16, FontStyle.Bold,
                    PendingColor, new Vector2(18f, y), new Vector2(386f, 28f));
            }

            // Footer progress
            progressText = CreateText(panelRoot.transform, "Progress", string.Empty, font, 15, FontStyle.Italic,
                new Color(0.88f, 0.80f, 0.64f, 1f), new Vector2(18f, -246f), new Vector2(386f, 26f));

            RefreshStepTexts();
        }

        private static Text CreateText(
            Transform parent,
            string name,
            string content,
            Font font,
            int fontSize,
            FontStyle style,
            Color color,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;
            txt.color = color;
            txt.text = content;

            Shadow sh = go.GetComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);

            return txt;
        }
    }
}
