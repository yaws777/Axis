using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlagQuiz
{
    /// <summary>
    /// Country borders from Resources/country_shapes.json, made from Natural Earth data
    /// (public domain).
    /// </summary>
    public class GlobeData
    {
        // Square degrees. Smaller countries are too hard to see to be asked about.
        private const float MinAskArea = 0.9f;

        [Serializable]
        public class Ring
        {
            public float[] p; // Longitude, latitude pairs.
        }

        [Serializable]
        public class Shape
        {
            public string code; // Same as flagSpriteName. Empty for land that is never asked.
            public float lon, lat; // Where to look to see the country.
            public float area;
            public Ring[] rings; // Largest first.
        }

        [Serializable]
        private class ShapeFile
        {
            public Shape[] shapes;
        }

        private readonly Dictionary<string, Shape> byCode = new Dictionary<string, Shape>();

        public Shape[] Shapes { get; private set; }

        public bool Load()
        {
            TextAsset json = Resources.Load<TextAsset>("country_shapes");
            if (json == null)
            {
                Debug.LogError("[FlagQuiz] Missing Assets/Resources/country_shapes.json");
                return false;
            }

            Shapes = JsonUtility.FromJson<ShapeFile>(json.text).shapes;
            // Large first, so that a country inside another one is drawn over it.
            Array.Sort(Shapes, (a, b) => b.area.CompareTo(a.area));

            byCode.Clear();
            foreach (Shape shape in Shapes)
            {
                if (!string.IsNullOrEmpty(shape.code)) byCode[shape.code] = shape;
            }
            return byCode.Count > 0;
        }

        public Shape Find(CountryData country) =>
            byCode.TryGetValue(country.flagSpriteName, out Shape shape) ? shape : null;

        public bool Has(CountryData country) => Find(country) != null;

        public bool CanAsk(CountryData country)
        {
            Shape shape = Find(country);
            return shape != null && shape.area >= MinAskArea;
        }

        /// <summary>Angle between two countries, seen from the center of the Earth.</summary>
        public float Distance(CountryData a, CountryData b)
        {
            Shape from = Find(a), to = Find(b);
            return Vector3.Angle(Direction(from.lon, from.lat), Direction(to.lon, to.lat));
        }

        public static Vector3 Direction(float lon, float lat)
        {
            float x = lon * Mathf.Deg2Rad, y = lat * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(y) * Mathf.Sin(x), Mathf.Sin(y), Mathf.Cos(y) * Mathf.Cos(x));
        }
    }
}
