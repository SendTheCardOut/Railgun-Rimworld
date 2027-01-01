using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RailgunMod
{
    // Invisible controller thing. It ticks for a short time and sends laser beams
    // down from the sky at random points around its position. Each beam explodes on impact.
    public class Thing_RailgunLaserRain : ThingWithComps
    {
        private const int BoltDurationTicks = 24;

        private float radius = 7f;
        private int damage = 30;
        private float explosionRadius = 1.1f;
        private float armorPenetration = 1.5f;
        private float chanceToStartFire = 0.2f;
        private int durationTicks = 420;
        private Thing instigator;
        private ThingDef weaponDef;
        private int startTick;
        private List<int> strikeTicks = new List<int>();
        private int nextStrikeIndex;

        public void Setup(CompProperties_AbilityRailgunRain props, Thing instigator, ThingDef weaponDef)
        {
            radius = props.radius;
            damage = props.damage;
            explosionRadius = props.explosionRadius;
            armorPenetration = props.armorPenetration;
            chanceToStartFire = props.chanceToStartFire;
            durationTicks = props.durationTicks;
            this.instigator = instigator;
            this.weaponDef = weaponDef;
            startTick = Find.TickManager.TicksGame;
            nextStrikeIndex = 0;

            strikeTicks.Clear();
            int strikes = Mathf.Max(1, props.strikes);
            for (int i = 0; i < strikes; i++)
            {
                float t = ((i + Rand.Range(0.1f, 0.9f)) / strikes) * durationTicks;
                strikeTicks.Add(Mathf.Max(1, Mathf.RoundToInt(t)));
            }
            strikeTicks.Sort();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref radius, "radius", 7f);
            Scribe_Values.Look(ref damage, "damage", 30);
            Scribe_Values.Look(ref explosionRadius, "explosionRadius", 1.1f);
            Scribe_Values.Look(ref armorPenetration, "armorPenetration", 1.5f);
            Scribe_Values.Look(ref chanceToStartFire, "chanceToStartFire", 0.2f);
            Scribe_Values.Look(ref durationTicks, "durationTicks", 420);
            Scribe_References.Look(ref instigator, "instigator");
            Scribe_Defs.Look(ref weaponDef, "weaponDef");
            Scribe_Values.Look(ref startTick, "startTick", 0);
            Scribe_Collections.Look(ref strikeTicks, "strikeTicks", LookMode.Value);
            Scribe_Values.Look(ref nextStrikeIndex, "nextStrikeIndex", 0);
            if (strikeTicks == null)
            {
                strikeTicks = new List<int>();
            }
        }

        protected override void Tick()
        {
            base.Tick();
            if (!Spawned || Map == null)
            {
                return;
            }
            int elapsed = Find.TickManager.TicksGame - startTick;
            while (nextStrikeIndex < strikeTicks.Count && elapsed >= strikeTicks[nextStrikeIndex])
            {
                nextStrikeIndex++;
                try
                {
                    Strike();
                }
                catch (System.Exception e)
                {
                    Log.ErrorOnce("[Railgun] Laser rain strike failed: " + e, 741925);
                }
            }
            if (elapsed >= durationTicks)
            {
                Destroy();
            }
        }

        private void Strike()
        {
            Map map = Map;
            IntVec3 cell = RandomCell(map);
            if (!cell.IsValid)
            {
                return;
            }

            // Beam from the sky down to the ground.
            OrbitalStrike bolt = (OrbitalStrike)GenSpawn.Spawn(RailgunDefOf.Railgun_LaserRainBolt, cell, map);
            bolt.instigator = instigator;
            bolt.weaponDef = weaponDef;
            bolt.duration = BoltDurationTicks;
            bolt.StartStrike();

            // Impact explosion.
            GenExplosion.DoExplosion(cell, map, explosionRadius, DamageDefOf.Bomb, instigator,
                damage, armorPenetration, null, weaponDef, null, null,
                chanceToStartFire: chanceToStartFire, damageFalloff: true);

            // Ground burst flecks.
            Vector3 pos = cell.ToVector3Shifted();
            FleckMaker.Static(pos + Vector3.up * 0.3f, map, RailgunDefOf.Railgun_Glow, 1.4f);
            FleckCreationData arc = FleckMaker.GetDataStatic(pos + Vector3.up * 0.4f, map, RailgunDefOf.Railgun_Arc, Rand.Range(0.7f, 1.1f));
            arc.rotation = Rand.Range(0f, 360f);
            map.flecks.CreateFleck(arc);
            for (int i = 0; i < 6; i++)
            {
                FleckCreationData spark = FleckMaker.GetDataStatic(pos + Gen.RandomHorizontalVector(0.4f) + Vector3.up * 0.2f, map, RailgunDefOf.Railgun_Spark, Rand.Range(0.5f, 0.9f));
                spark.rotation = Rand.Range(0f, 360f);
                spark.rotationRate = Rand.Range(-200f, 200f);
                spark.velocityAngle = Rand.Range(0f, 360f);
                spark.velocitySpeed = Rand.Range(0.4f, 2.2f);
                map.flecks.CreateFleck(spark);
            }
        }

        private IntVec3 RandomCell(Map map)
        {
            for (int tries = 0; tries < 8; tries++)
            {
                int index = Rand.Range(0, GenRadial.NumCellsInRadius(radius));
                IntVec3 cell = Position + GenRadial.RadialPattern[index];
                if (cell.InBounds(map))
                {
                    return cell;
                }
            }
            return Position;
        }
    }
}
