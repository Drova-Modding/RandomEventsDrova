using Drova_Modding_API.Access;
using Drova_Modding_API.Systems.Coop;
using Drova_Modding_API.Systems.Spawning;
using Drova_Modding_API.Systems.WorldEvents;
using Il2CppDrova;
using MelonLoader;
using RandomEvents.Encounters;
using RandomEvents.Util;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace RandomEvents.Events
{
    /// <summary>
    /// Global random world event. On each trigger it picks a fresh, level-scaled encounter
    /// dictionary from its pool so the same event keeps providing variety across the run.
    /// Supports both asset-backed creatures/bandits and <see cref="BanditEntry"/> bandits
    /// created via BanditCreator.
    /// </summary>
    public class ScaledEncounterEvent : EncounterEvent
    {
        private readonly string _poolName;
        private Vector2? _anchor;
        private readonly ActorWorldLocator _banditLocator = new();

        /// <summary>The boosts for the creatures of one asset still to spawn, null for one without.</summary>
        private readonly Dictionary<AssetReferenceGameObject, Queue<ActorBuff?>> _pendingBuffs = new();

        /// <summary>So the next event can start without waiting for the timer.</summary>
        protected override bool EndsWhenBeaten => true;

        /// <summary>
        /// Builds the event for the global pool with this name.
        /// </summary>
        /// <param name="poolName">Pool name as loaded by <see cref="EncounterLoader"/>.</param>
        /// <param name="selfEndInSecond">Seconds after which the framework ends the event.</param>
        public ScaledEncounterEvent(string poolName, int selfEndInSecond = 180)
            : base(new Dictionary<AssetReferenceGameObject, int>(), selfEndInSecond)
        {
            _poolName = poolName;
            WorldLocator.SetMinMaxRange(EncounterPlacement.Distance);
            _banditLocator.SetMinMaxRange(EncounterPlacement.Distance);
        }

        /// <summary>
        /// The pool this event spawns from, or <c>null</c> when its definition file is gone.
        /// Resolved on every trigger rather than captured in the constructor, so a definition
        /// reload reaches an event that was registered on an earlier load.
        /// </summary>
        private EncounterPool Pool => EncounterDefinitions.GetGlobal(_poolName);

        /// <summary>The pool's name, so a log line or a test can tell the global events apart.</summary>
        public override string ToString() => _poolName;

        public override void StartEvent()
        {
            // Only the world owner rolls an encounter, or each co-op player gets a different one.
            if (!CoopAccess.ShouldRun(CoopBehavior.AuthorityGated))
            {
                WorldEventSystemManager.Instance?.EndEvent();
                return;
            }

            EncounterPool pool = Pool;
            if (pool == null)
            {
                MelonLogger.Warning($"[RandomEvents] Pool '{_poolName}' is no longer loaded — skipping.");
                WorldEventSystemManager.Instance?.EndEvent();
                return;
            }

            // The stats are unreadable for the first frames of a world. Level 1 would build the weakest encounter.
            if (!PlayerLevelHelper.TryGetPlayerLevel(out int level))
            {
                MelonLogger.Warning("[RandomEvents] The player's level is not readable yet — skipping this event.");
                WorldEventSystemManager.Instance?.EndEvent();
                return;
            }

            var fresh = pool.Build(level);
            var banditEntries = pool.BuildBanditEntries(level);

            if (fresh.Count == 0 && banditEntries.Count == 0)
            {
                MelonLogger.Warning($"[RandomEvents] Pool '{_poolName}' had no eligible entries for player level — skipping.");
                WorldEventSystemManager.Instance?.EndEvent();
                return;
            }

            // Asset-backed entries feed the base EncounterEvent mechanism.
            EncountersToSpawn.Clear();
            _pendingBuffs.Clear();
            foreach ((CreatureEntry entry, int count) in fresh)
            {
                if (!_pendingBuffs.TryGetValue(entry.Asset, out Queue<ActorBuff?>? buffs))
                {
                    _pendingBuffs[entry.Asset] = buffs = new Queue<ActorBuff?>();
                }
                for (int i = 0; i < count; i++) buffs.Enqueue(entry.Boost?.Roll());
                EncountersToSpawn[entry.Asset] = buffs.Count;
            }
            _anchor = null;
            Tracker.DespawnAll();

            // BanditCreator bandits are spawned manually before handing off to the base class,
            // so they land at a valid world position regardless of EncountersToSpawn.
            if (banditEntries.Count > 0)
            {
                SpawnBanditCreatorEntries(banditEntries);
            }
            #if DEBUG
            MelonLogger.Msg($"[RandomEvents] Starting event from pool '{_poolName}' — {fresh.Count} asset type(s), {banditEntries.Count} bandit type(s).");
            #endif
            base.StartEvent();
        }

        private void SpawnBanditCreatorEntries(List<(BanditEntry Entry, int Count)> banditEntries)
        {
            if (!PlayerAccess.TryGetPlayer(out Actor? player)) return;

            Vector2? anchor = EncounterPlacement.FindAnchor(_banditLocator, player.transform.position);
            if (anchor == null)
            {
                MelonLogger.Warning($"[RandomEvents] Pool '{_poolName}': could not find a valid spawn position for BanditCreator bandits.");
                return;
            }
            EncounterPlacement.SpawnBandits(banditEntries, anchor.Value, Tracker);
        }

        protected override ActorBuff? NextBuff(AssetReferenceGameObject assetReference) => _pendingBuffs[assetReference].Dequeue();

        override protected void OnEncounterSpawned(GameObject spawnedObject, AssetReferenceGameObject assetReference, Vector2 position)
        {
            base.OnEncounterSpawned(spawnedObject, assetReference, position);
            if (spawnedObject == null) return;

            // The first valid framework pick becomes the group anchor; the rest snap into a
            // 5–30 unit ring around it. Also catches the framework's (0,0) fallback when
            // its locator fails on later picks.
            if (!_anchor.HasValue)
            {
                if (position == Vector2.zero) return;
                _anchor = position;
            }
            else
            {
                var finalPos = EncounterPlacement.Around(_anchor.Value);
                var t = spawnedObject.transform;
                t.position = new Vector3(finalPos.x, finalPos.y, t.position.z);
            }
        }
    }
}
