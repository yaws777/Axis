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
        private const int NearbyPool = 5;

        private readonly Dictionary<Continent, ContinentStageData> stages =
            new Dictionary<Continent, ContinentStageData>();
        private readonly Dictionary<string, Sprite> flagCache = new Dictionary<string, Sprite>();
        private readonly HashSet<string> missingFlags = new HashSet<string>();

        // Countries already asked, per stage, until the stage runs out.
        private readonly Dictionary<string, HashSet<CountryData>> history =
            new Dictionary<string, HashSet<CountryData>>();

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
            history.Clear();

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
        /// Picks up to <paramref name="questionCount"/> random countries of the stage. A country
        /// is not asked again until every other country of the stage was asked, so playing a
        /// stage again gives new questions. Wrong options come from the same continent and
        /// avoid the other answers of this round where possible.
        /// </summary>
        public List<QuizQuestion> BuildQuiz(Continent continent, int questionCount)
        {
            List<CountryData> asked =
                Draw(continent.ToString(), AskableCountries(continent), questionCount);

            var timesShown = new Dictionary<CountryData, int>(); // As a wrong option.
            var questions = new List<QuizQuestion>();
            foreach (CountryData country in asked)
            {
                questions.Add(BuildQuestion(country, asked, timesShown));
            }
            return questions;
        }

        /// <summary>
        /// Globe challenge: the same number of countries from every continent, in random order.
        /// Wrong options are close neighbors of the right answer.
        /// </summary>
        public List<QuizQuestion> BuildChallenge(GlobeData globe, int perContinent)
        {
            var asked = new List<CountryData>();
            foreach (ContinentStageData stage in stages.Values)
            {
                if (stage.continent == Continent.WorldMix) continue;
                asked.AddRange(Draw("Globe." + stage.continent,
                    stage.countries.FindAll(globe.CanAsk), perContinent));
            }
            Shuffle(asked);

            var questions = new List<QuizQuestion>();
            foreach (CountryData correct in asked) questions.Add(BuildNearby(correct, globe));
            return questions;
        }

        // Three of the five nearest countries, so that the wrong options change between games.
        private QuizQuestion BuildNearby(CountryData correct, GlobeData globe)
        {
            List<CountryData> near = stages[Continent.WorldMix].countries.FindAll(c =>
                c != correct && globe.Has(c));
            near.Sort((a, b) => globe.Distance(correct, a).CompareTo(globe.Distance(correct, b)));
            near = near.GetRange(0, Mathf.Min(NearbyPool, near.Count));
            Shuffle(near);

            var question = new QuizQuestion { correct = correct };
            question.options.Add(correct);
            question.options.AddRange(near.GetRange(0, Mathf.Min(OptionCount - 1, near.Count)));
            Shuffle(question.options);
            return question;
        }

        // Random picks without repeats. The history starts over when the pool runs out.
        private List<CountryData> Draw(string key, List<CountryData> pool, int count)
        {
            if (!history.TryGetValue(key, out HashSet<CountryData> used))
            {
                history[key] = used = new HashSet<CountryData>();
            }

            Shuffle(pool);
            List<CountryData> picked = pool.FindAll(c => !used.Contains(c));
            if (picked.Count > count) picked.RemoveRange(count, picked.Count - count);

            if (picked.Count < count)
            {
                used.Clear();
                foreach (CountryData country in pool)
                {
                    if (picked.Count >= count) break;
                    if (!picked.Contains(country)) picked.Add(country);
                }
                Shuffle(picked);
            }

            used.UnionWith(picked);
            return picked;
        }

        // Countries of the stage whose continent has enough others for the wrong options.
        private List<CountryData> AskableCountries(Continent continent)
        {
            return stages[continent].countries.FindAll(c => Others(c).Count >= OptionCount - 1);
        }

        // The other countries of the same continent.
        private List<CountryData> Others(CountryData country)
        {
            ContinentNames.TryParse(country.continent, out Continent home);
            return stages[home].countries.FindAll(c => c != country);
        }

        private QuizQuestion BuildQuestion(CountryData correct, List<CountryData> asked,
            Dictionary<CountryData, int> timesShown)
        {
            var question = new QuizQuestion { correct = correct };
            question.options.Add(correct);

            List<CountryData> spare = Others(correct);
            Shuffle(spare); // Random order among countries of equal rank.

            while (question.options.Count < OptionCount && spare.Count > 0)
            {
                // Countries that are not asked come first, then the least shown.
                int pick = 0;
                for (int i = 1; i < spare.Count; i++)
                {
                    if (Rank(spare[i]) < Rank(spare[pick])) pick = i;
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
            int Rank(CountryData c) => Shown(c) + (asked.Contains(c) ? 1000 : 0);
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
