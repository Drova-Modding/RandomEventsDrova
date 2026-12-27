using Drova_Modding_API.Access;

namespace RandomEvents.Encounters
{
    /// <summary>The <c>boost</c> block of an encounter entry. Every enemy the entry spawns rolls its own.</summary>
    public sealed class EnemyBoost
    {
        public StatBoost? Health { get; set; }
        public StatBoost? Damage { get; set; }
        public StatBoost? Armour { get; set; }
        public StatBoost? MagicResistance { get; set; }

        /// <summary>What the kill pays.</summary>
        public StatBoost? Experience { get; set; }

        /// <summary>The game only knows speeds as factors, so flat points do nothing here.</summary>
        public StatBoost? MoveSpeed { get; set; }

        /// <inheritdoc cref="MoveSpeed"/>
        public StatBoost? AttackSpeed { get; set; }

        public ActorBuff Roll()
        {
            (float healthFactor, int health) = Roll(Health);
            (float damageFactor, int damage) = Roll(Damage);
            (float armourFactor, int armour) = Roll(Armour);
            (float magicResistanceFactor, int magicResistance) = Roll(MagicResistance);
            (float experienceFactor, int experience) = Roll(Experience);
            return new ActorBuff(healthFactor, damageFactor, armour, magicResistance)
            {
                HealthPoints = health,
                DamagePoints = damage,
                ExperiencePoints = experience,
                ExperienceFactor = experienceFactor,
                ArmorFactor = armourFactor,
                MagicResistanceFactor = magicResistanceFactor,
                MoveSpeedFactor = Roll(MoveSpeed).Factor,
                AttackSpeedFactor = Roll(AttackSpeed).Factor
            };
        }

        private static (float Factor, int Points) Roll(StatBoost? boost)
        {
            return boost?.Roll() ?? (1f, 0);
        }
    }
}
