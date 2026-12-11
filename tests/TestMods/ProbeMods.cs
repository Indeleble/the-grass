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

/// <summary>Cannot start.</summary>
public sealed class ThrowingInitializeMod : IMod
{
    public void Initialize(IModSetup setup) => throw new NotSupportedException("The test mod cannot start.");
}
