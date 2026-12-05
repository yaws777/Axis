using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FlagQuiz
{
    /// <summary>
    /// A globe with real country borders. It spins, stops on one country, zooms in and
    /// highlights it. Everything is drawn in code.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class GlobeView : MonoBehaviour
    {
        private const int Size = 440;
        private const int MapWidth = 1440, MapHeight = 720, PerDegree = 4;
        private const float SpinSeconds = 2.4f;
        private const float ZoomSeconds = 0.6f;
        private const float MaxZoom = 5f;
        private const float SmallPixels = 30f; // Countries below this radius get a ring.
        private const float RingPixels = 38f;

        private GlobeData data;
        private ushort[] map; // Shape index + 1 for every quarter degree, 0 for ocean.
        private Texture2D texture;
        private readonly Color32[] pixels = new Color32[Size * Size];

        // The current view, per pixel.
        private readonly int[] owner = new int[Size * Size];
        private readonly float[] shade = new float[Size * Size];
        private readonly float[] latitude = new float[Size * Size];

        private float viewLon, viewLat = 15f, zoom = 1f;
        private int highlight; // Shape index + 1, 0 for none.
        private float smallRadius;
        private Vector2 ringCenter;
        private float redrawTimer;

        public static GlobeView Create(Transform parent, GlobeData data)
        {
            var go = new GameObject("ChallengeGlobe", typeof(RectTransform), typeof(RawImage));
            go.SetActive(false);
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.545f);
            rect.sizeDelta = Vector2.one * 500f;

            var view = go.AddComponent<GlobeView>();
            view.data = data;
            view.Build();
            return view;
        }

        private void Build()
        {
            BuildMap();
            texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            var image = GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
        }

        private void OnDestroy()
        {
            if (texture != null) Destroy(texture);
        }

        /// <summary>Spins, stops on the country, zooms in and lights it up.</summary>
        public IEnumerator Spin(CountryData country)
        {
            GlobeData.Shape target = data.Find(country);
            highlight = 0;

            float endLat = Mathf.Clamp(target.lat, -65f, 65f);
            float startLon = target.lon + 720f + UnityEngine.Random.Range(0f, 360f);
            for (float t = 0f; t < SpinSeconds; t += Time.deltaTime)
            {
                float left = 1f - t / SpinSeconds;
                float eased = 1f - left * left * left; // Slows down before it stops.
                Show(Mathf.Lerp(startLon, target.lon, eased), Mathf.Lerp(15f, endLat, eased), 1f);
                yield return null;
            }

            float radius = AngularRadius(target);
            float endZoom = Mathf.Clamp(0.4f / Mathf.Sin(radius * Mathf.Deg2Rad), 1f, MaxZoom);
            for (float t = 0f; t < ZoomSeconds; t += Time.deltaTime)
            {
                Show(target.lon, endLat, Mathf.SmoothStep(1f, endZoom, t / ZoomSeconds));
                yield return null;
            }

            highlight = Array.IndexOf(data.Shapes, target) + 1;
            smallRadius = Mathf.Sin(radius * Mathf.Deg2Rad) * endZoom * Size / 2f;
            Show(target.lon, endLat, endZoom);
            ringCenter = ToPixel(target.lon, target.lat);
            Paint();
        }

        // Half the size of the largest piece, in degrees.
        private static float AngularRadius(GlobeData.Shape shape)
        {
            float[] p = shape.rings[0].p;
            float minX = 180f, maxX = -180f, minY = 90f, maxY = -90f;
            for (int i = 0; i < p.Length; i += 2)
            {
                minX = Mathf.Min(minX, p[i]);
                maxX = Mathf.Max(maxX, p[i]);
                minY = Mathf.Min(minY, p[i + 1]);
                maxY = Mathf.Max(maxY, p[i + 1]);
            }
            float width = (maxX - minX) * Mathf.Cos(shape.lat * Mathf.Deg2Rad);
            return Mathf.Clamp(Mathf.Max(width, maxY - minY) / 2f, 0.5f, 90f);
        }

        // The highlight pulses.
        private void Update()
        {
            if (highlight == 0) return;
            redrawTimer += Time.deltaTime;
            if (redrawTimer < 1f / 20f) return;
            redrawTimer = 0f;
            Paint();
        }

        private void Show(float lon, float lat, float scale)
        {
            viewLon = lon;
            viewLat = lat;
            zoom = scale;
            Project();
            Paint();
        }

        // Works out which point of the Earth each pixel shows.
        private void Project()
        {
            float cos = Mathf.Cos(viewLat * Mathf.Deg2Rad), sin = Mathf.Sin(viewLat * Mathf.Deg2Rad);
            Vector3 sun = new Vector3(-0.35f, 0.4f, 0.85f).normalized;
            float half = Size / 2f;

            for (int i = 0; i < owner.Length; i++)
            {
                float x = (i % Size + 0.5f - half) / half / zoom;
                float y = (i / Size + 0.5f - half) / half / zoom;
                float squared = x * x + y * y;
                if (squared > 1f)
                {
                    owner[i] = -1; // Space.
                    continue;
                }

                float z = Mathf.Sqrt(1f - squared);
                float worldY = y * cos + z * sin;
                float worldZ = -y * sin + z * cos;
                float lat = Mathf.Asin(Mathf.Clamp(worldY, -1f, 1f)) * Mathf.Rad2Deg;
                float lon = Mathf.Repeat(Mathf.Atan2(x, worldZ) * Mathf.Rad2Deg + viewLon + 180f, 360f);

                int row = Mathf.Clamp((int)((lat + 90f) * PerDegree), 0, MapHeight - 1);
                int column = Mathf.Clamp((int)(lon * PerDegree), 0, MapWidth - 1);
                owner[i] = map[row * MapWidth + column];
                latitude[i] = Mathf.Abs(lat);
                shade[i] = 0.45f + 0.6f * Mathf.Clamp01(x * sun.x + y * sun.y + z * sun.z);
            }
        }

        private Vector2 ToPixel(float lon, float lat)
        {
            Vector3 d = GlobeData.Direction(lon - viewLon, lat);
            float cos = Mathf.Cos(viewLat * Mathf.Deg2Rad), sin = Mathf.Sin(viewLat * Mathf.Deg2Rad);
            float y = d.y * cos - d.z * sin;
            float half = Size / 2f;
            return new Vector2(d.x * zoom * half + half, y * zoom * half + half);
        }

        private void Paint()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            Color lit = Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.92f, 0.2f), pulse);
            var nearOcean = new Color(0.07f, 0.42f, 0.72f);
            var farOcean = new Color(0.03f, 0.2f, 0.45f);
            var land = new Color(0.25f, 0.55f, 0.24f);
            bool ring = highlight != 0 && smallRadius < SmallPixels;
            float half = Size / 2f;

            for (int i = 0; i < pixels.Length; i++)
            {
                int column = i % Size, row = i / Size;
                float dx = column + 0.5f - half, dy = row + 0.5f - half;
                float edge = half - Mathf.Sqrt(dx * dx + dy * dy); // The round window.
                if (edge <= 0f)
                {
                    pixels[i] = default;
                    continue;
                }

                int id = owner[i];
                Color color;
                if (id < 0) color = new Color(0.01f, 0.02f, 0.06f);
                else
                {
                    if (id == 0) color = Color.Lerp(nearOcean, farOcean, latitude[i] / 80f);
                    else if (id == highlight) color = lit;
                    else color = land;

                    // A dark line where two areas meet.
                    bool border = (column + 1 < Size && owner[i + 1] >= 0 && owner[i + 1] != id) ||
                                  (row + 1 < Size && owner[i + Size] >= 0 && owner[i + Size] != id);
                    if (border) color *= 0.35f;
                    // The lit country stays bright on the shaded side.
                    if (id != highlight) color *= shade[i];
                }

                if (ring)
                {
                    float distance = Vector2.Distance(new Vector2(column, row), ringCenter);
                    if (Mathf.Abs(distance - RingPixels - 4f * pulse) < 2.5f) color = lit;
                }

                color.a = Mathf.Clamp01(edge);
                pixels[i] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        // Fills every border ring into a flat world map, one row of latitude at a time.
        private void BuildMap()
        {
            map = new ushort[MapWidth * MapHeight];
            var crossings = new List<float>();

            for (int s = 0; s < data.Shapes.Length; s++)
            {
                foreach (GlobeData.Ring ring in data.Shapes[s].rings)
                {
                    float[] p = ring.p;
                    float minY = 90f, maxY = -90f;
                    for (int i = 1; i < p.Length; i += 2)
                    {
                        minY = Mathf.Min(minY, p[i]);
                        maxY = Mathf.Max(maxY, p[i]);
                    }

                    int first = Mathf.Clamp((int)((minY + 90f) * PerDegree), 0, MapHeight - 1);
                    int last = Mathf.Clamp((int)((maxY + 90f) * PerDegree), 0, MapHeight - 1);
                    for (int row = first; row <= last; row++)
                    {
                        float lat = (row + 0.5f) / PerDegree - 90f;
                        crossings.Clear();
                        for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
                        {
                            float y1 = p[i + 1], y2 = p[j + 1];
                            if ((y1 > lat) == (y2 > lat)) continue;
                            crossings.Add((p[j] - p[i]) * (lat - y1) / (y2 - y1) + p[i]);
                        }
                        crossings.Sort();

                        for (int c = 0; c + 1 < crossings.Count; c += 2)
                        {
                            int from = Mathf.CeilToInt((crossings[c] + 180f) * PerDegree - 0.5f);
                            int to = Mathf.FloorToInt((crossings[c + 1] + 180f) * PerDegree - 0.5f);
                            for (int x = Mathf.Max(0, from); x <= Mathf.Min(MapWidth - 1, to); x++)
                            {
                                map[row * MapWidth + x] = (ushort)(s + 1);
                            }
                        }
                    }
                }
            }
        }
    }
}
