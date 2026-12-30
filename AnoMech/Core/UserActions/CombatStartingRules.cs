using System;
using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.UserActions.StartingResource;

namespace AnoMech.Core.UserActions;

internal readonly record struct StartingComboRule(uint Action, string Name, int Level);
internal readonly record struct StartingResourceRule(StartingResource Key, string Name, int Level, int Max, int Default = 0)
{
    internal int Min => Key == ElementStance ? -3 : Key == MachinistSummonBattery ? 50 : 0;
    internal int MaxAt(int level, int maxMp) => Key switch
    {
        Mp => maxMp,
        DancerDance when level < 70 => 1,
        SmnOpening => level < 80 ? 1 : level < 100 ? 2 : 4,
        Polyglot => level < 80 ? 1 : level < 98 ? 2 : 3,
        RattlingCoils when level < 88 => 2,
        AnguineTribute when level < 96 => 4,
        MachinistSummonSeconds when level < 80 => 10,
        _ => Max,
    };

    internal string NameAt(int level) => Key switch
    {
        MachinistSummonSeconds => level < 80 ? "Rook time remaining" : "Queen time remaining",
        MachinistSummonBattery => level < 80 ? "Rook deployment Battery" : "Queen deployment Battery",
        _ => Name,
    };
}
internal readonly record struct StartingCooldownRule(uint Action, string Name, int Level, int Recharge, int Charges = 1,
    int Trait = 0, int TraitRecharge = 0, int TraitCharges = 0, int SecondTrait = 0, int SecondTraitCharges = 0)
{
    internal string NameAt(int level) => Action switch
    {
        38 => level >= 70 ? "Inner Release" : "Berserk",
        44 => level >= 92 ? "Damnation" : "Vengeance",
        3551 => level >= 82 ? "Bloodwhetting / Nascent Flash" : level >= 76 ? "Raw Intuition / Nascent Flash" : "Raw Intuition",
        7387 => level >= 86 ? "Upheaval / Orogeny" : "Upheaval",
        7383 => level >= 96 ? "Imperator" : "Requiescat",
        29 => level >= 86 ? "Expiacion" : "Spirits Within",
        3542 => level >= 82 ? "Holy Sheltron" : "Sheltron",
        17 => level >= 92 ? "Guardian" : "Sentinel",
        2874 => level >= 92 ? "Double Check" : "Gauss Round",
        2890 => level >= 92 ? "Checkmate" : "Ricochet",
        2872 => level >= 76 ? "Air Anchor" : "Hot Shot",
        2864 => level >= 80 ? "Automaton Queen" : "Rook Autoturret",
        16498 => level >= 72 ? "Drill / Bioblaster" : "Drill",
        _ => Name,
    };

    internal int RechargeAt(int level) => TraitRecharge > 0 && level >= Trait ? TraitRecharge : Recharge;
    internal int ChargesAt(int level) => SecondTraitCharges > 0 && level >= SecondTrait ? SecondTraitCharges : TraitCharges > 0 && level >= Trait ? TraitCharges : Charges;
    internal StartingCharges Normalize(StartingCharges state, int level)
    {
        var max = ChargesAt(level);
        var available = Math.Clamp(state.Available, 0, max);
        return available == max ? new(max, 0) : new(available, Math.Clamp(state.SecondsToNext, 1, RechargeAt(level)));
    }
}
internal readonly record struct StartingStatusRule(ushort Id, string Name, int Level, int Duration, int MaxStacks = 0);

internal sealed record CombatStartingRules(StartingResourceRule[] Resources, StartingCooldownRule[] Recasts, StartingStatusRule[] Statuses)
{
    internal StartingComboRule[] Combos { get; init; } = [];
    internal static int ScenarioLevel(int actual, int sync) => sync > 0 ? Math.Min(actual, sync) : actual;
    internal static CombatStartingRules? ForJob(JobId job) => Rules.GetValueOrDefault(job);

    private static readonly StartingCooldownRule[] TankRole =
    [
        new(7531, "Rampart", 8, 90), new(7535, "Reprisal", 22, 60), new(7548, "Arm's Length", 32, 120),
        new(7533, "Provoke", 15, 30), new(7537, "Shirk", 48, 120), new(7538, "Interject", 18, 30),
    ];

    private static readonly StartingCooldownRule[] MeleeRole =
    [
        new(7549, "Feint", 22, 90), new(7546, "True North", 50, 45, 2), new(7548, "Arm's Length", 32, 120),
    ];

    private static readonly StartingCooldownRule[] HealerRole =
    [
        new(7561, "Swiftcast", 18, 60, Trait: 94, TraitRecharge: 40), new(7562, "Lucid Dreaming", 14, 60), new(7559, "Surecast", 44, 120),
    ];

    private static readonly Dictionary<JobId, CombatStartingRules> Rules = new()
    {
        [JobId.Dancer] = new(
            [new(DancerFeathers, "Fourfold Feathers", 30, 4), new(DancerEsprit, "Esprit", 76, 100),
             new(DancerPartner, "Dance partner", 60, 8, (int)PartyRole.MeleeDpsA + 1),
             new(DancerDance, "Active dance", 15, 2),
             new(DancerProgress, "Completed steps", 15, 4), new(DancerDanceSeconds, "Dance remaining", 15, 15)],
            [new(15997, "Standard Step / Finishing Move", 15, 30), new(15998, "Technical Step", 70, 120),
             new(16006, "Closed Position / Ending", 60, 30), new(16011, "Devilment", 62, 120),
             new(16013, "Flourish", 72, 60), new(16014, "Improvisation", 80, 120),
             new(16015, "Curing Waltz", 52, 60), new(16012, "Shield Samba", 56, 120, Trait: 88, TraitRecharge: 90),
             new(16010, "En Avant", 50, 30, Trait: 68, TraitCharges: 2, SecondTrait: 78, SecondTraitCharges: 3),
             new(7541, "Second Wind", 8, 120), new(7551, "Head Graze", 24, 30), new(7548, "Arm's Length", 32, 120)],
            [new(1821, "Standard Finish", 15, 60, 2), new(1822, "Technical Finish", 70, 20, 4),
             new(1825, "Devilment", 62, 20), new(2693, "Silken Symmetry", 20, 30), new(2694, "Silken Flow", 40, 30),
             new(1820, "Threefold Fan Dance", 66, 30), new(3017, "Flourishing Symmetry", 72, 30),
             new(3018, "Flourishing Flow", 72, 30), new(2698, "Flourishing Finish", 82, 30),
             new(2699, "Fourfold Fan Dance", 86, 30), new(2700, "Flourishing Starfall", 90, 20),
             new(3867, "Last Dance Ready", 92, 30), new(3868, "Finishing Move Ready", 96, 30),
             new(3869, "Dance of the Dawn Ready", 100, 30)])
        { Combos = [new(15989, "After Cascade", 1), new(15993, "After Windmill", 15)] },

        [JobId.Summoner] = new(
            [new(Mp, "MP", 1, 10000), new(SmnAetherflow, "Aetherflow stacks", 10, 2),
             new(SmnCarbuncle, "Carbuncle summoned", 2, 1, 1), new(SmnOpening, "Demi opening", 70, 4),
             new(SmnTranceSeconds, "Trance remaining", 6, 15), new(SmnRuby, "Ruby Arcanum", 6, 1),
             new(SmnTopaz, "Topaz Arcanum", 15, 1), new(SmnEmerald, "Emerald Arcanum", 22, 1),
             new(SmnElement, "Attunement", 6, 3),
             new(SmnAttunement, "Attunement stacks", 6, 4), new(SmnAttunementSeconds, "Attunement remaining", 6, 30)],
            [new(25800, "Aethercharge / Trance / Demi-summon", 6, 60),
             new(25799, "Radiant Aegis", 2, 60, Trait: 88, TraitCharges: 2),
             new(16508, "Energy Drain / Energy Siphon", 10, 60), new(3582, "Deathflare / Rekindle / Sunflare", 60, 20),
             new(25801, "Searing Light", 66, 120), new(7429, "Enkindle", 70, 20), new(36997, "Lux Solaris", 100, 60),
             new(7560, "Addle", 8, 90), ..HealerRole],
            [new(2702, "Radiant Aegis", 2, 30), new(1204, "Lucid Dreaming", 14, 21),
             new(167, "Swiftcast", 18, 10), new(2701, "Further Ruin", 62, 60), new(2703, "Searing Light", 66, 20),
             new(2724, "Ifrit's Favor", 86, 0), new(4403, "Crimson Strike Ready", 86, 0),
             new(2853, "Titan's Favor", 86, 0), new(2725, "Garuda's Favor", 86, 0),
             new(3873, "Ruby's Glimmer", 96, 30), new(3874, "Refulgent Lux", 100, 30)]),

        [JobId.Astrologian] = new(
            [new(Mp, "MP", 1, 10000), new(AstNextDraw, "Next Draw (0=Astral, 1=Umbral)", 30, 1, 1),
             new(AstCardMask, "Card mask (1=Play I, 2=II, 4=III, 8=Arcana)", 30, 15, 15)],
            [new(37017, "Astral / Umbral Draw", 30, 55), new(3606, "Lightspeed", 6, 60, Trait: 68, TraitCharges: 2),
             new(3614, "Essential Dignity", 15, 40, Trait: 78, TraitCharges: 2, SecondTrait: 98, SecondTraitCharges: 3),
             new(16556, "Celestial Intersection", 74, 30, Trait: 88, TraitCharges: 2),
             new(16552, "Divination", 50, 120), new(7439, "Earthly Star", 62, 60),
             new(16557, "Horoscope", 76, 60), new(16559, "Neutral Sect", 80, 120),
             new(25874, "Macrocosmos", 90, 180), new(3613, "Collective Unconscious", 58, 60),
             new(16553, "Celestial Opposition", 60, 60), new(25873, "Exaltation", 86, 60), ..HealerRole],
            [new(841, "Lightspeed", 6, 15), new(3893, "Divining", 92, 30), new(3895, "Suntouched", 100, 30)]),

        [JobId.Scholar] = new(
            [new(Mp, "MP", 1, 10000), new(Aetherflow, "Aetherflow", 45, 3), new(FaerieGauge, "Faerie Gauge", 70, 100),
             new(FaerieSummoned, "Faerie summoned", 4, 1, 1)],
            [new(166, "Aetherflow", 45, 60), new(3587, "Dissipation", 60, 180), new(188, "Sacred Soil", 50, 30),
             new(3585, "Deployment Tactics", 56, 120, Trait: 88, TraitRecharge: 90), new(3586, "Emergency Tactics", 58, 15),
             new(16542, "Recitation", 74, 90, Trait: 98, TraitRecharge: 60), new(16545, "Summon Seraph", 80, 120),
             new(7436, "Chain Stratagem", 66, 120), new(7434, "Excogitation", 62, 45), new(16537, "Whispering Dawn", 20, 60),
             new(16538, "Fey Illumination", 40, 120), new(16543, "Fey Blessing", 76, 60),
             new(25867, "Protraction", 86, 60), new(25868, "Expedient", 90, 120), new(37014, "Seraphism", 100, 180), ..HealerRole],
            [new(1896, "Recitation", 74, 15), new(792, "Emergency Tactics", 58, 15), new(3882, "Impact Imminent", 92, 30)]),

        [JobId.Bard] = new(
            [new(BardSong, "Song (0=none, 1=Ballad, 2=Paeon, 3=Minuet)", 30, 3),
             new(BardSongSeconds, "Song seconds remaining", 30, 45), new(BardRepertoire, "Repertoire", 40, 4),
             new(BardSoulVoice, "Soul Voice", 80, 100), new(BardCoda, "Coda mask (1=Ballad, 2=Paeon, 4=Minuet)", 90, 7)],
            [new(114, "Mage's Ballad", 30, 120), new(116, "Army's Paeon", 40, 120), new(3559, "Wanderer's Minuet", 52, 120),
             new(107, "Barrage", 38, 120), new(101, "Raging Strikes", 2, 120), new(118, "Battle Voice", 50, 120),
             new(3558, "Empyreal Arrow", 54, 15), new(110, "Bloodletter / Heartbreak Shot", 12, 15, 2, Trait: 84, TraitCharges: 3),
             new(7405, "Troubadour", 62, 120, Trait: 88, TraitRecharge: 90), new(25785, "Radiant Finale", 90, 110),
             new(7408, "Nature's Minne", 66, 120), new(3561, "The Warden's Paean", 35, 45)],
            [new(3861, "Hawk's Eye", 2, 30), new(128, "Barrage", 38, 10), new(2692, "Blast Arrow Ready", 86, 10),
             new(3862, "Resonant Arrow Ready", 96, 30), new(3863, "Radiant Encore Ready", 100, 30),
             new(1932, "Army's Muse", 78, 10, 4), new(1933, "Army's Ethos", 78, 30, 4)]),

        [JobId.WhiteMage] = new(
            [new(Mp, "MP", 1, 10000), new(Lilies, "Lilies", 52, 3, 3), new(BloodLily, "Blood Lily", 74, 3, 3),
             new(LilyProgress, "Lily progress", 52, 19)],
            [new(136, "Presence of Mind", 30, 120), new(3571, "Assize", 56, 40), new(37008, "Aetherial Shift", 40, 60),
             new(3569, "Asylum", 52, 90), new(140, "Benediction", 50, 180), new(7430, "Thin Air", 58, 60, 2),
             new(7432, "Divine Benison", 66, 30, Trait: 88, TraitCharges: 2), new(3570, "Tetragrammaton", 60, 60, Trait: 98, TraitCharges: 2),
             new(7433, "Plenary Indulgence", 70, 60), new(16536, "Temperance", 80, 120), new(25861, "Aquaveil", 86, 60),
             new(25862, "Liturgy of the Bell", 90, 180), ..HealerRole],
            [new(157, "Presence of Mind", 30, 15), new(3879, "Sacred Sight", 92, 30, 3),
             new(155, "Freecure", 32, 15), new(1217, "Thin Air", 58, 12), new(3881, "Divine Grace", 100, 30)]),

        [JobId.Sage] = new(
            [new(Mp, "MP", 1, 10000), new(Addersgall, "Addersgall", 45, 3, 3), new(Addersting, "Addersting", 66, 3, 3),
             new(AddersgallProgress, "Addersgall progress", 45, 19), new(KardiaTarget, "Kardia target (0=none, 1=self, 2-9=party slot)", 4, 9)],
            [new(24285, "Kardia", 4, 5), new(24288, "Physis", 20, 60), new(24289, "Phlegma", 26, 40, 2),
             new(24294, "Soteria", 35, 90, Trait: 94, TraitRecharge: 60), new(24295, "Icarus", 40, 45),
             new(24296, "Druochole", 45, 1), new(24298, "Kerachole", 50, 30), new(24299, "Ixochole", 52, 30),
             new(24300, "Zoe", 56, 120, Trait: 88, TraitRecharge: 90), new(24301, "Pepsis", 58, 30),
             new(24303, "Taurochole", 62, 45), new(24305, "Haima", 70, 120), new(24309, "Rhizomata", 74, 90),
             new(24310, "Holos", 76, 120), new(24311, "Panhaima", 80, 120), new(24317, "Krasis", 86, 60),
             new(24318, "Pneuma", 90, 120), new(37033, "Psyche", 92, 60), new(37035, "Philosophia", 100, 180), ..HealerRole],
            [new(2606, "Eukrasia armed", 30, 0), new(2610, "Soteria", 35, 15, 4), new(2611, "Zoe", 56, 30)]),

        [JobId.Warrior] = new(
            [new(Beast, "Beast Gauge", 35, 100)],
            [new(38, "Berserk / Inner Release", 6, 60), new(52, "Infuriate", 50, 60, 2),
             new(7386, "Onslaught", 62, 30, 2, Trait: 88, TraitCharges: 3), new(7387, "Upheaval / Orogeny", 64, 30),
             new(40, "Thrill of Battle", 30, 90), new(44, "Vengeance / Damnation", 38, 120), new(43, "Holmgang", 42, 240),
             new(3551, "Raw Intuition / Bloodwhetting / Nascent Flash", 56, 25), new(3552, "Equilibrium", 58, 60),
             new(7388, "Shake It Off", 68, 90), ..TankRole],
            [new(91, "Defiance", 10, 0), new(2677, "Surging Tempest", 40, 60), new(1897, "Nascent Chaos", 72, 30),
             new(1177, "Inner Release", 70, 15, 3), new(2663, "Inner Strength", 70, 15),
             new(3833, "Burgeoning Fury", 96, 30, 2), new(3901, "Wrathful", 96, 30),
             new(2681, "Equilibrium", 84, 15), new(2624, "Primal Rend Ready", 90, 30), new(3834, "Primal Ruination Ready", 100, 20)])
        { Combos = [new(31, "After Heavy Swing", 4), new(37, "After Maim", 26), new(41, "After Overpower", 40)] },

        [JobId.Paladin] = new(
            [new(Mp, "MP", 1, 10000), new(Oath, "Oath Gauge", 35, 100, 100),
             new(ConfiteorStep, "Confiteor chain step", 90, 3), new(ConfiteorTime, "Confiteor chain time", 90, 30)],
            [new(20, "Fight or Flight", 2, 60), new(7383, "Requiescat / Imperator", 68, 60),
             new(16461, "Intervene", 66, 30, 2), new(29, "Spirits Within / Expiacion", 30, 30), new(23, "Circle of Scorn", 50, 30),
             new(3542, "Sheltron / Holy Sheltron", 35, 5), new(27, "Cover", 45, 120), new(7382, "Intervention", 62, 10),
             new(17, "Sentinel / Guardian", 38, 120), new(22, "Bulwark", 52, 90), new(30, "Hallowed Ground", 50, 420),
             new(3540, "Divine Veil", 56, 90), new(7385, "Passage of Arms", 70, 120), ..TankRole],
            [new(79, "Iron Will", 10, 0), new(2673, "Divine Might", 64, 30), new(76, "Fight or Flight", 2, 20),
             new(3847, "Goring Blade Ready", 54, 30), new(1902, "Atonement Ready", 76, 30),
             new(3827, "Supplication Ready", 76, 30), new(3828, "Sepulchre Ready", 76, 30),
             new(1368, "Requiescat", 68, 30, 4), new(3019, "Confiteor Ready", 80, 30), new(3831, "Blade of Honor Ready", 100, 30)])
        { Combos = [new(9, "After Fast Blade", 4), new(15, "After Riot Blade", 26), new(7381, "After Total Eclipse", 40)] },

        [JobId.Reaper] = new(
            [new(Soul, "Soul Gauge", 50, 100), new(Shroud, "Shroud Gauge", 80, 100),
             new(LemureShroud, "Lemure Shroud", 80, 5), new(VoidShroud, "Void Shroud", 86, 4)],
            [new(24380, "Soul Slice / Soul Scythe", 60, 30, Trait: 78, TraitCharges: 2), new(24393, "Gluttony", 76, 60),
             new(24405, "Arcane Circle", 72, 120), new(24401, "Hell's Ingress / Egress", 20, 20),
             new(24404, "Arcane Crest", 40, 30), new(24394, "Enshroud", 80, 5), ..MeleeRole],
            [new(2594, "Soulsow armed", 82, 0), new(2587, "Soul Reaver", 70, 30, 2), new(3858, "Executioner", 96, 30, 2),
             new(2588, "Enhanced Gibbet", 70, 60), new(2589, "Enhanced Gallows", 70, 60), new(2592, "Immortal Sacrifice", 88, 30, 8),
             new(2601, "Bloodsown Circle", 88, 6), new(3905, "Ideal Host", 88, 30), new(3859, "Perfectio Occulta", 100, 30),
             new(3860, "Perfectio Parata", 100, 30), new(2845, "Enhanced Harpe", 20, 10), new(2593, "Enshrouded", 80, 30),
             new(2590, "Enhanced Void Reaping", 80, 30), new(2591, "Enhanced Cross Reaping", 80, 30), new(3857, "Oblatio", 92, 30)])
        { Combos = [new(24373, "After Slice", 5), new(24374, "After Waxing Slice", 30), new(24376, "After Spinning Scythe", 45)] },

        [JobId.BlackMage] = new(
            [new(Mp, "MP", 1, 10000), new(ElementStance, "Element stance (-3=UI3, 0=neutral, 3=AF3)", 1, 3),
             new(UmbralHearts, "Umbral Hearts", 58, 3), new(AstralSoul, "Astral Soul", 100, 6),
             new(Paradox, "Paradox ready", 90, 1), new(Polyglot, "Polyglot", 70, 3), new(EnochianProgress, "Polyglot progress", 70, 29)],
            [new(3573, "Ley Lines", 52, 120, 2), new(7421, "Triplecast", 66, 60, 2),
             new(158, "Manafont", 30, 180, Trait: 84, TraitRecharge: 120), new(25796, "Amplifier", 86, 120),
             new(157, "Manaward", 30, 120), new(7560, "Addle", 8, 90), new(7561, "Swiftcast", 18, 60, Trait: 94, TraitRecharge: 40)],
            [new(165, "Firestarter", 42, 0), new(3870, "Thunderhead", 6, 0), new(1211, "Triplecast", 66, 15, 3)]),

        [JobId.Viper] = new(
            [new(RattlingCoils, "Rattling Coils", 82, 3), new(SerpentOffering, "Serpent Offerings", 90, 100), new(AnguineTribute, "Anguine Tribute", 90, 5)],
            [new(34620, "Vicewinder / Vicepit", 65, 40, 2), new(34646, "Slither", 40, 30, 2, Trait: 84, TraitCharges: 3),
             new(34647, "Serpent's Ire", 86, 120), ..MeleeRole],
            [new(3668, "Hunter's Instinct", 5, 40), new(3669, "Swiftscaled", 20, 40), new(3671, "Ready to Reawaken", 90, 30), new(3670, "Reawakened", 90, 30), new(3772, "Honed Reavers", 5, 60), new(3672, "Honed Steel", 10, 60), new(3645, "Flankstung Venom", 30, 60), new(3646, "Flanksbane Venom", 30, 60), new(3647, "Hindstung Venom", 30, 60), new(3648, "Hindsbane Venom", 30, 60), new(3649, "Grimhunter Venom", 50, 60), new(3650, "Grimskin Venom", 50, 60)])
        { Combos = [new(34606, "After Steel Fangs", 5), new(34607, "After Reaving Fangs", 10),
            new(34608, "After Hunter's Sting", 30), new(34609, "After Swiftskin's Sting", 30),
            new(34614, "After Steel Maw", 40), new(34615, "After Reaving Maw", 40),
            new(34616, "After Hunter's Bite", 50), new(34617, "After Swiftskin's Bite", 50)] },

        [JobId.Machinist] = new(
            [new(Heat, "Heat", 30, 100), new(Battery, "Battery", 40, 100),
             new(MachinistSummonSeconds, "Time remaining on Rook / Queen", 40, 12),
             new(MachinistSummonBattery, "Battery spent deploying Rook / Queen", 40, 100, 50)],
            [new(2876, "Reassemble", 10, 55, Trait: 84, TraitCharges: 2),
             new(2874, "Gauss Round / Double Check", 15, 30, 2, Trait: 74, TraitCharges: 3),
             new(2890, "Ricochet / Checkmate", 50, 30, 2, Trait: 74, TraitCharges: 3),
             new(2872, "Hot Shot / Air Anchor", 4, 40), new(16498, "Drill / Bioblaster", 58, 20, Trait: 94, TraitCharges: 2),
             new(25788, "Chain Saw", 90, 60), new(7414, "Barrel Stabilizer", 66, 120), new(17209, "Hypercharge", 30, 10),
             new(2878, "Wildfire", 45, 120), new(16889, "Tactician", 56, 120, Trait: 88, TraitRecharge: 90),
             new(2887, "Dismantle", 62, 120), new(7418, "Flamethrower", 70, 60), new(2864, "Rook / Queen", 40, 6),
             new(7551, "Head Graze", 24, 30), new(7548, "Arm's Length", 32, 120)],
            [new(851, "Reassembled", 10, 5), new(3864, "Hypercharged", 66, 30), new(2688, "Overheated", 30, 10, 5),
             new(3865, "Excavator Ready", 96, 30), new(3866, "Full Metal Machinist", 100, 30), new(1205, "Flamethrower", 70, 10)])
        { Combos = [new(2866, "After Split Shot", 2), new(2868, "After Slug Shot", 26)] },
    };
}
