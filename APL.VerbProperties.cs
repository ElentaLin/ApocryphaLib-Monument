using RimWorld;
using UnityEngine;
using Verse;

namespace ApocryphaLib
{
    public class VerbProperties_HMC : VerbProperties
    {
        public float shootingConeScanAngle = 15f;
        public float aimingConeScanAngle = 30f;
        public float RifleEnergyCapMultiplier = -1f;
        public float ShotgunEnergyCapMultiplier = -1f;
        public int totalEnergyBurstCount = 1;

    }
        public class VerbProperties_LaunchMissile : VerbProperties
    {
        public ThingDef missileDef; 
        public float maxHeight;
        public int totalFlightTime;
        public float initialHeight;
        public int ejectionTicks;
        public float ejectionSpeed;
        public int cruiseStartTick;
        public float explosionRadius = 5f;
        public DamageDef explosionDamageDef;
        public int explosionDamageAmount = -1; 
        public float explosionArmorPenetration = -1f;
        public SoundDef explosionSound;
        public ThingDef postExplosionSpawnThingDef;
        public float postExplosionSpawnChance = 0f;
        public int postExplosionSpawnThingCount = 1;
        public float chanceToStartFire = 0f;
        public bool damageFalloff = false;
        public new Color explosionRadiusRingColor = Color.white; 
        public ThingDef flightMarkerDef; 
    }
}