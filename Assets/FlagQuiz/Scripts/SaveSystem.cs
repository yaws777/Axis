using System;
using System.Globalization;
using UnityEngine;

namespace FlagQuiz
{
    /// <summary>Game progress in separate save slots, stored in PlayerPrefs.</summary>
    public static class SaveSystem
    {
        public const int SlotCount = 3;

        private const string MigratedKey = "GeoMaster.Migrated";

        private static readonly string[] SlotFields =
            { "exists", "name", "played", "mode", "tutorial" };

        private static string Key(int slot, string field) => $"GeoMaster.Slot{slot}.{field}";

        private static string Key(int slot, GameMode mode, Continent continent, string field) =>
            Key(slot, $"{mode}.{continent}.{field}");

        // Progress saved before slots existed.
        private static string OldKey(GameMode mode, Continent continent, string field) =>
            $"FlagQuiz.{mode}.{continent}.{field}";

        public static bool Exists(int slot) => PlayerPrefs.GetInt(Key(slot, "exists"), 0) == 1;

        public static bool AnyExists()
        {
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (Exists(slot)) return true;
            }
            return false;
        }

        /// <summary>Starts an empty game in the slot, erasing what was there.</summary>
        public static void Create(int slot)
        {
            Delete(slot);
            PlayerPrefs.SetInt(Key(slot, "exists"), 1);
            Touch(slot);
        }

        /// <summary>The player's name for the save, or "" if none was given.</summary>
        public static string Name(int slot) => PlayerPrefs.GetString(Key(slot, "name"), "");

        public static void SetName(int slot, string name)
        {
            // No angle brackets: the name is shown in rich text labels.
            string clean = (name ?? "").Replace("<", "").Replace(">", "").Trim();
            PlayerPrefs.SetString(Key(slot, "name"), clean);
            PlayerPrefs.Save();
        }

        public static void Delete(int slot)
        {
            foreach (string field in SlotFields) PlayerPrefs.DeleteKey(Key(slot, field));

            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
            {
                foreach (Continent continent in Enum.GetValues(typeof(Continent)))
                {
                    PlayerPrefs.DeleteKey(Key(slot, mode, continent, "stars"));
                    PlayerPrefs.DeleteKey(Key(slot, mode, continent, "best"));
                }
            }
        }

        /// <summary>Records the time of last play and writes to disk.</summary>
        public static void Touch(int slot)
        {
            PlayerPrefs.SetString(Key(slot, "played"),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        public static string LastPlayed(int slot) => PlayerPrefs.GetString(Key(slot, "played"), "");

        public static GameMode LastMode(int slot) =>
            (GameMode)PlayerPrefs.GetInt(Key(slot, "mode"), (int)GameMode.GuessFlag);

        public static void SetLastMode(int slot, GameMode mode) =>
            PlayerPrefs.SetInt(Key(slot, "mode"), (int)mode);

        public static bool TutorialDone(int slot) => PlayerPrefs.GetInt(Key(slot, "tutorial"), 0) == 1;

        public static void SetTutorialDone(int slot)
        {
            PlayerPrefs.SetInt(Key(slot, "tutorial"), 1);
            PlayerPrefs.Save();
        }

        public static int Stars(int slot, GameMode mode, Continent continent) =>
            PlayerPrefs.GetInt(Key(slot, mode, continent, "stars"), 0);

        public static int Best(int slot, GameMode mode, Continent continent) =>
            PlayerPrefs.GetInt(Key(slot, mode, continent, "best"), 0);

        public static void SetStars(int slot, GameMode mode, Continent continent, int value) =>
            PlayerPrefs.SetInt(Key(slot, mode, continent, "stars"), value);

        public static void SetBest(int slot, GameMode mode, Continent continent, int value) =>
            PlayerPrefs.SetInt(Key(slot, mode, continent, "best"), value);

        public static int TotalStars(int slot)
        {
            int total = 0;
            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
            {
                foreach (Continent continent in Enum.GetValues(typeof(Continent)))
                {
                    total += Stars(slot, mode, continent);
                }
            }
            return total;
        }

        /// <summary>Copies progress from before save slots into slot 1, once.</summary>
        public static void MigrateOldProgress()
        {
            // Without this flag, deleting every slot would bring the old progress back.
            if (PlayerPrefs.HasKey(MigratedKey)) return;
            PlayerPrefs.SetInt(MigratedKey, 1);
            PlayerPrefs.Save();

            if (AnyExists()) return;

            bool found = false;
            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
            {
                foreach (Continent continent in Enum.GetValues(typeof(Continent)))
                {
                    int stars = PlayerPrefs.GetInt(OldKey(mode, continent, "stars"), 0);
                    int best = PlayerPrefs.GetInt(OldKey(mode, continent, "best"), 0);
                    if (stars == 0 && best == 0) continue;

                    if (!found) Create(0);
                    found = true;
                    SetStars(0, mode, continent, stars);
                    SetBest(0, mode, continent, best);
                }
            }

            if (found) SetTutorialDone(0); // This player already knows the game.
        }

        /// <summary>Erases every slot and the old progress. Other PlayerPrefs stay.</summary>
        public static void DeleteAll()
        {
            for (int slot = 0; slot < SlotCount; slot++) Delete(slot);

            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
            {
                foreach (Continent continent in Enum.GetValues(typeof(Continent)))
                {
                    PlayerPrefs.DeleteKey(OldKey(mode, continent, "stars"));
                    PlayerPrefs.DeleteKey(OldKey(mode, continent, "best"));
                }
            }
            PlayerPrefs.Save();
        }
    }
}
