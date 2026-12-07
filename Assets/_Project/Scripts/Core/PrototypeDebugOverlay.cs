using UnityEngine;

namespace CluckOfTheColosseum
{
    /// <summary>
    /// Lightweight prototype HUD for testing Phase 1 &amp; Phase 2 before Phase 3 Canvas UI is added.
    /// Disable or remove once HUDController and UpgradeUIController are active.
    /// </summary>
    public class PrototypeDebugOverlay : MonoBehaviour
    {
        [SerializeField] private bool showOverlay = true;

        private string centerBanner = string.Empty;
        private float bossBannerTimer;

        private void OnEnable()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                Subscribe(gm);
            }
        }

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                Unsubscribe(gm);
                Subscribe(gm);
            }
        }

        private void OnDisable()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                Unsubscribe(gm);
            }
        }

        private void Update()
        {
            if (bossBannerTimer > 0f)
            {
                bossBannerTimer = Mathf.Max(0f, bossBannerTimer - Time.deltaTime);
            }
        }

        private void Subscribe(GameManager gm)
        {
            gm.OnCountdownTick += HandleCountdownTick;
            gm.OnBossPhase2Triggered += HandleBossPhase2;
        }

        private void Unsubscribe(GameManager gm)
        {
            gm.OnCountdownTick -= HandleCountdownTick;
            gm.OnBossPhase2Triggered -= HandleBossPhase2;
        }

        private void HandleCountdownTick(string label)
        {
            centerBanner = label;
        }

        private void HandleBossPhase2()
        {
            bossBannerTimer = 2.5f;
        }

        private void OnGUI()
        {
            if (!showOverlay)
            {
                return;
            }

            GameManager gm = GameManager.Instance;
            if (gm == null)
            {
                return;
            }

            DrawPlayerPanel(gm);
            DrawEnemyPanel(gm);
            DrawControlsHint();
            DrawCenterBanner();

            if (gm.CurrentState == MatchState.Upgrade)
            {
                DrawUpgradeWindow(gm);
            }
            else if (gm.CurrentState == MatchState.Victory || gm.CurrentState == MatchState.Defeat)
            {
                DrawEndMatchWindow(gm);
            }
        }

        private void DrawPlayerPanel(GameManager gm)
        {
            if (gm.Player == null || gm.Player.Stats == null)
            {
                return;
            }

            FighterStats stats = gm.Player.Stats;
            CombatController combat = gm.Player.Combat;

            GUILayout.BeginArea(new Rect(16, 16, 300, 145), GUI.skin.box);
            GUILayout.Label($"PLAYER: {stats.FighterName}   |   Gold: {gm.Upgrades.ArenaGold}");
            GUILayout.Label($"HP: {stats.CurrentHP:0}/{stats.MaxHP:0}");
            DrawBar(stats.HealthNormalized, Color.green);
            GUILayout.Label($"Stamina: {stats.CurrentStamina:0}/{stats.MaxStamina:0}");
            DrawBar(stats.StaminaNormalized, new Color(0.95f, 0.78f, 0.15f));
            string airTag = combat.IsFluttering ? " [FLOAT]" : (!combat.IsGrounded ? " [AIR]" : string.Empty);
            GUILayout.Label($"State: {combat.CurrentState}{airTag} | Heavy CD: {combat.HeavyCooldownNormalized:0.00} | Dash CD: {combat.DashCooldownNormalized:0.00}");
            GUILayout.EndArea();
        }

        private void DrawEnemyPanel(GameManager gm)
        {
            if (gm.CurrentEnemy == null || gm.CurrentEnemy.Stats == null)
            {
                return;
            }

            FighterStats stats = gm.CurrentEnemy.Stats;
            string bossTag = gm.CurrentEnemy.IsPhase2Active ? " [PHASE 2!]" : string.Empty;

            GUILayout.BeginArea(new Rect(Screen.width - 316, 16, 300, 120), GUI.skin.box);
            GUILayout.Label($"WAVE {gm.CurrentWaveIndex + 1}/{gm.TotalWaves}: {stats.FighterName}{bossTag}");
            GUILayout.Label($"HP: {stats.CurrentHP:0}/{stats.MaxHP:0}");
            DrawBar(stats.HealthNormalized, new Color(0.9f, 0.2f, 0.18f));
            GUILayout.Label($"AI State: {gm.CurrentEnemy.CurrentAIState}");
            GUILayout.EndArea();
        }

        private void DrawControlsHint()
        {
            GUILayout.BeginArea(new Rect(16, Screen.height - 62, 740, 46), GUI.skin.box);
            GUILayout.Label("WASD: Move | Space: Jump / Hold Float | Shift: Dash | LMB/J: Peck / Air Kick | RMB/K: Heavy / Dropkick | Q/L: Block");
            GUILayout.EndArea();
        }

        private void DrawCenterBanner()
        {
            string text = !string.IsNullOrEmpty(centerBanner)
                ? centerBanner
                : (bossBannerTimer > 0f ? "BOSS PHASE 2: ENRAGED SHOCKWAVE!" : string.Empty);

            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            style.normal.textColor = Color.yellow;

            GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, 60), text, style);
        }

        private void DrawUpgradeWindow(GameManager gm)
        {
            float w = 360f;
            float h = 240f;
            Rect rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

            GUILayout.BeginArea(rect, GUI.skin.window);
            GUILayout.Label($"ROUND {gm.CurrentWaveIndex + 1} CLEARED!   Arena Gold: {gm.Upgrades.ArenaGold}");
            GUILayout.Space(8);

            DrawUpgradeButton(gm, UpgradeType.MaxHealth);
            DrawUpgradeButton(gm, UpgradeType.AttackDamage);
            DrawUpgradeButton(gm, UpgradeType.StaminaRegen);

            GUILayout.Space(12);
            if (GUILayout.Button($"NEXT CHALLENGER (Wave {gm.CurrentWaveIndex + 2}/{gm.TotalWaves})", GUILayout.Height(36)))
            {
                gm.ProceedToNextWave();
            }
            GUILayout.EndArea();
        }

        private void DrawUpgradeButton(GameManager gm, UpgradeType type)
        {
            int cost = gm.Upgrades.GetUpgradeCost(type);
            int level = gm.Upgrades.GetUpgradeLevel(type);
            string desc = gm.Upgrades.GetUpgradeDescription(type);
            bool canAfford = gm.Upgrades.CanAfford(type);

            GUI.enabled = canAfford;
            if (GUILayout.Button($"{desc} (Lv.{level}) - {cost} Gold", GUILayout.Height(32)))
            {
                gm.PurchaseUpgrade(type);
            }
            GUI.enabled = true;
        }

        private void DrawEndMatchWindow(GameManager gm)
        {
            float w = 300f;
            float h = 150f;
            Rect rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

            GUILayout.BeginArea(rect, GUI.skin.window);
            string title = gm.CurrentState == MatchState.Victory
                ? "COLOSSEUM CHAMPION!"
                : "KNOCKED OUT!";
            GUILayout.Label(title);
            GUILayout.Space(12);

            if (gm.CurrentState == MatchState.Defeat)
            {
                if (GUILayout.Button("Retry Wave", GUILayout.Height(32)))
                {
                    gm.RetryCurrentWave();
                }
            }

            if (GUILayout.Button("Restart Full Run", GUILayout.Height(32)))
            {
                gm.StartNewRun();
            }

            GUILayout.EndArea();
        }

        private void DrawBar(float normalized, Color fillColor)
        {
            Rect rect = GUILayoutUtility.GetRect(260, 14);
            Color prev = GUI.color;
            GUI.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = fillColor;
            Rect fill = new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(normalized), rect.height);
            GUI.DrawTexture(fill, Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
