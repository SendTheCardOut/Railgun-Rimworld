using CombatExtended;
using RimWorld;
using UnityEngine;
using Verse;

namespace RailgunModCE
{
    // Combat Extended railgun slug. BulletCE does the damage, and the def
    // does the explosion. This class adds the beam, the electric trail,
    // and the laser line on the floor.
    [StaticConstructorOnStartup]
    public class Projectile_RailgunCE : BulletCE
    {
        private const float BeamWidth = 0.55f;
        private const float LaserLineWidth = 0.5f;
        private const float TrailStep = 0.3f;

        private static Material beamMat;

        private Vector3 lastTrailPos;
        private bool trailStarted;
        private bool lineSpawned;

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

        public override void Tick()
        {
            base.Tick();
            if (!Spawned || Map == null)
            {
                return;
            }
            Vector3 cur = ExactPosition;
            if (!trailStarted)
            {
                trailStarted = true;
                lastTrailPos = StartPoint(cur.y);
                SpawnMuzzleBurst(cur);
            }
            SpawnTrail(lastTrailPos, cur);
            lastTrailPos = cur;
        }

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            DrawBeam(drawLoc);
        }

        public override void Impact(Thing hitThing)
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
            base.Impact(hitThing);
        }

        private Vector3 StartPoint(float y)
        {
            return new Vector3(origin.x, y, origin.y);
        }

        private void DrawBeam(Vector3 drawLoc)
        {
            Vector3 from = StartPoint(drawLoc.y);
            Vector3 d = drawLoc - from;
            d.y = 0f;
            float len = d.magnitude;
            if (len < 0.05f)
            {
                return;
            }
            Vector3 mid = new Vector3((from.x + drawLoc.x) * 0.5f, drawLoc.y, (from.z + drawLoc.z) * 0.5f);
            float angle = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
            Matrix4x4 matrix = Matrix4x4.TRS(mid, Quaternion.AngleAxis(angle, Vector3.up), new Vector3(len, 1f, BeamWidth));
            Graphics.DrawMesh(MeshPool.plane10, matrix, BeamMat, 0);
        }

        private void SpawnMuzzleBurst(Vector3 pos)
        {
            FleckMaker.Static(pos, Map, RailgunCEDefOf.Railgun_Glow, 1.3f);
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
                FleckMaker.Static(p, Map, RailgunCEDefOf.Railgun_Glow, Rand.Range(0.6f, 1.0f));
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
            FleckCreationData data = FleckMaker.GetDataStatic(pos, Map, RailgunCEDefOf.Railgun_Arc, Rand.Range(0.6f, 1.0f));
            data.rotation = Rand.Range(0f, 360f);
            Map.flecks.CreateFleck(data);
        }

        private void SpawnSpark(Vector3 pos)
        {
            FleckCreationData data = FleckMaker.GetDataStatic(pos, Map, RailgunCEDefOf.Railgun_Spark, Rand.Range(0.5f, 0.9f));
            data.rotation = Rand.Range(0f, 360f);
            data.rotationRate = Rand.Range(-200f, 200f);
            data.velocityAngle = Rand.Range(0f, 360f);
            data.velocitySpeed = Rand.Range(0.4f, 2.2f);
            Map.flecks.CreateFleck(data);
        }

        private void SpawnLaserLine()
        {
            Vector3 end = ExactPosition;
            Vector3 a = StartPoint(0f);
            Vector3 b = new Vector3(end.x, 0f, end.z);
            if ((b - a).sqrMagnitude > 0.04f)
            {
                FleckMaker.ConnectingLine(a, b, RailgunCEDefOf.Railgun_LaserLine, Map, LaserLineWidth);
            }
            FleckMaker.Static(end + Vector3.up * 0.5f, Map, RailgunCEDefOf.Railgun_Glow, 1.4f);
            SpawnArc(end + Vector3.up * 0.4f);
            for (int i = 0; i < 8; i++)
            {
                SpawnSpark(b + Gen.RandomHorizontalVector(0.4f) + Vector3.up * 0.3f);
            }
        }
    }
}
