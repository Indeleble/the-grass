using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.Presentation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>Story bucle-y-hash 015: CA-30, CA-31, CA-32, CA-35, CA-35b, CA-35c and CA-21e.</summary>
public class TimeSettingsValidatorTests
{
    private const int ManySteps = 10_000;

    [Fact]
    public void ProposedData_IsAccepted() => Assert.Empty(Validate(Proposed()));

    [Theory]
    [InlineData("22:00-6:00:0.06 6:00-12:00:1 13:00-22:00:1", "12:00")] // CA-30a: an hour short
    [InlineData("22:00-6:00:0.06 6:00-13:00:1 12:00-21:00:1 21:00-22:00:1", "12:00")] // CA-30b: overlap
    public void Ca30_SlotsThatDoNotCoverTheDayOnce_NameTheSlot(string slots, string named)
    {
        var error = Assert.Single(Validate(Proposed() with { Slots = Slots(slots) }, maxStepsPerSecond: ManySteps));

        Assert.Equal("day_bands", error.Parameter);
        Assert.Contains(named, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0:00-0:24:1 0:24-24:00:1")] // CA-30c: 24 minutes
    [InlineData("0:00-12:00:0.9 12:00-24:00:0.9")] // CA-30d: no slot of weight 1
    public void Ca30_ASlotTooShortOrNoReferenceWeight_IsRejected(string slots)
    {
        var errors = Validate(Proposed() with { Slots = Slots(slots) }, maxStepsPerSecond: ManySteps);

        Assert.Equal("day_bands", Assert.Single(errors).Parameter);
    }

    [Theory]
    [InlineData("7:15", false)]
    [InlineData("7:30", true)]
    public void Ca30e_ALimitMustBeAMultipleOfTheWorldStep(string limit, bool accepted)
    {
        var settings = Proposed() with
        {
            DayRealSeconds = Number("60"),
            MaxStepRealSeconds = Number("2"),
            Slots = Slots($"0:00-{limit}:1 {limit}-24:00:1"),
        };

        var errors = Validate(settings, worldStepSeconds: 1_800, maxStepsPerSecond: ManySteps);

        Assert.Equal(accepted, errors.Count == 0);
        Assert.All(errors, error => Assert.Equal("day_bands", error.Parameter));
    }

    [Theory]
    [InlineData("11:01", true)] // lasts 1.0012 s
    [InlineData("10:59", false)] // lasts 0.9957 s
    public void Ca30f_ASlotMustLastTheMinimumRealTime(string end, bool accepted)
    {
        var settings = Proposed() with { DayRealSeconds = Number("60"), Slots = Slots($"0:00-{end}:0.02 {end}-24:00:1") };

        var errors = Validate(settings, maxStepsPerSecond: ManySteps);

        Assert.Equal(accepted, errors.All(error => error.Parameter != "day_bands"));
    }

    [Fact]
    public void Ca30_AHalfHourSlotOfWeightOne_IsAccepted() =>
        Assert.Empty(Validate(Proposed() with { Slots = Slots("0:00-0:30:1 0:30-24:00:1") }, maxStepsPerSecond: ManySteps));

    [Theory]
    [InlineData("0", false)]
    [InlineData("0.019", false)]
    [InlineData("1.01", false)]
    [InlineData("0.02", true)]
    [InlineData("1", true)]
    public void Ca31_TheWeightOfASlot_IsBounded(string weight, bool accepted)
    {
        var settings = Proposed() with { Slots = Slots($"0:00-12:00:{weight} 12:00-24:00:1") };

        var errors = Validate(settings, maxStepsPerSecond: ManySteps);

        Assert.Equal(accepted, errors.Count == 0);
        Assert.All(errors, error => Assert.Contains("00:00", error.Message, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("0.1 0.25 50 5 1")]
    [InlineData("1 5")]
    [InlineData("0.1 0.25 1 5 25 50")]
    [InlineData("0.1 1 1 5 50")]
    [InlineData("0.1 0.25 2 5 25")]
    [InlineData("0.1 0.25 1 5 101")]
    [InlineData("0 0.25 1 5 50")]
    [InlineData("0.099 0.25 1 5 50")]
    public void Ca32_SpeedsThatBreakTheirRules_AreRejected(string speeds)
    {
        var errors = Validate(Proposed() with { Speeds = Numbers(speeds) }, maxStepsPerSecond: ManySteps);

        Assert.Equal("speeds", Assert.Single(errors).Parameter);
    }

    [Fact]
    public void Ca32_FiveIncreasingSpeedsWithOne_AreAccepted() =>
        Assert.Empty(Validate(Proposed() with { Speeds = Numbers("0.1 1 2.5 10 100") }, maxStepsPerSecond: ManySteps));

    [Theory]
    [InlineData("0.1 0.25 1 5 50", true)] // 120 steps per second exactly
    [InlineData("0.1 0.25 1 5 50.02", false)]
    public void Ca35b_TheMaximumOfStepsPerSecond_IsComparedExactly(string speeds, bool accepted)
    {
        var settings = Proposed() with { Speeds = Numbers(speeds), Slots = Slots("0:00-24:00:1") };

        var errors = Validate(settings, maxStepsPerSecond: 120);

        Assert.Equal(accepted, errors.Count == 0);
        Assert.All(errors, error => Assert.Equal("speeds", error.Parameter));
        Assert.All(errors, error => Assert.Contains("max_steps_per_s", error.Message, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("59", false)]
    [InlineData("60", true)]
    [InlineData("900", true)]
    [InlineData("901", false)]
    public void Ca35_TheRealLengthOfADay_IsBounded(string seconds, bool accepted)
    {
        var settings = Proposed() with { DayRealSeconds = Number(seconds), Slots = Slots("0:00-24:00:1") };

        var errors = Validate(settings, maxStepsPerSecond: ManySteps);

        Assert.Equal(accepted, errors.Count == 0);
        Assert.All(errors, error => Assert.Equal("day_real_s", error.Parameter));
    }

    [Theory]
    [InlineData("900", "max_step_real_s")] // 1.13 s per step
    [InlineData("60", "speeds")] // 1200 steps per second at 50x
    public void Ca35_ADayInRange_CanStillBreakTheLatencyOrTheRate(string seconds, string parameter)
    {
        var errors = Validate(Proposed() with { DayRealSeconds = Number(seconds) }, maxStepsPerSecond: 300);

        Assert.Contains(errors, error => error.Parameter == parameter);
    }

    [Theory]
    [InlineData("0:00-15:00:1 15:00-24:00:0.02", true)] // 0.988 s per step
    [InlineData("0:00-14:30:1 14:30-24:00:0.02", false)] // 1.021 s per step
    public void Ca21e_AStepAtOneTimesOrFaster_LastsAtMostTheBound(string slots, bool accepted)
    {
        var settings = Proposed() with { DayRealSeconds = Number("900"), Slots = Slots(slots) };

        var errors = Validate(settings, maxStepsPerSecond: ManySteps);

        Assert.Equal(accepted, errors.Count == 0);
        Assert.All(errors, error => Assert.Equal("max_step_real_s", error.Parameter));
    }

    [Theory]
    [InlineData("720", true)] // 0.5 s exactly
    [InlineData("721", false)]
    public void Ca21e_TheLatencyBoundary_IsExact(string seconds, bool accepted)
    {
        var settings = Proposed() with
        {
            DayRealSeconds = Number(seconds),
            MaxStepRealSeconds = Number("0.5"),
            Slots = Slots("0:00-24:00:1"),
        };

        Assert.Equal(accepted, Validate(settings, maxStepsPerSecond: ManySteps).Count == 0);
    }

    // Slow speeds have long steps by design (ADR-0002 D9): they are not checked.
    [Fact]
    public void Ca21e_SlowSpeeds_AreNotBoundByTheLatency() => Assert.Empty(Validate(Proposed()));

    [Theory]
    [InlineData("balance_tolerance_frac", "0.005", true)]
    [InlineData("balance_tolerance_frac", "0.004", false)]
    [InlineData("balance_tolerance_frac", "0.05", true)]
    [InlineData("balance_tolerance_frac", "0.051", false)]
    [InlineData("real_speed_window_s", "1", true)]
    [InlineData("real_speed_window_s", "0.999", false)]
    [InlineData("real_speed_window_s", "10", true)]
    [InlineData("real_speed_window_s", "10.001", false)]
    [InlineData("slot_min_real_s", "0.5", true)]
    [InlineData("slot_min_real_s", "0.499", false)]
    [InlineData("slot_min_real_s", "5", true)]
    [InlineData("slot_min_real_s", "5.001", false)]
    [InlineData("auto_pause_cooldown_days", "0", true)]
    [InlineData("auto_pause_cooldown_days", "-1", false)]
    [InlineData("auto_pause_cooldown_days", "15", true)]
    [InlineData("auto_pause_cooldown_days", "16", false)]
    [InlineData("resume_guard_ms", "0", true)]
    [InlineData("resume_guard_ms", "-1", false)]
    [InlineData("resume_guard_ms", "2000", true)]
    [InlineData("resume_guard_ms", "2001", false)]
    [InlineData("max_step_real_s", "0.5", false)] // below the 0.753 s of the proposed slots
    [InlineData("max_step_real_s", "0.499", false)]
    [InlineData("max_step_real_s", "2", true)]
    [InlineData("max_step_real_s", "2.001", false)]
    [InlineData("guard_notice_s", "1", true)]
    [InlineData("guard_notice_s", "0.999", false)]
    [InlineData("guard_notice_s", "5", true)]
    [InlineData("guard_notice_s", "5.001", false)]
    public void Ca35c_EachParameter_IsBoundedAndNamed(string parameter, string value, bool accepted)
    {
        var errors = Validate(With(Proposed(), parameter, value));

        Assert.Equal(accepted, errors.Count == 0);
        Assert.All(errors, error => Assert.Equal(parameter, error.Parameter));
    }

    [Theory]
    [InlineData("0.5", "0.95", null)]
    [InlineData("0.95", "0.99", null)]
    [InlineData("0.9", "0.94", null)]
    [InlineData("0.92", "0.95", null)]
    [InlineData("0.9", "0.93", null)]
    [InlineData("0.9", "0.929", "real_speed_hide_frac")]
    [InlineData("0.49", "0.95", "real_speed_show_frac")]
    [InlineData("0.96", "0.99", "real_speed_show_frac")]
    [InlineData("0.9", "0.991", "real_speed_hide_frac")]
    [InlineData("0.9", "0.92", "real_speed_hide_frac")]
    [InlineData("0.95", "0.9", "real_speed_hide_frac")]
    public void Ca35c_TheTwoRealSpeedThresholds_AreCheckedAsAPair(string show, string hide, string? rejected)
    {
        var errors = Validate(Proposed() with { RealSpeedShowFraction = Number(show), RealSpeedHideFraction = Number(hide) });

        Assert.Equal(rejected is null ? [] : [rejected], errors.Select(error => error.Parameter));
    }

    [Fact]
    public void ADecimalWithMoreThanThreePlaces_IsRejected()
    {
        var errors = Validate(Proposed() with { GuardNoticeSeconds = Number("2.0001") });

        Assert.Equal("guard_notice_s", Assert.Single(errors).Parameter);
    }

    [Fact]
    public void EveryDefect_IsReportedInOnePass()
    {
        var errors = Validate(Proposed() with { ResumeGuardMs = -1, GuardNoticeSeconds = Number("9"), Speeds = Numbers("1 5") });

        Assert.Equal(["guard_notice_s", "resume_guard_ms", "speeds"], errors.Select(error => error.Parameter).Order());
    }

    private static IReadOnlyList<TimeSettingsError> Validate(
        TimeSettings settings, int worldStepSeconds = StepSeconds, int maxStepsPerSecond = 2_400) =>
        TimeSettingsValidator.Validate(settings, worldStepSeconds, maxStepsPerSecond);

    private static TimeSettings With(TimeSettings settings, string parameter, string value)
    {
        int Whole() => int.Parse(value, CultureInfo.InvariantCulture);
        return parameter switch
        {
            "balance_tolerance_frac" => settings with { BalanceToleranceFraction = Number(value) },
            "real_speed_window_s" => settings with { RealSpeedWindowSeconds = Number(value) },
            "slot_min_real_s" => settings with { SlotMinRealSeconds = Number(value) },
            "auto_pause_cooldown_days" => settings with { AutoPauseCooldownDays = Whole() },
            "resume_guard_ms" => settings with { ResumeGuardMs = Whole() },
            "max_step_real_s" => settings with { MaxStepRealSeconds = Number(value) },
            "guard_notice_s" => settings with { GuardNoticeSeconds = Number(value) },
            _ => throw new ArgumentOutOfRangeException(nameof(parameter)),
        };
    }
}
