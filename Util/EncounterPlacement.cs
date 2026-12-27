using Drova_Modding_API.Access;
using Drova_Modding_API.Systems.Spawning;
using Il2CppDrova.Utilities.LazyLoading;
using RandomEvents.Encounters;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RandomEvents.Util
{
    /// <summary>Where the members of one encounter stand: one free spot near the player, the others in a ring around it.</summary>
    internal static class EncounterPlacement
    {
        /// <summary>How far from the player an encounter appears.</summary>
        public static readonly Vector2 Distance = new(260f, 420f);

        /// <summary>A free spot for the first member, null when none was found.</summary>
        public static Vector2? FindAnchor(ActorWorldLocator locator, Vector2 origin)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2? pick = locator.GetRandomFreePosition(origin);
                if (pick.HasValue && pick.Value != Vector2.zero) return pick;
            }
            return null;
        }

        public static Vector2 Around(Vector2 anchor)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float distance = Random.Range(5f, 30f);
            return anchor + new Vector2(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance);
        }

        /// <summary>Spawns generated bandits as lazy actors, which load on their own, and lets them attack as one group.</summary>
        public static void SpawnBandits(List<(BanditEntry Entry, int Count)> entries, Vector2 anchor, SpawnTracker tracker)
        {
            List<LazyActor> group = [];
            foreach ((BanditEntry entry, int count) in entries)
            {
                for (int i = 0; i < count; i++)
                {
                    LazyActor bandit = entry.Spawn("Bandit", tracker.Count == 0 ? anchor : Around(anchor));
                    tracker.Add(bandit, entry.Boost?.Roll());
                    group.Add(bandit);
                }
            }

            // A bandit waits at its spawn point, so it has to notice the player from there.
            EnemyAccess.MakeAggressiveGroup(group, BanditEntry.AggroRange);
        }
    }
}
