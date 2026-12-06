using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The stages of a life, in order (ciclo-de-vida, F1).</summary>
public enum LifeStageId
{
    Childhood,
    Adolescence,
    Adulthood,
    Maturity,
    OldAge,
}

/// <summary>A stage and how much work it can do, from 0 to 1.</summary>
public sealed record LifeStage(LifeStageId Id, Ratio WorkCapacity);

/// <summary>A point of a table by age: the table is read by linear interpolation.</summary>
public sealed record AgePoint(Ratio AgeYears, Ratio Value);

/// <summary>How health moves the risk of death (F2).</summary>
public sealed record HealthRisk(Ratio ReferencePoints, Ratio Slope, Ratio FactorMin, Ratio FactorMax);

/// <summary>Forming pairs (F4).</summary>
public sealed record PairRules(
    Ratio FormationRatePerYear, Ratio MinAgeYears, Ratio MaxAgeGapYears, Ratio WidowhoodWaitYears);

/// <summary>Conception, gestation and the wait after a birth (F5).</summary>
public sealed record ConceptionRules(Ratio RatePerYear, Ratio GestationNaturalDays, Ratio PostpartumWaitYears);

/// <summary>The tree that grows where a settler dies (F7). The species are text ids of vegetation.</summary>
public sealed record FuneraryRules(Ratio MinViability, IReadOnlyList<string> Species);

/// <summary>The relative weights, not percentages, of the three orientations of a new settler.</summary>
public sealed record OrientationWeights(Ratio Heterosexual, Ratio Homosexual, Ratio Bisexual);

/// <summary>The given names of the three lists. They are proper names: the same in every language.</summary>
public sealed record SettlerNames(
    IReadOnlyList<string> Female, IReadOnlyList<string> Male, IReadOnlyList<string> Neutral) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteTexts(Female);
        writer.WriteTexts(Male);
        writer.WriteTexts(Neutral);
    }
}

/// <summary>How the parts of the definition write themselves into the hash of the content.</summary>
internal static class LifecycleHashing
{
    internal static void WriteRatio(this ContentHashWriter writer, Ratio value)
    {
        writer.WriteInteger(value.Numerator);
        writer.WriteInteger(value.Denominator);
    }

    internal static void WriteTexts(this ContentHashWriter writer, IReadOnlyList<string> texts)
    {
        writer.WriteInteger(texts.Count);
        foreach (var text in texts)
        {
            writer.WriteText(text);
        }
    }

    internal static void WriteRatios(this ContentHashWriter writer, params Ratio[] values)
    {
        foreach (var value in values)
        {
            writer.WriteRatio(value);
        }
    }

    internal static void WritePoints(this ContentHashWriter writer, IReadOnlyList<AgePoint> points)
    {
        writer.WriteInteger(points.Count);
        foreach (var point in points)
        {
            writer.WriteRatios(point.AgeYears, point.Value);
        }
    }

    internal static void WriteStages(this ContentHashWriter writer, IReadOnlyList<LifeStage> stages)
    {
        writer.WriteInteger(stages.Count);
        foreach (var stage in stages)
        {
            writer.WriteInteger((int)stage.Id);
            writer.WriteRatio(stage.WorkCapacity);
        }
    }
}
