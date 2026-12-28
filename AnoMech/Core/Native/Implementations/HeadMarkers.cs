using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace AnoMech.Core.Native.Implementations;

internal sealed unsafe class HeadMarkers : IHeadMarkers
{
    private const uint NoTarget = 0xE0000000;

    public GameObjectId? MarkedWith(Sign sign)
    {
        var controller = MarkingController.Instance();
        if (controller == null) return null;
        var id = controller->Markers[(int)sign];
        return id.ObjectId is 0 or NoTarget ? null : id;
    }
}
