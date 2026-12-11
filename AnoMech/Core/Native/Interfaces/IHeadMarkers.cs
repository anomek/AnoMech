using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.Native.Interfaces;

// The party head markers as the local client shows them, including ones the player placed
// themselves with /mk.
public interface IHeadMarkers
{
    // Null when the sign is on nobody.
    GameObjectId? MarkedWith(Sign sign);
}
