using UnityEngine;

namespace SmartTriage.UI
{
    /// <summary>
    /// Generates crisp procedural 9-sliced rounded rectangles, pills, crisp anti-aliased outlines,
    /// soft shadows, circles, and medical icons at runtime for clean clinical uGUI rendering.
    /// </summary>
    public static class RuntimeUISprites
    {
        private static Sprite _roundedRect;
        private static Sprite _roundedBorder;
        private static Sprite _pillRect;
        private static Sprite _pillBorder;
        private static Sprite _softShadow;
        private static Sprite _circle;
        private static Sprite _circleRing;
        private static Sprite _medicalCrossIcon;
        private static Sprite _chatBubbleIcon;

        public static Sprite RoundedRect
        {
            get
            {
                if (_roundedRect == null)
                    _roundedRect = CreateRoundedRectSprite(64, 14, 1.4f, false, 0f);
                return _roundedRect;
            }
        }

        public static Sprite RoundedBorder
        {
            get
            {
                if (_roundedBorder == null)
                    _roundedBorder = CreateRoundedRectSprite(64, 14, 1.3f, true, 1.6f);
                return _roundedBorder;
            }
        }

        public static Sprite PillRect
        {
            get
            {
                if (_pillRect == null)
                    _pillRect = CreateRoundedRectSprite(64, 24, 1.4f, false, 0f);
                return _pillRect;
            }
        }

        public static Sprite PillBorder
        {
            get
            {
                if (_pillBorder == null)
                    _pillBorder = CreateRoundedRectSprite(64, 24, 1.3f, true, 1.7f);
                return _pillBorder;
            }
        }

        public static Sprite SoftShadow
        {
            get
            {
                if (_softShadow == null)
                    _softShadow = CreateSoftShadowSprite(96, 20, 14f);
                return _softShadow;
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

        public static Sprite MedicalCrossIcon
        {
            get
            {
                if (_medicalCrossIcon == null)
                    _medicalCrossIcon = CreateMedicalCrossSprite(96);
                return _medicalCrossIcon;
            }
        }

        public static Sprite ChatBubbleIcon
        {
            get
            {
                if (_chatBubbleIcon == null)
                    _chatBubbleIcon = CreateChatBubbleSprite(96);
                return _chatBubbleIcon;
            }
        }

        private static Sprite CreateRoundedRectSprite(int size, int radius, float aa, bool borderOnly, float borderWidth)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float r = radius;
            float half = size * 0.5f;
            float boxHalf = half - r - 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);
                    float dx = Mathf.Max(px - boxHalf, 0f);
                    float dy = Mathf.Max(py - boxHalf, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;

                    float alpha;
                    if (borderOnly)
                    {
                        float outer = Mathf.Clamp01(0.5f - dist / aa);
                        float inner = Mathf.Clamp01(0.5f - (-dist - borderWidth) / aa);
                        alpha = outer * inner;
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(0.5f - dist / aa);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            int b = Mathf.Min(size / 2 - 2, radius + 3);
            var border = new Vector4(b, b, b, b);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static Sprite CreateSoftShadowSprite(int size, int radius, float blur)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = size * 0.5f;
            float inset = blur + 2f;
            float boxHalf = half - inset - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);
                    float dx = Mathf.Max(px - boxHalf, 0f);
                    float dy = Mathf.Max(py - boxHalf, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    float t = Mathf.Clamp01(1f - Mathf.Max(dist, 0f) / blur);
                    float alpha = t * t * (3f - 2f * t);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            int b = Mathf.Min(size / 2 - 2, (int)(inset + radius));
            var border = new Vector4(b, b, b, b);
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
            float innerR = outerR - 4.5f;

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

        private static Sprite CreateMedicalCrossSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = size * 0.5f;
            float armLen = size * 0.34f;
            float armThick = size * 0.135f;
            float cornerR = size * 0.08f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);

                    // Horizontal rounded bar
                    float hdx = Mathf.Max(px - (armLen - cornerR), 0f);
                    float hdy = Mathf.Max(py - (armThick - cornerR), 0f);
                    float hDist = Mathf.Sqrt(hdx * hdx + hdy * hdy) - cornerR;

                    // Vertical rounded bar
                    float vdx = Mathf.Max(px - (armThick - cornerR), 0f);
                    float vdy = Mathf.Max(py - (armLen - cornerR), 0f);
                    float vDist = Mathf.Sqrt(vdx * vdx + vdy * vdy) - cornerR;

                    float dist = Mathf.Min(hDist, vDist);
                    float alpha = Mathf.Clamp01(0.5f - dist / 1.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateChatBubbleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = size * 0.5f;
            float cx = half;
            float cy = half + size * 0.04f;
            float rx = size * 0.34f;
            float ry = size * 0.27f;
            float r = size * 0.14f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;

                    // Main rounded bubble
                    float bx = Mathf.Abs(px - cx);
                    float by = Mathf.Abs(py - cy);
                    float dx = Mathf.Max(bx - (rx - r), 0f);
                    float dy = Mathf.Max(by - (ry - r), 0f);
                    float bubbleDist = Mathf.Sqrt(dx * dx + dy * dy) - r;

                    // Small bottom-left pointer tail
                    float tx = px - (cx - rx * 0.55f);
                    float ty = py - (cy - ry - size * 0.04f);
                    float tailDist = Mathf.Max(Mathf.Abs(tx + ty * 0.6f) - size * 0.07f, Mathf.Abs(ty) - size * 0.08f);

                    float shapeDist = Mathf.Min(bubbleDist, tailDist);
                    float outerAlpha = Mathf.Clamp01(0.5f - shapeDist / 1.4f);

                    // Cut out 3 tiny horizontal dots inside the bubble
                    float dotR = size * 0.042f;
                    float d1 = Vector2.Distance(new Vector2(px, py), new Vector2(cx - size * 0.13f, cy)) - dotR;
                    float d2 = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy)) - dotR;
                    float d3 = Vector2.Distance(new Vector2(px, py), new Vector2(cx + size * 0.13f, cy)) - dotR;
                    float dotAlpha = Mathf.Clamp01(0.5f - Mathf.Min(d1, Mathf.Min(d2, d3)) / 1.2f);

                    float finalAlpha = outerAlpha * (1f - dotAlpha);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, finalAlpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
