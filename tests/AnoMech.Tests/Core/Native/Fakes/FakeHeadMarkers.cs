using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Tests;

// Fed by the marking ActorControlTarget, as the game's MarkingController is.
internal sealed class FakeHeadMarkers : IHeadMarkers
{
    public const uint MarkingCategory = 0x1F6;
    private const uint NoTarget = 0xE0000000;

    private readonly GameObjectId?[] markers = new GameObjectId?[Enum.GetValues<Sign>().Length];

    public GameObjectId? MarkedWith(Sign sign) => markers[(int)sign];

    // A character wears one sign at a time: marking it again moves it.
    public void Mark(Sign sign, GameObjectId target)
    {
        if (target.ObjectId is 0 or NoTarget)
        {
            markers[(int)sign] = null;
            return;
        }
        for (var i = 0; i < markers.Length; i++)
            if (markers[i] == target) markers[i] = null;
        markers[(int)sign] = target;
    }
}
