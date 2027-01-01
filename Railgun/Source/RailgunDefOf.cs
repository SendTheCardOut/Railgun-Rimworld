using RimWorld;
using Verse;

namespace RailgunMod
{
    [DefOf]
    public static class RailgunDefOf
    {
        public static ThingDef Railgun_Weapon;
        public static ThingDef Railgun_Projectile;
        public static ThingDef Railgun_LaserRain;
        public static ThingDef Railgun_LaserRainBolt;
        public static FleckDef Railgun_LaserLine;
        public static FleckDef Railgun_Glow;
        public static FleckDef Railgun_Spark;
        public static FleckDef Railgun_Arc;

        static RailgunDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RailgunDefOf));
        }
    }
}
