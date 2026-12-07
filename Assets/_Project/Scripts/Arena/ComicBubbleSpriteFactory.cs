using UnityEngine;

namespace CluckOfTheColosseum
{
    public static class ComicBubbleSpriteFactory
    {
        private static Sprite normalBubbleSprite;
        private static Sprite shoutBubbleSprite;

        public static Sprite GetNormalBubbleSprite()
        {
            if (normalBubbleSprite == null)
            {
                normalBubbleSprite = BuildComicBubbleSprite(isShout: false);
            }
            return normalBubbleSprite;
        }

        public static Sprite GetShoutBubbleSprite()
        {
            if (shoutBubbleSprite == null)
            {
                shoutBubbleSprite = BuildComicBubbleSprite(isShout: true);
            }
            return shoutBubbleSprite;
        }

        private static Sprite BuildComicBubbleSprite(bool isShout)
        {
            const int width = 288;
            const int height = 184;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);
            tex.name = isShout ? "ComicShoutBubbleTex" : "ComicNormalBubbleTex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[width * height];

            // Main bubble center & radii (leaving room at bottom for pointer tail)
            Vector2 center = new Vector2(width * 0.5f, height * 0.60f);
            float rx = isShout ? 114f : 124f;
            float ry = isShout ? 54f : 58f;

            // Pointer tail triangle dipping toward bottom center-left
            Vector2 tailA = new Vector2(width * 0.44f, height * 0.34f);
            Vector2 tailB = new Vector2(width * 0.58f, height * 0.34f);
            Vector2 tailTip = new Vector2(width * 0.46f, 8f);

            Color inkColor = new Color(0.09f, 0.06f, 0.05f, 1f);
            Color shadowColor = new Color(0.08f, 0.05f, 0.04f, 0.42f);
            Color fillTop = isShout ? new Color(1.00f, 0.94f, 0.36f, 1f) : new Color(1.00f, 0.99f, 0.95f, 1f);
            Color fillBot = isShout ? new Color(1.00f, 0.74f, 0.18f, 1f) : new Color(0.95f, 0.92f, 0.84f, 1f);
            Color highlightColor = new Color(1f, 1f, 1f, isShout ? 0.32f : 0.65f);

            const float outlineThickness = 6.2f;
            const float aaWidth = 1.6f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = EvaluateBubbleSdf(p, center, rx, ry, tailA, tailB, tailTip, isShout);

                    // Comic offset drop shadow (bottom-right)
                    float dShadow = EvaluateBubbleSdf(p + new Vector2(-6f, 6f), center, rx, ry, tailA, tailB, tailTip, isShout);
                    float shadowAlpha = Mathf.Clamp01((outlineThickness * 0.5f - dShadow) / aaWidth) * shadowColor.a;

                    // Outer silhouette including black ink outline
                    float outerAlpha = Mathf.Clamp01((outlineThickness - d) / aaWidth);
                    float innerMask = Mathf.Clamp01((-d) / aaWidth);

                    Color col = Color.clear;
                    if (shadowAlpha > 0.001f)
                    {
                        col = new Color(shadowColor.r, shadowColor.g, shadowColor.b, shadowAlpha);
                    }

                    if (outerAlpha > 0.001f)
                    {
                        float gradT = Mathf.Clamp01((p.y - (center.y - ry)) / (ry * 2f));
                        Color fill = Color.Lerp(fillBot, fillTop, gradT);

                        // Subtle comic glossy highlight near upper-left interior
                        float hlDist = Vector2.Distance(
                            new Vector2((p.x - (center.x - rx * 0.36f)) / 42f, (p.y - (center.y + ry * 0.44f)) / 12f),
                            Vector2.zero);
                        if (hlDist < 1f && innerMask > 0.5f)
                        {
                            float hl = (1f - hlDist) * highlightColor.a;
                            fill = Color.Lerp(fill, Color.white, hl);
                        }

                        Color bubblePixel = Color.Lerp(inkColor, fill, innerMask);
                        bubblePixel.a = outerAlpha;

                        // Alpha-composite bubble over shadow
                        float outA = bubblePixel.a + col.a * (1f - bubblePixel.a);
                        if (outA > 0.0001f)
                        {
                            col.r = (bubblePixel.r * bubblePixel.a + col.r * col.a * (1f - bubblePixel.a)) / outA;
                            col.g = (bubblePixel.g * bubblePixel.a + col.g * col.a * (1f - bubblePixel.a)) / outA;
                            col.b = (bubblePixel.b * bubblePixel.a + col.b * col.a * (1f - bubblePixel.a)) / outA;
                            col.a = outA;
                        }
                    }

                    pixels[y * width + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);

            return Sprite.Create(
                tex,
                new Rect(0f, 0f, width, height),
                new Vector2(0.46f, 0.04f),
                100f);
        }

        private static float EvaluateBubbleSdf(
            Vector2 p,
            Vector2 center,
            float rx,
            float ry,
            Vector2 tailA,
            Vector2 tailB,
            Vector2 tailTip,
            bool isShout)
        {
            Vector2 q = p - center;
            float dBody;

            if (!isShout)
            {
                // Rounded comic pill-oval (super-ellipse blend for friendly comic silhouette)
                float nx = Mathf.Abs(q.x) / rx;
                float ny = Mathf.Abs(q.y) / ry;
                float power = 2.65f;
                float norm = Mathf.Pow(Mathf.Pow(nx, power) + Mathf.Pow(ny, power), 1f / power);
                dBody = (norm - 1f) * Mathf.Min(rx, ry);
            }
            else
            {
                // Spiky 14-point comic shout starburst
                float angle = Mathf.Atan2(q.y / ry, q.x / rx);
                float spike = Mathf.Abs(Mathf.Cos(angle * 7f));
                float jaggedRadiusScale = 0.84f + 0.25f * Mathf.Pow(spike, 1.4f);
                float nx = q.x / (rx * jaggedRadiusScale);
                float ny = q.y / (ry * jaggedRadiusScale);
                float distNorm = Mathf.Sqrt(nx * nx + ny * ny);
                dBody = (distNorm - 1f) * Mathf.Min(rx, ry) * 0.85f;
            }

            float dTail = SignedDistanceTriangle(p, tailA, tailB, tailTip);
            return Mathf.Min(dBody, dTail);
        }

        private static float SignedDistanceTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 e0 = b - a; Vector2 v0 = p - a;
            Vector2 e1 = c - b; Vector2 v1 = p - b;
            Vector2 e2 = a - c; Vector2 v2 = p - c;

            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));

            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d0 = new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x));
            Vector2 d1 = new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x));
            Vector2 d2 = new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x));

            Vector2 d = new Vector2(
                Mathf.Min(d0.x, Mathf.Min(d1.x, d2.x)),
                Mathf.Min(d0.y, Mathf.Min(d1.y, d2.y)));

            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }
    }
}
