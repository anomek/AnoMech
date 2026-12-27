using System;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Scenarios.Fru;

public static class FruActions
{
    private static readonly VulnSpec VulnToMagic = VulnerableTo(StatusId.MagicVulnerabilityUp);
    private static readonly VulnSpec VulnToMagicFire = VulnToMagic.VulnerableTo(StatusId.FireResistanceDownII);
    private static readonly VulnSpec VulnToMagicTankBuster = VulnerableTo(StatusId.MagicVulnerabilityUp, requiredMitigation: 0.4f);

    public static readonly EnemyAction Lightsteep = new(ActionId.Lightsteep)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.67f },
        DeathExplanation = "a fifth Lightsteeped stack exploded",
    };

    private static readonly IEnemyActionEffect AddLightsteeped = ApplyStatus(StatusId.Lightsteeped, 36f, atImpact: true);

    private static IEnemyActionEffect ApplyPhysicalVuln(float duration, bool atImpact = false)
        => ApplyStatus(StatusId.PhysicalVulnerabilityUp, duration, atImpact, amplitude: 3000);

    // amplitude UNVERIFIED: assumed the same as the physical one, which retail sends with the same byte.
    private static IEnemyActionEffect ApplyMagicVuln(float duration, bool atImpact = false, bool inActionEffect = true)
        => ApplyStatus(StatusId.MagicVulnerabilityUp, duration, atImpact, amplitude: 3000, inActionEffect: inActionEffect);

    // amplitude UNVERIFIED: retail's byte; resistance downs don't decode like vulns.
    private static IEnemyActionEffect ApplyFireResistanceDown(float duration, bool atImpact = false)
        => ApplyStatus(StatusId.FireResistanceDownII, duration, atImpact, amplitude: 72);

    // -- P2 Diamond Dust --

    public static readonly EnemyAction DiamondDust = new(ActionId.DiamondDust)
    {
        Cast = new() { AnimationLock = 2.6f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.18f },
    };

    public static readonly EnemyAction AxeKick = new(ActionId.AxeKick)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.09f },
    };

    public static readonly EnemyAction ScytheKick = new(ActionId.ScytheKick)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = 4f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.09f },
    };

    public static readonly EnemyAction HouseOfLightDiamondDust = new(ActionId.HouseOfLightDiamondDust)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = MathF.PI / 12f },
        Effects = [Damage(VulnToMagic), ApplyMagicVuln(1.96f)],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction FrigidStone = new(ActionId.FrigidStone)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(VulnToMagic), ApplyMagicVuln(1.96f)],
        Timing = new() { ImpactDelay = 0.26f },
    };

    public static readonly EnemyAction IcicleImpact = new(ActionId.IcicleImpact)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.93f },
    };

    public static readonly EnemyAction FrigidNeedleCircle = new(ActionId.FrigidNeedleCircle)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.93f },
    };

    public static readonly EnemyAction FrigidNeedleCross = new(ActionId.FrigidNeedleCross)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.93f },
    };

    public static readonly EnemyAction HeavenlyStrike = new(ActionId.HeavenlyStrike)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(), Knockback(KnockbackId.HeavenlyStrike, knockbackDelay: 0.78f)],
        Timing = new() { ImpactDelay = 0.9f },
    };

    public static readonly EnemyAction SinboundHoly = new(ActionId.SinboundHoly)
    {
        Cast = new() { AnimationLock = 1.6f, FaceTarget = false },
        Effects = [Damage(VulnToMagic, split: Stack(4)), ApplyMagicVuln(0.96f)],
        Timing = new() { ImpactDelay = 0.64f },
    };

    public static readonly EnemyAction ShiningArmor = new(ActionId.ShiningArmor)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Gaze(lookAway: true)],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "looked at the gaze",
    };

    // The range-30 halves hit everything but the 90° behind the Mirror; the range-40 halves hit
    // only that 90°.
    private static EnemyAction TwinFront(uint actionId, float animationLock, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Area = new() { Size = 3f * MathF.PI / 4f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = impactDelay },
    };

    private static EnemyAction TwinBack(uint actionId, float animationLock, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Area = new() { Size = MathF.PI / 4f, Rotation = MathF.PI },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = impactDelay },
    };

    public static readonly EnemyAction TwinStillnessFirst = TwinFront(ActionId.TwinStillnessFirst, 2.1f, 1.1f);
    public static readonly EnemyAction TwinStillnessSecond = TwinBack(ActionId.TwinStillnessSecond, 3.1f, 0.9f);
    public static readonly EnemyAction TwinSilenceFirst = TwinBack(ActionId.TwinSilenceFirst, 2.1f, 1.1f);
    public static readonly EnemyAction TwinSilenceSecond = TwinFront(ActionId.TwinSilenceSecond, 3.1f, 0.81f);

    // -- P2 Light Rampant --

    public static readonly EnemyAction LightRampant = new(ActionId.LightRampant)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.19f },
    };

    public static readonly EnemyAction BrightHunger = new(ActionId.BrightHunger)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), AddLightsteeped],
        Timing = new() { ImpactDelay = 0.65f },
    };

    public static readonly EnemyAction BrightHungerCenter = BrightHunger with
    {
        Effects = [Damage(split: Stack(4)), AddLightsteeped],
    };

    public static readonly EnemyAction LuminousHammer = new(ActionId.LuminousHammer)
    {
        Cast = new() { AnimationLock = 1.6f, FaceTarget = false },
        Effects = [Damage(VulnToMagic), ApplyMagicVuln(0.96f)],
        Timing = new() { ImpactDelay = 0.64f },
    };

    public static readonly EnemyAction PowerfulLight = new(ActionId.PowerfulLight)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [Damage(split: Stack(4)), AddLightsteeped],
        Timing = new() { ImpactDelay = 0.65f },
    };

    public static readonly EnemyAction Burst = new(ActionId.Burst)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.79f },
    };

    // Retail hits hard and leaves Damage Down rather than killing outright.
    public static readonly EnemyAction RefulgentFate = new(ActionId.RefulgentFate)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.66f },
        DeathExplanation = "an Everlasting Light chain broke",
    };

    public static readonly EnemyAction InescapableIllumination = new(ActionId.InescapableIllumination)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "a tower went unsoaked",
    };

    public static readonly EnemyAction BanishPairs = new(ActionId.BanishPairs)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [Damage(VulnToMagic, split: Stack(2)), ApplyMagicVuln(1.96f)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction BanishSpread = new(ActionId.BanishSpread)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [Damage(VulnToMagic), ApplyMagicVuln(1.96f)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction HouseOfLight = new(ActionId.HouseOfLight)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(VulnToMagic), ApplyMagicVuln(1.96f), AddLightsteeped],
        Timing = new() { ImpactDelay = 0.64f },
    };

    // -- P3 --

    public static readonly EnemyAction UltimateRelativity = new(ActionId.UltimateRelativity)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.2f },
    };

    public static readonly EnemyAction DarkFire = new(ActionId.DarkFire)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnToMagicFire),
            ApplyMagicVuln(0.95f),
            ApplyFireResistanceDown(11.95f, atImpact: true),
        ],
        Timing = new() { ImpactDelay = 0.64f },
    };

    public static readonly EnemyAction DarkBlizzard = new(ActionId.DarkBlizzard)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new() { Size = 3f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction UnholyDarkness = new(ActionId.UnholyDarkness)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(VulnToMagic, split: Stack(5)), ApplyMagicVuln(0.95f)],
        Timing = new() { ImpactDelay = 0.76f },
    };

    public static readonly EnemyAction SpellInWaitingRefrain = new(ActionId.SpellInWaitingRefrain)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.14f },
        Effects = [ApplyStatus(StatusId.SpellInWaitingRefrain, 0f)],
    };

    public static readonly EnemyAction DarkWaterCast = new(ActionId.DarkWaterCast)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.15f },
        Effects = [RemoveStatus(StatusId.SpellInWaitingRefrain)],
    };

    public static readonly EnemyAction DarkWater = new(ActionId.DarkWater)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(VulnToMagic, split: Stack(4)), ApplyMagicVuln(0.96f)],
        Timing = new() { ImpactDelay = 0.51f },
    };

    public static readonly EnemyAction DarkEruption = new(ActionId.DarkEruption)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(VulnToMagic), ApplyMagicVuln(0.96f)],
        Timing = new() { ImpactDelay = 0.65f },
    };

    // Comes out of its holder, who isn't caught by it.
    public static readonly EnemyAction Shadoweye = new(ActionId.Shadoweye)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { AdjustTargets = ExceptOriginator },
        Effects = [Gaze(lookAway: true)],
        DeathExplanation = "looked at the gaze",
    };

    public static readonly EnemyAction Quicken = new(ActionId.Quicken) { Cast = new() { AnimationLock = 1.1f, FaceTarget = false } };
    public static readonly EnemyAction Slow = new(ActionId.Slow) { Cast = new() { AnimationLock = 1.1f, FaceTarget = false } };

    public static readonly EnemyAction SinboundMeltdownFirst = new(ActionId.SinboundMeltdownFirst)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(VulnToMagicFire), ApplyFireResistanceDown(11.96f)],
        Timing = new() { ImpactDelay = 0.64f },
    };

    public static readonly EnemyAction SinboundMeltdownRest = new(ActionId.SinboundMeltdownRest)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction ShellCrusher = new(ActionId.ShellCrusher)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(split: Stack(8))],
        Timing = new() { ImpactDelay = 0.86f },
    };

    public static readonly EnemyAction Apocalypse = new(ActionId.Apocalypse)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction SpiritTaker = new(ActionId.SpiritTaker)
    {
        Cast = new() { AnimationLock = 2.8f },
        Effects = [Damage(), On(ExceptCastTarget, Knockback(KnockbackId.SpiritTaker))],
        Timing = new() { ImpactDelay = 0.88f },
    };

    public static readonly EnemyAction DarkestDance = new(ActionId.DarkestDance)
    {
        Cast = new() { AnimationLock = 2.8f },
        Effects = [Damage(TankBuster), ApplyPhysicalVuln(3.78f, atImpact: true)],
        Timing = new() { ImpactDelay = 1.15f },
    };

    public static readonly EnemyAction DarkestDanceKnockback = new(ActionId.DarkestDanceKnockback)
    {
        Cast = new() { AnimationLock = 3.3f },
        Effects = [Damage(), Knockback(KnockbackId.DarkestDance)],
        Timing = new() { ImpactDelay = 0.82f },
    };

    public static readonly EnemyAction ShockwavePulsar = new(ActionId.ShockwavePulsar)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.09f },
    };

    // -- P4 --

    private static readonly IEnemyActionEffect DamageFragment = OnNpcs(BNpcBaseId.FragmentOfFate, Damage());

    public static readonly EnemyAction AkhRhai = new(ActionId.AkhRhai)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.18f },
    };

    public static readonly EnemyAction DarklitDragonsong = new(ActionId.DarklitDragonsong)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(), DamageFragment],
        Timing = new() { ImpactDelay = 1.21f },
    };

    public static readonly EnemyAction PathOfLight = new(ActionId.PathOfLight)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), ApplyMagicVuln(1.96f), ApplyStatus(StatusId.Lightsteeped, 12f, atImpact: true)],
        Timing = new() { ImpactDelay = 0.67f },
    };

    public static readonly EnemyAction BrightHungerDarklit = BrightHunger with
    {
        Effects = [Damage(split: Stack(2)), AddLightsteeped],
    };

    private static EnemyAction HallowedWings(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Lethal), DamageFragment],
        Timing = new() { ImpactDelay = 1.77f },
    };

    public static readonly EnemyAction HallowedWingsLeft = HallowedWings(ActionId.HallowedWingsLeft);
    public static readonly EnemyAction HallowedWingsRight = HallowedWings(ActionId.HallowedWingsRight);

    public static readonly EnemyAction SomberDanceFar = new(ActionId.SomberDanceFar)
    {
        Cast = new() { AnimationLock = 3.3f },
        Effects = [Damage(TankBuster), ApplyPhysicalVuln(3.96f, atImpact: true)],
        Timing = new() { ImpactDelay = 1.16f },
    };

    public static readonly EnemyAction SomberDanceNear = new(ActionId.SomberDanceNear)
    {
        Cast = new() { AnimationLock = 2.8f },
        Effects = [Damage(VulnerableTo(StatusId.PhysicalVulnerabilityUp, requiredMitigation: 1f), TankBuster)],
        Timing = new() { ImpactDelay = 1.30f },
    };

    public static readonly EnemyAction AkhMornUsurperHit = new(ActionId.AkhMornUsurperHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [
            Damage(VulnerableTo(StatusId.DarknessDesign), split: Stack(4, understacked: TankBuster)),
            ApplyStatus(StatusId.LightsDesign, 3.96f, atImpact: true)
        ],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction AkhMornOracleHit = new(ActionId.AkhMornOracleHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [
            Damage(VulnerableTo(StatusId.LightsDesign), split: Stack(4, understacked: TankBuster)),
            ApplyStatus(StatusId.DarknessDesign, 3.96f, atImpact: true)
        ],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction CrystallizeTimeUsurper = new(ActionId.CrystallizeTimeUsurper)
    {
        Cast = new() { AnimationLock = 3.1f },
    };

    public static readonly EnemyAction CrystallizeTimeOracle = new(ActionId.CrystallizeTimeOracle)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [Damage(), DamageFragment],
        Timing = new() { ImpactDelay = 1.15f },
    };

    public static readonly EnemyAction EdgeOfOblivion = new(ActionId.EdgeOfOblivion)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.94f },
    };

    // The Fragment keeps retail's battalion 0, and a friendly caster's ActionEffect plays no
    // animation; a hostile helper on its spot casts this beside the Fragment's own cast to show it.
    public static readonly EnemyAction EdgeOfOblivionAnimation = EdgeOfOblivion with { Area = new() { AdjustTargets = Nobody }, Effects = [] };

    public static readonly EnemyAction Maelstrom = new(ActionId.Maelstrom)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal), DamageFragment],
        Timing = new() { ImpactDelay = 0.93f },
    };

    // Only a Wyrmclaw holder survives the blast, and it takes the Wyrmclaw off.
    public static readonly EnemyAction LongingOfTheLost = new(ActionId.LongingOfTheLost)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(ProtectedBy(StatusId.Wyrmclaw), Lethal), RemoveStatus(StatusId.Wyrmclaw, atImpact: true)],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction JoylessDragonsong = new(ActionId.JoylessDragonsong)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "a dragon head kept a catch",
    };

    // Hits its holder too; only the others are pushed, away from the holder.
    public static readonly EnemyAction DarkAero = new(ActionId.DarkAero)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(), ApplyMagicVuln(0.95f), On(ExceptCastTarget, Knockback(KnockbackId.DarkAero, 0.81f))],
        Timing = new() { ImpactDelay = 0.61f },
    };

    public static readonly EnemyAction TidalLightFirst = new(ActionId.TidalLightFirst)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal), DamageFragment],
        Timing = new() { ImpactDelay = 0.93f },
    };

    public static readonly EnemyAction TidalLightRest = new(ActionId.TidalLightRest)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal), DamageFragment],
        Timing = new() { ImpactDelay = 0.93f },
    };

    public static readonly EnemyAction Quietus = new(ActionId.Quietus)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), DamageFragment],
        Timing = new() { ImpactDelay = 0.62f },
    };

    // The sheet's bar is too short to take the ActionEffect offset off; retail shows it whole.
    public static readonly EnemyAction HallowedWingsSwap = new(ActionId.HallowedWingsSwap)
    {
        Cast = new() { AnimationLock = 1.4f, CastSecondsOverride = 0.2f },
    };

    // Hits and pushes everyone in its 40y x 50y rectangle, in order of distance along the Usurper's
    // facing, for less the further down the line (base ~160k, 70k, 55k, 55k, 40k, 15k, 10k, 10k);
    // the front four gain Magic Vuln Up, which quadruples a hit. So the first is a tank buster, and
    // the second too when it carries the first wing's vuln; a vulnerable tank there needs its 40%
    // personal. Further down, party mitigation covers a vulnerable hit.
    public static readonly EnemyAction HallowedWingsKnockback = new(ActionId.HallowedWingsKnockback)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            On(ByRank(1), Damage(VulnToMagicTankBuster, TankBuster)),
            On(ByRank(2),
                On(HavingStatus(StatusId.MagicVulnerabilityUp), Damage(VulnToMagicTankBuster, TankBuster)),
                On(NotHavingStatus(StatusId.MagicVulnerabilityUp), Damage())),
            On(BehindFront(2), Damage()),
            On(Front(4), ApplyMagicVuln(6f, atImpact: true, inActionEffect: false)),
            Knockback(KnockbackId.HallowedWings, 1.36f, ignoresKbi: false),
            DamageFragment,
        ],
        Timing = new() { ImpactDelay = 1.8f },
    };

    // -- P5 --

    // Pandora's own swing (PandoraAttack) hits no one; a helper lands this on each tank.
    public static readonly EnemyAction PandoraAutoAttack = new(ActionId.PandoraAutoAttack)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.64f },
    };

    public static readonly EnemyAction FulgentBlade = new(ActionId.FulgentBlade)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.12f },
    };

    public static readonly EnemyAction PathOfLightFirst = new(ActionId.PathOfLightFirst)
    {
        Cast = new() { OmenDelay = 5f, AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
    };

    public static readonly EnemyAction PathOfDarknessFirst = PathOfLightFirst with { ActionId = ActionId.PathOfDarknessFirst };

    public static readonly EnemyAction PathOfLightRest = new(ActionId.PathOfLightRest)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction PathOfDarknessRest = PathOfLightRest with
    {
        ActionId = ActionId.PathOfDarknessRest,
        Timing = new() { ImpactDelay = 0.62f },
    };

    // Both stacks land on one tick: whoever stands in both dies to the second.
    public static readonly EnemyAction AkhMornPandoraLeft = new(ActionId.AkhMornPandoraLeft)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [Damage(VulnToMagic, split: Stack(4)), ApplyMagicVuln(0.95f)],
        Timing = new() { ImpactDelay = 0.34f },
    };

    public static readonly EnemyAction AkhMornPandoraRight = AkhMornPandoraLeft with
    {
        ActionId = ActionId.AkhMornPandoraRight,
        Timing = new() { ImpactDelay = 0.36f },
    };

    // 120° either side of a line 60° off the boss's facing; the boss keeps facing the tank, as
    // the cleave resource carries the turn itself.
    public static readonly EnemyAction WingsCleaveLight = new(ActionId.WingsCleaveLight)
    {
        Cast = new() { AnimationLock = 3.6f, Rotation = MathF.PI / 3f },
        Area = new() { Size = 2f * MathF.PI / 3f },
        Effects = [Damage(VulnerableTo(StatusId.PhysicalVulnerabilityUp), TankBuster), ApplyPhysicalVuln(3.96f, atImpact: true)],
        Timing = new() { ImpactDelay = 0.82f },
    };

    public static readonly EnemyAction WingsCleaveDark = WingsCleaveLight with
    {
        ActionId = ActionId.WingsCleaveDark,
        Cast = new() { AnimationLock = 3.6f, Rotation = -MathF.PI / 3f },
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction WingsBusterLight = new(ActionId.WingsBusterLight)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(VulnToMagic, TankBuster), ApplyMagicVuln(3.96f, atImpact: true)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction WingsBusterDark = WingsBusterLight with
    {
        ActionId = ActionId.WingsBusterDark,
        Timing = new() { ImpactDelay = 0.46f },
    };

    public static readonly EnemyAction ParadiseTowerExplosion = new(ActionId.ParadiseTowerExplosion)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(VulnToMagic), ApplyMagicVuln(6.96f, atImpact: true)],
        Timing = new() { ImpactDelay = 0.64f },
    };

    public static readonly EnemyAction ParadiseTowerFailure = new(ActionId.ParadiseTowerFailure)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        DeathExplanation = "tower soaked by fewer than two",
        Timing = new() { ImpactDelay = 0.67f },
    };

    // A line stack; only its front bait takes the resistance down. A second hit of the same colour
    // kills, and so does both lines of one round.
    private static EnemyAction CruelPath(uint actionId, ushort resistanceDown) => new(actionId)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Damage(VulnToMagic.VulnerableTo(resistanceDown), split: Stack(4)),
            ApplyMagicVuln(0.96f),
            On(Front(1), ApplyStatus(resistanceDown, 15.95f, atImpact: true)),
        ],
        Timing = new() { ImpactDelay = 0.95f },
    };

    public static readonly EnemyAction CruelPathOfLight = CruelPath(ActionId.CruelPathOfLight, StatusId.LightResistanceDown);
    public static readonly EnemyAction CruelPathOfDarkness = CruelPath(ActionId.CruelPathOfDarkness, StatusId.DarkResistanceDown);

    public static readonly EnemyAction CruelPathOfLightEcho = new(ActionId.CruelPathOfLightEcho)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.54f },
    };

    public static readonly EnemyAction CruelPathOfDarknessEcho = CruelPathOfLightEcho with { ActionId = ActionId.CruelPathOfDarknessEcho };
}
