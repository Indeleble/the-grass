using System;
using TheGrass.ModApi;

namespace TheGrass.TestMods;

/// <summary>Does what it is given on every step.</summary>
public sealed class ProbeMod(Action<AnnouncementInfo> onStep) : IMod
{
    public void Initialize(IModSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        setup.Subscribe(Announcement.Step, onStep);
    }
}

/// <summary>Does what it is given on every step and then, on the steps it is told to, throws.</summary>
public sealed class ThrowingStepMod(Action<AnnouncementInfo> beforeThrowing, Func<AnnouncementInfo, bool> fails) : IMod
{
    public void Initialize(IModSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        setup.Subscribe(Announcement.Step, info =>
        {
            beforeThrowing(info);
            if (fails(info))
            {
                throw new InvalidOperationException("The test mod fails on this step.");
            }
        });
    }
}

/// <summary>Counts the steps it is told of, and keeps the count in its section of the save.</summary>
public sealed class CounterMod(Action<string>? calls = null, string name = "") : IMod, IModSaveHook
{
    public long Count { get; set; }

    public int StateVersion { get; set; } = 1;

    /// <summary>The version <see cref="Load"/> was last given, or 0.</summary>
    public int LoadedVersion { get; private set; }

    public bool FailsToSave { get; set; }

    public void Initialize(IModSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        calls?.Invoke($"{name} Initialize");
        setup.Subscribe(Announcement.Step, _ => Count++);
        setup.RegisterSaveHook(this);
    }

    public byte[] Save() => FailsToSave
        ? throw new InvalidOperationException("The test mod cannot save.")
        : BitConverter.GetBytes(Count);

    public void Load(int stateVersion, ReadOnlySpan<byte> data)
    {
        calls?.Invoke($"{name} Load");
        if (stateVersion > StateVersion)
        {
            throw new NotSupportedException($"The test mod does not read state version {stateVersion}.");
        }

        LoadedVersion = stateVersion;
        Count = BitConverter.ToInt64(data);
    }
}

/// <summary>Registers two save hooks, which is one too many.</summary>
public sealed class TwoHooksMod : IMod, IModSaveHook
{
    public int StateVersion => 1;

    public void Initialize(IModSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        setup.RegisterSaveHook(this);
        setup.RegisterSaveHook(this);
    }

    public byte[] Save() => [];

    public void Load(int stateVersion, ReadOnlySpan<byte> data)
    {
    }
}

/// <summary>Cannot start.</summary>
public sealed class ThrowingInitializeMod : IMod
{
    public void Initialize(IModSetup setup) => throw new NotSupportedException("The test mod cannot start.");
}
