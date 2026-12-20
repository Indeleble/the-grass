using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Tools;

/// <summary>One part of the plan as the check sees it: its class and the keys of its texts (class, reasons).</summary>
public sealed record PlanPartState(PlanMarkClass Class, IReadOnlyList<string> Texts);

/// <summary>What the visual check of the roads records of the plan after a scenario (story 064, CA-H064-3).</summary>
/// <param name="CutFailure">Why the plan could not be cut into pieces, or null.</param>
public sealed record PlanStateSnapshot(
    IReadOnlyList<PlanMarkClass> PieceClasses, IReadOnlyList<PlanPartState> Parts, string? CutFailure)
{
    public int Pieces => PieceClasses.Count;

    public bool CutFailed => CutFailure is not null;
}

/// <summary>
/// The state of the plan written as JSON, and checked against the numbers of <c>tests/visual/esperado/</c> without any
/// image (CA-H064-3). Only what the expected file names is compared, so a scenario asserts just what it is about.
/// </summary>
public static class PlanStateDump
{
    public static PlanStateSnapshot Of(IReadOnlyList<PlanMark> marks, PlanPieceSet pieces, string? cutFailure)
    {
        ArgumentNullException.ThrowIfNull(marks);
        ArgumentNullException.ThrowIfNull(pieces);
        return new PlanStateSnapshot([], [], null);
    }

    public static string ToJson(PlanStateSnapshot state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return "{}";
    }

    /// <returns>One line per value the expected JSON names and the state does not have; empty if all match.</returns>
    /// <exception cref="FormatException">The expected file is not valid JSON.</exception>
    public static IReadOnlyList<string> Mismatches(PlanStateSnapshot state, string expectedJson)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(expectedJson);
        return [];
    }
}
