using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>What changes from step to step of a living settler, one row each, in id order.</summary>
public readonly record struct LivingSettlerRow(SettlerId Id, Ratio AgeYears, LifeStageId Stage, bool IsPregnant);

/// <summary>Who a settler is. The name is a proper name, not a translatable text.</summary>
public sealed record SettlerSheet(
    SettlerId Id,
    string Name,
    Sex Sex,
    Orientation Orientation,
    SettlerId Mother,
    SettlerId Father,
    SettlerId Partner);

/// <summary>The tree of a dead settler (ciclo-de-vida, rule 25).</summary>
public enum FuneraryTreeState
{
    Alive,
    Dead,
    Stump,
    None,
    Pending,
}

/// <summary>The frozen sheet of a dead settler; the cause is a text key and the date a counter of natural days.</summary>
public sealed record DeceasedSheet(
    SettlerSheet Settler,
    Ratio DiedAtCounter,
    Ratio AgeAtDeathYears,
    string CauseKey,
    FuneraryTreeState Tree);

/// <summary>The sheets of the living, in id order. Built again only when a sheet changes (ADR-0010 D4, shape B).</summary>
public sealed class LivingSheets : SharedSnapshot
{
    internal LivingSheets(IReadOnlyList<SettlerSheet> sheets) => Sheets = sheets;

    public IReadOnlyList<SettlerSheet> Sheets { get; }
}

/// <summary>The register of the dead, in id order. It only grows.</summary>
public sealed class DeceasedRegister : SharedSnapshot
{
    internal DeceasedRegister(IReadOnlyList<DeceasedSheet> sheets) => Sheets = sheets;

    public IReadOnlyList<DeceasedSheet> Sheets { get; }
}

/// <summary>What the life cycle publishes from.</summary>
/// <param name="NameOf">The given name behind a reference.</param>
public sealed record LifecycleViewSources(
    SettlerTable Settlers,
    PregnancyTable Pregnancies,
    LifeStageResolver Stages,
    Calendar Calendar,
    Func<NameRef, string> NameOf);

/// <summary>
/// Publishes the data of the settlers (ciclo-de-vida, rule 25; ADR-0010 D3). No estimate of what is to come
/// leaves from here: neither a due date nor a life expectancy.
/// </summary>
public sealed class SettlerPublication : IStatePublisher
{
    public SettlerPublication(LifecycleViewSources sources)
    {
    }

    public string PublisherId => throw new NotImplementedException();

    public void Publish(in PublishContext context, PublicationWriter writer) => throw new NotImplementedException();
}
