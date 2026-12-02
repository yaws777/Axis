using UnityEngine;

namespace FlagQuiz
{
    /// <summary>Sprites generated in code, so the game needs no art assets to run.</summary>
    public static class QuizSprites
    {
        private static Sprite star;

        /// <summary>A solid 3:2 rectangle whose color is stable for a given key.</summary>
        public static Sprite CreatePlaceholder(string key)
        {
            int hash = 17;
            foreach (char c in key) hash = unchecked(hash * 31 + c);
            float hue = ((hash & 0x7fffffff) % 360) / 360f;
            Color color = Color.HSVToRGB(hue, 0.65f, 0.75f);

            const int width = 96, height = 64;
            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;

            return CreateSprite(pixels, width, height);
        }

        /// <summary>White five-pointed star. Tint it with Image.color.</summary>
        public static Sprite Star
        {
            get
            {
                if (star != null) return star;

                const int size = 128;
                var points = new Vector2[10];
                for (int i = 0; i < points.Length; i++)
                {
                    float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
                    float radius = (i % 2 == 0 ? 0.5f : 0.21f) * size;
                    points[i] = new Vector2(size / 2f + Mathf.Cos(angle) * radius,
                                            size / 2f + Mathf.Sin(angle) * radius);
                }

                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        pixels[y * size + x] = IsInside(points, p) ? Color.white : Color.clear;
                    }
                }

                star = CreateSprite(pixels, size, size);
                return star;
            }
        }

        private static Sprite speaker;
        private static Sprite speakerMuted;

        /// <summary>White speaker with sound waves.</summary>
        public static Sprite Speaker =>
            speaker != null ? speaker : speaker = DrawSpeaker(false);

        /// <summary>White speaker with a cross.</summary>
        public static Sprite SpeakerMuted =>
            speakerMuted != null ? speakerMuted : speakerMuted = DrawSpeaker(true);

        private static Sprite DrawSpeaker(bool muted)
        {
            const int size = 128;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hits = 0; // 2 x 2 samples per pixel smooth the edges.
                    for (int s = 0; s < 4; s++)
                    {
                        var p = new Vector2(x + 0.25f + 0.5f * (s % 2), y + 0.25f + 0.5f * (s / 2));
                        if (IsSpeaker(p, muted)) hits++;
                    }
                    pixels[y * size + x] = new Color(1f, 1f, 1f, hits / 4f);
                }
            }
            return CreateSprite(pixels, size, size);
        }

        private static bool IsSpeaker(Vector2 p, bool muted)
        {
            float dy = Mathf.Abs(p.y - 64f);
            if (p.x >= 12f && p.x <= 36f && dy <= 18f) return true;              // Box.
            if (p.x > 36f && p.x <= 64f && dy <= 18f + (p.x - 36f)) return true; // Cone.

            if (muted)
            {
                // Two diagonal strokes.
                float dx = Mathf.Abs(p.x - 96f);
                return dx <= 18f && Mathf.Abs(dx - dy) <= 6f;
            }

            // Two arcs, within 50 degrees of straight ahead.
            Vector2 d = p - new Vector2(64f, 64f);
            if (d.x <= 0f || Mathf.Abs(d.y) > d.x * 1.2f) return false;
            float r = d.magnitude;
            return Mathf.Abs(r - 25f) <= 5f || Mathf.Abs(r - 47f) <= 5f;
        }

        private static Sprite home;

        /// <summary>White house with a door. Tint it with Image.color.</summary>
        public static Sprite Home
        {
            get
            {
                if (home != null) return home;

                const int size = 128;
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        int hits = 0; // 2 x 2 samples per pixel smooth the edges.
                        for (int s = 0; s < 4; s++)
                        {
                            var p = new Vector2(x + 0.25f + 0.5f * (s % 2), y + 0.25f + 0.5f * (s / 2));
                            if (IsHome(p)) hits++;
                        }
                        pixels[y * size + x] = new Color(1f, 1f, 1f, hits / 4f);
                    }
                }
                home = CreateSprite(pixels, size, size);
                return home;
            }
        }

        private static bool IsHome(Vector2 p)
        {
            float dx = Mathf.Abs(p.x - 64f);
            if (p.y >= 62f) return p.y <= 118f - dx;          // Roof.
            if (p.y < 12f || dx > 40f) return false;
            return dx > 12f || p.y > 44f;                     // Walls around the door.
        }

        private static Sprite skip;

        /// <summary>White "skip" sign: two arrows and a bar. Tint it with Image.color.</summary>
        public static Sprite Skip
        {
            get
            {
                if (skip != null) return skip;

                const int size = 128;
                var first = new[] { new Vector2(10, 24), new Vector2(60, 64), new Vector2(10, 104) };
                var second = new[] { new Vector2(58, 24), new Vector2(108, 64), new Vector2(58, 104) };
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        bool bar = p.x >= 108f && p.x <= 120f && p.y >= 24f && p.y <= 104f;
                        bool solid = bar || IsInside(first, p) || IsInside(second, p);
                        pixels[y * size + x] = solid ? Color.white : Color.clear;
                    }
                }

                skip = CreateSprite(pixels, size, size);
                return skip;
            }
        }

        // Even-odd ray casting point-in-polygon test.
        private static bool IsInside(Vector2[] polygon, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if ((a.y > p.y) != (b.y > p.y) &&
                    p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static Sprite CreateSprite(Color[] pixels, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
        }
    }
}
