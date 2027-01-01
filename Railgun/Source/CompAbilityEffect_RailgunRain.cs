using RimWorld;
using Verse;

namespace RailgunMod
{
    // Ability effect: call down a rain of railgun lasers around a target cell.
    public class CompProperties_AbilityRailgunRain : CompProperties_AbilityEffect
    {
        public float radius = 7f;
        public int strikes = 12;
        public int durationTicks = 420;
        public int damage = 30;
        public float explosionRadius = 1.1f;
        public float armorPenetration = 1.5f;
        public float chanceToStartFire = 0.2f;

        public CompProperties_AbilityRailgunRain()
        {
            compClass = typeof(CompAbilityEffect_RailgunRain);
        }
    }

    public class CompAbilityEffect_RailgunRain : CompAbilityEffect
    {
        public new CompProperties_AbilityRailgunRain Props => (CompProperties_AbilityRailgunRain)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Map map = parent.pawn.MapHeld;
            if (map == null || !target.Cell.IsValid || !target.Cell.InBounds(map))
            {
                return;
            }
            Thing_RailgunLaserRain rain = (Thing_RailgunLaserRain)GenSpawn.Spawn(
                RailgunDefOf.Railgun_LaserRain, target.Cell, map);
            rain.Setup(Props, parent.pawn, parent.verb?.EquipmentSource?.def);
        }
    }
}
