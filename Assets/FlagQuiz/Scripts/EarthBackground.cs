using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FlagQuiz
{
    /// <summary>
    /// Space background with twinkling stars and a rotating Earth, all made in code.
    /// Drag to spin the planet. Click empty space to make a ripple.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class EarthBackground : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public Color spaceColor = new Color(0.015f, 0.035f, 0.09f);
        public float autoSpinDegrees = 6f;
        public float globeSize = 1000f;
        [Range(0, 300)] public int starCount = 120;

        private const int TextureSize = 384;
        private const int MapWidth = 360, MapHeight = 180;
        private const float TiltDegrees = 18f;

        private RawImage globe;
        private Texture2D globeTexture;
        private Color32[] pixels;
        private Color32[] map;

        // Per globe pixel, computed once: map row, longitude offset, light and edge alpha.
        private int[] rows, columns;
        private float[] light, alpha;

        private Image[] stars;
        private float[] starPhase;
        private RectTransform ripple;
        private Image rippleImage;
        private float rippleTime = 1f;

        private float longitude = 20f;
        private float velocity;
        private bool dragging;
        private float redrawTimer;
        private float brightness = 1f, targetBrightness = 1f;

        /// <summary>Dims the planet so that gameplay text stays readable.</summary>
        public void SetDimmed(bool dimmed) => targetBrightness = dimmed ? 0.4f : 1f;

        private void Awake()
        {
            GetComponent<Image>().color = spaceColor;
            velocity = autoSpinDegrees;

            CreateStars();
            CreateGlow();
            BuildMap();
            BuildProjection();
            CreateGlobe();
            CreateRipple();
            Redraw();
        }

        private void OnDestroy()
        {
            if (globeTexture != null) Destroy(globeTexture);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (!dragging)
            {
                // A flick keeps spinning, then settles back to the idle speed.
                velocity = Mathf.Lerp(velocity, autoSpinDegrees, 1f - Mathf.Exp(-1.5f * dt));
                longitude = Mathf.Repeat(longitude - velocity * dt, 360f);
            }

            brightness = Mathf.MoveTowards(brightness, targetBrightness, dt * 2f);
            globe.color = new Color(brightness, brightness, brightness, 1f);

            redrawTimer += dt;
            if (redrawTimer >= 1f / 30f)
            {
                redrawTimer = 0f;
                Redraw();
            }

            for (int i = 0; i < stars.Length; i++)
            {
                float a = 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 1.6f + starPhase[i]);
                stars[i].color = new Color(1f, 1f, 1f, a);
            }

            if (rippleTime < 1f)
            {
                rippleTime += dt * 1.8f;
                float t = Mathf.Clamp01(rippleTime);
                ripple.sizeDelta = Vector2.one * Mathf.Lerp(20f, 260f, t);
                rippleImage.color = new Color(0.5f, 0.85f, 1f, 1f - t);
            }
        }

        // ---------- Input ----------

        public void OnBeginDrag(PointerEventData eventData) => dragging = true;

        public void OnDrag(PointerEventData eventData)
        {
            float degrees = eventData.delta.x * 180f / Mathf.Max(1, Screen.width);
            longitude = Mathf.Repeat(longitude - degrees, 360f);
            float speed = degrees / Mathf.Max(0.001f, Time.unscaledDeltaTime);
            velocity = Mathf.Clamp(speed, -240f, 240f);
        }

        public void OnEndDrag(PointerEventData eventData) => dragging = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.dragging) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                    eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                ripple.anchoredPosition = local;
                rippleTime = 0f;
            }
        }

        // ---------- Scene pieces ----------

        private Image AddImage(string childName, float size)
        {
            var go = new GameObject(childName, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.sizeDelta = Vector2.one * size;
            var image = go.GetComponent<Image>();
            image.raycastTarget = false; // Drags and clicks go to the background itself.
            return image;
        }

        private void CreateStars()
        {
            stars = new Image[starCount];
            starPhase = new float[starCount];
            var random = new System.Random(7);

            for (int i = 0; i < starCount; i++)
            {
                stars[i] = AddImage("Star", 2f + (float)random.NextDouble() * 4f);
                RectTransform rect = stars[i].rectTransform;
                var anchor = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
                rect.anchorMin = rect.anchorMax = anchor;
                starPhase[i] = (float)random.NextDouble() * Mathf.PI * 2f;
            }
        }

        private void CreateGlow()
        {
            Image glow = AddImage("Atmosphere", globeSize * 1.2f);
            glow.sprite = RadialSprite(256, r =>
            {
                float edge = 1f / 1.2f; // Where the planet's rim is.
                float a = r < edge ? 0.45f : 0.45f * Mathf.Pow(Mathf.Clamp01((1f - r) / (1f - edge)), 2f);
                return new Color(0.25f, 0.6f, 1f, a);
            });
        }

        private void CreateGlobe()
        {
            globeTexture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };

            var go = new GameObject("Earth", typeof(RectTransform), typeof(RawImage));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.sizeDelta = Vector2.one * globeSize;
            globe = go.GetComponent<RawImage>();
            globe.texture = globeTexture;
            globe.raycastTarget = false;
        }

        private void CreateRipple()
        {
            rippleImage = AddImage("Ripple", 20f);
            rippleImage.sprite = RadialSprite(128,
                r => new Color(1f, 1f, 1f, r > 0.82f && r <= 1f ? 1f : 0f));
            rippleImage.color = Color.clear;
            ripple = rippleImage.rectTransform;
        }

        private static Sprite RadialSprite(int size, System.Func<float, Color> colorAt)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            var colors = new Color[size * size];
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude / half;
                    colors[y * size + x] = colorAt(r);
                }
            }
            texture.SetPixels(colors);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        // ---------- Globe rendering ----------

        private void BuildProjection()
        {
            int count = TextureSize * TextureSize;
            pixels = new Color32[count];
            rows = new int[count];
            columns = new int[count];
            light = new float[count];
            alpha = new float[count];

            float tilt = TiltDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(tilt), sin = Mathf.Sin(tilt);
            Vector3 sun = new Vector3(-0.45f, 0.5f, 0.75f).normalized;
            float half = TextureSize / 2f;

            for (int i = 0; i < count; i++)
            {
                float x = (i % TextureSize + 0.5f - half) / (half - 1f);
                float y = (i / TextureSize + 0.5f - half) / (half - 1f);
                float r = Mathf.Sqrt(x * x + y * y);
                alpha[i] = Mathf.Clamp01((1f - r) * half); // Smooth edge.
                if (r > 1f) continue;

                float z = Mathf.Sqrt(1f - r * r);
                float worldY = y * cos + z * sin;
                float worldZ = -y * sin + z * cos;

                float lat = Mathf.Asin(Mathf.Clamp(worldY, -1f, 1f)) * Mathf.Rad2Deg;
                float lon = Mathf.Atan2(x, worldZ) * Mathf.Rad2Deg;
                rows[i] = Mathf.Clamp((int)(lat + 90f), 0, MapHeight - 1);
                columns[i] = Mathf.RoundToInt(lon + 180f);
                light[i] = 0.3f + 0.75f * Mathf.Clamp01(Vector3.Dot(new Vector3(x, y, z), sun));
            }
        }

        private void Redraw()
        {
            int shift = Mathf.RoundToInt(longitude);
            for (int i = 0; i < pixels.Length; i++)
            {
                float a = alpha[i];
                if (a <= 0f) continue;

                int column = (columns[i] + shift) % MapWidth;
                Color32 land = map[rows[i] * MapWidth + column];
                float l = light[i];
                pixels[i] = new Color32(
                    (byte)Mathf.Min(255f, land.r * l),
                    (byte)Mathf.Min(255f, land.g * l),
                    (byte)Mathf.Min(255f, land.b * l),
                    (byte)(a * 255f));
            }
            globeTexture.SetPixels32(pixels);
            globeTexture.Apply(false);
        }

        // ---------- World map (rough outlines, decoration only) ----------

        private void BuildMap()
        {
            var land = new List<Vector2[]>();
            foreach (float[] outline in Outlines)
            {
                var points = new Vector2[outline.Length / 2];
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = new Vector2(outline[i * 2], outline[i * 2 + 1]);
                }
                land.Add(points);
            }

            map = new Color32[MapWidth * MapHeight];
            for (int row = 0; row < MapHeight; row++)
            {
                float lat = row - 90f + 0.5f;
                for (int column = 0; column < MapWidth; column++)
                {
                    float lon = column - 180f + 0.5f;
                    var point = new Vector2(lon, lat);
                    bool isLand = lat < -70f || land.Exists(p => IsInside(p, point));
                    map[row * MapWidth + column] = isLand ? LandColor(lon, lat) : OceanColor(lat);
                }
            }
        }

        private static Color32 OceanColor(float lat) =>
            Color.Lerp(new Color(0.07f, 0.42f, 0.72f), new Color(0.03f, 0.2f, 0.45f),
                Mathf.Abs(lat) / 80f);

        private static Color32 LandColor(float lon, float lat)
        {
            bool greenland = lat > 60f && lon > -55f && lon < -18f;
            if (lat < -65f || lat > 74f || greenland) return new Color(0.9f, 0.95f, 1f);

            float noise = Mathf.PerlinNoise(lon * 0.09f + 40f, lat * 0.09f + 40f);
            bool sahara = lat > 15f && lat < 32f && lon > -17f && lon < 60f;
            bool outback = lat < -19f && lat > -31f && lon > 118f && lon < 142f;
            bool gobi = lat > 38f && lat < 47f && lon > 75f && lon < 110f;
            if (sahara || outback || gobi)
            {
                return Color.Lerp(new Color(0.8f, 0.66f, 0.38f), new Color(0.9f, 0.78f, 0.5f), noise);
            }
            return Color.Lerp(new Color(0.13f, 0.45f, 0.2f), new Color(0.45f, 0.66f, 0.28f), noise);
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

        // Pairs of longitude, latitude.
        private static readonly float[][] Outlines =
        {
            // North and Central America
            new float[] { -168,66, -156,71, -128,70, -95,69, -82,73, -62,60, -56,52, -66,45, -75,37,
                          -81,31, -80,25, -84,30, -97,28, -97,22, -91,19, -87,21, -88,16, -83,15,
                          -83,9, -78,9, -85,10, -94,16, -105,20, -112,31, -117,33, -124,40, -124,48,
                          -135,58, -150,60, -165,55, -158,59, -166,62 },
            // Greenland
            new float[] { -55,60, -43,60, -22,70, -18,80, -35,83, -60,81, -68,77, -55,70 },
            // South America
            new float[] { -78,9, -62,11, -50,1, -35,-6, -39,-14, -41,-22, -48,-28, -58,-38, -65,-42,
                          -68,-55, -74,-52, -73,-40, -70,-18, -81,-6, -80,2 },
            // Africa
            new float[] { -17,15, -16,28, -6,36, 10,37, 20,31, 32,31, 35,28, 43,12, 51,12, 40,-4,
                          40,-15, 35,-24, 28,-33, 18,-35, 12,-18, 13,-6, 9,4, -8,4 },
            // Madagascar
            new float[] { 44,-25, 47,-25, 50,-15, 49,-12, 44,-17 },
            // Europe and Asia
            new float[] { -10,36, -9,43, -1,44, -5,48, 2,51, 8,54, 8,57, 12,56, 5,59, 5,62, 14,68,
                          28,71, 45,68, 70,73, 105,78, 140,73, 170,70, 180,66, 163,60, 156,51,
                          156,60, 142,59, 135,54, 140,47, 129,35, 122,40, 118,38, 122,30, 110,20,
                          106,20, 109,12, 105,9, 100,13, 104,1, 98,8, 94,17, 90,22, 80,15, 77,8,
                          72,20, 67,25, 57,25, 56,27, 48,30, 56,24, 60,22, 52,17, 43,12, 39,21,
                          35,28, 36,36, 27,37, 26,40, 23,37, 19,41, 14,45, 18,40, 16,38, 8,44,
                          3,43, -2,37 },
            // Great Britain
            new float[] { -6,50, 1,51, 2,53, -2,56, -3,58, -6,58, -5,54, -3,53 },
            // Japan
            new float[] { 130,31, 136,34, 141,36, 142,40, 145,44, 141,45, 139,38, 133,36 },
            // South-East Asian islands
            new float[] { 95,5, 106,-6, 102,-5 },
            new float[] { 109,1, 117,7, 119,1, 115,-4, 110,-3 },
            new float[] { 105,-6, 115,-9, 105,-8 },
            new float[] { 120,18, 124,13, 126,7, 122,7, 120,14 },
            new float[] { 131,-1, 142,-3, 150,-10, 141,-9, 132,-4 },
            // Australia
            new float[] { 114,-22, 122,-18, 130,-12, 137,-12, 140,-17, 142,-11, 146,-19, 153,-26,
                          150,-37, 140,-38, 131,-31, 115,-34 },
            // New Zealand
            new float[] { 173,-35, 178,-38, 175,-41, 172,-44, 167,-46, 172,-41, 174,-39 }
        };
    }
}
