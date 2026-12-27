using System.Collections;
using Drova_Modding_API.Access;
using Drova_Modding_API.Systems;
using Drova_Modding_API.Systems.Coop;
using Drova_Modding_API.Systems.Spawning;
using Drova_Modding_API.Systems.WorldEvents;
using Drova_Modding_API.Systems.WorldEvents.Regional;
using MelonLoader;
using RandomEvents.Encounters;
using RandomEvents.Util;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace RandomEvents.Events
{
	/// <summary>
	/// Regional ambush. When the player enters the region, after a short delay, a level-scaled
	/// encounter from the pool is spawned around them. After the player leaves, spawned creatures
	/// stick around for a grace period (so a quick re-entry keeps them), and a re-entry cooldown
	/// prevents respawning by walking in and out. An ambush whose creatures are all killed ends at
	/// once and leaves no cooldown of its own, so only the player's regional cooldown setting applies.
	/// </summary>
	public class ScaledRegionalEvent : ARegionalEvent
	{
		private readonly float _selfEndSeconds;
		private readonly float _reEntryCooldownSeconds;
		private readonly float _despawnGraceSeconds;
		private readonly bool _runParallel;
		private readonly WaitForSeconds _enterDelayWait;

		private readonly ActorWorldLocator _locator = new();
		private readonly SpawnTracker _tracker = new();
		private object? _delayToken;
		private object? _safetyToken;
		private object? _despawnToken;
		private float _lastEndedAtRealtime = float.NegativeInfinity;
		private bool _suppressCooldownStamp;
		private float _despawnDeadline;
		private int _run;

		public ScaledRegionalEvent(
			Region region,
			float enterDelaySeconds = 8f,
			float selfEndSeconds = 240f,
			float reEntryCooldownSeconds = 600f,
			float despawnGraceSeconds = 30f,
			bool runParallel = false)
			: base(region)
		{
			_selfEndSeconds = selfEndSeconds;
			_reEntryCooldownSeconds = reEntryCooldownSeconds;
			_despawnGraceSeconds = despawnGraceSeconds;
			_runParallel = runParallel;
			_enterDelayWait = new WaitForSeconds(enterDelaySeconds);
			_locator.SetMinMaxRange(EncounterPlacement.Distance);
		}

		/// <summary>
		/// The pool this event spawns from, or <c>null</c> when no definition file is loaded for
		/// the region. Resolved on every trigger rather than captured in the constructor, so a
		/// definition reload reaches an event that was registered on an earlier load.
		/// </summary>
		private EncounterPool Pool => EncounterDefinitions.GetRegional(Region);

		public override bool CanRunParallel() => _runParallel;

		public override void OnRegionEntered()
		{
			// Re-entry within the grace period: a pending despawn waits as long as a new ambush would stay.
			// Not cancelled, because the regional cooldown may keep StartEvent from taking over.
			_despawnDeadline = Time.time + _selfEndSeconds;
		}

		public override void OnRegionLeft()
		{
			// No-op. Framework calls EndEvent right after this; despawn is scheduled there.
		}

		public override void StartEvent()
		{
			// Only the world owner spawns, or each co-op player gets a different camp.
			if (!CoopAccess.ShouldRun(CoopBehavior.AuthorityGated))
			{
				EndWithoutCooldown();
				return;
			}

			base.StartEvent();

			if (_despawnToken != null)
			{
				MelonCoroutines.Stop(_despawnToken);
				_despawnToken = null;
			}

			// Player came back while previous creatures are still alive (despawn was pending).
			if (!TryReleaseBeaten() && _tracker.HasAny())
			{
				if (_safetyToken != null) MelonCoroutines.Stop(_safetyToken);
				_safetyToken = MelonCoroutines.Start(SafetyEnd());
				return;
			}

			EncounterPool pool = Pool;
			if (pool == null)
			{
				EndWithoutCooldown();
				return;
			}

			// Re-entry cooldown gate.
			if (Time.realtimeSinceStartup - _lastEndedAtRealtime < _reEntryCooldownSeconds)
			{
                #if DEBUG
				MelonLogger.Msg($"[RandomEvents] Regional event '{Region}' on cooldown — skipping.");
                #endif
				EndWithoutCooldown();
				return;
			}

			// A skip roll is the pool's own outcome, so it starts a cooldown like a real spawn
			// does. Without that, re-entering until the roll finally passes would defeat skipChance.
			float skipChance = pool.SkipChance;
			if (skipChance > 0f && UnityEngine.Random.value < skipChance)
			{
                #if DEBUG
				MelonLogger.Msg($"[RandomEvents] Regional event '{Region}' skipped by random chance ({skipChance:P0}).");
                #endif
				EndEvent();
				return;
			}
			var instance = WorldEventSystemManager.Instance;
			// The player this ambush is for: the host's own, or a co-op teammate alone in the region (the host rolls theirs too).
			if (instance != null && (IsAnchorInBlockedRegion() || (!IsAnchorRemote && WorldEventSystemManager.IsPlayerInDialogueOrTeleporting())))
			{
                #if DEBUG
				MelonLogger.Msg($"[RandomEvents] Regional event '{Region}' skipped: the {(IsAnchorRemote ? "teammate" : "player")} it is for " +
					(IsAnchorInBlockedRegion() ? "stands in a blocked region." : "is dead, teleporting or in a dialogue."));
  #endif
				EndWithoutCooldown();
				return;
			}
			_delayToken = MelonCoroutines.Start(SpawnAfterDelay(++_run));
		}

		public override void EndEvent()
		{
			_run++;
			if (_delayToken != null)
			{
				MelonCoroutines.Stop(_delayToken);
				_delayToken = null;
			}
			if (_safetyToken != null)
			{
				MelonCoroutines.Stop(_safetyToken);
				_safetyToken = null;
			}

			// Hand spawned entities off to delayed-despawn instead of killing immediately,
			// so a quick re-entry can keep them alive.
			bool isBeaten = TryReleaseBeaten();
			if (_tracker.HasAny() && _despawnToken == null)
			{
				_despawnToken = MelonCoroutines.Start(DelayedDespawn());
			}

			if (_suppressCooldownStamp || isBeaten)
			{
				_suppressCooldownStamp = false;
			}
			else
			{
				_lastEndedAtRealtime = Time.realtimeSinceStartup;
			}

			base.EndEvent();
		}

		/// <summary>
		/// Clears the cooldown once every creature is killed and leaves the bodies to be looted.
		/// </summary>
		private bool TryReleaseBeaten()
		{
			if (!_tracker.Refresh()) return false;

            #if DEBUG
			MelonLogger.Msg($"[RandomEvents] Regional event '{Region}' ended: all enemies are dead.");
            #endif
			_lastEndedAtRealtime = float.NegativeInfinity;
			_tracker.ReleaseBodies();
			return true;
		}

		/// <summary>
		/// Ends the event without moving the cooldown timestamp. Used for the gates that say
		/// nothing about the pool: the cooldown itself, a missing definition, and a player state
		/// the spawn cannot run in. Stamping there would push the next possible spawn a full
		/// cooldown further out every time the player crossed the region border.
		/// </summary>
		private void EndWithoutCooldown()
		{
			_suppressCooldownStamp = true;
			EndEvent();
		}

		/// <summary>
		/// Ends this event and removes its creatures at once, because the world now belongs to another player.
		/// The usual re-entry grace period does not apply: the host never saw these creatures.
		/// </summary>
		public void AbandonForCoop()
		{
			_run++;
			if (_delayToken != null)
			{
				MelonCoroutines.Stop(_delayToken);
				_delayToken = null;
			}
			if (_safetyToken != null)
			{
				MelonCoroutines.Stop(_safetyToken);
				_safetyToken = null;
			}
			if (_despawnToken != null)
			{
				MelonCoroutines.Stop(_despawnToken);
				_despawnToken = null;
			}

			_tracker.DespawnAll();
			_lastEndedAtRealtime = Time.realtimeSinceStartup;

			base.EndEvent();
		}

		/// <summary>
		/// Every early exit ends the event without a cooldown. A running event is never started again, so the region would stay silent.
		/// Creatures load one at a time and asynchronously. Once they load, <see cref="EndEvent"/> moves <paramref name="run"/> on
		/// rather than stopping this, so an instance arriving for an ended run is destroyed.
		/// </summary>
		private IEnumerator SpawnAfterDelay(int run)
		{
			yield return _enterDelayWait;
			if (!IsRunning) yield break;

			// A teammate's regions reach the host one by one, so the blocked one may have arrived only after the start.
			if (IsAnchorInBlockedRegion()) { _delayToken = null; EndWithoutCooldown(); yield break; }

			EncounterPool pool = Pool;
			if (pool == null) { _delayToken = null; EndWithoutCooldown(); yield break; }

			// A failed read is "not yet", not "level 1". See PlayerLevelHelper.
			if (!PlayerLevelHelper.TryGetPlayerLevel(out int level)) { _delayToken = null; EndWithoutCooldown(); yield break; }
			List<(CreatureEntry Entry, int Count)> creatures = pool.Build(level);
			List<(BanditEntry Entry, int Count)> bandits = pool.BuildBanditEntries(level);
			if (creatures.Count == 0 && bandits.Count == 0)
			{
                #if DEBUG
				MelonLogger.Msg($"[RandomEvents] Regional pool '{Region}' had nothing eligible for level {level}.");
                #endif
				_delayToken = null;
				EndWithoutCooldown();
				yield break;
			}

			// Around the player it is for, which in co-op may be a teammate rather than this machine's player.
			if (!TryGetAnchor(out Vector2 origin)) { _delayToken = null; EndWithoutCooldown(); yield break; }

			Vector2? anchor = EncounterPlacement.FindAnchor(_locator, origin);
			if (anchor == null)
			{
                #if DEBUG
				MelonLogger.Msg($"[RandomEvents] Regional event '{Region}' could not find a valid spawn anchor.");
                #endif
				_delayToken = null;
				EndWithoutCooldown();
				yield break;
			}

			_delayToken = null;
			foreach ((CreatureEntry creature, int count) in creatures)
			{
				for (int i = 0; i < count; i++)
				{
					Vector2 spot = _tracker.Count == 0 ? anchor.Value : EncounterPlacement.Around(anchor.Value);
					AsyncOperationHandle<GameObject> handle = creature.Asset.InstantiateAsync(spot, Quaternion.identity);
					while (!handle.IsDone)
					{
						yield return null;
					}

					GameObject? go = handle.Status == AsyncOperationStatus.Succeeded ? handle.Result : null;
					if (run != _run)
					{
						if (go != null) Object.Destroy(go);
						yield break;
					}
					_tracker.Add(go, creature.Boost?.Roll());

					// Recorded with its asset, so a co-op session can build the same creature on the other machine.
					if (go != null)
					{
						ActorSpawnAccess.RecordSpawn(go.GetComponent<Il2CppDrova.Actor>(), creature.Asset.AssetGUID);
					}
				}
			}

			EncounterPlacement.SpawnBandits(bandits, anchor.Value, _tracker);

            #if DEBUG
			MelonLogger.Msg($"[RandomEvents] Regional event '{Region}' queued {_tracker.Count} entities at level {level}.");
            #endif

			_safetyToken = MelonCoroutines.Start(SafetyEnd());
		}

		private IEnumerator SafetyEnd()
		{
			float deadline = Time.time + _selfEndSeconds;
			do
			{
				yield return SpawnTracker.RefreshWait;
			}
			while (!_tracker.Refresh() && Time.time < deadline);
			EndEvent();
		}

		private IEnumerator DelayedDespawn()
		{
			_despawnDeadline = Time.time + _despawnGraceSeconds;
			do
			{
				yield return SpawnTracker.RefreshWait;
				if (TryReleaseBeaten())
				{
					_despawnToken = null;
					yield break;
				}
			}
			while (Time.time < _despawnDeadline);

			MelonLogger.Msg($"[RandomEvents] Regional event '{Region}' despawning {_tracker.Count} entities after grace period.");
			_tracker.DespawnAll();
			_despawnToken = null;
		}
	}
}
