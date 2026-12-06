using System;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

public static class DsrActions
{
    // A jump or a tower on someone still burning from the last one kills them.
    private static readonly VulnSpec Burning =
        VulnerableTo(StatusId.FireResistanceDownII).VulnerableTo(StatusId.PhysicalVulnerabilityUp);

    public static readonly EnemyAction AutoAttack = new(ActionId.NidhoggAutoAttack)
    {
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction FinalChorus = new(ActionId.FinalChorusRaidwide)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.18f },
    };

    // The clone lands where the jumper stood, facing their way: the arrow towers follow that facing.
    // Anyone clipped besides the jumper is thrown into the wall.
    private static EnemyAction Jump(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(Burning),
            // amplitudes UNVERIFIED: the vuln assumed 3000 like FRU's same byte; the resistance down is retail's byte.
            ApplyStatus(StatusId.FireResistanceDownII, 12f, amplitude: 84),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 3f, amplitude: 3000),
            On(ExceptCastTarget, Knockback(KnockbackId.DiveFromGraceJump)),
        ],
        Timing = new() { ImpactDelay = 0.58f },
        DeathExplanation = "hit by a jump while still burning from a jump or tower",
    };

    public static readonly EnemyAction DarkHighJump = Jump(ActionId.DarkHighJump);
    public static readonly EnemyAction DarkSpineshatterDive = Jump(ActionId.DarkSpineshatterDive);
    public static readonly EnemyAction DarkElusiveJump = Jump(ActionId.DarkElusiveJump);

    private static readonly IEnemyActionEffect[] TowerEffects =
    [
        Damage(Burning),
        // amplitudes UNVERIFIED, as for Jump.
        ApplyStatus(StatusId.PhysicalVulnerabilityUp, 7f, amplitude: 3000),
        ApplyStatus(StatusId.FireResistanceDownII, 12f, amplitude: 84),
    ];

    public static readonly EnemyAction DarkdragonDive = new(ActionId.DarkdragonDive)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects = TowerEffects,
        Timing = new() { ImpactDelay = 0.79f },
        DeathExplanation = "soaked a tower while still burning from a jump or tower",
    };

    public static readonly EnemyAction[] DarkdragonDiveForSoakers =
    [
        .. Array.ConvertAll(ActionId.DarkdragonDiveForSoakers, id => new EnemyAction(id)
        {
            Cast = new() { AnimationLock = 1.6f },
            Effects = TowerEffects,
            Timing = new() { ImpactDelay = 0.79f },
            DeathExplanation = "soaked a tower while still burning from a jump or tower",
        }),
    ];

    public static readonly EnemyAction DarkdragonDiveFail = new(ActionId.DarkdragonDiveFail)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "a tower went unsoaked",
    };

    public static readonly EnemyAction EyeOfTheTyrant = new(ActionId.EyeOfTheTyrant)
    {
        Cast = new() { AnimationLock = 3.4f, FaceTarget = false },
        Effects = [Damage(split: Stack(5))],
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction GnashingWheel = new(ActionId.GnashingWheel)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.88f },
        DeathExplanation = "inside Gnashing Wheel; get out",
    };

    public static readonly EnemyAction LashingWheel = new(ActionId.LashingWheel)
    {
        Cast = new() { AnimationLock = 3.1f },
        Area = new() { Size = 8f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.88f },
        DeathExplanation = "outside Lashing Wheel; get in",
    };

    public static readonly EnemyAction Geirskogul = new(ActionId.Geirskogul)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.19f },
        Cast = new() { OmenDelay = 3.5f, AnimationLock = 2.1f },
        DeathExplanation = "in a Geirskogul line; each is aimed at whoever is closest to its clone when it starts",
    };

    public static readonly EnemyAction DrachenlanceCleave = new(ActionId.DrachenlanceCleave)
    {
        Cast = new() { OmenDelay = 2.5f, AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.52f },
        DeathExplanation = "in front of Nidhogg for Drachenlance",
    };

    // Only the four the server picked at random.
    public static readonly EnemyAction Deathstorm = new(ActionId.Deathstorm)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new()
        {
            CastTypeOverride = CastType.Circle,
            AdjustTargets = Designated(Designations.Doomed),
        },
        Effects = [ApplyStatus(StatusId.Doom, 25.9f, atImpact: true)],
        Timing = new() { ImpactDelay = 0.75f },
    };

    // A ring hit is Damage Down and a stun. UNVERIFIED: the first circle's delay; only a later ring
    // was ever seen to hit.
    public static readonly EnemyAction HeavyImpactHit = new(ActionId.HeavyImpactHit)
    {
        Cast = new() { AnimationLock = 1.9f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.7f },
        DeathExplanation = "caught by a Heavy Impact ring; follow behind the wave",
    };

    public static readonly EnemyAction[] HeavyImpactRings =
    [
        .. ActionId.HeavyImpactRings.Select((id, i) => new EnemyAction(id)
        {
            Cast = new() { AnimationLock = 1.9f },
            Area = new() { Size = 6f * (i + 1) },
            Effects = [Damage(Lethal)],
            Timing = new() { ImpactDelay = 0.4f },
            DeathExplanation = "caught by a Heavy Impact ring; follow behind the wave",
        }),
    ];

    public static readonly EnemyAction SpearOfTheFury = new(ActionId.SpearOfTheFury)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
        DeathExplanation = "in Ser Zephirin's Spear of the Fury line",
    };

    public static readonly EnemyAction TwistingDive = new(ActionId.TwistingDive)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.97f },
        DeathExplanation = "in Vedrfolnir's Twisting Dive line",
    };

    // Cast at whoever walks into a twister: they die, and everyone else near it is thrown to the wall.
    // UNVERIFIED: the animation lock, taken from UCOB's Twister.
    public static readonly EnemyAction Twister = new(ActionId.Twister)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [On(OnlyCastTarget, Instakill()), On(ExceptCastTarget, Damage(), Knockback(KnockbackId.Twister))],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "walked into a twister",
    };

    public static readonly EnemyAction Cauterize = new(ActionId.Cauterize)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
        DeathExplanation = "in Darkscale's Cauterize line",
    };

    public static readonly EnemyAction LightningStormHit = new(ActionId.LightningStormHit)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(StatusId.LightningResistanceDownII)),
            // amplitude UNVERIFIED: retail's byte; resistance downs don't decode like vulns.
            ApplyStatus(StatusId.LightningResistanceDownII, 3f, amplitude: 24),
        ],
        Timing = new() { ImpactDelay = 0.21f },
        DeathExplanation = "Lightning Storm spreads overlapped",
    };

    // Resolves so the puddle can follow. UNVERIFIED: what the drop does to anyone under it; no pull
    // shows it hitting.
    public static readonly EnemyAction WingsOfSalvationHit = new(ActionId.WingsOfSalvationHit)
    {
        Cast = new() { AnimationLock = 1.1f },
    };

    // Looking at either is Damage Down.
    private static EnemyAction DragonsGaze(uint actionId, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Gaze(lookAway: true)],
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = "looked at the gaze",
    };

    public static readonly EnemyAction DragonsGazeHit = DragonsGaze(ActionId.DragonsGazeHit, 0.45f);
    public static readonly EnemyAction DragonsGlory = DragonsGaze(ActionId.DragonsGlory, 1.29f);

    public static readonly EnemyAction FaithUnmoving = new(ActionId.FaithUnmoving)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), Knockback(KnockbackId.FaithUnmoving, knockbackDelay: 0.54f)],
        Timing = new() { ImpactDelay = 0.92f },
    };

    public static readonly EnemyAction HeavensflameHit = new(ActionId.HeavensflameHit)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(StatusId.FireResistanceDownII)),
            // amplitude UNVERIFIED: retail's byte; resistance downs don't decode like vulns.
            ApplyStatus(StatusId.FireResistanceDownII, 3f, amplitude: 24),
        ],
        Timing = new() { ImpactDelay = 0.66f },
        DeathExplanation = "Heavensflame spreads overlapped",
    };

    // One raidwide on whoever still holds Burning Chains about three seconds after they went out:
    public static readonly EnemyAction HolyChain = new(ActionId.HolyChain)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new()
        {
            CastTypeOverride = CastType.Circle,
            AdjustTargets = HavingStatus(StatusId.BurningChains),
        },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "Burning Chains held; the knockback has to carry you 36y from your partner",
    };

    // Both go off together: one tank holding both tethers takes the second on the first's vuln.
    public static readonly EnemyAction SoulTether = new(ActionId.SoulTether)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(VulnerableTo(StatusId.SoulTetherVuln), TankBuster), ApplyStatus(StatusId.SoulTetherVuln, 1f)],
        Timing = new() { ImpactDelay = 1.16f },
        DeathExplanation = "Soul Tether is a tank buster on whoever holds the tether; one tank can't take both",
    };

    // Retail only splits the damage, and six have lived through it; held to all eight here.
    public static readonly EnemyAction AkhMorn = new(ActionId.AkhMorn)
    {
        Cast = new() { AnimationLock = 1.6f, FaceTarget = false },
        Effects = [Damage(split: Stack(8))],
        Timing = new() { ImpactDelay = 1.17f },
        DeathExplanation = "Akh Morn is a party stack",
    };

    public static readonly EnemyAction AkhMornFollowUp = AkhMorn with
    {
        ActionId = ActionId.AkhMornFollowUp,
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.89f },
    };

    // A hit is Damage Down.
    public static readonly EnemyAction FlameBlast = new(ActionId.FlameBlast)
    {
        Cast = new() { OmenDelay = 3.0f, AnimationLock = 2.1f },
        Effects = [Damage(Lethal), DefeatCaster()],
        Timing = new() { ImpactDelay = 0.48f },
        DeathExplanation = "in a Scarlet Price's Flame Blast cross",
    };

    // UNVERIFIED: lethal; nobody was ever caught by this one.
    public static readonly EnemyAction HraesvelgrCauterize = new(ActionId.HraesvelgrCauterize)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
        DeathExplanation = "in Hraesvelgr's Cauterize; its lane runs from where he lands",
    };

    public static readonly EnemyAction HotTailHit = new(ActionId.HotTailHit)
    {
        Cast = new() { OmenDelay = 5.5f, AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.84f },
        DeathExplanation = "in Hot Tail; it takes the middle band",
    };

    // UNVERIFIED: the omen delay, taken from Hot Tail.
    public static readonly EnemyAction HotWingHit = new(ActionId.HotWingHit)
    {
        Cast = new() { OmenDelay = 5.5f, AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.84f },
        DeathExplanation = "in Hot Wing; only the middle band is safe",
    };

    // Goes off on its holder, who takes nothing; anyone else in it dies.
    public static readonly EnemyAction SpreadingFlames = new(ActionId.SpreadingFlames)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new() { AdjustTargets = ExceptOriginator },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.65f },
        DeathExplanation = "caught in someone's Spreading Flames",
    };

    // Three or more in it all die. Alone, retail lets the holder live through it and kills them with
    // the Entangled Pyre it sets off, through the Fire Resistance Down this hit just gave them. Here
    // Exactly(2) kills the lone holder outright instead: the same death, credited to this action.
    public static readonly EnemyAction EntangledFlames = new(ActionId.EntangledFlames)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(StatusId.FireResistanceDownII), split: Exactly(2)),
            ApplyStatus(StatusId.FireResistanceDownII, 3f, amplitude: 72),
        ],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "Entangled Flames takes exactly two, one of them without a debuff",
    };

    // A party-wide Damage Down.
    public static readonly EnemyAction EntangledPyre = new(ActionId.EntangledPyre)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "Entangled Flames went off on its holder alone, or on a dead holder",
    };

    // The nearest one within 5y takes the Vow, anyone else in it Suppuration. It passes over those
    // with Mortal Atonement, the one handing it on included.
    public static readonly EnemyAction MortalVowPass = new(ActionId.MortalVowPass)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new() { AdjustTargets = NotHavingStatus(StatusId.MortalAtonement) },
        Effects =
        [
            Damage(),
            On(Front(1), ApplyStatus(StatusId.MortalVow, 34f, statusParam: StatusId.MortalVowParam, amplitude: DamageOverTimeAmplitude)),
            On(BehindFront(1), ApplyStatus(StatusId.Suppuration, 120f)),
        ],
        Timing = new() { ImpactDelay = 0.3f },
    };

    // UNVERIFIED: the impact delay; nobody was ever caught by an eruption.
    public static readonly EnemyAction ExaflaresEdgeHit = new(ActionId.ExaflaresEdgeHit)
    {
        Cast = new() { AnimationLock = 1.9f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "in an Exaflare's Edge eruption; each rolls forward and to both sides, never back",
    };

    public static readonly EnemyAction ExaflaresEdgeFollowUp = ExaflaresEdgeHit with { ActionId = ActionId.ExaflaresEdgeFollowUp };

    // UNVERIFIED: the impact delay.
    public static readonly EnemyAction FlamesOfAscalon = new(ActionId.FlamesOfAscalon)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "inside Flames of Ascalon; a red sword means get away from Thordan",
    };

    // UNVERIFIED: the safe radius, taken from Flames of Ascalon's reach, and the impact delay.
    public static readonly EnemyAction IceOfAscalon = new(ActionId.IceOfAscalon)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = 8f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "outside Ice of Ascalon; a blue sword means get under Thordan",
    };
}
