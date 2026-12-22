using System;
using System.Numerics;
using System.Collections.Generic;
using Dalamud.Hooking;
using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;

namespace AnoMech.Core.Native.Implementations;

internal sealed unsafe class GroundVfx : IDisposable
{
    private delegate nint RunVfx(VfxObject* effect, float time, uint flags);
    private delegate nint RemoveVfx(VfxObject* effect);

    private sealed class Functions : IDisposable
    {
        public readonly Dictionary<nint, GroundVfx> Live = [];
        [Signature("E8 ?? ?? ?? ?? B0 02 EB 02")]
        public readonly RunVfx Run = null!;
        [Signature("40 53 48 83 EC 20 48 8B D9 48 8B 89 ?? ?? ?? ?? 48 85 C9 74 28 33 D2 E8 ?? ?? ?? ?? 48 8B 8B ?? ?? ?? ?? 48 85 C9")]
        public readonly RemoveVfx Remove = null!;
        [Signature("40 53 48 83 EC 20 48 8B D9 48 8B 89 ?? ?? ?? ?? 48 85 C9 74 28 33 D2 E8 ?? ?? ?? ?? 48 8B 8B ?? ?? ?? ?? 48 85 C9", DetourName = nameof(OnRemove))]
        public readonly Hook<RemoveVfx> Removal = null!;
        public Functions()
        {
            Plugin.GameInterop.InitializeFromAttributes(this);
            Removal.Enable();
        }
        private nint OnRemove(VfxObject* effect)
        {
            if (Live.Remove((nint)effect, out var owner)) owner.effect = null;
            return Removal.Original(effect);
        }
        public void Dispose()
        {
            foreach (var owner in new List<GroundVfx>(Live.Values)) owner.Dispose();
            Removal.Dispose();
        }
    }

    private static readonly Lazy<Functions> Engine = new(() => new Functions());
    private VfxObject* effect;

    public GroundVfx(string path, Vector3 position, float rotation)
    {
        if (!Plugin.DataManager.FileExists(path))
        {
            DiagnosticLog.Warn($"[GroundVfx] Missing resource: {path}");
            return;
        }
        var engine = Engine.Value;
        effect = VfxObject.Create(path, "Client.System.Scheduler.Instance.VfxObject");
        if (effect == null) return;
        effect->Position = new(position.X, position.Y, position.Z);
        effect->Rotation = FFXIVClientStructs.FFXIV.Common.Math.Quaternion.CreateFromYawPitchRoll(rotation, 0f, 0f);
        effect->UpdateTransforms(true);
        engine.Live[(nint)effect] = this;
        engine.Run(effect, 0f, uint.MaxValue);
        DiagnosticLog.Info($"[GroundVfx] Created {path} at ({position.X:F2},{position.Y:F2},{position.Z:F2}), rotation={rotation:F3}.");
    }

    public void Dispose()
    {
        if (effect == null) return;
        var previous = effect;
        effect = null;
        Engine.Value.Remove(previous);
    }

    public static void Shutdown()
    {
        if (Engine.IsValueCreated) Engine.Value.Dispose();
    }
}
