using System.Reflection;
using System.Text.Json;
using Drova_Modding_API.Access;
using Drova_Modding_API.Systems;
using Drova_Modding_API.Systems.Spawning.Templates;
using MelonLoader;
using UnityEngine.AddressableAssets;

namespace RandomEvents.Encounters
{
    /// <summary>
    /// Loads encounter pools from JSON files next to the mod assembly.
    ///
    /// Expected layout (relative to the .dll location):
    ///   RandomEvents/regions/&lt;RegionName&gt;.json   -> populates RegionalPools[Region.&lt;RegionName&gt;]
    ///   RandomEvents/global/&lt;AnyName&gt;.json       -> appended to GlobalPools
    ///
    /// Each file describes a single EncounterPool. Pool name = filename without extension.
    /// Entries reference creatures/bandits by their field name on
    /// Drova_Modding_API.Access.AddressableAccess.Creatures / .Bandits.
    /// </summary>
    internal static class EncounterLoader
    {
        private const string RootFolderName = "RandomEvents";
        private const string RegionsFolderName = "regions";
        private const string GlobalFolderName = "global";

        /// <summary>
        /// Creatures that are gone from the game, or that the player can't beat outside their quest.
        /// Keep in step with Definitions/SPAWNABLES.md.
        /// </summary>
        private static readonly HashSet<string> UnspawnableCreatures =
        [
            "Banshee",
            "BigSpider_Leuchtwald_Spot_01",
            "BrutusEnd_Outro_Creatures",
            "Critter_NurturingSprite",
            "Draugr_Mage_BrutusCave",
            "Draugr_Mage_RedTower_Stage_03_Letter",
            "Draugr_Spear_BrutusCave",
            "Draugr_Spear_BrutusCave_StartAlive",
            "Draugr_Spear_RedTower_Stage_03",
            "Draugr_Sword_Shield_BrutusCave",
            "Draugr_Sword_Shield_BrutusCave_StartAlive",
            "Draugr_Sword_Shield_RedTower_Stage_03",
            "Golem_ChallengeCave",
            "Golem_Library",
            "GreatTusk",
            "Menshee",
            "Snapper_ForestDungeonBoss",
            "Spitter_ForestDungeonBoss"
        ];

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public static void Load(Dictionary<Region, EncounterPool> regionalPools, Dictionary<string, EncounterPool> globalPools)
        {
            string root = ResolveRootDir();
            if (root == null || !Directory.Exists(root))
            {
                MelonLogger.Warning($"[RandomEvents] Definition folder '{root}' not found. No encounters loaded.");
                return;
            }

            int regionCount = LoadRegional(Path.Combine(root, RegionsFolderName), regionalPools);
            int globalCount = LoadGlobal(Path.Combine(root, GlobalFolderName), globalPools);
            MelonLogger.Msg($"[RandomEvents] Loaded {regionCount} regional pool(s) and {globalCount} global pool(s) from '{root}'.");
        }

        private static string ResolveRootDir()
        {
            string asmDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            return asmDir == null ? null : Path.Combine(asmDir, RootFolderName);
        }

        private static int LoadRegional(string dir, Dictionary<Region, EncounterPool> regionalPools)
        {
            if (!Directory.Exists(dir)) return 0;
            int count = 0;
            foreach (string path in Directory.GetFiles(dir, "*.json"))
            {
                string regionName = Path.GetFileNameWithoutExtension(path);
                if (!Enum.TryParse(regionName, ignoreCase: false, out Region region))
                {
                    MelonLogger.Warning($"[RandomEvents] '{path}' name '{regionName}' is not a known Region — skipping.");
                    continue;
                }
                EncounterPool pool = ReadPool(path, regionName);
                if (pool != null && pool.HasAny)
                {
                    regionalPools[region] = pool;
                    count++;
                }
            }
            return count;
        }

        private static int LoadGlobal(string dir, Dictionary<string, EncounterPool> globalPools)
        {
            if (!Directory.Exists(dir)) return 0;
            int count = 0;
            foreach (string path in Directory.GetFiles(dir, "*.json"))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                EncounterPool pool = ReadPool(path, name);
                if (pool != null && pool.HasAny)
                {
                    globalPools[name] = pool;
                    count++;
                }
            }
            return count;
        }

        private static EncounterPool ReadPool(string path, string name)
        {
            try
            {
                string text = File.ReadAllText(path);
                PoolDto dto = JsonSerializer.Deserialize<PoolDto>(text, JsonOptions);
                if (dto == null) return null;

                var pool = new EncounterPool(name);
                if (dto.MinTypesAtLow.HasValue) pool.MinTypesAtLow = dto.MinTypesAtLow.Value;
                if (dto.MaxTypesAtHigh.HasValue) pool.MaxTypesAtHigh = dto.MaxTypesAtHigh.Value;
                if (dto.SkipChance.HasValue) pool.SkipChance = dto.SkipChance.Value;

                if (dto.Entries == null) return pool;
                foreach (EntryDto e in dto.Entries)
                {
                    if (e.Boost?.MoveSpeed is { IsPercent: false } || e.Boost?.AttackSpeed is { IsPercent: false })
                    {
                        MelonLogger.Warning($"[RandomEvents] '{path}': moveSpeed and attackSpeed need a percentage like \"20%\" — ignoring the flat number of '{e.Creature ?? e.Bandit ?? e.BanditType}'.");
                    }

                    // BanditCreator entry — new path
                    if (!string.IsNullOrEmpty(e.BanditType))
                    {
                        BanditEntry banditEntry = ResolveBanditEntry(e, path);
                        if (banditEntry != null)
                            pool.Add(banditEntry);
                        continue;
                    }

                    if (UnspawnableCreatures.Contains(e.Creature))
                    {
                        MelonLogger.Warning($"[RandomEvents] '{path}': '{e.Creature}' can't be used in encounters, see SPAWNABLES.md — skipping.");
                        continue;
                    }

                    // Asset-backed entry (creature or legacy AddressableAccess bandit)
                    AssetReferenceGameObject asset = Resolve(e);
                    if (asset == null)
                    {
                        MelonLogger.Error($"[RandomEvents] '{path}': could not resolve entry (creature='{e.Creature}', bandit='{e.Bandit}') — skipping.");
                        continue;
                    }
                    pool.Add(asset,
                        minLevel: e.MinLevel ?? 1,
                        maxLevel: e.MaxLevel ?? EncounterEntry.TopLevel,
                        weight: e.Weight ?? 1f,
                        baseCount: e.BaseCount ?? 1,
                        countGrowth: e.CountGrowth ?? 0,
                        boost: e.Boost);
                }
                return pool;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[RandomEvents] Failed to load '{path}': {ex.Message}");
                return null;
            }
        }

        private static BanditEntry ResolveBanditEntry(EntryDto e, string path)
        {
            if (!Enum.TryParse(e.BanditType, ignoreCase: true, out BanditType banditType))
            {
                MelonLogger.Warning($"[RandomEvents] '{path}': unknown banditType '{e.BanditType}' — skipping.");
                return null;
            }

            BanditDifficulty difficulty = BanditDifficulty.Normal;
            if (!string.IsNullOrEmpty(e.BanditDifficulty) &&
                !Enum.TryParse(e.BanditDifficulty, ignoreCase: true, out difficulty))
            {
                MelonLogger.Warning($"[RandomEvents] '{path}': unknown banditDifficulty '{e.BanditDifficulty}' — defaulting to Normal.");
                difficulty = BanditDifficulty.Normal;
            }

            return new BanditEntry(
                banditType,
                difficulty,
                minLevel: e.MinLevel ?? 1,
                maxLevel: e.MaxLevel ?? EncounterEntry.TopLevel,
                weight: e.Weight ?? 1f,
                baseCount: e.BaseCount ?? 1,
                countGrowth: e.CountGrowth ?? 0,
                boost: e.Boost);
        }

        private static AssetReferenceGameObject Resolve(EntryDto e)
        {
            bool hasCreature = !string.IsNullOrEmpty(e.Creature);
            bool hasBandit = !string.IsNullOrEmpty(e.Bandit);
            if (hasCreature && hasBandit) return null;
            if (hasCreature) return FindField(typeof(AddressableAccess.Creatures), e.Creature);
            if (hasBandit) return FindField(typeof(AddressableAccess.Bandits), e.Bandit);
            return null;
        }

        private static AssetReferenceGameObject FindField(Type host, string fieldName)
        {
            FieldInfo field = host.GetField(fieldName, BindingFlags.Public | BindingFlags.Static);
            return field?.GetValue(null) as AssetReferenceGameObject;
        }

        private sealed class PoolDto
        {
            public int? MinTypesAtLow { get; set; }
            public int? MaxTypesAtHigh { get; set; }
            public float? SkipChance { get; set; }
            public List<EntryDto> Entries { get; set; }
        }

        private sealed class EntryDto
        {
            public string Creature { get; set; }
            public string Bandit { get; set; }
            /// <summary>
            /// BanditCreator archetype name. One of: Random, Dagger, Sword, Axe, SwordShield,
            /// Spear, SpearShield, Bow, SpearSlingshot, SwordSlingshot, SwordBow, SpearBow, SwordNet, AxeNet,
            /// SpearNet, SwordKnives, SpearKnives.
            /// Mutually exclusive with <c>creature</c> and <c>bandit</c>.
            /// </summary>
            public string BanditType { get; set; }
            /// <summary>
            /// Equipment quality tier for BanditCreator entries. One of: Easy, Normal, Hard.
            /// Defaults to Normal when omitted.
            /// </summary>
            public string BanditDifficulty { get; set; }
            public int? MinLevel { get; set; }
            public int? MaxLevel { get; set; }
            public float? Weight { get; set; }
            public int? BaseCount { get; set; }
            public int? CountGrowth { get; set; }
            public EnemyBoost? Boost { get; set; }
        }
    }
}
