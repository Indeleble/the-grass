using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// What a process may read about the step being run (ADR-0002 D2). What changes between phases is fixed by
/// partida/tiempo, rule 12.
/// </summary>
/// <param name="Step">Number of the step being run, counted from 1.</param>
/// <param name="StepSeconds">World seconds of the step, which per step processes apply.</param>
/// <param name="StartDate">Date and time when the step started, the same in every phase.</param>
/// <param name="Date">Date and time the phase reads: the start of the step until phase 4, its end after.</param>
/// <param name="CompletedSteps">Step counter as the phase reads it: it includes this step from phase 3.</param>
/// <param name="NaturalDays">Natural days that <paramref name="CompletedSteps"/> are worth.</param>
/// <param name="ClosesDay">True if the step ends at 24:00.</param>
/// <param name="Announcement">
/// The day close that time announces, from phase 3 of the step that closes it. A deferred daily step also reads,
/// in phase 3, the one of the day it was waiting for; no other phase of that later step does.
/// </param>
public readonly record struct StepContext(
    long Step,
    long StepSeconds,
    WorldDate StartDate,
    WorldDate Date,
    long CompletedSteps,
    Ratio NaturalDays,
    bool ClosesDay,
    DayAnnouncement? Announcement = null);
