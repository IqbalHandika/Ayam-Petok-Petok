using UnityEngine;
using UnityEngine.UI;

namespace CluckOfTheColosseum
{
    public class ComicSpeechBubble : MonoBehaviour
    {
        private RectTransform rootRect;
        private RectTransform canvasRect;
        private Image bubbleImage;
        private Text bubbleText;

        private SpectatorRooster targetSpectator;
        private float elapsed;
        private float duration;
        private float baseTiltDeg;
        private bool isShout;
        private bool active;

        public bool IsActive => active;
        public SpectatorRooster TargetSpectator => targetSpectator;
        public Vector2 CurrentCanvasPosition => rootRect != null ? rootRect.anchoredPosition : Vector2.zero;

        public static ComicSpeechBubble Create(RectTransform parentCanvasRect, Font font, int poolIndex)
        {
            GameObject go = new GameObject($"ComicBubble_{poolIndex:00}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parentCanvasRect, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.46f, 0.04f);
            rt.sizeDelta = new Vector2(180f, 92f);

            Image img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = false;
            img.sprite = ComicBubbleSpriteFactory.GetNormalBubbleSprite();

            GameObject txtGo = new GameObject("GibberishText", typeof(RectTransform), typeof(Text), typeof(Outline));
            txtGo.transform.SetParent(rt, false);

            RectTransform txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.14f, 0.36f);
            txtRt.anchorMax = new Vector2(0.86f, 0.88f);
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            Text txt = txtGo.GetComponent<Text>();
            txt.font = font;
            txt.fontStyle = FontStyle.BoldAndItalic;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 13;
            txt.resizeTextMaxSize = 25;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;
            txt.color = new Color(0.10f, 0.07f, 0.05f, 1f);

            Outline outline = txtGo.GetComponent<Outline>();
            outline.effectColor = new Color(1f, 0.98f, 0.90f, 0.85f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            ComicSpeechBubble bubble = go.AddComponent<ComicSpeechBubble>();
            bubble.rootRect = rt;
            bubble.canvasRect = parentCanvasRect;
            bubble.bubbleImage = img;
            bubble.bubbleText = txt;
            go.SetActive(false);

            return bubble;
        }

        public void Show(SpectatorRooster spectator, string gibberishText, float lifetime, bool shout, Camera cam)
        {
            targetSpectator = spectator;
            duration = Mathf.Max(0.6f, lifetime);
            elapsed = 0f;
            isShout = shout;
            baseTiltDeg = Random.Range(shout ? -8.5f : -5.5f, shout ? 8.5f : 5.5f);
            active = true;

            bubbleImage.sprite = shout
                ? ComicBubbleSpriteFactory.GetShoutBubbleSprite()
                : ComicBubbleSpriteFactory.GetNormalBubbleSprite();

            bubbleText.text = gibberishText;
            bubbleText.color = shout
                ? new Color(0.58f, 0.07f, 0.04f, 1f)
                : new Color(0.11f, 0.07f, 0.05f, 1f);

            float width = Mathf.Clamp(98f + gibberishText.Length * 10.2f, 136f, 258f) * (shout ? 1.12f : 1f);
            float height = shout ? 106f : 86f;
            rootRect.sizeDelta = new Vector2(width, height);

            gameObject.SetActive(true);
            spectator.StartChatter(duration * 0.92f, shout);

            if (cam != null)
            {
                UpdateScreenPlacement(cam);
            }
        }

        public void HideImmediate()
        {
            active = false;
            targetSpectator = null;
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        public void Tick(float dt, Camera cam, bool allowVisible)
        {
            if (!active)
            {
                return;
            }

            elapsed += dt;
            if (elapsed >= duration || targetSpectator == null || cam == null || !allowVisible)
            {
                HideImmediate();
                return;
            }

            UpdateScreenPlacement(cam);
        }

        private void UpdateScreenPlacement(Camera cam)
        {
            Vector3 worldPos = targetSpectator.BubbleAnchor.position;
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);

            // Hide cleanly if spectator swung behind camera
            if (screenPos.z <= 1.2f)
            {
                rootRect.localScale = Vector3.zero;
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, null, out Vector2 localPos))
            {
                rootRect.localScale = Vector3.zero;
                return;
            }

            // Clamp slightly inside visible canvas bounds so edges don't clip awkwardly
            Vector2 halfCanvas = canvasRect.rect.size * 0.5f;
            localPos.x = Mathf.Clamp(localPos.x, -halfCanvas.x + 115f, halfCanvas.x - 115f);
            localPos.y = Mathf.Clamp(localPos.y, -halfCanvas.y + 70f, halfCanvas.y - 125f);

            // Slight comic shake on shout bubbles
            if (isShout && elapsed < duration * 0.65f)
            {
                localPos.x += Mathf.Sin(elapsed * 58f) * 2.8f;
                localPos.y += Mathf.Cos(elapsed * 49f) * 2.0f;
            }

            rootRect.anchoredPosition = localPos;

            // Distance scaling so closer front-row roosters feel punchier than upper stands
            float depthScale = Mathf.Clamp(22f / Mathf.Max(8f, screenPos.z), 0.60f, 1.06f);
            float animScale = ComputePopScale();
            float finalScale = depthScale * animScale;
            rootRect.localScale = new Vector3(finalScale, finalScale, 1f);

            float tilt = baseTiltDeg + Mathf.Sin(elapsed * (isShout ? 18f : 7f)) * (isShout ? 3.5f : 1.5f);
            rootRect.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        private float ComputePopScale()
        {
            const float popInTime = 0.16f;
            const float popOutTime = 0.16f;

            if (elapsed < popInTime)
            {
                float t = elapsed / popInTime;
                // Elastic comic overshoot 0 -> 1.22 -> 1.0
                if (t < 0.65f)
                {
                    float u = t / 0.65f;
                    return Mathf.Lerp(0f, 1.22f, 1f - (1f - u) * (1f - u));
                }
                float v = (t - 0.65f) / 0.35f;
                return Mathf.Lerp(1.22f, 1f, v);
            }

            float remaining = duration - elapsed;
            if (remaining < popOutTime)
            {
                float t = Mathf.Clamp01(remaining / popOutTime);
                return t * t;
            }

            return 1f;
        }
    }
}
