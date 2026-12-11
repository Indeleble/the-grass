using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.ClockRig;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

public sealed class RealSpeedMeterTests
{
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(3);

    private static TimeInput Choose(int speed) => new(TimeAction.ChooseSpeed, speed);

    private static TimeInput Space() => new(TimeAction.Toggle);

    /// <summary>A clock rig whose meter reads every frame.</summary>
    private sealed class MeterRig
    {
        public MeterRig(TimeSettings? settings = null)
        {
            Rig = new ClockRig(settings);
            Meter = new RealSpeedMeter(settings ?? Proposed(), Rig.Planner, Rig.Clock);
        }

        public ClockRig Rig { get; }

        public RealSpeedMeter Meter { get; }

        public TimeSpan Now => Rig.Time.Now;

        public RealSpeedText Text => Meter.Reading.Text;

        public void Frame(params TimeInput[] inputs)
        {
            Rig.Frame(inputs);
            Meter.Sample(Now);
        }

        public void Seconds(double seconds)
        {
            for (var i = 0; i < seconds * 60; i++)
            {
                Frame();
            }
        }

        /// <summary>Frames until one publishes a step: the next step starts in it.</summary>
        public void ToStepStart()
        {
            var published = Rig.Published.Count;
            while (Rig.Published.Count == published)
            {
                Frame();
            }
        }

        public static MeterRig Full(int speed, TimeSettings? settings = null)
        {
            var rig = new MeterRig(settings);
            rig.Frame(Choose(speed));
            rig.Seconds(12);
            return rig;
        }

        public static MeterRig Overloaded(int speed, double stepsPerFrame, TimeSettings? settings = null)
        {
            var rig = Full(speed, settings);
            rig.Rig.Runner.StepsPerFrame = stepsPerFrame;
            rig.Seconds(12);
            Assert.Equal(RealSpeedText.Value, rig.Text);
            return rig;
        }

        /// <summary>The runner is fast again and the indicator has not hidden yet.</summary>
        public static MeterRig RecoveringAtOneTimes()
        {
            // A long window keeps the indicator up for the steps that the test walks.
            var rig = Overloaded(OneTimes, 0.01, Proposed() with { RealSpeedWindowSeconds = Number("10") });
            rig.Rig.Runner.StepsPerFrame = 1;
            rig.ToStepStart();
            rig.ToStepStart();
            Assert.Equal(RealSpeedText.Value, rig.Text);
            return rig;
        }

        /// <summary>Walks to the frame where the effective state changes and returns its instant.</summary>
        public TimeSpan UntilEffect(TimeInput input)
        {
            var before = Rig.Planner.Effective;
            Frame(input);
            while (Rig.Planner.Effective == before)
            {
                Frame();
            }

            return Now;
        }

        /// <summary>No value until the window that started at <paramref name="effect"/> is full.</summary>
        public void AssertMeasuresFrom(TimeSpan effect, RealSpeedText meanwhile)
        {
            while (Now < effect + Window)
            {
                Assert.Null(Meter.RealSpeed);
                Assert.Equal(meanwhile, Text);
                Frame();
            }

            Assert.NotNull(Meter.RealSpeed);
        }
    }

    [Fact]
    public void Ca21_HalfTheBudgetAtFiftyTimes_RunsEveryStepAndShowsTwentyFive()
    {
        var rig = new MeterRig();
        rig.Frame(Choose(FiftyTimes));
        rig.Rig.Runner.StepsPerFrame = 1;
        var start = rig.Now;

        while (rig.Rig.Published.Count < 1_440)
        {
            rig.Frame();
            if (rig.Now >= start + Window + FrameLength)
            {
                Assert.InRange(rig.Meter.RealSpeed ?? 0, 24, 26);
                Assert.Equal(RealSpeedText.Value, rig.Text);
            }
        }

        Assert.Equal(Enumerable.Range(1, rig.Rig.Published.Count).Select(step => (long)step), rig.Rig.Published);
    }

    [Fact]
    public void Ca21b_TheThresholds_HaveHysteresis()
    {
        var indicator = new RealSpeedIndicator(Proposed());
        var shown = new List<bool>();
        var now = TimeSpan.Zero;

        foreach (var realSpeed in new[] { 45.5, 45, 44.5, 47, 47.5, 47.6 })
        {
            indicator.Evaluate(now += TimeSpan.FromSeconds(1), realSpeed, new Ratio(50, 1));
            shown.Add(indicator.Reading.Text == RealSpeedText.Value);
        }

        Assert.Equal([false, false, true, true, true, false], shown);
    }

    [Theory]
    [InlineData(30, 40)] // Always shown, with another number every frame.
    [InlineData(40, 49)] // Across both thresholds every frame.
    public void Ca21b_TheText_ChangesAtMostTwiceASecond(double first, double second)
    {
        var indicator = new RealSpeedIndicator(Proposed());
        var changes = new List<TimeSpan>();
        var previous = indicator.Reading;

        for (var frame = 0; frame < 600; frame++)
        {
            var now = frame * FrameLength;
            indicator.Evaluate(now, (frame % 2 == 0 ? first : second) + (frame % 7 * 0.01), new Ratio(50, 1));
            if (indicator.Reading != previous)
            {
                changes.Add(now);
                previous = indicator.Reading;
            }
        }

        Assert.NotEmpty(changes);
        Assert.All(
            Enumerable.Range(2, Math.Max(0, changes.Count - 2)),
            i => Assert.True(changes[i] - changes[i - 2] >= TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("3")]
    [InlineData("10")]
    public void Ca21c_AWholeDayAtOneTimesWithoutOverload_ReadsOne(string window)
    {
        var rig = new MeterRig(Proposed() with { RealSpeedWindowSeconds = Number(window) });
        rig.Frame(Choose(OneTimes));
        var values = new List<double>();

        while (rig.Rig.Published.Count < 1_440)
        {
            rig.Frame();
            Assert.Equal(RealSpeedText.Hidden, rig.Text);
            if (rig.Meter.RealSpeed is { } value)
            {
                values.Add(value);
            }
        }

        Assert.NotEmpty(values);
        Assert.All(values, value => Assert.InRange(value, 0.98, 1.0));
    }

    [Fact]
    public void Ca21da_ChangingSpeedWithoutIndicator_ShowsNothingUntilTheWindowIsFull()
    {
        var rig = MeterRig.Full(FiveTimes);

        var effect = rig.UntilEffect(Choose(FiftyTimes));

        rig.AssertMeasuresFrom(effect, RealSpeedText.Hidden);
    }

    [Fact]
    public void Ca21db_ChangingSpeedWithTheIndicator_ShowsMeasuring()
    {
        var rig = MeterRig.Overloaded(FiveTimes, 0.05);

        var effect = rig.UntilEffect(Choose(FiftyTimes));

        rig.AssertMeasuresFrom(effect, RealSpeedText.Measuring);
    }

    [Fact]
    public void Ca21dc_Pausing_HidesTheIndicatorWhenThePauseTakesEffect()
    {
        var rig = MeterRig.Overloaded(FiveTimes, 0.05);
        rig.Frame(Space());

        while (rig.Rig.Planner.Effective.Run == TimeRunState.Running)
        {
            Assert.NotEqual(RealSpeedText.Hidden, rig.Text);
            rig.Frame();
        }

        Assert.Equal(RealSpeedText.Hidden, rig.Text);
        rig.Seconds(5);
        Assert.Equal(RealSpeedText.Hidden, rig.Text);
        Assert.Null(rig.Meter.RealSpeed);
    }

    [Fact]
    public void Ca21dd_ResumingWithTheIndicatorBefore_ShowsMeasuring()
    {
        var rig = MeterRig.Overloaded(FiveTimes, 0.05);
        rig.UntilEffect(Space());
        rig.Seconds(1);

        var effect = rig.UntilEffect(Space());

        rig.AssertMeasuresFrom(effect, RealSpeedText.Measuring);
    }

    [Fact]
    public void Ca21de_TheWindowStartsWhenTheChangeTakesEffect_NotWhenAsked()
    {
        var rig = MeterRig.Full(OneTimes);
        rig.ToStepStart();

        var effect = rig.UntilEffect(Choose(FiftyTimes));

        rig.AssertMeasuresFrom(effect, RealSpeedText.Hidden);
    }

    [Theory]
    [InlineData(false)] // (f) key 3 and then key 1.
    [InlineData(true)] // (g) Space twice.
    public void Ca21dfg_AnAnnulledAction_DoesNotRestartTheWindow(bool space)
    {
        var rig = MeterRig.RecoveringAtOneTimes();
        var published = rig.Rig.Published.Count;

        rig.Frame(space ? Space() : Choose(FiftyTimes));
        rig.Frame();
        rig.Frame();
        rig.Frame(space ? Space() : Choose(OneTimes));

        while (rig.Rig.Published.Count < published + 2)
        {
            Assert.NotEqual(RealSpeedText.Measuring, rig.Text);
            Assert.NotNull(rig.Meter.RealSpeed);
            rig.Frame();
        }
    }

    [Fact]
    public void Ca21dh_ChoosingTheEffectiveSpeed_DoesNotRestartTheWindow()
    {
        var rig = MeterRig.Full(OneTimes);

        rig.Frame(Choose(OneTimes));

        Assert.NotNull(rig.Meter.RealSpeed);
    }
}
