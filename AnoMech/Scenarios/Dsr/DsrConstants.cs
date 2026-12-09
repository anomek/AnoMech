using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr;

public static class DsrConstants
{
    public const byte Level = 90;
    public const uint DirectorEventId = 0x8003759A;
    // UNVERIFIED what reads it. Retail sends (half, step) as each mechanic starts: 0 before the door
    // boss, 1 after, the step climbing through the fight (P5 start 0x1, Wrath of the Heavens 0xF).
    public const uint DirectorCheckpoint = 0x80000016;

    public static class Geometry
    {
        public const float ArenaRadius = 21f;
        public const float ArenaHalfWidth = 22f;
        public const float P5EyeRadius = 40f;
    }

    // The twisters Twisting Dive leaves where each player stood.
    public static class TwisterSpec
    {
        public const float ShowsAfterSnapshot = 0.62f;
        // UNVERIFIED: the spawn packet's radius; players killed stood up to 1.17y off, and one 0.63y off as
        // it appeared lived, so it may arm a little after it shows.
        public const float Reach = 1f;
        public const float AvoidRadius = 2f;
    }

    // A-D on the cardinals, 1-4 on the intercardinals clockwise from NW.
    public static IReadOnlyList<Waymark> NaurWaymarks =>
    [
        new(WaymarkSlot.A,     new Vector3(     0f, 0f,  -9.500f)),
        new(WaymarkSlot.B,     new Vector3( 12.728f, 0f, -12.728f)),
        new(WaymarkSlot.C,     new Vector3(  9.500f, 0f,      0f)),
        new(WaymarkSlot.D,     new Vector3( 12.728f, 0f,  12.728f)),
        new(WaymarkSlot.One,   new Vector3(     0f, 0f,   9.500f)),
        new(WaymarkSlot.Two,   new Vector3(-12.728f, 0f,  12.728f)),
        new(WaymarkSlot.Three, new Vector3( -9.500f, 0f,      0f)),
        new(WaymarkSlot.Four,  new Vector3(-12.728f, 0f, -12.728f)),
    ];

    public static class BgmId
    {
        public const ushort Freefall = 922;
        public const ushort AlternativeEnd = 925;
        public const ushort RevengeTwofold = 926;
        public const ushort Dragonsong = 907;
    }

    public static class BNpcBaseId
    {
        public const uint NidhoggP3 = 12605;
        public const uint NidhoggClone = 12606;
        public const uint KingThordanP5 = 12611;
        public const uint SerGrinnaux = 12602;
        public const uint SerCharibert = 12603;
        public const uint SerNoudenet = 12639;
        public const uint SerGuerrique = 12637;
        public const uint SerIgnasse = 12635;
        public const uint SerPaulecrain = 12634;
        public const uint SerVellguine = 12633;
        public const uint SerZephirin = 12592;
        public const uint Vedrfolnir = 12646;
        public const uint VidofnirP5 = 12631;
        public const uint DarkscaleP5 = 12630;
        public const uint MeteorCircle = 13920;
        public const uint NidhoggP6 = 12612;
        public const uint HraesvelgrP6 = 12613;
        public const uint ScarletPrice = 13238;
        public const uint DragonKingThordan = 12616;
    }

    public static class BNpcNameId
    {
        // The boss and its clones are both named Nidhogg.
        public const uint Nidhogg = 3458;
        public const uint WanderingMinstrel = 4494;
        public const uint KingThordan = 3632;
        public const uint SerGrinnaux = 3639;
        public const uint SerCharibert = 3642;
        public const uint SerNoudenet = 3644;
        public const uint SerGuerrique = 3641;
        public const uint SerIgnasse = 3638;
        public const uint SerPaulecrain = 3637;
        public const uint SerVellguine = 3636;
        public const uint SerZephirin = 3633;
        public const uint Vedrfolnir = 3984;
        public const uint Vidofnir = 11314;
        public const uint Darkscale = 3983;
        public const uint MeteorCircle = 4386;
        public const uint Hraesvelgr = 4954;
        public const uint ScarletPrice = 3459;
        public const uint DragonKingThordan = 11319;
    }

    public static class LayoutId
    {
        public const uint NidhoggP3 = 0x87DFFD;
        public const uint NidhoggClone = 0x87DFFF;
        public const uint KingThordanP5 = 0x87E014;
        public const uint SerGrinnaux = 0x875BF5;
        public const uint SerCharibert = 0x875BF1;
        public const uint SerNoudenet = 0x87C991;
        public const uint SerGuerrique = 0x87C98F;
        public const uint SerIgnasse = 0x87C98E;
        public const uint SerPaulecrain = 0x87C98D;
        public const uint SerVellguine = 0x87C994;
        public const uint SerZephirin = 0x875C22;
        public const uint Vedrfolnir = 0x88AD0A;
        public const uint VidofnirP5 = 0x88AD11;
        public const uint DarkscaleP5 = 0x88AD10;
        public const uint MeteorCircle = 0x88AD13;
        public const uint NidhoggP6 = 0x890A49;
        public const uint HraesvelgrP6 = 0x87E015;
        public const uint ScarletPrice = 0x87DFFE;
        public const uint DragonKingThordan = 0x88A3CF;
    }

    public static class Appearance
    {
        public static readonly NpcAppearance Nidhogg = new(MainHand: 0x100011F49);
        public static readonly NpcAppearance KingThordan = new(MainHand: 0x1002805DD, Equipment: [0x0, 0x20001]);
        public static readonly NpcAppearance SerGrinnaux = new(MainHand: 0x500010194, Equipment: [0x10002, 0x10002, 0x0, 0x40001]);
        public static readonly NpcAppearance SerCharibert = new(MainHand: 0x4000E03E9, Equipment: [0x10004, 0x10004, 0x0, 0xA0001]);
        public static readonly NpcAppearance SerNoudenet = new(MainHand: 0x400160321, Equipment: [0x30004, 0x30004, 0x0, 0xC0001]);
        public static readonly NpcAppearance SerGuerrique = new(MainHand: 0x200300191, Equipment: [0x30002, 0x30002, 0x0, 0x60001]);
        public static readonly NpcAppearance SerIgnasse = new(MainHand: 0x3000901F5, Equipment: [0x30003, 0x30003, 0x0, 0x90001]);
        public static readonly NpcAppearance SerPaulecrain = new(MainHand: 0x8000501F5, Equipment: [0x20003, 0x20003, 0x0, 0x80001]);
        public static readonly NpcAppearance SerVellguine = new(MainHand: 0x4001401F5, Equipment: [0x10003, 0x10003, 0x0, 0x70001]);
        public static readonly NpcAppearance SerZephirin = new(MainHand: 0x3002305DD, Equipment: [0x10001, 0x10001, 0x0, 0x10001]);
    }

    public static class VoiceLineId
    {
        public const uint NidhoggArrives = 8201236;
        public const uint DiveFromGrace = 8201234;
        public const uint DeathOfTheHeavens = 8201187;
        public const uint WrathOfTheHeavens = 8201185;
    }

    public static class BattleTalkId
    {
        public const uint MinstrelBeforeNidhogg = 32624;
        public const uint NidhoggArrives = 32607;
        public const uint NidhoggTaunt = 32608;
        public const uint ExaflaresEdge = 32617;
    }

    public static class ActionId
    {
        public const uint NidhoggAutoAttack = 0x6730;
        public const uint FinalChorus = 0x6708;
        public const uint FinalChorusRaidwide = 0x6709;
        public const uint Geirskogul = 0x670A;
        public const uint Drachenlance = 0x670B;
        public const uint DrachenlanceCleave = 0x670C;
        public const uint DiveFromGrace = 0x670D;
        public const uint DarkHighJump = 0x670E;
        public const uint DarkSpineshatterDive = 0x670F;
        public const uint DarkElusiveJump = 0x6710;
        public const uint DarkdragonDive = 0x6711;
        public const uint GnashAndLash = 0x6712;
        public const uint LashAndGnash = 0x6713;
        public const uint EyeOfTheTyrant = 0x6714;
        public const uint GnashingWheel = 0x6715;
        public const uint LashingWheel = 0x6716;
        public static readonly uint[] DarkdragonDiveForSoakers = [0x6717, 0x6718, 0x6719, 0x671A];
        public const uint DarkdragonDiveFail = 0x671B;
        public const uint SoulTether = 0x671C;
        public const uint RevengeOfTheHorde = 0x7436;
        public const uint WrathOfTheHeavens = 0x6B89;
        public const uint SpiralPierce = 0x6B8A;
        public const uint SkywardLeap = 0x72A2;
        public const uint VidofnirCauterize = 0x6B8E;
        public const uint ChainLightning = 0x6B8F;
        public const uint ChainLightningHit = 0x6B90;
        public const uint LiquidHeaven = 0x6B91;
        public const uint AscalonsMercyRevealed = 0x63CA;
        public const uint AscalonsMercyRevealedHit = 0x63CB;
        public const uint AltarFlare = 0x63E4;
        public const uint AltarFlareHit = 0x63E5;
        public const uint EmptyDimension = 0x62DA;
        public const uint AncientQuaga = 0x63C6;
        public const uint DeathOfTheHeavens = 0x6B92;
        public const uint Deathstorm = 0x6B94;
        public const uint HeavyImpact = 0x63D5;
        public const uint HeavyImpactHit = 0x63D6;
        public static readonly uint[] HeavyImpactRings = [0x63D7, 0x63D8, 0x63D9, 0x63DA];
        public const uint SpearOfTheFury = 0x6B93;
        public const uint TwistingDive = 0x6B8B;
        public const uint Twister = 0x6B8C;
        public const uint Cauterize = 0x6B8D;
        public const uint LightningStorm = 0x63CC;
        public const uint LightningStormHit = 0x63CD;
        public const uint WingsOfSalvation = 0x6B95;
        public const uint WingsOfSalvationHit = 0x6B96;
        public const uint DragonsGaze = 0x63D0;
        public const uint DragonsGazeHit = 0x63D1;
        public const uint DragonsGlory = 0x63D2;
        public const uint FaithUnmoving = 0x62DC;
        public const uint Heavensflame = 0x62DE;
        public const uint HeavensflameHit = 0x62DF;
        public const uint HolyMeteor = 0x6B97;
        public const uint HolyChain = 0x62E0;
        public const uint EmpowerOnFailure = 0x6D2F;
        public const uint MortalVowPass = 0x6D31;
        public const uint HraesvelgrCauterize = 0x6D3F;
        public const uint HotWing = 0x6D2B;
        public const uint HotWingHit = 0x6D2C;
        public const uint HotTail = 0x6D2D;
        public const uint HotTailHit = 0x6D2E;
        public const uint WrothFlames = 0x6D45;
        public const uint AkhMorn = 0x6D46;
        public const uint AkhMornFollowUp = 0x6D47;
        public const uint FlameBlast = 0x6729;
        public const uint SpreadingFlames = 0x742B;
        public const uint EntangledFlames = 0x742C;
        public const uint EntangledPyre = 0x742D;
        public const uint FlamesOfAscalon = 0x6D91;
        public const uint IceOfAscalon = 0x6D92;
        public const uint ExaflaresEdge = 0x6D9B;
        public const uint ExaflaresEdgeHit = 0x6D9C;
        public const uint ExaflaresEdgeFollowUp = 0x6D9D;
    }

    public static class Designations
    {
        public static readonly Designation Doomed = new(nameof(Doomed));
        public static readonly Designation Thunderstruck = new(nameof(Thunderstruck));
    }

    public static class StatusId
    {
        public const ushort FirstInLine = 3004;
        public const ushort SecondInLine = 3005;
        public const ushort ThirdInLine = 3006;
        public const ushort HighJumpTarget = 2755;
        public const ushort SpineshatterDiveTarget = 2756;
        public const ushort ElusiveJumpTarget = 2757;
        public const ushort FireResistanceDownII = 2902;
        public const ushort PhysicalVulnerabilityUp = 2940;
        public const ushort MagicVulnerabilityUp = 2941;
        public const ushort Thunderstruck = 2833;
        public const ushort Burns = 2945;
        public const ushort HeartOfMan = 2746;
        public const ushort SoulTetherVuln = SimOnlyStatus.First + 0;
        public const ushort Doom = 2976;
        public const ushort LightningResistanceDownII = 2998;
        public const ushort BurningChains = 769;
        public const ushort LightOfAscalon = 943;
        public const ushort SpreadingFlames = 2758;
        public const ushort EntangledFlames = 2759;
        public const ushort MortalVow = 2896;
        public const ushort MortalAtonement = 2897;
        public const ushort Suppuration = 3133;
        public const ushort Bleeding = 2951;
        public const ushort DamageUp = 3129;
        public const ushort VulnerabilityDown = 2198;
        public const ushort MortalVowParam = 65441;
        // Its param picks the glow on Thordan's sword.
        public const ushort AscalonGlow = 2056;
        public const ushort FlamesOfAscalonGlow = 298;
        public const ushort IceOfAscalonGlow = 299;
    }

    public static class LockonId
    {
        public const uint FirstInLine = 0x13F;
        public const uint SecondInLine = 0x140;
        public const uint ThirdInLine = 0x141;
        // Circle, triangle, square, cross in a row.
        public const uint Circle = 0x119;
        public const uint SkywardLeap = 0xE;
        // Both dragons' Cauterize aim at whoever holds it.
        public const uint Cauterize = 0x14;
    }

    public static class TetherId
    {
        public const ushort SoulTether = 84;
        public const ushort BurningChains = 9;
        public const ushort SpiralPierce = 5;
    }

    public static class KnockbackId
    {
        // UNVERIFIED: a stand-in row with the right feel (a very fast push far past the arena's edge).
        // Retail's row has never been captured.
        public const uint DiveFromGraceJump = 6;
        public const uint FaithUnmoving = 169;
        // UNVERIFIED: UCOB's Twister row, the same 50y at 50y/s throw; no DSR twister has been seen to go off.
        public const uint Twister = 111;
    }

    // P5's eye, in the MapEffect slot of its compass point.
    public static class MapEffect
    {
        public const uint EyeOpens = 0x20001;
        public const uint EyeGlares = 0x100001;
        public const uint EyeCloses = 0x400020;
    }

    public static class EObjId
    {
        public const uint WingsOfSalvationPuddle = 2012805;
        public const uint Twister = 2001168;
        public const uint LiquidHeavenPuddle = 2012804;
        public const uint MeteorCircleMark = 2012807;
        public const uint AkhMornFire = 2012803;
    }

    public static class TimelineId
    {
        public const ushort KnightAppears = 4562;
        public const ushort KnightLeaves = 4573;
        public const ushort HraesvelgrTakesOff = 7737;
        public const ushort HraesvelgrLands = 7747;
    }
}

// The eight compass points as indices, 0 = N clockwise to 7 = NW. Scenario-local, centred on
// the arena; north is -Z.
public static class Compass
{
    public const int N = 0, NE = 1, E = 2, SE = 3, S = 4, SW = 5, W = 6, NW = 7;

    public static float Bearing(int index) => index * MathF.PI / 4f;

    public static Vector3 Point(int index, float radius) => AtBearing(Bearing(index), radius);

    public static Vector3 AtBearing(float bearing, float radius) =>
        new(MathF.Sin(bearing) * radius, 0f, -MathF.Cos(bearing) * radius);

    public static float BearingOf(Vector3 position) => MathF.Atan2(position.X, -position.Z);
}
