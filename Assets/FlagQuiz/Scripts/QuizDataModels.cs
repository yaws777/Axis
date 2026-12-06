using System;
using System.Collections.Generic;

namespace FlagQuiz
{
    public enum GameMode
    {
        GuessFlag,      // Prompt: country name. Answers: flags.
        GuessCountry,   // Prompt: flag. Answers: country names.
        GuessCapital,   // Prompt: country name. Answers: capital cities.
        GuessGlobe      // Prompt: country on the globe. Answers: nearby country names.
    }

    // Declaration order is the level order, easiest first. It is also the unlock order.
    public enum Continent
    {
        Asia,
        Europe,
        NorthAmerica,
        SouthAmerica,
        Africa,
        Oceania,
        WorldMix
    }

    /// <summary>One entry of countries.json. Field names must match the JSON keys.</summary>
    [Serializable]
    public class CountryData
    {
        public string countryName;
        public string capitalName;
        public string continent;      // "Africa", "North America", ...
        public string flagSpriteName; // File name in Resources/Flags, without extension.
    }

    /// <summary>Root object of countries.json (JsonUtility cannot parse a top-level array).</summary>
    [Serializable]
    public class QuizDatabase
    {
        public List<CountryData> countries = new List<CountryData>();
    }

    /// <summary>All countries that belong to one stage. Built at load time.</summary>
    [Serializable]
    public class ContinentStageData
    {
        public Continent continent;
        public string displayName;
        public List<CountryData> countries = new List<CountryData>();
    }

    /// <summary>One generated question: the right answer plus the shuffled options.</summary>
    public class QuizQuestion
    {
        public CountryData correct;
        public List<CountryData> options = new List<CountryData>();
    }

    public static class ContinentNames
    {
        public static string Display(Continent continent)
        {
            switch (continent)
            {
                case Continent.NorthAmerica: return "North America";
                case Continent.SouthAmerica: return "South America";
                case Continent.Oceania: return "Australia"; // The design document's name.
                case Continent.WorldMix: return "World Mix";
                default: return continent.ToString();
            }
        }

        /// <summary>Accepts "North America", "NorthAmerica" or "north america".</summary>
        public static bool TryParse(string text, out Continent continent)
        {
            continent = Continent.Africa;
            if (string.IsNullOrWhiteSpace(text)) return false;

            return Enum.TryParse(text.Replace(" ", ""), true, out continent)
                   && Enum.IsDefined(typeof(Continent), continent)
                   && continent != Continent.WorldMix; // WorldMix is not a real continent.
        }
    }
}
