using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Core.Map;

// What a duty's server sends the client on entering it. Every client adds Rsv/Rsf before the zone load.
// MapEffectSnapshot is every slot's resting state (the same at zone-in and every wipe reset), sent
// at the start of every run merged with IPhase.ArenaMapEffectOverrides; slots past its end are 0,
// and empty = the zone has no MapEffect slots. PlayerSpawn is the centre retail scatters the party
// around at zone-in, not the barrier's position (TOP's barrier EObj sits 5y off it).
public sealed record DutyInitData(
    EntranceBarrier EntranceBarrier,
    Vector3 PlayerSpawn,
    HelperPool HelperPool,
    IReadOnlyList<ushort> MapEffectSnapshot,
    IReadOnlyList<byte[]> Rsv,
    IReadOnlyList<byte[]> Rsf);
