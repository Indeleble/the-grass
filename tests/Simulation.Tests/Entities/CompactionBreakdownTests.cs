using System;
using System.Linq;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

/// <summary>
/// Where the time of a compaction goes (TD-117 and TD-118, story entidades 016). They time the machine, so
/// they are explicit. Build in Release and run the test executable with
/// <c>-explicit only -class TheGrass.Simulation.Tests.Entities.CompactionBreakdownTests -showLiveOutput</c>.
/// The index cases replay what <c>IdIndex</c> and <c>OwnerIndex</c> do when rows are removed, one phase at a
/// time, because the real code cannot be timed by parts.
/// </summary>
public sealed class CompactionBreakdownTests(ITestOutputHelper output)
{
    public enum Removal
    {
        StorageOfIds,
        StorageOfMarks,
        ReferenceLoop,
    }

    public enum IdPhase
    {
        ReadIds,
        RemoveMarked,
        RewriteSurvivors,
        Both,
    }

    public enum OwnerPhase
    {
        UnlinkMarked,
        RemoveFromOwnerColumn,
        Both,
    }

    public static readonly TheoryData<int, Removal> RemovalCases = new MatrixTheoryData<int, Removal>(
        [1_000, 100_000, 1_000_000], Enum.GetValues<Removal>());

    public static readonly TheoryData<int, IdPhase> IdCases = new MatrixTheoryData<int, IdPhase>(
        [1_000, 100_000, 1_000_000], Enum.GetValues<IdPhase>());

    public static readonly TheoryData<int, OwnerPhase> OwnerCases = new MatrixTheoryData<int, OwnerPhase>(
        [1_000, 100_000, 1_000_000], Enum.GetValues<OwnerPhase>());

    // TD-117: the cost of the removal loop on its own, against a plain loop over an array.
    [Theory(Explicit = true)]
    [MemberData(nameof(RemovalCases))]
    public void RemoveRows_CostPerRow(int rows, Removal removal) =>
        Report($"RemoveRows {removal}, {rows} rows", MeasureRemoval(rows, removal));

    // TD-118: what the dictionary of the id index costs, by phase.
    [Theory(Explicit = true)]
    [MemberData(nameof(IdCases))]
    public void IdIndex_RemovalPhases_CostPerRow(int rows, IdPhase phase) =>
        Report($"IdIndex {phase}, {rows} rows", MeasureIdPhase(rows, phase));

    // TD-118: what the lists of the owner index cost, by phase.
    [Theory(Explicit = true)]
    [MemberData(nameof(OwnerCases))]
    public void OwnerIndex_RemovalPhases_CostPerRow(int rows, OwnerPhase phase) =>
        Report($"OwnerIndex {phase}, {rows} rows", MeasureOwnerPhase(rows, phase));

    private static double[] MeasureRemoval(int rows, Removal removal) =>
        throw new NotImplementedException($"{rows} {removal}");

    private static double[] MeasureIdPhase(int rows, IdPhase phase) =>
        throw new NotImplementedException($"{rows} {phase}");

    private static double[] MeasureOwnerPhase(int rows, OwnerPhase phase) =>
        throw new NotImplementedException($"{rows} {phase}");

    private void Report(string what, double[] nsPerRow)
    {
        var median = nsPerRow.Order().ElementAt(nsPerRow.Length / 2);
        output.WriteLine($"{what}: median {median:F2} ns/row (min {nsPerRow.Min():F2}, max {nsPerRow.Max():F2})");
    }
}
