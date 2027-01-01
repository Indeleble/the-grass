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

/// <summary>The rows of the living as built for the day, when their cadence is daily.</summary>
public sealed class LivingSettlers : SharedSnapshot
{
    internal LivingSettlers(IReadOnlyList<LivingSettlerRow> rows) => Rows = rows;

    public IReadOnlyList<LivingSettlerRow> Rows { get; }
}

/// <summary>The summary as built for the day, when its cadence is daily.</summary>
public sealed class LifecycleDaySummary : SharedSnapshot
{
    internal LifecycleDaySummary(LifecycleSummaryRow row) => Row = row;

    public LifecycleSummaryRow Row { get; }
}

/// <summary>What the life cycle publishes from.</summary>
/// <param name="NameOf">The given name behind a reference.</param>
public sealed record LifecycleViewSources(
    SettlerTable Settlers,
    PregnancyTable Pregnancies,
    LifeStageResolver Stages,
    Calendar Calendar,
    Func<NameRef, string> NameOf,
    LifecycleCadences Cadences);

/// <summary>
/// Publishes the data of the settlers (ciclo-de-vida, rule 25; ADR-0010 D3). No estimate of what is to come
/// leaves from here: neither a due date nor a life expectancy.
/// </summary>
public sealed class SettlerPublication : IStatePublisher
{
    private const string CauseKeyPrefix = "reasons.lifecycle.";

    private readonly LifecycleViewSources _sources;
    private readonly LifecycleSummary _summary;

    private readonly SheetsDatum<LivingSheets> _livingSheets;
    private readonly SheetsDatum<DeceasedRegister> _register;
    private readonly DailyDatum<LivingSettlers> _livingRows;
    private readonly DailyDatum<LifecycleDaySummary> _daySummary;

    private LivingSheets? _living;
    private DeceasedRegister? _deceased;
    private long _revision = -1;

    // Of the step being published, for whichever datum is built or copied.
    private Ratio _counter;

    public SettlerPublication(LifecycleViewSources sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        _sources = sources;
        _summary = new LifecycleSummary(sources.Settlers, sources.Calendar, sources.Stages);
        _livingSheets = new SheetsDatum<LivingSheets>(() => _living!);
        _register = new SheetsDatum<DeceasedRegister>(() => _deceased!);
        _livingRows = new DailyDatum<LivingSettlers>(BuildLivingRows, CopyLivingRows);
        _daySummary = new DailyDatum<LifecycleDaySummary>(
            () => new LifecycleDaySummary(_summary.At(_counter)), writer => writer.Add(_summary.At(_counter)));
    }

    public string PublisherId => _sources.Settlers.SystemId;

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        var settlers = _sources.Settlers;
        if (_revision != settlers.Revision)
        {
            Rebuild();
        }

        _counter = context.StepContext.NaturalDays;
        var date = context.StepContext.Date;
        var day = (date.Year, date.Season, date.Day);
        _livingRows.At(day, _revision);
        _daySummary.At(day, _revision);

        var cadences = _sources.Cadences;
        writer.Publish(cadences.Identity, _livingSheets);
        writer.Publish(cadences.Death, _register);
        writer.Publish(cadences.Age, _livingRows); // Stage and pregnancy travel in the same row.
        writer.Publish(cadences.Summary, _daySummary);
    }

    private LivingSettlerRow RowOf(SettlerId id)
    {
        var age = SettlerAge.YearsAt(_counter, _sources.Settlers.Get(id).BirthCounter);
        return new LivingSettlerRow(id, age, _sources.Stages.StageAt(age), _sources.Pregnancies.IsPregnant(id));
    }

    private void CopyLivingRows(PublicationWriter writer)
    {
        foreach (var id in _sources.Settlers.LivingIds)
        {
            writer.Add(RowOf(id));
        }
    }

    private LivingSettlers BuildLivingRows()
    {
        var rows = new List<LivingSettlerRow>(_sources.Settlers.AliveCount);
        foreach (var id in _sources.Settlers.LivingIds)
        {
            rows.Add(RowOf(id));
        }

        return new LivingSettlers(rows);
    }

    private void Rebuild()
    {
        var settlers = _sources.Settlers;
        var living = new List<SettlerSheet>(settlers.AliveCount);
        foreach (var id in settlers.LivingIds)
        {
            living.Add(SheetOf(settlers.Get(id)));
        }

        _living?.Retire();
        _living = new LivingSheets(living);

        // Sheets are never removed, so the register is out of date only if there are more dead than in it.
        if (_deceased is null || _deceased.Sheets.Count != settlers.Count - settlers.AliveCount)
        {
            var grown = GrownRegister();
            _deceased?.Retire();
            _deceased = grown;
        }

        _revision = settlers.Revision;
    }

    // In id order, sharing the entries already built: a frozen sheet never changes.
    private DeceasedRegister GrownRegister()
    {
        var settlers = _sources.Settlers;
        var known = _deceased?.Sheets ?? [];
        var sheets = new List<DeceasedSheet>(settlers.Count - settlers.AliveCount);
        var next = 0;
        for (var value = 1; value <= settlers.Count; value++)
        {
            var record = settlers.Get(new SettlerId(value));
            if (record.State != LifecycleState.Deceased)
            {
                continue;
            }

            if (next < known.Count && known[next].Settler.Id == record.Id)
            {
                sheets.Add(known[next++]);
            }
            else
            {
                sheets.Add(FrozenSheetOf(record));
            }
        }

        return new DeceasedRegister(sheets);
    }

    private SettlerSheet SheetOf(in SettlerRecord record) =>
        new(
            record.Id, _sources.NameOf(record.Name), record.Sex, record.Orientation,
            record.Mother, record.Father, record.Partner);

    // Funerary trees do not exist yet (stories 019 to 021): nobody has one.
    private DeceasedSheet FrozenSheetOf(in SettlerRecord record) =>
        new(
            SheetOf(record), record.Death.Counter, record.Death.AgeYears,
            CauseKeyPrefix + DeathCauses.IdOf(record.Death.CauseCode), FuneraryTreeState.None);

    // Sheets carry text, which no row can copy: they only exist by reference.
    private sealed class SheetsDatum<TSnapshot>(Func<TSnapshot> current) : ICadencedDatum<TSnapshot>
        where TSnapshot : SharedSnapshot
    {
        public TSnapshot DailySnapshot => current();

        public void CopyTo(PublicationWriter writer) =>
            throw new InvalidOperationException("The sheets of the settlers have no per step form.");
    }

    // Built at most once per day, or again when a sheet changes (ADR-0010 D4, shape B).
    private sealed class DailyDatum<TSnapshot>(Func<TSnapshot> build, Action<PublicationWriter> copy)
        : ICadencedDatum<TSnapshot>
        where TSnapshot : SharedSnapshot
    {
        private (long, Season, int) _day;
        private long _revision;
        private TSnapshot? _built;
        private bool _stale = true;

        public TSnapshot DailySnapshot
        {
            get
            {
                if (_stale)
                {
                    _built?.Retire();
                    _built = build();
                    _stale = false;
                }

                return _built!;
            }
        }

        public void At((long, Season, int) day, long revision)
        {
            if ((day, revision) != (_day, _revision))
            {
                (_day, _revision, _stale) = (day, revision, true);
            }
        }

        public void CopyTo(PublicationWriter writer) => copy(writer);
    }
}
