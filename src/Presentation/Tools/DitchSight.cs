using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What the view draws of the plan of ditches.</summary>
/// <param name="IsPending">The plan is that of another tool than the open one.</param>
public sealed record DitchDrawing(IReadOnlyList<PlanMark> Marks, PlanPieceSet Pieces, bool IsPending);

/// <summary>One row of the options of the ditch in the panel: its name, its value as written and whether each of
/// its two buttons can move it.</summary>
public sealed record DitchOptionRow(DitchOption Option, TextKey Name, string Value, bool CanLower, bool CanRaise);

/// <summary>The button of "at one height" in the panel: whether it is shown pressed, whether it can be pressed and, if
/// not, why.</summary>
public sealed record DitchLevelButton(TextKey Name, bool IsOn, bool IsEnabled, TextKey? DisabledReason);

/// <summary>
/// What is shown of a plan of ditches (story obras-hidraulicas 016b): one mark per ditch of the answer, with its class
/// and the text of each reason, the band of each one by its stroke, the rows of its options in the panel (016d) and,
/// while the tool is open, the size and slope of the next ditch written next to the cursor and the ghost of what the click there would dig (016c), which draws the stroke in progress instead of its band in the plan. While the answer is not here, the strokes drawn with no class. It says
/// nothing of the water (rule 29 of the extension). It gives each only when it changes.
/// </summary>
public sealed class DitchSight(
    DitchToolFeed feed, DitchOptions options, GridShape shape, ITextCatalogue catalogue, QuantityFormatter quantities)
{
    // The buttons of a row.
    public const string LowerSign = "−";
    public const string RaiseSign = "+";

    // Universal unit conversions, and the decimals the label shows of each quantity.
    private const int MillimetresPerMetre = 1000;
    private const int MillimetresPerCentimetre = 10;
    private const int SlopeUnitsPerMetrePerMetre = 1_000_000;
    private const int SlopeUnitsPerPercent = SlopeUnitsPerMetrePerMetre / 100;
    private const int SizeDecimals = 1;
    private const int IntakeDecimals = 2;
    private const int SlopeDecimals = 1;
    private const string MetreSymbol = "m";
    private const string PercentSymbol = "%";

    // Signs, the same in every language: they are not texts of the player.
    private const string SizeSeparator = " × ";
    private const string PartSeparator = " · ";
    private static readonly TextKey CalculatingKey = new("tools.status.calculating");
    private static readonly TextKey QueryFailedKey = new("tools.status.query_failed");
    private static readonly TextKey CursorIntakeKey = new("tools.ditch_option.cursor_intake");
    private static readonly TextKey LevelKey = new("tools.ditch_option.level");
    private static readonly TextKey LevelNeedsStrokeKey = new("tools.disabled.level_needs_stroke");

    // In the order of the panel.
    private static readonly (DitchOption Option, TextKey Name)[] RowNames =
    [
        (DitchOption.Width, new("tools.ditch_option.width")),
        (DitchOption.Depth, new("tools.ditch_option.depth")),
        (DitchOption.Intake, new("tools.ditch_option.intake")),
        (DitchOption.Slope, new("tools.ditch_option.slope")),
    ];

    // What the marks and the pieces were built from; version -1 is nothing.
    private (int Version, PreviewResult? Result, long Ground, bool Ghosted) _built = (-1, null, 0, false);
    private IReadOnlyList<PlanMark> _marks = [];
    private PlanPieceSet _pieces = PlanPieceSet.Empty;
    private bool _pending;
    private bool _stale;
    private ((int Plan, int? Intake) Options, string Text)? _cursor;

    // What the version of the options was last counted for.
    private ((int Plan, int? Intake) Values, DitchLevelState Level) _options = ((-1, null), default);
    private int _optionsVersion;
    private (DitchGhostView? View, long Ground) _ghost;

    /// <summary>What is written next to the cursor, the same object while it does not change; null with the tool
    /// closed.</summary>
    public string? CursorText
    {
        get
        {
            if (!feed.IsActive)
            {
                return null;
            }

            if (_cursor is not { } written || written.Options != OptionsNow)
            {
                _cursor = (OptionsNow, SizeAndSlope());
            }

            return _cursor.Value.Text;
        }
    }

    /// <summary>Changes when the values of the options may have.</summary>
    public int OptionsVersion
    {
        get
        {
            var now = (OptionsNow, feed.Level);
            if (_options != now)
            {
                _options = now;
                _optionsVersion++;
            }

            return _optionsVersion;
        }
    }

    // Every change of an option is a step of the plan; the intake of a joint comes later, with the answer.
    private (int Plan, int? Intake) OptionsNow => (feed.PlanVersion, options.JointIntake);

    /// <summary>The rows of the options, in the order of the panel.</summary>
    public IReadOnlyList<DitchOptionRow> OptionRows() =>
    [
        .. RowNames.Select(row => new DitchOptionRow(
            row.Option, row.Name, ValueText(row.Option), options.CanLower(row.Option), options.CanRaise(row.Option))),
    ];

    /// <summary>The button of "at one height". It can be pressed only with a stroke in progress; without one it shows
    /// what the last stroke is.</summary>
    public DitchLevelButton LevelButton()
    {
        var level = feed.Level;
        TextKey? reason = level.CanToggle ? null : level.HasStroke ? CalculatingKey : LevelNeedsStrokeKey;

        return new(LevelKey, level.IsOn, level.CanToggle, reason);
    }

    /// <summary>Turns what the button shows round, also while the next answer is on its way.</summary>
    public void PressLevel()
    {
        var level = feed.Level;
        if (level.CanToggle)
        {
            options.SetLevel(!level.IsOn);
        }
    }

    /// <summary>Everything written has to be written again: the language changed.</summary>
    public void Refresh() => (_stale, _cursor) = (true, null);

    /// <summary>The ghost to draw, empty with none; null while what is drawn is still right.</summary>
    public PlanPieceSet? TakeGhost()
    {
        var wanted = (View: feed.IsActive ? feed.Ghost : null, Ground: feed.GroundVersion);
        if (ReferenceEquals(wanted.View, _ghost.View) && (wanted.View is null || wanted.Ground == _ghost.Ground))
        {
            return null;
        }

        _ghost = wanted;
        return wanted.View is { } view ? GhostBands(view) : PlanPieceSet.Empty;
    }

    /// <summary>The plan to draw, empty with no tool open; null while what is drawn is still right. The pieces are
    /// another object only when they have to be laid on the ground again.</summary>
    public DitchDrawing? TakeDrawing()
    {
        var version = feed.IsSeen ? feed.PlanVersion : -1;
        var wanted = (
            Version: version, Result: version < 0 ? null : feed.Result, Ground: feed.GroundVersion,
            Ghosted: feed.IsActive && feed.Ghost is not null);
        var rebuild = IsOutdated(wanted);
        if (!rebuild && !_stale && feed.IsPending == _pending)
        {
            return null;
        }

        if (rebuild)
        {
            _built = wanted;
            Build(wanted.Version < 0 ? [] : feed.Traces);
        }

        (_stale, _pending) = (false, feed.IsPending);
        return new(_pending ? PlanMarkModel.AsPending(_marks) : _marks, _pieces, _pending);
    }

    // With no band drawn there is nothing to lay again on new ground.
    private bool IsOutdated((int Version, PreviewResult? Result, long Ground, bool Ghosted) wanted) =>
        wanted.Version != _built.Version || !ReferenceEquals(wanted.Result, _built.Result)
        || wanted.Ghosted != _built.Ghosted
        || (wanted.Ground != _built.Ground && !_pieces.Pieces.IsEmpty);

    /// <summary>The line of a stroke, its arcs walked as chords.</summary>
    internal static Mm2[] AxisOf(IReadOnlyList<Mm2> points, IReadOnlyList<Primitive> primitives)
    {
        var axis = new List<Mm2> { points[0] };
        for (var i = 0; i < primitives.Count; i++)
        {
            var sagitta = primitives[i].SagittaMm;
            var chords = new Mm2[ArcSampling.ChordCount(points[i], points[i + 1], sagitta) + 1];
            ArcSampling.WriteVertices(points[i], points[i + 1], sagitta, chords);
            axis.AddRange(chords.Skip(1));
        }

        return [.. axis];
    }

    private static Mm2[] AxisOf(Stroke stroke) =>
        AxisOf([.. stroke.Points.ToArray().Select(point => point.Position)], stroke.Primitives.ToArray());

    private static PlanMark MarkOf(PlanMarkClass markClass, IReadOnlyList<TextKey> texts, Mm2[] axis) =>
        new(markClass, texts, [.. axis.Select(PlanCut.MetresOf)]);

    /// <param name="drawn">The traces of the plan as drawn, those the answer is about.</param>
    private void Build(ImmutableArray<DitchTrace> drawn)
    {
        var marks = new List<PlanMark>();
        var bands = new PieceSetBuilder();
        if (!drawn.IsEmpty)
        {
            AddPlan(drawn, marks, bands);
        }

        (_marks, _pieces) = (marks, bands.ToSet());
    }

    // With no answer the band is the stroke to the cursor as drawn, with no class; with it, the ditches of that stroke.
    private PlanPieceSet GhostBands(DitchGhostView view)
    {
        var bands = new PieceSetBuilder();
        if (view.Answer is { } answer)
        {
            foreach (var ditch in answer.Traces.Where(ditch => ditch.Source >= view.First))
            {
                AddBand(bands, AxisOf(ditch.Stroke), view.Traces[ditch.Source], PlanCut.ClassOf(ditch.Class));
            }
        }
        else
        {
            foreach (var stroke in view.Strokes)
            {
                var axis = AxisOf(stroke.Points, [.. stroke.Spans.Select(span => span.Primitive)]);
                bands.Add(StrokeBand.Outline(axis, stroke.Size!.Value.WidthMm, shape), PlanMarkClass.Unknown);
            }
        }

        return bands.ToSet();
    }

    private void AddPlan(ImmutableArray<DitchTrace> drawn, List<PlanMark> marks, PieceSetBuilder bands)
    {
        if (feed.Detail is not { } detail)
        {
            AddUnanswered(drawn, marks, bands);
        }
        else if (detail.Traces.IsEmpty)
        {
            AddPlanThatDigsNothing(drawn, marks, bands);
        }
        else
        {
            AddDitches(detail.Traces, drawn, marks, bands);
        }
    }

    private void AddUnanswered(ImmutableArray<DitchTrace> drawn, List<PlanMark> marks, PieceSetBuilder bands)
    {
        var text = feed.Result is null ? CalculatingKey : QueryFailedKey;
        for (var source = 0; source < drawn.Length; source++)
        {
            var axis = AxisOf(drawn[source].Stroke);
            marks.Add(MarkOf(PlanMarkClass.Unknown, [text], axis));
            if (HasOwnBand(source))
            {
                AddBand(bands, axis, drawn[source], PlanMarkClass.Unknown);
            }
        }
    }

    // A problem of the whole plan: said once, over all that was drawn.
    private void AddPlanThatDigsNothing(ImmutableArray<DitchTrace> drawn, List<PlanMark> marks, PieceSetBuilder bands)
    {
        var text = DitchRejectionTexts.Of(DitchPreview.PlanChangesNothing);
        marks.Add(MarkOf(PlanMarkClass.NotBuildable, [text], AxisOf(drawn[0].Stroke)));
        for (var source = 0; source < drawn.Length; source++)
        {
            if (HasOwnBand(source))
            {
                AddBand(bands, AxisOf(drawn[source].Stroke), drawn[source], PlanMarkClass.NotBuildable);
            }
        }
    }

    private void AddDitches(
        ImmutableArray<DitchTracePreview> ditches, ImmutableArray<DitchTrace> drawn, List<PlanMark> marks,
        PieceSetBuilder bands)
    {
        foreach (var ditch in ditches)
        {
            var source = drawn[ditch.Source];
            var markClass = PlanCut.ClassOf(ditch.Class);
            var axis = AxisOf(ditch.Stroke);
            TextKey[] texts = [.. ditch.Findings.Select(finding => DitchRejectionTexts.Of(finding.Reason)).Distinct()];
            // Under an adjusted ditch stays what the player drew (rule 3 of the tools), dashed along the mark.
            var said = markClass == PlanMarkClass.Adjusted ? AxisOf(source.Stroke) : axis;
            marks.Add(MarkOf(markClass, texts, said));
            if (HasOwnBand(ditch.Source))
            {
                AddBand(bands, axis, source, markClass);
            }
        }
    }

    // The ghost draws the stroke in progress, after the finished ones, as the click would leave it: not twice.
    private bool HasOwnBand(int source) => !_built.Ghosted || source < feed.FinishedStrokes;

    private void AddBand(PieceSetBuilder bands, Mm2[] axis, DitchTrace trace, PlanMarkClass markClass) =>
        bands.Add(StrokeBand.Outline(axis, trace.Profile.WidthCm * MillimetresPerCentimetre, shape), markClass);

    private string SizeAndSlope()
    {
        var width = ValueText(DitchOption.Width);
        // The unit is written once, after the depth: the width loses its own and the space before it.
        var size = string.Concat(
            width.AsSpan(0, width.Length - MetreSymbol.Length - 1), SizeSeparator, ValueText(DitchOption.Depth));
        var text = size + PartSeparator + ValueText(DitchOption.Slope);

        return (feed.ChosenIntake ?? options.JointIntake) is { } intake && intake != options.Depth
            ? text + PartSeparator + CursorIntake(intake)
            : text;
    }

    private string CursorIntake(int intake) =>
        catalogue.Format(CursorIntakeKey, TextArguments.Of(("depth", IntakeText(intake))));

    private string ValueText(DitchOption option) => option switch
    {
        DitchOption.Width => Metres((decimal)options.WidthMm / MillimetresPerMetre, SizeDecimals),
        DitchOption.Depth => Metres((decimal)options.Depth / Elevation.UnitsPerMetre, SizeDecimals),
        DitchOption.Intake => IntakeText(options.IntakeDepth),
        DitchOption.Slope => SlopeText(),
        _ => throw new ArgumentOutOfRangeException(nameof(option), option, null),
    };

    private string IntakeText(int units) => Metres((decimal)units / Elevation.UnitsPerMetre, IntakeDecimals);

    private string SlopeText()
    {
        var percent = (decimal)options.Slope.FloorOf(SlopeUnitsPerMetrePerMetre) / SlopeUnitsPerPercent;
        var decimals = percent == decimal.Truncate(percent) ? 0 : SlopeDecimals;

        return quantities.Format(new Quantity(percent, PercentSymbol, decimals));
    }

    private string Metres(decimal value, int decimals) =>
        quantities.Format(new Quantity(value, MetreSymbol, decimals));
}
