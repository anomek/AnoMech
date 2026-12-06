using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;

namespace AnoMech.Scenarios.Umad;

public static class UmadActions
{
    private static readonly VulnSpec MagicVulns = VulnerableTo(UmadConstants.StatusId.MagicVulnerabilityUp);

    // amplitude UNVERIFIED: no pull shows a magic hit on a holder; 1000 is the round number with retail's byte.
    private static readonly IEnemyActionEffect MagicVulnerabilityUp =
        ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 0.96f, amplitude: 1000);

    private static readonly IEnemyActionEffect LongMagicVulnerabilityUp =
        ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 1.96f, amplitude: 1000);

    public static readonly EnemyAction AutoAttack = new(UmadConstants.ActionId.AutoAttack1)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.80f },
    };

    public static readonly EnemyAction ChaosAutoAttack = AutoAttack with { Timing = new() { ImpactDelay = 0.54f } };

    // -- Kefka's poses --
    public static readonly EnemyAction KefkaRest = Pose(UmadConstants.ActionId.KefkaRest, 2.1f, 1.09f, 0x04);
    public static readonly EnemyAction KefkaUnrest = Pose(UmadConstants.ActionId.KefkaUnrest, 2.1f, 0.82f, 0x00);
    public static readonly EnemyAction LookUponMeAndDespairCast = Pose(UmadConstants.ActionId.LookUponMeAndDespair, 3.1f, 1.45f, 0x07);
    public static readonly EnemyAction LookUponMeAndDespairCast2 = Pose(UmadConstants.ActionId.LookUponMeAndDespair2, 3.1f, 1.44f, 0x07);
    public static readonly EnemyAction StandUpToWall = Pose(UmadConstants.ActionId.StandUp_ToWall, 4.1f, 0.84f, 0x05);
    public static readonly EnemyAction StandUpLevitate = Pose(UmadConstants.ActionId.StandUp_Levitate, 4.1f, 0.77f, 0x06);
    public static readonly EnemyAction StompAMoleCast = Pose(UmadConstants.ActionId.StompAMole_Cast, 8.1f, 1.92f, 0x05);

    private static EnemyAction Pose(uint actionId, float animationLock, float impactDelay, byte modelState) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Timing = new() { ImpactDelay = impactDelay },
        Effects = [SetCasterModelState(modelState)],
    };

    public static readonly EnemyAction ManaCharge = new(UmadConstants.ActionId.ManaCharge)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.01f },
        Effects = [ApplyStatus(UmadConstants.StatusId.ManaCharge, 0f)],
    };

    // -- Casts that end the caster's true/lie mark --
    public static readonly EnemyAction Inferno = EndsLieMark(UmadConstants.ActionId.Inferno, 3.0f, 1.0f);
    public static readonly EnemyAction Tsunami = EndsLieMark(UmadConstants.ActionId.Tsunami, 3.0f, 1.0f);
    public static readonly EnemyAction FloodOfNaughtBlackTrue = EndsLieMark(UmadConstants.ActionId.FloodOfNaught_BlackTrue, 3.1f, 0.99f);
    public static readonly EnemyAction FloodOfNaughtWhiteFake = EndsLieMark(UmadConstants.ActionId.FloodOfNaught_WhiteFake, 3.1f, 0.99f);
    // UNVERIFIED: no replay casts these two; taken to match their counterparts.
    public static readonly EnemyAction FloodOfNaughtWhiteTrue = EndsLieMark(UmadConstants.ActionId.FloodOfNaught_WhiteTrue, 3.1f, 0.99f);
    public static readonly EnemyAction FloodOfNaughtBlackFake = EndsLieMark(UmadConstants.ActionId.FloodOfNaught_BlackFake, 3.1f, 0.99f);

    private static EnemyAction EndsLieMark(uint actionId, float animationLock, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Timing = new() { ImpactDelay = impactDelay },
        Effects = [RemoveStatus(UmadConstants.StatusId.KefkaLiesVfx)],
    };

    // -- P1 Tele-trouncing --

    // The helpers casting these at a player stay as they stand, unturned.
    public static readonly EnemyAction TeleTrouncingArrowSpawn = new(UmadConstants.ActionId.TeleTrouncingArrowSpawn)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Harmless)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction DoubleTroubleTrapStack = new(UmadConstants.ActionId.DoubleTroubleTrapStack)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        // Centred on its holder, who isn't hit.
        Area = new() { AdjustTargets = ExceptCastTarget },
        Effects =
        [
            Damage(MagicVulns, split: Stack(3)),
            MagicVulnerabilityUp,
            Knockback(UmadConstants.KnockbackId.DoubleTroubleTrapStack, knockbackDelay: 0.70f),
        ],
        Timing = new() { ImpactDelay = 0.64f },
    };

    public static readonly EnemyAction IndulgentWill = new(UmadConstants.ActionId.IndulgentWill)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        // amplitude UNVERIFIED: retail's byte read as signed.
        Effects = [Damage(MagicVulns), ApplyStatus(UmadConstants.StatusId.Confused, 6f, atImpact: true, amplitude: -92)],
        Timing = new() { ImpactDelay = 0.61f },
    };

    public static readonly EnemyAction IdyllicWill = new(UmadConstants.ActionId.IdyllicWill)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns), MagicVulnerabilityUp, ApplyStatus(UmadConstants.StatusId.Sleep, 6f, atImpact: true)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction ThrummingThunderReal1 = ThrummingThunder(UmadConstants.ActionId.ThrummingThunderIII_Real);
    public static readonly EnemyAction ThrummingThunderReal2 = ThrummingThunder(UmadConstants.ActionId.ThrummingThunderIII_FakeAnim);

    private static EnemyAction ThrummingThunder(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.92f },
    };

    public static readonly EnemyAction IndolentWill = StatueGaze(UmadConstants.ActionId.IndolentWill, lookAway: true);
    public static readonly EnemyAction AveMaria = StatueGaze(UmadConstants.ActionId.AveMaria, lookAway: false);

    private static EnemyAction StatueGaze(uint actionId, bool lookAway) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Gaze(lookAway)],
        Timing = new() { ImpactDelay = 0.71f },
    };

    public static readonly EnemyAction FlagrantFireSpread = new(UmadConstants.ActionId.FlagrantFireSpread)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns), MagicVulnerabilityUp],
        Timing = new() { ImpactDelay = 0.60f },
    };

    public static readonly EnemyAction FlagrantFireStack = new(UmadConstants.ActionId.FlagrantFireStack)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns, split: Stack(4)), MagicVulnerabilityUp],
        Timing = new() { ImpactDelay = 0.62f },
    };

    // -- P2 Forsaken --

    public static readonly EnemyAction Forsaken = new(UmadConstants.ActionId.Forsaken)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { ImpactDelay = 1.91f },
    };

    public static readonly EnemyAction LightOfJudgment = new(UmadConstants.ActionId.LightOfJudgment)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns.VulnerableTo(UmadConstants.StatusId.SpellsTrouble))],
        Timing = new() { ImpactDelay = 1.1f },
    };

    public static readonly EnemyAction TheRiverOfLight = new(UmadConstants.ActionId.TheRiverOfLight)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "a tower taken by fewer than two",
    };

    public static readonly EnemyAction ThePathOfLight = new(UmadConstants.ActionId.ThePathOfLight)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Harmless)],
        Timing = new() { ImpactDelay = 0.64f },
    };

    public static readonly EnemyAction Spelldriver = new(UmadConstants.ActionId.Spelldriver)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, split: Stack(3)), LongMagicVulnerabilityUp],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction Spellscatter = new(UmadConstants.ActionId.Spellscatter)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns), LongMagicVulnerabilityUp],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction Spellwave = new(UmadConstants.ActionId.Spellwave)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4, AdjustTargets = ExceptOriginator },
        Effects = [Damage(MagicVulns), LongMagicVulnerabilityUp],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction FuturesEndHit = EndHit(UmadConstants.ActionId.FutureSEnd_Resolve);
    public static readonly EnemyAction FuturesEndCloneHit = EndHit(UmadConstants.ActionId.FutureSEnd_CloneResolve);
    public static readonly EnemyAction PastsEndHit = EndHit(UmadConstants.ActionId.PastSEnd_Resolve);
    public static readonly EnemyAction PastsEndCloneHit = EndHit(UmadConstants.ActionId.PastSEnd_CloneResolve);

    private static EnemyAction EndHit(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 6f },
        Effects = [Damage(MagicVulns), LongMagicVulnerabilityUp],
        Timing = new() { ImpactDelay = 0.75f },
    };

    public static readonly EnemyAction AllThingsEndingFuture = AllThingsEnding(UmadConstants.ActionId.AllThingsEnding_Future, 0f);
    public static readonly EnemyAction AllThingsEndingPast = AllThingsEnding(UmadConstants.ActionId.AllThingsEnding_Past, MathF.PI);

    // Snapshots as the ability lands, not at bar end: from bar end there is no time left to reach
    // the tower that follows. UNVERIFIED in game.
    private static EnemyAction AllThingsEnding(uint actionId, float rotation) => new(actionId)
    {
        Cast = new() { AnimationLock = 3f, Rotation = rotation },
        Area = new() { Size = UmadConstants.Geometry.AllThingsEndHalfCone },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 1.10f, ResolveSnapshotOffset = CastSpec.ActionEffectOffset },
    };

    // -- P3 Black Hole --

    public static readonly EnemyAction ExdeathAutoAttack = new(UmadConstants.ActionId.AutoAttack2)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction SlapHappySlap = new(UmadConstants.ActionId.SlapHappy_Slap)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.18f },
    };

    public static readonly EnemyAction SlapHappyFinalSlap = new(UmadConstants.ActionId.SlapHappy_FinalSlap)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.48f },
    };

    // Half-angle estimated from the animation.
    private const float SlapConeHalfAngle = MathF.PI / 6;

    public static readonly EnemyAction ShockwaveCone = new(UmadConstants.ActionId.ShockwaveCone)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = SlapConeHalfAngle },
        Effects = [Damage(MagicVulns), LongMagicVulnerabilityUp],
        Timing = new() { ImpactDelay = 0.65f },
    };

    public static readonly EnemyAction ShockingImpact = new(UmadConstants.ActionId.ShockingImpact)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = SlapConeHalfAngle },
        Effects = [Damage(MagicVulns, split: Stack(8)), LongMagicVulnerabilityUp],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction DamningEdict = new(UmadConstants.ActionId.DamningEdict)
    {
        Cast = new() { AnimationLock = 3.1f, OmenDelay = 4f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 1.19f },
    };

    public static readonly EnemyAction LookUponMeAndDespair = new(UmadConstants.ActionId.LookUponMeAndDespair_Omen)
    {
        Cast = new() { AnimationLock = 1.1f, OmenDelay = 4f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.48f },
    };

    public static readonly EnemyAction ThunderIII = new(UmadConstants.ActionId.ThunderIII_Resolve)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(MagicVulns.VulnerableTo(UmadConstants.StatusId.LightningResistanceDownII, 1f), TankBuster.MinMit(0.60f)),
            // amplitude UNVERIFIED: retail's byte read as signed; resistance downs don't decode like vulns.
            ApplyStatus(UmadConstants.StatusId.LightningResistanceDownII, 3.96f, amplitude: -1),
        ],
        Timing = new() { ImpactDelay = 0.22f },
    };

    public static readonly EnemyAction ImplosionShockwave = new(UmadConstants.ActionId.Shockwave)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4 },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.49f },
    };

    public static readonly EnemyAction BlizzardIII = new(UmadConstants.ActionId.BlizzardIII)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.92f },
    };

    public static readonly EnemyAction KnockDown = new(UmadConstants.ActionId.KnockDown)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, split: Stack(4)), LongMagicVulnerabilityUp],
        Timing = new() { ImpactDelay = 0.48f },
    };

    public static readonly EnemyAction UnmitigatedImpact = new(UmadConstants.ActionId.UnmitigatedImpact)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.67f },
        DeathExplanation = "a tower nobody took",
    };

    public static readonly EnemyAction StompAMole = new(UmadConstants.ActionId.StompAMole)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            Damage(MagicVulns, split: Stack(2)),
            ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 3f, amplitude: 1000),
        ],
        Timing = new() { ImpactDelay = 0.48f },
    };

    public static readonly EnemyAction EarthquakeCleanse = new(UmadConstants.ActionId.Earthquake_Cleanse)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            On(ExceptCastTarget, Damage(VulnerableTo(UmadConstants.StatusId.EarthResistanceDownII))),
            // amplitude UNVERIFIED: retail's byte read as signed; resistance downs don't decode like vulns.
            On(ExceptCastTarget, ApplyStatus(UmadConstants.StatusId.EarthResistanceDownII, 1.96f, amplitude: -1)),
        ],
        Timing = new() { ImpactDelay = 0.64f },
    };

    public static readonly EnemyAction StrayEarth = new(UmadConstants.ActionId.StrayEarth)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "Primordial Crust ran out",
    };

    public static readonly EnemyAction WhiteHole = new(UmadConstants.ActionId.WhiteHole)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Harmless)],
        Timing = new() { ImpactDelay = 1.43f },
    };

    public static readonly EnemyAction Nothingness = new(UmadConstants.ActionId.Nothingness)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [new NothingnessEffect()],
        Timing = new() { ImpactDelay = 0.5f },
    };

    // -- P3 Limit Cut --

    public static readonly EnemyAction UmbraSmash = new(UmadConstants.ActionId.UmbraSmash)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [Damage(split: Falloff(20f))],
        Timing = new() { ImpactDelay = 2.00f },
    };

    public static readonly EnemyAction VacuumWave = new(UmadConstants.ActionId.VacuumWave)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects =
        [
            Push(VacuumWavePush, 40f, pushDelay: 1.06f),
            new ConsumeWindEffect(),
        ],
        Timing = new() { ImpactDelay = 1.06f },
    };

    private enum WindFacing { NoWind, Correct, Opposite, Sideways }

    // UNVERIFIED: Sideways. Players left with their wind after Vacuum Wave fly ~20y, as if windless,
    // and die to Stray Gusts when it runs out; facing sideways is the inferred cause, never observed.
    private static WindFacing ClassifyWindFacing(EnemyActionContext ctx, SimCharacter target)
    {
        var headwind = target.HasStatus(UmadConstants.StatusId.Headwind);
        if (!headwind && !target.HasStatus(UmadConstants.StatusId.Tailwind)) return WindFacing.NoWind;
        var facing = target.Placement();
        var from = ctx.Caster.Position;
        var toward = facing.IsLookingAt(from);
        var away = facing.IsLookingAwayFrom(from);
        if (headwind ? away : toward) return WindFacing.Correct;
        if (headwind ? toward : away) return WindFacing.Opposite;
        return WindFacing.Sideways;
    }

    private static float? VacuumWavePush(EnemyActionContext ctx, SimCharacter target) => ClassifyWindFacing(ctx, target) switch
    {
        WindFacing.Correct => 10f,
        WindFacing.Opposite => 40f,
        _ => 20f,
    };

    public static readonly EnemyAction StrayGusts = new(UmadConstants.ActionId.StrayGusts)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "wind ran out uncleansed",
    };

    // Shorter than the clone's 1.8s materialise leaves it frozen white and translucent.
    public static readonly EnemyAction UltimaBlaster = new(UmadConstants.ActionId.UltimaBlaster)
    {
        Cast = new() { AnimationLock = 1.8f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { ImpactDelay = 0.38f },
    };

    public static readonly EnemyAction UltimaBlasterCharge = new(UmadConstants.ActionId.UltimaBlasterCharge)
    {
        Cast = new() { AnimationLock = 1.8f },
        Effects = [Damage(MagicVulns, split: Falloff(35f)), ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 2.96f, amplitude: 1000)],
        Timing = new() { ImpactDelay = 0.36f },
    };

    public static readonly EnemyAction Cyclone = new(UmadConstants.ActionId.Cyclone)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(UmadConstants.StatusId.WindResistanceDownII, 0.80f), split: Stack(2, understacked: TankBuster.MinMit(0.80f))),
            // amplitude UNVERIFIED: retail's byte read as signed; resistance downs don't decode like vulns.
            ApplyStatus(UmadConstants.StatusId.WindResistanceDownII, 0.96f, amplitude: -1),
        ],
        Timing = new() { ImpactDelay = 0.63f },
    };

    // -- P4 Kefka Says --

    public static readonly EnemyAction GrandCross = new(UmadConstants.ActionId.GrandCross)
    {
        Cast = new() { AnimationLock = 3.0f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { ImpactDelay = 1.41f },
    };

    public static readonly EnemyAction InfernoRaidwide = new(UmadConstants.ActionId.Inferno_Visual)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { ImpactDelay = 2.10f },
    };

    public static readonly EnemyAction TsunamiRaidwide = new(UmadConstants.ActionId.Tsunami_Visual)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { ImpactDelay = 0.93f },
    };

    public static readonly EnemyAction UltimaUpsurge = new(UmadConstants.ActionId.UltimaUpsurge)
    {
        Cast = new() { AnimationLock = 2.7f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { ImpactDelay = 1.11f },
    };

    public static readonly EnemyAction BlizzardIIIBlowout = MysteryBlizzard(UmadConstants.ActionId.BlizzardIIIBlowout_Real);
    public static readonly EnemyAction BlizzardIIIBlowoutLie = MysteryBlizzard(UmadConstants.ActionId.BlizzardIIIBlowout_FakeAnim);

    private static EnemyAction MysteryBlizzard(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4 },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.93f },
    };

    public static readonly EnemyAction ThrummingThunderIII = MysteryThunder(UmadConstants.ActionId.ThrummingThunderIII_Real);
    public static readonly EnemyAction ThrummingThunderIIILie = MysteryThunder(UmadConstants.ActionId.ThrummingThunderIII_FakeAnim);

    private static EnemyAction MysteryThunder(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.93f },
    };

    public static readonly EnemyAction EdgeOfDeath = new(UmadConstants.ActionId.EdgeOfDeath)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.48f },
    };

    public static readonly EnemyAction WhiteAntilight = Antilight(UmadConstants.ActionId.WhiteAntilight, debuffsTrue: true, UmadConstants.StatusId.WhiteWound);
    public static readonly EnemyAction WhiteAntilightLie = Antilight(UmadConstants.ActionId.WhiteAntilight, debuffsTrue: false, UmadConstants.StatusId.WhiteWound);
    public static readonly EnemyAction BlackAntilight = Antilight(UmadConstants.ActionId.BlackAntilight, debuffsTrue: true, UmadConstants.StatusId.BlackWound);
    public static readonly EnemyAction BlackAntilightLie = Antilight(UmadConstants.ActionId.BlackAntilight, debuffsTrue: false, UmadConstants.StatusId.BlackWound);

    private static EnemyAction Antilight(uint actionId, bool debuffsTrue, ushort wound)
    {
        var lethalWound = debuffsTrue ? wound : OtherWound(wound);
        var cleansedBy = debuffsTrue ? UmadConstants.StatusId.BeyondDeath : UmadConstants.StatusId.AllaganField;
        return new(actionId)
        {
            Cast = new() { AnimationLock = 2.1f },
            Effects =
            [
                Damage(VulnerableTo(lethalWound).ProtectedBy(cleansedBy), Flat),
                On(HavingStatus(lethalWound), RemoveStatus(cleansedBy, inActionEffect: false)),
                RemoveStatus(OtherWound(wound), atImpact: true, inActionEffect: false),
                ApplyStatus(wound, 0f, atImpact: true),
            ],
            Timing = new() { ImpactDelay = 0.48f },
        };
    }

    private static ushort OtherWound(ushort wound)
        => wound == UmadConstants.StatusId.WhiteWound ? UmadConstants.StatusId.BlackWound : UmadConstants.StatusId.WhiteWound;

    public static readonly EnemyAction DeathBoltStack = DeathElement(UmadConstants.ActionId.DeathBolt_Lie, stack: true);
    public static readonly EnemyAction DeathBoltSpread = DeathElement(UmadConstants.ActionId.DeathBolt, stack: false);
    public static readonly EnemyAction DeathWaveStack = DeathElement(UmadConstants.ActionId.DeathWave, stack: true);
    public static readonly EnemyAction DeathWaveSpread = DeathElement(UmadConstants.ActionId.DeathWave_Lie, stack: false);

    private static EnemyAction DeathElement(uint actionId, bool stack) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            stack ? Damage(MagicVulns, split: Stack(3)) : Damage(MagicVulns),
            ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 1.96f, atImpact: true, amplitude: 1000),
        ],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction DeathShriekLookAway = DeathShriek(lookAway: true);
    public static readonly EnemyAction DeathShriekLookAt = DeathShriek(lookAway: false);

    private static EnemyAction DeathShriek(bool lookAway) => new(lookAway ? UmadConstants.ActionId.DeathShriek : UmadConstants.ActionId.DeathShriek_Lie)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Gaze(lookAway)],
        Timing = new() { ImpactDelay = 0.58f },
    };

    public static readonly EnemyAction StrayFlamesChariot = StrayBait(UmadConstants.ActionId.StrayFlames_Chariot);
    public static readonly EnemyAction StrayFlamesDonut = StrayBait(UmadConstants.ActionId.StrayFlames_Donut);
    public static readonly EnemyAction StraySprayDonut = StrayBait(UmadConstants.ActionId.StraySpray_Donut);
    public static readonly EnemyAction StraySprayChariot = StrayBait(UmadConstants.ActionId.StraySpray_Chariot);

    private static EnemyAction StrayBait(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, OmenDelay = 4f },
        Area = new() { Size = 6f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.93f },
    };

    public static readonly EnemyAction DeathBomb = new(UmadConstants.ActionId.DeathBomb)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.18f },
        DeathExplanation = "failed Acceleration Bomb",
    };

    public static readonly EnemyAction DeathSurge = new(UmadConstants.ActionId.DeathSurge)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Harmless)],
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction DeathSurgeWipe = DeathSurge with
    {
        Effects = [Damage(InstantDeath)],
        DeathExplanation = "Allagan Field holder died",
    };

    // -- P5 Celestriad --

    public static readonly EnemyAction CelestriadFireTower = CelestriadTower(
        UmadConstants.ActionId.CelestriadFireIII, UmadConstants.StatusId.FireResistanceDownII);

    public static readonly EnemyAction CelestriadIceTower = CelestriadTower(
        UmadConstants.ActionId.CelestriadBlizzardIII, UmadConstants.StatusId.IceResistanceDownII);

    public static readonly EnemyAction CelestriadLightningTower = CelestriadTower(
        UmadConstants.ActionId.CelestriadThunderIII, UmadConstants.StatusId.LightningResistanceDownII);

    public static readonly EnemyAction StardustFireIII = Stardust(UmadConstants.ActionId.StardustFireIII);
    public static readonly EnemyAction StardustBlizzardIII = Stardust(UmadConstants.ActionId.StardustBlizzardIII);
    public static readonly EnemyAction StardustThunderIII = Stardust(UmadConstants.ActionId.StardustThunderIII);

    private static EnemyAction CelestriadTower(uint actionId, ushort resistanceDown) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            Damage(VulnerableTo(resistanceDown), split: Stack(2)),
            ApplyStatus(resistanceDown, 20f, atImpact: true),
        ],
        Timing = new() { ImpactDelay = 0.64f },
    };

    private static EnemyAction Stardust(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            Damage(),
            ApplyStatus(UmadConstants.StatusId.DamageDown, 180f, amplitude: -90),
        ],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction CatastrophicChoiceAero = new(UmadConstants.ActionId.CatastrophicChoiceAero_Resolve)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = 10f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.18f },
    };

    public static readonly EnemyAction CatastrophicChoiceEarth = new(UmadConstants.ActionId.CatastrophicChoiceEarth_Resolve)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.18f },
    };

    // -- P5 Exaflares --

    public static readonly EnemyAction ExaflareHit = new(UmadConstants.ActionId.ExaflareHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction ExaflareSpread = new(UmadConstants.ActionId.ExaflareSpread)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns), LongMagicVulnerabilityUp],
        Timing = new() { ImpactDelay = 0.62f },
    };

    // -- P5 Flood --

    public static readonly EnemyAction FloodWave = new(UmadConstants.ActionId.FloodAOE)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction ChaoticFlood = new(UmadConstants.ActionId.ChaoticFlood)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns, split: Stack(8))],
        Timing = new() { ImpactDelay = 0.64f },
    };

    private sealed class ConsumeWindEffect : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            foreach (var target in hits)
            {
                if (ctx.IsKilled(target) || !target.IsAlive()) continue;
                if (ClassifyWindFacing(ctx, target) is not (WindFacing.Correct or WindFacing.Opposite)) continue;
                ctx.RemoveStatusAtImpact(target, UmadConstants.StatusId.Headwind);
                ctx.RemoveStatusAtImpact(target, UmadConstants.StatusId.Tailwind);
            }
        }
    }

    private sealed class NothingnessEffect : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            foreach (var target in hits)
            {
                if (ctx.IsKilled(target) || !target.IsAlive()) continue;
                var dies = target.HasStatus(UmadConstants.StatusId.MeanestExistence) && !target.HasStatus(UmadConstants.StatusId.PrimordialCrust);
                var severity = dies ? InstantDeath : Normal;
                ctx.ShowDamage(target, severity.FlyTextAmount(kills: dies), DamageType.Of(ctx.Action.ActionId, severity));
                if (dies)
                {
                    ctx.Kill(target, "hit with Meanest Existence and no Primordial Crust");
                    continue;
                }
                if (target.HasStatus(UmadConstants.StatusId.MeanestExistence))
                {
                    ctx.RemoveStatusAtImpact(target, UmadConstants.StatusId.PrimordialCrust);
                    ctx.RemoveStatusAtImpact(target, UmadConstants.StatusId.FirstInLine);
                    ctx.RemoveStatusAtImpact(target, UmadConstants.StatusId.SecondInLine);
                    ctx.RemoveStatusAtImpact(target, UmadConstants.StatusId.ThirdInLine);
                }
                else if (target.HasStatus(UmadConstants.StatusId.Unbecoming))
                {
                    target.RemoveStatus(UmadConstants.StatusId.Unbecoming);
                    target.AddStatus(UmadConstants.StatusId.MeanestExistence);
                }
                else
                {
                    ctx.AddStatus(target, UmadConstants.StatusId.Unbecoming);
                }
            }
        }
    }
}
