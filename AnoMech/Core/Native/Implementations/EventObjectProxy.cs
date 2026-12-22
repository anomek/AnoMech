using System.Numerics;
using AnoMech.Core.Native.Implementations.Pointers;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Network;

namespace AnoMech.Core.Native.Implementations;

internal sealed unsafe class EventObjectProxy(int slot, GameObject* obj) : IEventObjectProxy
{
    private const uint NoTarget = 0xE0000000;

    public int Slot => slot;
    public uint EntityId => obj->EntityId;

    public Vector3 Position => obj->Position;
    public float Rotation => obj->Rotation;

    public Matrix4x4? VisualTransform
    {
        get
        {
            var group = obj->SharedGroupLayoutInstance;
            if (group == null) return null;
            var t = group->Transform;
            var scale = new Vector3(t.Scale.X, t.Scale.Y, t.Scale.Z);
            var rotation = new Quaternion(t.Rotation.X, t.Rotation.Y, t.Rotation.Z, t.Rotation.W);
            if (!float.IsFinite(scale.LengthSquared()) || scale.LengthSquared() < 0.0001f
                || !float.IsFinite(rotation.LengthSquared()) || rotation.LengthSquared() < 0.0001f)
                return null;
            return Matrix4x4.CreateScale(scale) * Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(rotation))
                * Matrix4x4.CreateTranslation(new Vector3(t.Translation.X, t.Translation.Y, t.Translation.Z));
        }
    }

    public void ActorControl(uint category, uint arg1 = 0, uint arg2 = 0, uint arg3 = 0, uint arg4 = 0, uint arg5 = 0, uint arg6 = 0, uint arg7 = 0, uint arg8 = 0)
        => PacketDispatcher.HandleActorControlPacket(obj->EntityId, category, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, NoTarget, false);

    public void Despawn()
    {
        byte[] packet = [(byte)slot];
        fixed (byte* packetPtr = packet)
            PacketDispatcherPointers.HandleDespawnObjectPacket(0, packetPtr);
    }
}
