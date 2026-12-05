using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu;

public static class UwuActions
{

    private static readonly AreaSpec SparesGaoled = new() { AdjustTargets = NotHavingStatus(StatusId.Fetters) };

    // TODO: find proper delay and knockbackId; a push until the row is known
    private static readonly IEnemyActionEffect LandslideKnockback = Push(distance: 30, speed: 50, pushDelay: 0.7f);

    // -- Shared --
    public static readonly EnemyAction FeatherRain = new(ActionId.FeatherRain)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.72f },
    };

    public static readonly EnemyAction EruptionPuddle = new(ActionId.EruptionPuddle)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
    };

    // Titan's own row, on top of the front helper line: it lists whoever is in it but never hurts them.
    public static readonly EnemyAction LandslideTitanNormal = new(ActionId.LandslideTitanNormal)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled,
    };

    public static readonly EnemyAction LandslideLine = Landslide(ActionId.LandslideLine, 2.1f);
    public static readonly EnemyAction LandslideAwaken = Landslide(ActionId.LandslideAwaken, 1.1f);
    public static readonly EnemyAction LandslideLineUltima = Landslide(ActionId.LandslideLineUltima, 1.1f);

    private static EnemyAction Landslide(uint actionId, float animationLock) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Area = SparesGaoled,
        Effects = [Damage(), LandslideKnockback],
        Timing = new() { ImpactDelay = 1.19f },
    };

    // -- Ultima --
    public static readonly EnemyAction UltimaAttack = new(ActionId.UltimaAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.16f },
    };

    public static readonly EnemyAction ViscousAetheroplasmUltima = new(ActionId.ViscousAetheroplasmUltima) 
    {
       Cast = new() { AnimationLock = 2.1f },
       Effects = [Damage(), ApplyStatus(StatusId.ViscousAetheroplasm, 10, atImpact: true)], 
       Timing = new() { ImpactDelay = 1.1f },
    };
    
    public static readonly EnemyAction ViscousAetheroplasm = new(ActionId.ViscousAetheroplasmEffect)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [
            Damage(VulnerableTo(StatusId.ViscousVuln), split: Distribution.Stack(8, understacked: TankBuster.MinMit(1f))),
            ApplyStatus(StatusId.ViscousVuln, 1f),
        ],
        Timing = new() { ImpactDelay = 0.6f },
    };
        
    public static readonly EnemyAction CeruleumVent = new(ActionId.CeruleumVent)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.81f },
    };

    public static readonly EnemyAction RadiantPlumePuddle = new(ActionId.RadiantPlumePuddle)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
    };

    public static readonly EnemyAction HomingLasers = new(ActionId.HomingLasers)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 2.92f },
    };

    // TODO: real tank-purge damage
    public static readonly EnemyAction TankPurge = new(ActionId.TankPurge)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(VulnerableTo(StatusId.AetheroplasmVuln))],
        Timing = new() { ImpactDelay = 1.12f },
    };

    public static readonly EnemyAction Aetheroplasm = new(ActionId.Aetheroplasm)
    {
        Cast = new() { AnimationLock = 1.3f },
        Effects = [Damage(), ApplyStatus(StatusId.AetheroplasmVuln, 1f, atImpact: true), DefeatCaster()],
        Timing = new() { ImpactDelay = 0.31f },
    };

    public static readonly EnemyAction LightPillarCircle = new(ActionId.LightPillarCircle)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
    };

    public static readonly EnemyAction AetherochemicalLaserCenter = AetherochemicalLaser(ActionId.AetherochemicalLaserCenter, 0f);
    public static readonly EnemyAction AetherochemicalLaserRight = AetherochemicalLaser(ActionId.AetherochemicalLaserRight, -45f);
    public static readonly EnemyAction AetherochemicalLaserLeft = AetherochemicalLaser(ActionId.AetherochemicalLaserLeft, 45f);

    public static EnemyAction AetherochemicalLaserById(uint actionId) => actionId switch
    {
        ActionId.AetherochemicalLaserRight => AetherochemicalLaserRight,
        ActionId.AetherochemicalLaserLeft => AetherochemicalLaserLeft,
        _ => AetherochemicalLaserCenter,
    };

    private static EnemyAction AetherochemicalLaser(uint actionId, float rotationDegrees) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, Rotation = float.DegreesToRadians(rotationDegrees) },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.8f }, // TODO: verify with replay
    };

    // -- Garuda --
    public static readonly EnemyAction WickedWheelAwaken = new(ActionId.WickedWheelAwaken)
    {
        Cast = new() { AnimationLock = 2.8f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.31f }, // TODO: verify with replay
    };

    // The donut's inner radius is Wicked Wheel's reach.
    public static readonly EnemyAction WickedTornado = new(ActionId.WickedTornado)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = 8.7f }, 
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction WickedWheel = new(ActionId.WickedWheel)
    {
        Cast = new() { AnimationLock = 2.8f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.37f }, // TODO: verify with replay
    };

    public static readonly EnemyAction MistralShriek = Raidwide(ActionId.MistralShriek, 2.3f, damage: 1.23f);

    // The sheet only has the circle; the eye is safe.
    public static readonly EnemyAction EyeOfTheStorm = new(ActionId.EyeOfTheStorm)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled with { CastTypeOverride = CastType.Donut, Size = 12f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.65f },
    };

    public static readonly EnemyAction MistralSong = new(ActionId.MistralSong)
    {
        Cast = new() { AnimationLock = 1.8f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.79f },
    };
    public static readonly EnemyAction MistralSongSuparnaChirada = new(ActionId.MistralSongSuparnaChirada)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { CastTypeOverride = CastType.Cone2 },
        Effects = [
            Damage(split: Distribution.WildCharge(front: 1, frontHit: new Hit(VulnerableTo(StatusId.MistralSongVuln), TankBuster))),
            On(Front(1), ApplyStatus(StatusId.MistralSongVuln, 1f)),
        ],
        Timing = new() { ImpactDelay = 0.4f },
    };
    public static readonly EnemyAction GreatWhirlwind = new(ActionId.GreatWhirlwind)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f }, // TODO: verify with replay
    };
    public static readonly EnemyAction Mesohigh = new(ActionId.Mesohigh)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [
            Damage(ProtectedBy(StatusId.ThermalLow), Lethal),
            RemoveStatus(StatusId.ThermalLow, atImpact: true, inActionEffect: false),
            ApplyStatus(StatusId.ThermalHigh, 3f, atImpact: true),
        ],
        Timing = new() { ImpactDelay = 0.99f },
    };

    public static EnemyAction SuperCyclone(int thermalLowStacks) => thermalLowStacks switch
    {
        1 => SuperCyclone1,
        2 => SuperCyclone2,
        _ => SuperCyclone3,
    };

    private static readonly IEnemyActionEffect SuperCycloneRazorPlumeKnockback =
        OnNpcs(BNpcBaseId.RazorPlume, Knockback(KnockbackId.SuperCyclone, knockbackDelay: 0.6f));

    private static readonly EnemyAction SuperCyclone1 = new(ActionId.SuperCyclone1)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), SuperCycloneRazorPlumeKnockback],
        Timing = new() { ImpactDelay = 0.5f },
    };

    private static readonly EnemyAction SuperCyclone2 = new(ActionId.SuperCyclone2)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [
            Damage(VulnerableTo(StatusId.SuperCycloneVuln)),
            ApplyStatus(StatusId.SuperCycloneVuln, 2f),
            SuperCycloneRazorPlumeKnockback,
        ],
        Timing = new() { ImpactDelay = 0.5f }, 
    };

    private static readonly EnemyAction SuperCyclone3 = new(ActionId.SuperCyclone3)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal), SuperCycloneRazorPlumeKnockback],
        Timing = new() { ImpactDelay = 0.5f }, 
    };

    public static readonly EnemyAction Featherlance = new(ActionId.Featherlance)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal), DefeatCaster()],
        Timing = new() { ImpactDelay = 0.63f },
    };

    // -- Ifrit --
    public static readonly EnemyAction InfernoHowl = new(ActionId.InfernoHowl)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), ApplyStatus(StatusId.SearingWind, 30f, atImpact: true, amplitude: DamageOverTimeAmplitude)],
        Timing = new() { ImpactDelay = 1.2f },
    };

    public static readonly EnemyAction SearingWind = new(ActionId.SearingWind)
    {
        Cast = new() { AnimationLock = 0.6f },
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = ExceptOriginator },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.31f },
    };

    public static readonly EnemyAction CrimsonCyclone = new(ActionId.CrimsonCyclone)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.67f },
    };

    public static readonly EnemyAction InfernalFetters = new(ActionId.InfernalFetters)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.30f },
    };

    public static readonly EnemyAction CrimsonCycloneAwaken = new(ActionId.CrimsonCycloneAwaken)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.66f },
        DeathExplanation = "Awaken",
    };

    public static readonly EnemyAction FlamingCrush = new(ActionId.FlamingCrush)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [
            Damage(split: Distribution.Stack(6)), 
            ApplyStatus(StatusId.AccursedFlame, 3f, inActionEffect: false)
        ],
        Timing = new() { ImpactDelay = 0.93f },
    };

    // -- Titan --
    public static readonly EnemyAction TitanAutoAttack = new(ActionId.TitanAutoAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.78f },
    };

    public static readonly EnemyAction Tumult = Raidwide(ActionId.Tumult, 1.1f, damage: 0.9f);

    public static readonly EnemyAction Upheaval = new(ActionId.Upheaval)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), Knockback(KnockbackId.Upheaval, knockbackDelay: 0.383f), ApplyStatus(StatusId.Stun, 2f)],
        Timing = new() { ImpactDelay = 0.77f },
    };

    // UNVERIFIED: the lethal radius. Retail non-tanks lived at 24y and beyond; a tank's HP and mitigation
    // carry it closer, which the sim doesn't model.
    public static readonly EnemyAction GeocrushJump = new(ActionId.GeocrushJump)
    {
        Cast = new() { AnimationLock = 2.4f },
        Effects = [Damage(split: Distribution.Falloff(lethalWithin: 20f))],
        Timing = new() { ImpactDelay = 0.74f },
    };

    public static readonly EnemyAction WeightOfTheLand = new(ActionId.WeightOfTheLand)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    private static readonly IEnemyActionEffect DamageGaols = OnNpcs(BNpcBaseId.GraniteGaol, Damage());

    // The gaol dies by its own Freefire.
    public static readonly EnemyAction Freefire = new(ActionId.Freefire)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal), DamageGaols, DefeatCaster()],
        Timing = new() { ImpactDelay = 0.62f },
    };

    // A gaol left unbroken: the whole arena dies, its prisoner too.
    // UNVERIFIED: the animation lock, and GraniteImpactShort's damage delay; no clear replay lets one go off.
    public static readonly EnemyAction GraniteImpactShort = GaolExplodes(ActionId.GraniteImpactShort, impactDelay: 1f);
    public static readonly EnemyAction GraniteImpactLong = GaolExplodes(ActionId.GraniteImpactLong, impactDelay: 0.70f);

    private static EnemyAction GaolExplodes(uint actionId, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = impactDelay },
    };

    public static readonly EnemyAction RockThrow = new(ActionId.RockThrow)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    public static readonly EnemyAction RockThrowHelper = new(ActionId.RockThrowHelper)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    public static readonly EnemyAction Bury = new(ActionId.Bury)
    {
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.67f },
    };

    public static readonly EnemyAction Burst = new(ActionId.Burst)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal), DamageGaols],
        Timing = new() { ImpactDelay = 0.60f },
    };

    private static EnemyAction Raidwide(uint actionId, float animationLock, float damage) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = damage },
    };
}
