using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.Scenarios;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr;

public sealed class DsrZone : IZone
{
    public static readonly DsrZone Instance = new();
    // The weather picks the arena: every phase's floor is in the one layout, each in an OB set shown
    // only under its own weathers. 66 shows P3's square r1fz_e00 floor.
    public static readonly Phase P3 = new(Instance, "P3", 66, DsrConstants.BgmId.Freefall,
        init: world => world.EnforceArenaBoundary(new SquareArena(DsrConstants.Geometry.ArenaHalfWidth), "Went past the arena's edge."));
    public static readonly Phase P5 = new(Instance, "P5", 46, DsrConstants.BgmId.AlternativeEnd, init: world =>
    {
        world.EnforceArenaBoundary(new CircleArena(DsrConstants.Geometry.ArenaRadius), "Went past the arena's edge.");
        SpawnMeteorCircleMarks(world);
    }, arenaMapEffectOverrides: new Dictionary<byte, ushort> { [5] = 0x20 });
    public static readonly Phase P6 = new(Instance, "P6", 3, DsrConstants.BgmId.RevengeTwofold,
        init: world => world.EnforceArenaBoundary(new SquareArena(DsrConstants.Geometry.ArenaHalfWidth), "Went past the arena's edge."));
    public static readonly Phase P7 = new(Instance, "P7", 47, DsrConstants.BgmId.Dragonsong,
        init: world => world.EnforceArenaBoundary(new CircleArena(DsrConstants.Geometry.ArenaRadius), "Went past the arena's edge."));

    public string Name => "Dragonsong's Reprise";
    public uint TerritoryId => 968;
    public Vector3 Origin => new(100f, 0f, 100f);

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
        [new WaymarkLayout("NAUR", DsrConstants.NaurWaymarks)];

    public DutyInitData DutyInitData => DsrReplayData.DutyInitData;

    // P5 lays the eight spots its Meteor Circles will drop on, 14y out, as it starts.
    private static void SpawnMeteorCircleMarks(SimWorld world)
    {
        uint[] layouts = [0x88AD57, 0x88AD4F, 0x88AD51, 0x88AD52, 0x88AD53, 0x88AD54, 0x88AD55, 0x88AD56];
        uint[] arg2Indices = [0x4F, 0x48, 0x49, 0x4A, 0x4B, 0x4C, 0x4D, 0x4E];
        foreach (var point in Direction.All)
            world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = DsrConstants.EObjId.MeteorCircleMark,
                Placement = point.Apply(new Placement(new Vector3(0f, 0f, -14f), 0f)),
                LayoutId = layouts[point.Index()],
                EventId = DsrConstants.DirectorEventId,
                TargetableStatus = 5,
                TimelineState = 4,
                Arg2 = arg2Indices[point.Index()] << 16 | 3,
            });
    }
}
