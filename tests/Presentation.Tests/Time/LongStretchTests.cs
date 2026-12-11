using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.ClockRig;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

public sealed class LongStretchTests
{
    private const int Tenth = 0;
    private const int Quarter = 1;
    private const double FrameSeconds = 1.0 / 60;

    // F1 with a day of 600 s and steps of 60 s.
    private const double TenthStepSeconds = 600.0 / 1_440 * 10;
    private const double QuarterStepSeconds = 600.0 / 1_440 * 4;
    private const double AdaptiveStepSeconds = 15;

    private static TimeInput Choose(int speed) => new(TimeAction.ChooseSpeed, speed);

    private static TimeInput Space() => new(TimeAction.Toggle);

    private static AdaptiveMode Adaptive(ClockRig rig) => new(rig.Planner, Number("4"), Number("600"));

    private static StretchProgress Progress(ClockRig rig) => rig.Clock.ProgressAt(rig.Time.Now);

    /// <returns>Frames until one more step is published.</returns>
    private static int FramesToPublish(ClockRig rig)
    {
        var published = rig.Published.Count;
        var frames = 0;
        while (rig.Published.Count == published)
        {
            rig.Frame();
            frames++;
        }

        return frames;
    }

    /// <summary>A clock in the middle of a long stretch, at 0.1x or braked by the adaptive mode.</summary>
    private static (ClockRig Rig, double StepSeconds) MidStretch(bool adaptive)
    {
        var rig = new ClockRig();
        if (adaptive)
        {
            Adaptive(rig).Follow(isWalking: true);
        }

        rig.Resume(adaptive ? OneTimes : Tenth);
        rig.Frames(121);
        return (rig, adaptive ? AdaptiveStepSeconds : TenthStepSeconds);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CaB0211_PausingALongStretch_FreezesTheFractionInTheFrameOfTheAction(bool adaptive)
    {
        var (rig, stepSeconds) = MidStretch(adaptive);

        rig.Frame(Space());
        var frozen = Progress(rig);
        rig.Frames(2_000);

        Assert.Equal(TimeRunState.Paused, rig.Planner.Effective.Run);
        Assert.Equal(frozen, Progress(rig));
        Assert.InRange(frozen.Fraction, (2 / stepSeconds) - 0.01, (2 / stepSeconds) + 0.01);
        Assert.Empty(rig.Published);

        rig.Frame(Space());
        Assert.Equal(frozen.Fraction, Progress(rig).Fraction, 0.001);

        var rest = (1 - frozen.Fraction) * stepSeconds / FrameSeconds;
        Assert.InRange(FramesToPublish(rig), rest - 2, rest + 2);
        Assert.Equal([1L], rig.Runner.Run.Take(1));
    }

    [Fact]
    public void CaB0212_ChangingSpeedInALongStretch_RescalesWhatIsLeft()
    {
        var (rig, _) = MidStretch(adaptive: false);
        var before = Progress(rig).Fraction;

        rig.Frame(Choose(Quarter));
        var after = Progress(rig).Fraction;

        Assert.Equal(before + (FrameSeconds / TenthStepSeconds), after, 0.001);
        var rest = (1 - after) * QuarterStepSeconds / FrameSeconds;
        Assert.InRange(FramesToPublish(rig), rest - 2, rest + 2);
    }

    [Fact]
    public void CaB0212_ResumingAtAnotherSpeed_RescalesWhatIsLeft()
    {
        var (rig, _) = MidStretch(adaptive: false);
        rig.Frame(Space());
        var frozen = Progress(rig).Fraction;

        rig.Frame(Choose(Quarter));

        var rest = (1 - frozen) * QuarterStepSeconds / FrameSeconds;
        Assert.InRange(FramesToPublish(rig), rest - 2, rest + 2);
    }

    [Fact]
    public void CaB0212_EnteringAndLeavingTheAdaptiveMode_RescalesWhatIsLeft()
    {
        var rig = new ClockRig();
        var mode = Adaptive(rig);
        rig.Resume();
        rig.Frames(21);
        var before = Progress(rig);

        mode.Follow(isWalking: true);
        rig.Frames(300);
        var braked = Progress(rig);

        // A step at 1x by day lasts 600 / 13.28 / 60 s. The frame that brakes still counts at that pace.
        const double dayStepSeconds = 600.0 / 13.28 / 60;
        Assert.Equal(before.Step, braked.Step);
        Assert.Equal(
            before.Fraction + (FrameSeconds / dayStepSeconds) + (299 * FrameSeconds / AdaptiveStepSeconds),
            braked.Fraction,
            0.001);

        mode.Follow(isWalking: false);
        rig.Frame();
        Assert.InRange(Progress(rig).Fraction - braked.Fraction, 0, 0.05);

        var rest = (1 - Progress(rig).Fraction) * dayStepSeconds / FrameSeconds;
        Assert.InRange(FramesToPublish(rig), rest - 2, rest + 2);
        Assert.Equal(Enumerable.Range(1, rig.Runner.Run.Count).Select(step => (long)step), rig.Runner.Run);
    }

    [Fact]
    public void CaB0212_AShortStretch_StillWaitsForItsEnd()
    {
        var rig = new ClockRig();
        rig.Resume();
        rig.Frames(10);

        rig.Frame(Choose(FiftyTimes));

        Assert.Equal(OneTimes, rig.Planner.Effective.ChosenSpeed);
    }

    [Fact]
    public void CaB0213_TheAdaptiveMode_OnlyChangesTheStepsPerRealSecond()
    {
        var rig = new ClockRig();
        var mode = Adaptive(rig);
        rig.Resume();
        rig.Frames(2);

        mode.Follow(isWalking: true);
        rig.Frame();

        Assert.True(mode.IsBraking);
        Assert.Equal(new Ratio(1, 36), rig.Planner.EffectiveSpeed);
        Assert.Equal(OneTimes, rig.Planner.ChosenSpeed);
        FramesToPublish(rig);
        Assert.InRange(FramesToPublish(rig), 899, 901);

        mode.Follow(isWalking: false);

        Assert.False(mode.IsBraking);
        Assert.Equal(new Ratio(1, 1), rig.Planner.EffectiveSpeed);
    }

    [Fact]
    public void CaB0213_DisabledOrAlreadySlower_ItDoesNotBrake()
    {
        var rig = new ClockRig();
        var mode = Adaptive(rig);
        rig.Resume();

        mode.IsEnabled = false;
        mode.Follow(isWalking: true);
        Assert.Equal(new Ratio(1, 1), rig.Planner.EffectiveSpeed);

        // 4 world seconds per real second are 1/36x: faster than the 1/72x that N = 2 gives, slower than 0.1x.
        mode.IsEnabled = true;
        rig.Frame(Choose(Tenth));
        FramesToPublish(rig);
        rig.Frame();
        Assert.Equal(new Ratio(1, 36), rig.Planner.EffectiveSpeed);
    }

    [Fact]
    public void CaB0213_TheRealSpeed_IsComparedWithTheAdaptiveOne()
    {
        var rig = new ClockRig();
        var mode = Adaptive(rig);
        var meter = new RealSpeedMeter(Proposed(), rig.Planner, rig.Clock);
        rig.Resume();
        rig.Frames(10);
        mode.Follow(isWalking: true);

        for (var frame = 0; frame < 600; frame++)
        {
            rig.Frame();
            meter.Sample(rig.Time.Now);
        }

        Assert.Equal(1.0 / 36, meter.RealSpeed ?? 0, 0.0005);
        Assert.Equal(RealSpeedText.Hidden, meter.Reading.Text);
    }

    [Theory]
    [InlineData(23)]
    [InlineData(10)]
    public void Ca53_ChangingSpeed_DoesNotMakeThePhaseJumpAndPauseHoldsIt(int hour)
    {
        var rig = new ClockRig(startSecondOfDay: hour * 3_600);
        rig.Resume();
        rig.Frames(30);

        // The largest advance of one frame at either speed: by night 1x runs faster than 5x.
        var previous = rig.Clock.AdvancedWorldSeconds(rig.Time.Now);
        rig.Frame();
        var oneTimes = rig.Clock.AdvancedWorldSeconds(rig.Time.Now) - previous;
        var frame = Math.Max(oneTimes, 86_400 / (600.0 / 5) * FrameSeconds);
        previous += oneTimes;

        for (var i = 0; i < 200; i++)
        {
            rig.Frame(i == 0 ? [Choose(FiveTimes)] : []);
            var phase = rig.Clock.AdvancedWorldSeconds(rig.Time.Now);
            Assert.InRange(phase - previous, 0, frame + 0.01);
            previous = phase;
        }

        rig.Frame(Space());
        rig.Frames(60);
        var paused = rig.Clock.AdvancedWorldSeconds(rig.Time.Now);
        rig.Frames(600);

        Assert.Equal(paused, rig.Clock.AdvancedWorldSeconds(rig.Time.Now));
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(5, 0.5)]
    [InlineData(10, 1)]
    [InlineData(25, 1)]
    public void Ca53_TheFraction_StaysBetweenZeroAndOne(int now, double expected) =>
        Assert.Equal(
            expected,
            InterpolationFraction.At(TimeSpan.FromSeconds(now), TimeSpan.Zero, TimeSpan.FromSeconds(10)));
}
