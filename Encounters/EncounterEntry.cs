namespace RandomEvents.Encounters
{
    /// <summary>What every entry of an encounter pool has in common: when it may appear, how often and how many.</summary>
    public abstract class EncounterEntry
    {
        /// <summary>Our guess for the highest level a player can reach without other mods. The highest one seen is 31.</summary>
        public const int TopLevel = 40;

        /// <summary>Minimum player level at which this entry may appear.</summary>
        public int MinLevel { get; }

        /// <summary>Maximum player level at which this entry may still appear (inclusive).</summary>
        public int MaxLevel { get; }

        /// <summary>Selection weight. Higher = more likely. Default 1.</summary>
        public float Weight { get; }

        /// <summary>Base group size at <see cref="MinLevel"/>.</summary>
        public int BaseCount { get; }

        /// <summary>Extra count reached at <see cref="MaxLevel"/> (linear interpolation between).</summary>
        public int CountGrowth { get; }

        /// <summary>Raises the stats of every spawned member. Null leaves them as they are.</summary>
        public EnemyBoost? Boost { get; }

        protected EncounterEntry(int minLevel, int maxLevel, float weight, int baseCount, int countGrowth, EnemyBoost? boost)
        {
            MinLevel = minLevel;

            // The default end would come before the start of an entry for higher levels.
            MaxLevel = minLevel > TopLevel && maxLevel == TopLevel ? int.MaxValue : maxLevel;
            Weight = weight;
            BaseCount = baseCount;
            CountGrowth = countGrowth;
            Boost = boost;
        }

        public bool MatchesLevel(int level) => level >= MinLevel && level <= MaxLevel;

        /// <summary>Group size at this player level, at least 1.</summary>
        public int ScaledCount(int level)
        {
            if (CountGrowth <= 0 || MaxLevel == MinLevel) return Math.Max(BaseCount, 1);
            float t = (Math.Clamp(level, MinLevel, MaxLevel) - MinLevel) / (float)(MaxLevel - MinLevel);
            return Math.Max(BaseCount + (int)Math.Round(CountGrowth * t), 1);
        }
    }
}
