using UnityEngine;

namespace SmartTriage.UI
{
    /// <summary>
    /// Generates crisp procedural 9-sliced rounded rectangles, circles, and glow sprites at runtime
    /// so uGUI panels never look like flat sharp-cornered white boxes.
    /// </summary>
    public static class RuntimeUISprites
    {
        private static Sprite _roundedRect;
        private static Sprite _circle;
        private static Sprite _circleRing;

        public static Sprite RoundedRect
        {
            get
            {
                if (_roundedRect == null)
                    _roundedRect = CreateRoundedRectSprite(64, 14, 1.5f);
                return _roundedRect;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (_circle == null)
                    _circle = CreateCircleSprite(128, false);
                return _circle;
            }
        }

        public static Sprite CircleRing
        {
            get
            {
                if (_circleRing == null)
                    _circleRing = CreateCircleSprite(128, true);
                return _circleRing;
            }
        }

        private static Sprite CreateRoundedRectSprite(int size, int radius, float aa)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float r = radius;
            float half = size * 0.5f;
            float boxHalf = half - r;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);
                    float dx = Mathf.Max(px - boxHalf, 0f);
                    float dy = Mathf.Max(py - boxHalf, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float alpha = Mathf.Clamp01(0.5f - dist / aa);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            var border = new Vector4(radius + 2, radius + 2, radius + 2, radius + 2);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static Sprite CreateCircleSprite(int size, bool ringOnly)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = size * 0.5f;
            float outerR = half - 2f;
            float innerR = outerR - 5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha;
                    if (ringOnly)
                    {
                        float aOut = Mathf.Clamp01(outerR - d + 0.5f);
                        float aIn = Mathf.Clamp01(d - innerR + 0.5f);
                        alpha = aOut * aIn;
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(outerR - d + 0.5f);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
