using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

/// <summary>
/// The parameters of world time that only the presentation reads (partida/tiempo, parameters). Every decimal is
/// the exact value written in data, so that the boundaries of the validation are compared without rounding.
/// </summary>
public sealed record TimeSettings(
    Ratio DayRealSeconds,
    IReadOnlyList<DaySlot> Slots,
    Ratio SlotMinRealSeconds,
    IReadOnlyList<Ratio> Speeds,
    Ratio MaxStepRealSeconds,
    bool AutoPauseByDefault,
    int AutoPauseCooldownDays,
    int ResumeGuardMs,
    Ratio GuardNoticeSeconds,
    Ratio RealSpeedWindowSeconds,
    Ratio RealSpeedShowFraction,
    Ratio RealSpeedHideFraction,
    Ratio BalanceToleranceFraction);
