using RimWorld;
using UnityEngine;
using Verse;

namespace RailgunMod
{
    // Railgun slug: draws a beam from the muzzle to the slug, leaves electric particles
    // along the flight path, and paints a fading laser line on the floor up to the impact point.
    // It derives from Bullet so it applies damage like a normal ranged shot.
    [StaticConstructorOnStartup]
    public class Projectile_Railgun : Bullet
    {
        private const float BeamWidth = 0.55f;
        private const float LaserLineWidth = 0.5f;
        private const float TrailStep = 0.3f;

        private static Material beamMat;

        private Vector3 lastTrailPos;
        private bool trailStarted;
        private bool lineSpawned;
        private bool exploded;

        private const float ExplosionRadius = 1.9f;
        private const int ExplosionDamage = 45;
        private const float ExplosionAP = 1.5f;

        private static Material BeamMat
        {
            get
            {
                if (beamMat == null)
                {
                    beamMat = MaterialPool.MatFrom("Things/Mote/RailgunBeam", ShaderDatabase.MoteGlow);
                }
                return beamMat;
            }
        }

        public override void Launch(Thing launcher, Vector3 origin, LocalTargetInfo usedTarget, LocalTargetInfo intendedTarget,
            ProjectileHitFlags hitFlags, bool preventFriendlyFire = false, Thing equipment = null, ThingDef targetCoverDef = null)
        {
            base.Launch(launcher, origin, usedTarget, intendedTarget, hitFlags, preventFriendlyFire, equipment, targetCoverDef);
            lastTrailPos = origin;
            trailStarted = false;
            lineSpawned = false;
            exploded = false;
        }

        protected override void TickInterval(int delta)
        {
            base.TickInterval(delta);
            if (!Spawned || Map == null)
            {
                return;
            }
            Vector3 cur = ExactPosition;
            if (!trailStarted)
            {
                trailStarted = true;
                SpawnMuzzleBurst(cur);
            }
            SpawnTrail(lastTrailPos, cur);
            lastTrailPos = cur;
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            DrawBeam(drawLoc);
        }

        protected override void Impact(Thing hitThing, bool blockedByShield = false)
        {
            if (!lineSpawned && Map != null)
            {
                lineSpawned = true;
                try
                {
                    SpawnLaserLine();
                }
                catch (System.Exception e)
                {
                    Log.ErrorOnce("[Railgun] Laser line failed: " + e, 741923);
                }
            }
            if (!exploded && Map != null)
            {
                exploded = true;
                try
                {
                    SpawnExplosion();
                }
                catch (System.Exception e)
                {
                    Log.ErrorOnce("[Railgun] Explosion failed: " + e, 741924);
                }
            }
            base.Impact(hitThing, blockedByShield);
        }

        private void SpawnExplosion()
        {
            GenExplosion.DoExplosion(Position, Map, ExplosionRadius, DamageDefOf.Bomb, launcher,
                ExplosionDamage, ExplosionAP, null, equipmentDef, def, intendedTarget.Thing,
                chanceToStartFire: 0.3f, damageFalloff: true);
        }

        private void DrawBeam(Vector3 drawLoc)
        {
            Vector3 d = drawLoc - origin;
            d.y = 0f;
            float len = d.magnitude;
            if (len < 0.05f)
            {
                return;
            }
            Vector3 mid = new Vector3((origin.x + drawLoc.x) * 0.5f, drawLoc.y, (origin.z + drawLoc.z) * 0.5f);
            float angle = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
            Matrix4x4 matrix = Matrix4x4.TRS(mid, Quaternion.AngleAxis(angle, Vector3.up), new Vector3(len, 1f, BeamWidth));
            Graphics.DrawMesh(MeshPool.plane10, matrix, BeamMat, 0);
        }

        private void SpawnMuzzleBurst(Vector3 pos)
        {
            FleckMaker.Static(pos, Map, RailgunDefOf.Railgun_Glow, 1.3f);
            SpawnArc(pos);
            for (int i = 0; i < 6; i++)
            {
                SpawnSpark(pos + Gen.RandomHorizontalVector(0.15f));
            }
        }

        private void SpawnTrail(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dist / TrailStep), 1, 30);
            for (int i = 1; i <= steps; i++)
            {
                Vector3 p = from + delta * ((float)i / steps);
                FleckMaker.Static(p, Map, RailgunDefOf.Railgun_Glow, Rand.Range(0.6f, 1.0f));
                if (Rand.Chance(0.35f))
                {
                    SpawnArc(p + Gen.RandomHorizontalVector(0.25f) + Vector3.up * 0.2f);
                }
                if (Rand.Chance(0.5f))
                {
                    SpawnSpark(p);
                }
            }
        }

        private void SpawnArc(Vector3 pos)
        {
            FleckCreationData data = FleckMaker.GetDataStatic(pos, Map, RailgunDefOf.Railgun_Arc, Rand.Range(0.6f, 1.0f));
            data.rotation = Rand.Range(0f, 360f);
            Map.flecks.CreateFleck(data);
        }

        private void SpawnSpark(Vector3 pos)
        {
            FleckCreationData data = FleckMaker.GetDataStatic(pos, Map, RailgunDefOf.Railgun_Spark, Rand.Range(0.5f, 0.9f));
            data.rotation = Rand.Range(0f, 360f);
            data.rotationRate = Rand.Range(-200f, 200f);
            data.velocityAngle = Rand.Range(0f, 360f);
            data.velocitySpeed = Rand.Range(0.4f, 2.2f);
            Map.flecks.CreateFleck(data);
        }

        private void SpawnLaserLine()
        {
            Vector3 end = ExactPosition;
            Vector3 a = new Vector3(origin.x, 0f, origin.z);
            Vector3 b = new Vector3(end.x, 0f, end.z);
            if ((b - a).sqrMagnitude > 0.04f)
            {
                FleckMaker.ConnectingLine(a, b, RailgunDefOf.Railgun_LaserLine, Map, LaserLineWidth);
            }
            FleckMaker.Static(end + Vector3.up * 0.5f, Map, RailgunDefOf.Railgun_Glow, 1.4f);
            SpawnArc(end + Vector3.up * 0.4f);
            for (int i = 0; i < 8; i++)
            {
                SpawnSpark(b + Gen.RandomHorizontalVector(0.4f) + Vector3.up * 0.3f);
            }
        }
    }
}
