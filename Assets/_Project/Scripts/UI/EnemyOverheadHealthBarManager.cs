using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CluckOfTheColosseum
{
    public class EnemyOverheadHealthBarManager : MonoBehaviour
    {
        private class BarSlot
        {
            public GameObject root;
            public RectTransform rootRect;
            public Image borderImage;
            public Image fillImage;
            public Text labelText;
        }

        private readonly List<BarSlot> pool = new List<BarSlot>();
        private RectTransform canvasRect;
        private Font uiFont;

        private void Awake()
        {
            BuildCanvas();
        }

        private void LateUpdate()
        {
            GameManager gm = GameManager.Instance;
            Camera cam = Camera.main;

            bool shouldShow = gm != null &&
                              cam != null &&
                              gm.ActiveEnemies != null &&
                              gm.ActiveEnemies.Count > 1 &&
                              (gm.CurrentState == MatchState.Countdown || gm.CurrentState == MatchState.Fighting);

            if (!shouldShow)
            {
                HideUnusedSlots(0);
                return;
            }

            IReadOnlyList<EnemyAIController> enemies = gm.ActiveEnemies;
            int used = 0;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyAIController enemy = enemies[i];
                if (enemy == null || !enemy.gameObject.activeInHierarchy || enemy.Stats == null || enemy.Stats.IsDead)
                {
                    continue;
                }

                float heightOffset = enemy.IsBoss ? 2.85f : 2.15f;
                Vector3 worldPos = enemy.transform.position + Vector3.up * heightOffset;
                Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
                if (screenPos.z <= 0.5f)
                {
                    continue;
                }

                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, null, out Vector2 localPos))
                {
                    continue;
                }

                BarSlot slot = GetOrCreateSlot(used++);
                slot.root.SetActive(true);
                slot.rootRect.anchoredPosition = localPos;

                bool isBoss = enemy.IsBoss;
                bool isSniper = enemy.IsRangedSniper;
                float barWidth = isBoss ? 146f : (isSniper ? 108f : 98f);
                float barHeight = isBoss ? 15f : 11f;
                slot.rootRect.sizeDelta = new Vector2(barWidth, barHeight);

                float hpNorm = enemy.Stats.HealthNormalized;
                RectTransform fillRt = slot.fillImage.rectTransform;
                fillRt.anchorMax = new Vector2(Mathf.Clamp01(hpNorm), 1f);

                if (isBoss)
                {
                    slot.fillImage.color = enemy.IsPhase2Active
                        ? new Color(1f, 0.36f, 0.08f, 1f)
                        : new Color(0.92f, 0.18f, 0.14f, 1f);
                    slot.borderImage.color = new Color(0.94f, 0.74f, 0.22f, 0.95f);
                }
                else if (isSniper)
                {
                    slot.fillImage.color = enemy.IsAimingShot
                        ? new Color(1f, 0.62f, 0.12f, 1f)
                        : new Color(0.18f, 0.76f, 0.86f, 1f);
                    slot.borderImage.color = enemy.IsAimingShot
                        ? new Color(1f, 0.22f, 0.14f, 0.98f)
                        : new Color(0.12f, 0.32f, 0.38f, 0.94f);
                }
                else
                {
                    slot.fillImage.color = new Color(0.88f, 0.24f, 0.18f, 1f);
                    slot.borderImage.color = new Color(0.14f, 0.10f, 0.08f, 0.90f);
                }

                slot.labelText.enabled = isBoss || isSniper;
                if (isBoss)
                {
                    slot.labelText.text = enemy.IsPhase2Active ? "BOSS RAGE!" : "BOSS";
                    slot.labelText.color = new Color(1f, 0.86f, 0.28f, 1f);
                }
                else if (isSniper)
                {
                    slot.labelText.text = enemy.IsAimingShot ? "KEKER!" : "EGG SNIPER";
                    slot.labelText.color = enemy.IsAimingShot
                        ? new Color(1f, 0.32f, 0.16f, 1f)
                        : new Color(0.45f, 0.92f, 1f, 1f);
                }
            }

            HideUnusedSlots(used);
        }

        private void BuildCanvas()
        {
            GameObject canvasObj = new GameObject("EnemyOverheadBarsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);

            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above comic crowd bubbles (-10), cleanly behind main HUDCanvas (0) and modals
            canvas.sortingOrder = -5;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasRect = canvasObj.GetComponent<RectTransform>();
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private BarSlot GetOrCreateSlot(int index)
        {
            while (pool.Count <= index)
            {
                pool.Add(CreateSlot(pool.Count));
            }
            return pool[index];
        }

        private BarSlot CreateSlot(int index)
        {
            GameObject root = new GameObject($"OverheadHP_{index:00}", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(canvasRect, false);

            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(98f, 11f);

            Image border = root.GetComponent<Image>();
            border.color = new Color(0.12f, 0.08f, 0.06f, 0.92f);
            border.raycastTarget = false;

            GameObject bgObj = new GameObject("Track", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(rt, false);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(2f, 2f);
            bgRt.offsetMax = new Vector2(-2f, -2f);
            Image trackImg = bgObj.GetComponent<Image>();
            trackImg.color = new Color(0.16f, 0.11f, 0.10f, 0.95f);
            trackImg.raycastTarget = false;

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(bgRt, false);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.color = new Color(0.88f, 0.24f, 0.18f, 1f);
            fillImg.raycastTarget = false;

            GameObject lblObj = new GameObject("BossTag", typeof(RectTransform), typeof(Text), typeof(Shadow));
            lblObj.transform.SetParent(rt, false);
            RectTransform lblRt = lblObj.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0.5f, 1f);
            lblRt.anchorMax = new Vector2(0.5f, 1f);
            lblRt.pivot = new Vector2(0.5f, 0f);
            lblRt.anchoredPosition = new Vector2(0f, 3f);
            lblRt.sizeDelta = new Vector2(140f, 20f);

            Text lbl = lblObj.GetComponent<Text>();
            lbl.font = uiFont;
            lbl.fontSize = 13;
            lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = new Color(1f, 0.86f, 0.28f, 1f);
            lbl.raycastTarget = false;
            lbl.enabled = false;

            Shadow sh = lblObj.GetComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.9f);
            sh.effectDistance = new Vector2(1f, -1f);

            root.SetActive(false);

            return new BarSlot
            {
                root = root,
                rootRect = rt,
                borderImage = border,
                fillImage = fillImg,
                labelText = lbl
            };
        }

        private void HideUnusedSlots(int startIndex)
        {
            for (int i = startIndex; i < pool.Count; i++)
            {
                if (pool[i].root.activeSelf)
                {
                    pool[i].root.SetActive(false);
                }
            }
        }
    }
}
