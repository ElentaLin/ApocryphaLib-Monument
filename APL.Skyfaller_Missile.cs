using RimWorld;
using UnityEngine;
using Verse;

namespace ApocryphaLib
{
    [DefOf]
    public static class APL_FleckDefOf
    {
        public static FleckDef DMS_Smoke;
        public static FleckDef DMS_Fleck_RocketFlame;

        static APL_FleckDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(APL_FleckDefOf));
        }
    }
    public class Missile : Skyfaller
    {
        private Thing launcher;
        private Vector3 origin;
        private float maxHeight;
        private int totalFlightTime;
        private int ejectionTicks;
        private float ejectionSpeed;
        private float initialHeight;
        private int cruiseStartTick;
        private float explosionRadius;
        private DamageDef explosionDamageDef;
        private int explosionDamageAmount;
        private float explosionArmorPenetration;
        private SoundDef explosionSound;
        private ThingDef postExplosionSpawnThingDef;
        private float postExplosionSpawnChance;
        private int postExplosionSpawnThingCount;
        private float chanceToStartFire;
        private bool damageFalloff;
        private Thing flightMarker; 
        private ThingDef flightMarkerDef; 
        public void Launch(Thing launcher, LocalTargetInfo target, VerbProperties_LaunchMissile props)
        {
            this.launcher = launcher;
            this.origin = launcher.DrawPos;
            this.maxHeight = props.maxHeight;
            this.totalFlightTime = props.totalFlightTime;
            this.ejectionTicks = props.ejectionTicks;
            this.ejectionSpeed = props.ejectionSpeed;
            this.initialHeight = props.initialHeight;
            this.cruiseStartTick = props.cruiseStartTick;
            this.explosionRadius = props.explosionRadius;
            this.explosionDamageDef = props.explosionDamageDef;
            this.explosionDamageAmount = props.explosionDamageAmount;
            this.explosionArmorPenetration = props.explosionArmorPenetration;
            this.explosionSound = props.explosionSound;
            this.postExplosionSpawnThingDef = props.postExplosionSpawnThingDef;
            this.postExplosionSpawnChance = props.postExplosionSpawnChance;
            this.postExplosionSpawnThingCount = props.postExplosionSpawnThingCount;
            this.chanceToStartFire = props.chanceToStartFire;
            this.damageFalloff = props.damageFalloff;
            this.flightMarkerDef = props.flightMarkerDef;
        }
        public override Vector3 DrawPos
        {
            get
            {
                int ticksExisted = this.totalFlightTime - this.ticksToImpact;
                Vector3 currentExactPos = CalculateDrawPosInternal(ticksExisted);
                float yOffset = currentExactPos.y * 0.84f;
                return new Vector3(currentExactPos.x, this.def.altitudeLayer.AltitudeFor(), currentExactPos.z + yOffset);
            }
        }
        protected override void GetDrawPositionAndRotation(ref Vector3 drawLoc, out float extraRotation)
        {
            drawLoc = this.DrawPos;
            int ticksExisted = this.totalFlightTime - this.ticksToImpact;
            Vector3 lastPos = CalculateDrawPos(ticksExisted - 1);
            Vector3 currentPos = this.DrawPos;
            Vector3 direction = currentPos - lastPos;

            if (direction.sqrMagnitude > 0.001f)
            {
                extraRotation = direction.AngleFlat();
            }
            else
            {
                extraRotation = 90f;
            }
        }
        protected override void Tick()
        {
            base.Tick(); 

            if (this.Destroyed)
            {
                return;
            }

            int ticksExisted = this.totalFlightTime - this.ticksToImpact;

            if (ticksExisted > this.ejectionTicks)
            {
                Vector3 lastPos = CalculateDrawPos(ticksExisted - 1);
                Vector3 currentPos = this.DrawPos; 
                Vector3 direction = currentPos - lastPos;

                if (direction.sqrMagnitude > 0.001f)
                {
                    Vector3 tailPos = this.DrawPos - direction.normalized * 0.75f;
                    FleckCreationData smokeData = FleckMaker.GetDataStatic(tailPos, this.Map, APL_FleckDefOf.DMS_Smoke); 
                    smokeData.scale = 0.8f;
                    this.Map.flecks.CreateFleck(smokeData);

                    if (ticksExisted < this.cruiseStartTick)
                    {
                        FleckCreationData fireData = FleckMaker.GetDataStatic(tailPos, this.Map, APL_FleckDefOf.DMS_Fleck_RocketFlame); 
                        fireData.scale = 0.7f;
                        this.Map.flecks.CreateFleck(fireData);
                    }
                }
                }
            }
        private Vector3 CalculateDrawPos(int ticks)
        {
            if (ticks < 0) return this.origin;
            int tempTicksToImpact = this.totalFlightTime - ticks;
            int ticksExisted = this.totalFlightTime - tempTicksToImpact;
            Vector3 currentExactPos = CalculateDrawPosInternal(ticksExisted);
            float yOffset = currentExactPos.y * 0.84f;
            return new Vector3(currentExactPos.x, this.def.altitudeLayer.AltitudeFor(), currentExactPos.z + yOffset);
        }
        private Vector3 CalculateDrawPosInternal(int ticksExisted)
        {
            Vector3 visualOrigin = this.origin;
            visualOrigin.y = this.initialHeight;
            Vector3 groundTarget = this.Position.ToVector3Shifted();
            Vector3 parabolaStart = new Vector3(visualOrigin.x, visualOrigin.y, visualOrigin.z);
            Vector3 parabolaEnd = new Vector3(groundTarget.x, groundTarget.y, groundTarget.z);

            if (ticksExisted <= this.ejectionTicks)
            {
                Vector3 exactPos = visualOrigin;
                exactPos.y += this.ejectionSpeed * ticksExisted;
                return exactPos;
            }

            if (ticksExisted >= this.cruiseStartTick)
            {
                float t = (float)ticksExisted / (float)this.totalFlightTime;
                t = Mathf.Clamp01(t);
                return GetParabolaPoint(parabolaStart, parabolaEnd, this.maxHeight, t);
            }

            Vector3 p0 = visualOrigin;
            p0.y += this.ejectionSpeed * this.ejectionTicks;
            float t_cruise = (float)this.cruiseStartTick / (float)this.totalFlightTime;
            Vector3 p3 = GetParabolaPoint(parabolaStart, parabolaEnd, this.maxHeight, t_cruise);
            Vector3 p1 = new Vector3(p0.x, Mathf.Lerp(p0.y, p3.y, 0.33f), p0.z);
            Vector3 velocityAtP3 = GetParabolaVelocity(parabolaStart, parabolaEnd, this.maxHeight, this.totalFlightTime, t_cruise);
            float turnDuration = this.cruiseStartTick - this.ejectionTicks;
            Vector3 p2 = p3 - (velocityAtP3 * (turnDuration / 3.0f));
            float t_turn = (float)(ticksExisted - this.ejectionTicks) / (float)(this.cruiseStartTick - this.ejectionTicks);

            float one_t = 1f - t_turn;
            float one_t_sq = one_t * one_t;
            float t_sq = t_turn * t_turn;

            return (one_t_sq * one_t * p0) +                    
                   (3f * one_t_sq * t_turn * p1) +            
                   (3f * one_t * t_sq * p2) +                  
                   (t_sq * t_turn * p3);                       
        }
        private Vector3 GetParabolaPoint(Vector3 start, Vector3 end, float height, float t)
        {
            Vector3 horizontalPos = Vector3.Lerp(
                new Vector3(start.x, 0, start.z),
                new Vector3(end.x, 0, end.z),
                t
            );

            float baselineHeight = Mathf.Lerp(start.y, end.y, t);
            float baselineAtPeak = Mathf.Lerp(start.y, end.y, 0.5f);
            float parabolaArcHeight = height - baselineAtPeak;
            float altitude = baselineHeight + (4f * parabolaArcHeight * (t - t * t));

            return new Vector3(horizontalPos.x, altitude, horizontalPos.z);
        }
        private Vector3 GetParabolaVelocity(Vector3 start, Vector3 end, float height, int totalTicks, float t)
        {
            Vector3 horizontalVel = (new Vector3(end.x, 0, end.z) - new Vector3(start.x, 0, start.z)) / (float)totalTicks;
            float baselineVel = (end.y - start.y) / (float)totalTicks;
            float baselineAtPeak = Mathf.Lerp(start.y, end.y, 0.5f);
            float parabolaArcHeight = height - baselineAtPeak;
            float parabolaVel = (4f * parabolaArcHeight * (1f - 2f * t)) / (float)totalTicks;
            return new Vector3(horizontalVel.x, baselineVel + parabolaVel, horizontalVel.z);
        }
        protected override void Impact()
        {
            if (this.flightMarker != null && !this.flightMarker.Destroyed)
            {
                this.flightMarker.Destroy();
            }

            Map map = this.Map;
            if (map == null) return;
            GenExplosion.DoExplosion(
                center: this.Position,
                map: map,
                radius: this.explosionRadius,
                damType: this.explosionDamageDef,
                instigator: this.launcher,
                damAmount: this.explosionDamageAmount,
                armorPenetration: this.explosionArmorPenetration,
                explosionSound: this.explosionSound,
                weapon: null,
                projectile: null, 
                intendedTarget: null,
                postExplosionSpawnThingDef: this.postExplosionSpawnThingDef,
                postExplosionSpawnChance: this.postExplosionSpawnChance,
                postExplosionSpawnThingCount: this.postExplosionSpawnThingCount,
                postExplosionGasType: null,
                applyDamageToExplosionCellsNeighbors: false,
                preExplosionSpawnThingDef: null,
                preExplosionSpawnChance: 0f,
                preExplosionSpawnThingCount: 1,
                chanceToStartFire: this.chanceToStartFire,
                damageFalloff: this.damageFalloff
            );
            base.Impact();
        }
        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (!respawningAfterLoad)
            {
                this.ticksToImpact = this.totalFlightTime;

                if (this.flightMarkerDef != null)
                {
                    this.flightMarker = GenSpawn.Spawn(this.flightMarkerDef, this.Position, map);
                }
            }
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref this.launcher, "launcher");
            Scribe_Values.Look(ref this.origin, "origin");
            Scribe_Values.Look(ref this.maxHeight, "maxHeight");
            Scribe_Values.Look(ref this.totalFlightTime, "totalFlightTime");
            Scribe_Values.Look(ref this.cruiseStartTick, "cruiseStartTick");
            Scribe_Values.Look(ref this.ejectionTicks, "ejectionTicks");
            Scribe_Values.Look(ref this.ejectionSpeed, "ejectionSpeed");
            Scribe_Values.Look(ref this.initialHeight, "initialHeight");
            Scribe_Values.Look(ref this.explosionRadius, "explosionRadius");
            Scribe_Defs.Look(ref this.explosionDamageDef, "explosionDamageDef");
            Scribe_Values.Look(ref this.explosionDamageAmount, "explosionDamageAmount");
            Scribe_Values.Look(ref this.explosionArmorPenetration, "explosionArmorPenetration");
            Scribe_Defs.Look(ref this.explosionSound, "explosionSound");
            Scribe_Defs.Look(ref this.postExplosionSpawnThingDef, "postExplosionSpawnThingDef");
            Scribe_Values.Look(ref this.postExplosionSpawnChance, "postExplosionSpawnChance");
            Scribe_Values.Look(ref this.postExplosionSpawnThingCount, "postExplosionSpawnThingCount");
            Scribe_Values.Look(ref this.chanceToStartFire, "chanceToStartFire");
            Scribe_Values.Look(ref this.damageFalloff, "damageFalloff");
            Scribe_Defs.Look(ref this.flightMarkerDef, "flightMarkerDef");
            Scribe_References.Look(ref this.flightMarker, "flightMarker");
        }
    }
}