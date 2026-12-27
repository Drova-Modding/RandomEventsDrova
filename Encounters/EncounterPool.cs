using UnityEngine.AddressableAssets;

namespace RandomEvents.Encounters
{
    /// <summary>
    /// Weighted, level-gated pool of creatures and/or <see cref="BanditEntry"/> bandits.
    /// Asset-backed creatures are returned by <see cref="Build"/> (fed into EncounterEvent).
    /// BanditCreator bandits are returned by <see cref="BuildBanditEntries"/> and spawned
    /// directly by the event classes.
    /// </summary>
    public class EncounterPool
    {
        private readonly List<CreatureEntry> _entries = new();
        private readonly List<BanditEntry> _banditEntries = new();

        /// <summary>Human readable label, useful for logging.</summary>
        public string Name { get; }

        /// <summary>Minimum number of distinct creature types picked per spawn at level 1.</summary>
        public int MinTypesAtLow { get; set; } = 1;

        /// <summary>Maximum number of distinct creature types picked per spawn from <see cref="EncounterEntry.TopLevel"/> on.</summary>
        public int MaxTypesAtHigh { get; set; } = 3;

        /// <summary>Chance that this pool skips spawning when triggered (0.0 to 1.0).</summary>
        public float SkipChance { get; set; } = 0.25f;

        public EncounterPool(string name) { Name = name; }

        public EncounterPool Add(CreatureEntry entry)
        {
            _entries.Add(entry);
            return this;
        }

        public EncounterPool Add(AssetReferenceGameObject asset, int minLevel = 1, int maxLevel = EncounterEntry.TopLevel, float weight = 1f, int baseCount = 1, int countGrowth = 0, EnemyBoost? boost = null)
        {
            _entries.Add(new CreatureEntry(asset, minLevel, maxLevel, weight, baseCount, countGrowth, boost));
            return this;
        }

        public EncounterPool Add(BanditEntry entry)
        {
            _banditEntries.Add(entry);
            return this;
        }

        public bool HasAny => _entries.Count > 0 || _banditEntries.Count > 0;

        /// <summary>
        /// The creatures to spawn with their counts, scaled to the given player level. Picks from the entries of that level by
        /// weight, with a number of types between <see cref="MinTypesAtLow"/> and <see cref="MaxTypesAtHigh"/>.
        /// </summary>
        public List<(CreatureEntry Entry, int Count)> Build(int playerLevel) => Draw(_entries, playerLevel);

        /// <summary>The generated bandits to spawn, picked the same way as in <see cref="Build"/>.</summary>
        public List<(BanditEntry Entry, int Count)> BuildBanditEntries(int playerLevel) => Draw(_banditEntries, playerLevel);

        private List<(T Entry, int Count)> Draw<T>(List<T> entries, int playerLevel) where T : EncounterEntry
        {
            if (playerLevel > EncounterEntry.TopLevel && !HasEntryFor(playerLevel)) playerLevel = EncounterEntry.TopLevel;

            List<(T, int)> result = [];
            List<T> eligible = entries.FindAll(entry => entry.MatchesLevel(playerLevel));
            for (int types = Math.Min(ScaleTypeCount(playerLevel), eligible.Count); types > 0; types--)
            {
                T pick = WeightedPick(eligible);
                eligible.Remove(pick);
                result.Add((pick, pick.ScaledCount(playerLevel)));
            }
            return result;
        }

        private bool HasEntryFor(int playerLevel)
        {
            return _entries.Exists(entry => entry.MatchesLevel(playerLevel)) || _banditEntries.Exists(entry => entry.MatchesLevel(playerLevel));
        }

        private int ScaleTypeCount(int playerLevel)
        {
            float t = (Math.Clamp(playerLevel, 1, EncounterEntry.TopLevel) - 1f) / (EncounterEntry.TopLevel - 1);
            return MinTypesAtLow + (int)Math.Round((MaxTypesAtHigh - MinTypesAtLow) * t);
        }

        private static T WeightedPick<T>(List<T> entries) where T : EncounterEntry
        {
            float roll = UnityEngine.Random.Range(0f, entries.Sum(entry => entry.Weight));
            foreach (T entry in entries)
            {
                roll -= entry.Weight;
                if (roll <= 0f) return entry;
            }
            return entries[^1];
        }
    }
}
