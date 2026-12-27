using UnityEngine.AddressableAssets;

namespace RandomEvents.Encounters
{
    /// <summary>
    /// One spawnable creature entry inside an encounter pool.
    /// </summary>
    public class CreatureEntry : EncounterEntry
    {
        /// <summary>Addressable for the creature prefab. See AddressableAccess.Creatures / Bandits.</summary>
        public AssetReferenceGameObject Asset { get; }

        public CreatureEntry(
            AssetReferenceGameObject asset,
            int minLevel = 1,
            int maxLevel = TopLevel,
            float weight = 1f,
            int baseCount = 1,
            int countGrowth = 0,
            EnemyBoost? boost = null)
            : base(minLevel, maxLevel, weight, baseCount, countGrowth, boost)
        {
            Asset = asset;
        }
    }
}
