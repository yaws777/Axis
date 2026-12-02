using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlagQuiz
{
    /// <summary>Loads countries.json and flag sprites from Resources, and generates questions.</summary>
    public class QuizDatabaseLoader
    {
        private const string DatabasePath = "countries"; // Assets/Resources/countries.json
        private const string FlagFolder = "Flags/";      // Assets/Resources/Flags/
        private const int OptionCount = 4;

        private readonly Dictionary<Continent, ContinentStageData> stages =
            new Dictionary<Continent, ContinentStageData>();
        private readonly Dictionary<string, Sprite> flagCache = new Dictionary<string, Sprite>();
        private readonly HashSet<string> missingFlags = new HashSet<string>();

        public QuizDatabaseLoader()
        {
            foreach (Continent continent in Enum.GetValues(typeof(Continent)))
            {
                stages[continent] = new ContinentStageData
                {
                    continent = continent,
                    displayName = ContinentNames.Display(continent)
                };
            }
        }

        /// <summary>Returns false if the file is missing, malformed or has no valid entries.</summary>
        public bool Load()
        {
            foreach (ContinentStageData stage in stages.Values) stage.countries.Clear();

            TextAsset json = Resources.Load<TextAsset>(DatabasePath);
            if (json == null)
            {
                Debug.LogError("[FlagQuiz] Missing Assets/Resources/countries.json");
                return false;
            }

            QuizDatabase database;
            try
            {
                database = JsonUtility.FromJson<QuizDatabase>(json.text);
            }
            catch (ArgumentException e)
            {
                Debug.LogError("[FlagQuiz] countries.json is not valid JSON: " + e.Message);
                return false;
            }

            if (database == null || database.countries == null) return false;

            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CountryData country in database.countries)
            {
                if (string.IsNullOrWhiteSpace(country.countryName) ||
                    string.IsNullOrWhiteSpace(country.capitalName) ||
                    !ContinentNames.TryParse(country.continent, out Continent continent))
                {
                    Debug.LogWarning($"[FlagQuiz] Skipped invalid entry '{country.countryName}'.");
                    continue;
                }

                if (!seenNames.Add(country.countryName.Trim()))
                {
                    Debug.LogWarning($"[FlagQuiz] Skipped duplicate entry '{country.countryName}'.");
                    continue;
                }

                stages[continent].countries.Add(country);
                stages[Continent.WorldMix].countries.Add(country);
            }

            return stages[Continent.WorldMix].countries.Count >= OptionCount;
        }

        public ContinentStageData GetStage(Continent continent) => stages[continent];

        /// <summary>How many different questions a stage can ask.</summary>
        public int MaxQuestions(Continent continent) => AskableCountries(continent).Count;

        /// <summary>
        /// Picks up to <paramref name="questionCount"/> questions from the countries marked
        /// "isQuestion". Wrong options come from the same continent and only from countries that
        /// are never asked, so they are never the answer to another question. Each one is used
        /// again only after every other spare country of that continent has been used.
        /// </summary>
        public List<QuizQuestion> BuildQuiz(Continent continent, int questionCount)
        {
            List<CountryData> asked = AskableCountries(continent);
            Shuffle(asked);

            var timesShown = new Dictionary<CountryData, int>(); // As a wrong option.
            var questions = new List<QuizQuestion>();
            int total = Mathf.Min(questionCount, asked.Count);
            for (int i = 0; i < total; i++)
            {
                questions.Add(BuildQuestion(asked[i], timesShown));
            }
            return questions;
        }

        // Question countries of the stage whose continent has enough spare countries.
        private List<CountryData> AskableCountries(Continent continent)
        {
            return stages[continent].countries.FindAll(c =>
                c.isQuestion && SpareCountries(c).Count >= OptionCount - 1);
        }

        // Countries of the same continent that are never asked.
        private List<CountryData> SpareCountries(CountryData country)
        {
            ContinentNames.TryParse(country.continent, out Continent home);
            return stages[home].countries.FindAll(c => !c.isQuestion);
        }

        private QuizQuestion BuildQuestion(CountryData correct, Dictionary<CountryData, int> timesShown)
        {
            var question = new QuizQuestion { correct = correct };
            question.options.Add(correct);

            List<CountryData> spare = SpareCountries(correct);
            Shuffle(spare); // Random order among countries shown equally often.

            while (question.options.Count < OptionCount && spare.Count > 0)
            {
                // Take the least shown country first.
                int pick = 0;
                for (int i = 1; i < spare.Count; i++)
                {
                    if (Shown(spare[i]) < Shown(spare[pick])) pick = i;
                }
                CountryData candidate = spare[pick];
                spare.RemoveAt(pick);

                // No two options may share a country, capital or flag.
                bool clashes = question.options.Exists(o =>
                    o.countryName == candidate.countryName ||
                    o.capitalName == candidate.capitalName ||
                    o.flagSpriteName == candidate.flagSpriteName);
                if (clashes) continue;

                question.options.Add(candidate);
                timesShown[candidate] = Shown(candidate) + 1;
            }

            Shuffle(question.options);
            return question;

            int Shown(CountryData c) => timesShown.TryGetValue(c, out int n) ? n : 0;
        }

        /// <summary>
        /// Returns the flag sprite, or a colored placeholder if the PNG is not there.
        /// </summary>
        public Sprite LoadFlag(CountryData country, out bool isPlaceholder)
        {
            string key = string.IsNullOrWhiteSpace(country.flagSpriteName)
                ? country.countryName
                : country.flagSpriteName;

            if (!flagCache.TryGetValue(key, out Sprite sprite))
            {
                sprite = Resources.Load<Sprite>(FlagFolder + key);
                if (sprite == null)
                {
                    sprite = QuizSprites.CreatePlaceholder(key);
                    missingFlags.Add(key);
                }
                flagCache[key] = sprite;
            }

            isPlaceholder = missingFlags.Contains(key);
            return sprite;
        }

        /// <summary>Fisher-Yates shuffle.</summary>
        private static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
