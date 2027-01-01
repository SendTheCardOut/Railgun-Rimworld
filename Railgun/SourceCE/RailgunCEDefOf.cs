using RimWorld;
using Verse;

namespace RailgunModCE
{
    [DefOf]
    public static class RailgunCEDefOf
    {
        public static FleckDef Railgun_LaserLine;
        public static FleckDef Railgun_Glow;
        public static FleckDef Railgun_Spark;
        public static FleckDef Railgun_Arc;

        static RailgunCEDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RailgunCEDefOf));
        }
    }
}
