using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// How often the view gets each published datum of a settler (<c>publication_cadence</c>). The default declares none,
/// so publishing with it throws.
/// </summary>
public readonly record struct LifecycleCadences(
    PublicationCadence Identity,
    PublicationCadence Age,
    PublicationCadence Stage,
    PublicationCadence Pregnancy,
    PublicationCadence Death,
    PublicationCadence Summary);

/// <summary>
/// The parameters and tables of the life cycle of settlers, typed from <c>data/settlers/lifecycle</c>.
/// </summary>
/// <remarks>
/// It is only obtained from the content loader, which validates it: a hand-built instance is not checked.
/// It is a class, so <c>default</c> is null and never a valid definition (it would have no stages).
/// The start of maturity and of old age belong to attributes and are not here. Every number is exact (ADR-0004).
/// </remarks>
public sealed record LifecycleDefinition(
    IReadOnlyList<LifeStage> Stages,
    Ratio ChildhoodEndAgeYears,
    Ratio AdolescenceEndAgeYears,
    IReadOnlyList<AgePoint> MortalityByAge,
    HealthRisk Health,
    Ratio DeprivationRiskFactor,
    PairRules Pairs,
    ConceptionRules Conception,
    IReadOnlyList<AgePoint> FemaleFertilityByAge,
    IReadOnlyList<AgePoint> MaleFertilityByAge,
    Ratio FemaleProbability,
    OrientationWeights Orientation,
    FuneraryRules Funerary,
    Ratio MortalityFreeUntilAgeYears,
    LifecycleCadences Cadences = default) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStages(Stages);
        writer.WriteRatios(ChildhoodEndAgeYears, AdolescenceEndAgeYears);
        writer.WritePoints(MortalityByAge);
        writer.WriteRatio(MortalityFreeUntilAgeYears);
        writer.WriteRatios(Health.ReferencePoints, Health.Slope, Health.FactorMin, Health.FactorMax, DeprivationRiskFactor);
        writer.WriteRatios(Pairs.FormationRatePerYear, Pairs.MinAgeYears, Pairs.MaxAgeGapYears, Pairs.WidowhoodWaitYears);
        writer.WriteRatios(Conception.RatePerYear, Conception.GestationNaturalDays, Conception.PostpartumWaitYears);
        writer.WritePoints(FemaleFertilityByAge);
        writer.WritePoints(MaleFertilityByAge);
        writer.WriteRatios(FemaleProbability, Orientation.Heterosexual, Orientation.Homosexual, Orientation.Bisexual);
        writer.WriteRatio(Funerary.MinViability);
        writer.WriteTexts(Funerary.Species);
        // Cadences are left out: how often the view gets a datum is not part of the simulation.
    }
}
