using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>What the player would lose by discarding: the marks or else the plan, as they are. Equal while nothing of it
/// changes.</summary>
/// <param name="PlanVersion">Null if the marks are what is discarded.</param>
/// <param name="Marks">Compared by reference: it is a new list whenever it changes.</param>
/// <param name="Walls">The walls marked, if they are what is discarded; compared as <paramref name="Marks"/>.</param>
public readonly record struct DiscardableContent(
    int? PlanVersion, IReadOnlyList<long>? Marks, IReadOnlyList<WallId>? Walls = null);

/// <summary>
/// The roads tool between the valley and the publication (story 018b-1b): every publication the valley takes reaches
/// the replica of the tool first, the region of the open tool is added to the interest of the valley, and the plan, its
/// answer and what the panel shows, of the plan or of the marks of Edit, are worked out once per frame. No engine
/// types: the session of the valley only hands its results to the nodes. It belongs to the view thread.
/// </summary>
public sealed partial class RoadToolFeed : ISimulationView
{
    private readonly ISimulationView _view;
    private readonly CaptureBuilder _capture;
    private readonly RoadPlanController _controller;
    private readonly RoadEditController? _edit;
    private readonly Func<SubTool?>? _activeSubTool;

    // The interest last given to the simulation; null until the valley states its own, which is never replaced.
    private ViewInterest? _declared;
    private bool _open;
    private bool _shownOpen;
    private int _shownVersion = -1;
    private PreviewResult? _shownResult;
    private ConfirmationOutcome? _shownOutcome;
    private long _shownQueued;
    private PlanSummary? _summary;

    // The summary of the marks, kept for the marks, the queue and the network it was worked out for.
    private EraseSummary? _erase;
    private IReadOnlyList<long>? _eraseOf;
    private IReadOnlyList<long>? _eraseBehind;
    private PublishedRoadNetwork? _eraseIn;

    // What the open dialog said; null with none.
    private (IReadOnlyList<long> Marked, EraseSummary Summary)? _asked;
    private ShownMarks _shownMarks;

    /// <param name="edit">What erases in Edit; none while the host does not offer it.</param>
    /// <param name="activeSubTool">The subtool the player has; asked when the plan and the marks both claim the
    /// buttons of the panel, or neither does.</param>
    public RoadToolFeed(
        ISimulationView view, CaptureBuilder capture, RoadPlanController controller, RoadEditController? edit = null,
        Func<SubTool?>? activeSubTool = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(controller);
        (_view, _capture, _controller, _edit) = (view, capture, controller, edit);
        _activeSubTool = activeSubTool;
    }

    /// <summary>Confirming with marks asks for the dialog that says what is destroyed; nothing is sent yet.</summary>
    public event Action<EraseSummary>? EraseConfirmationRequested;

    public GameStatePublication GameState => _view.GameState;

    /// <summary>The answer to the plan as it is now, for the drawing; null while it calculates.</summary>
    public PreviewResult? Result => _controller.View;

    /// <summary>The last answer the panel shows; while calculating, the previous one stays. None with the tool closed:
    /// the panel of another tool does not show the counts of this plan.</summary>
    public PlanSummary? Summary => _open ? _summary : null;

    /// <summary>The strokes of each order of the tool still queued, also with the tool closed: the mark is of the work.</summary>
    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => _controller.Queued;

    /// <summary>Changes only when an order joins <see cref="Queued"/> or leaves it.</summary>
    public long QueuedVersion => _controller.QueuedVersion;

    /// <summary>The line of each section of each order of <see cref="Queued"/>, as it will be built, in metres of the
    /// map. It is built on each call: ask for it only when <see cref="QueuedVersion"/> changes.</summary>
    public IReadOnlyList<IReadOnlyList<IReadOnlyList<Vector2>>> QueuedAxes() =>
        [.. _controller.QueuedAxes().Select(plan => plan.Select(axis => Array.ConvertAll(axis, PlanCut.MetresOf)).ToArray())];

    /// <summary>What the last confirmation gave; none with the tool closed, as <see cref="Summary"/>.</summary>
    public ConfirmationOutcome? Outcome => _open ? _controller.Outcome : null;

    public bool IsCalculating => _open && !OnWalls && Marks is null && _controller.HasSections && Result is null;

    /// <summary>Whether the open tool has a plan or marks, whichever the buttons of the panel act on; false with the
    /// tool closed, as are undo and redo.</summary>
    public bool HasPlan => _open && (OnWalls || (Marks is { } marks ? marks.Marked.Count > 0 : Plan.HasContent));

    /// <summary>What <see cref="Discard"/> would empty now. While the dialog that asks is open, another one means that
    /// the player was not asked about it.</summary>
    public DiscardableContent Discardable =>
        OnWalls ? new(null, null, Walls!.Marked)
        : Marks is { } marks ? new(null, marks.Marked)
        : new(Plan.Version, null);

    public bool CanUndo => _open && !OnWalls && (Marks?.CanUndo ?? Plan.CanUndo);

    public bool CanRedo => _open && !OnWalls && (Marks?.CanRedo ?? Plan.CanRedo);

    /// <summary>What the panel shows of the roads, of the plan or of the marks; an order to erase that came back says
    /// why also when there is nothing left to mark.</summary>
    public PanelPlanState State => new(IsOnPlan ? Summary : null, IsCalculating, HasPlan, CanUndo, CanRedo)
    {
        Queued = Queued.Count,
        Outcome = (IsOnPlan ? RoadRejectionTexts.StatusOf(Outcome) : null) ?? EraseOutcome ?? DemolitionOutcome,
        Erase = Erase,
        LostMarks = LostMarks,
    };

    private ToolPlan Plan => _controller.Plan;

    private bool IsOnPlan => !OnWalls && Marks is null;

    // Null while the buttons act on the plan. With both marks and strokes, or neither, the subtool rules.
    private RoadEditController? Marks
    {
        get
        {
            if (_edit is null)
            {
                return null;
            }

            var marked = _edit.Marked.Count > 0;
            var onMarks = marked != Plan.HasContent ? marked : _activeSubTool?.Invoke() == SubTool.Edit;
            return onMarks ? _edit : null;
        }
    }

    private TextKey? EraseOutcome =>
        _open && _edit is { Rejection: { } reason } edit && IsStillSaid(edit, edit.PlanVersionAtRejection)
            ? RoadRejectionTexts.OfErase(reason)
            : null;

    private int LostMarks => _open && _edit is { } edit && IsStillSaid(edit, edit.PlanVersionAtLoss) ? edit.LostMarks : 0;

    // With no marks left there is nothing to act on, so a notice of theirs goes with the plan it arrived over, as that
    // of building does.
    private bool IsStillSaid(RoadEditController edit, int planVersionThen) =>
        edit.Marked.Count > 0 || Plan.Version == planVersionThen;

    private EraseSummary? Erase => Marks is null ? null : SummaryOfMarks();

    // Whoever has the buttons: a dialog already asked is still about the marks.
    private EraseSummary? SummaryOfMarks()
    {
        if (!_open || _edit is not { Marked.Count: > 0 } edit || _capture.Roads is not { } network)
        {
            return null;
        }

        if (!ReferenceEquals(_eraseOf, edit.Marked) || !ReferenceEquals(_eraseBehind, edit.Queued)
            || !ReferenceEquals(_eraseIn, network))
        {
            (_eraseOf, _eraseBehind, _eraseIn) = (edit.Marked, edit.Queued, network);
            _erase = EraseSummary.Of(network, edit.Marked, edit.Queued);
        }

        return _erase;
    }

    /// <summary>The replica of the tool takes every publication, also with the tool closed: the relief comes once, in
    /// the full snapshot, and a replica that missed it could never mount a capture (CA-H018b1-5). So do the orders,
    /// whose outcomes come once (CA-H018b-2a-2).</summary>
    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication)
    {
        if (!_view.TryTakeNext(out publication))
        {
            return false;
        }

        _capture.Apply(publication);
        _controller.ReadOrders(publication);
        _controller.PublicationApplied(publication.ToolRegionChunks);
        _edit?.PublicationApplied(publication, _capture.Roads);
        ApplyToWalls(publication);
        return true;
    }

    public void Release(StepPublication publication) => _view.Release(publication);

    /// <summary>The interest of the valley, to which the region of the open tool is added.</summary>
    public void SetInterest(ViewInterest interest)
    {
        ArgumentNullException.ThrowIfNull(interest);
        Declare(interest);
    }

    /// <summary>Called every frame, after the valley took the publications.</summary>
    /// <returns>True if what the drawing and the panel show changed since the last frame.</returns>
    public bool Frame(bool toolOpen)
    {
        _open = toolOpen;
        if (!toolOpen)
        {
            CancelErase();
            CancelDemolition();
        }

        // First, as in the terrain tool: a confirmation under way finishes and a rejected order gives its plan back, also
        // with the tool closed, so that a returned plan has its region declared before it is asked about.
        _controller.PollConfirmation();

        // The region of the plan as it is now is declared before asking, so that the query waits for its chunks.
        if (_declared is { } declared)
        {
            Declare(declared);
        }

        if (toolOpen)
        {
            _controller.Frame();
        }

        return TakeWhatIsShown();
    }

    public void Undo()
    {
        if (!_open || OnWalls)
        {
            return;
        }

        if (Marks is { } marks)
        {
            marks.Undo();
        }
        else
        {
            Plan.Undo();
        }
    }

    public void Redo()
    {
        if (!_open || OnWalls)
        {
            return;
        }

        if (Marks is { } marks)
        {
            marks.Redo();
        }
        else
        {
            Plan.Redo();
        }
    }

    /// <summary>The player accepted the dialog of the panel: the plan is emptied, or the marks removed.</summary>
    public void Discard()
    {
        if (!_open)
        {
            return;
        }

        if (OnWalls)
        {
            Walls!.Discard();
        }
        else if (Marks is { } marks)
        {
            marks.Discard();
        }
        else
        {
            Plan.TryDiscard(confirmed: true);
        }
    }

    /// <summary>The player pressed «Confirm» on the panel: the plan is revalidated and, if nothing changed, sent; with
    /// marks, the dialog is asked for.</summary>
    public void Confirm()
    {
        if (!_open)
        {
            return;
        }

        if (OnWalls)
        {
            AskToDemolish(Walls!);
        }
        else if (Marks is { Marked.Count: > 0 })
        {
            AskToErase();
        }
        else
        {
            _controller.Confirm();
        }
    }

    /// <summary>The player accepted the dialog of <see cref="EraseConfirmationRequested"/>: the marks are sent, unless
    /// what it said is no longer so, and then it is asked for again.</summary>
    public void AcceptErase()
    {
        if (_asked is not { } asked)
        {
            return;
        }

        CancelErase();
        if (!_open || _edit is not { Marked.Count: > 0 } edit)
        {
            return;
        }

        if (ReferenceEquals(asked.Marked, edit.Marked) && asked.Summary == SummaryOfMarks())
        {
            edit.Confirm();
        }
        else
        {
            AskToErase();
        }
    }

    /// <summary>The player closed the dialog: the marks stay.</summary>
    public void CancelErase() => _asked = null;

    private void AskToErase()
    {
        if (_edit is { } edit && SummaryOfMarks() is { } summary)
        {
            _asked = (edit.Marked, summary);
            EraseConfirmationRequested?.Invoke(summary);
        }
    }

    // The builder gives back the same interest while the region does not change, so nothing is sent or reserved then.
    private void Declare(ViewInterest current)
    {
        var wanted = _open ? _controller.Declare(current) : _capture.Close(current);
        if (!ReferenceEquals(wanted, _declared))
        {
            _declared = wanted;
            _view.SetInterest(wanted);
        }
    }

    private bool TakeWhatIsShown()
    {
        var result = Result;
        var outcome = Outcome;
        var queued = _controller.QueuedVersion;
        var marks = MarksShown();
        if (_shownOpen == _open && _shownVersion == Plan.Version && ReferenceEquals(_shownResult, result)
            && ReferenceEquals(_shownOutcome, outcome) && _shownQueued == queued && _shownMarks == marks)
        {
            return false;
        }

        (_shownOpen, _shownVersion, _shownResult) = (_open, Plan.Version, result);
        (_shownOutcome, _shownQueued, _shownMarks) = (outcome, queued, marks);
        // With no road to ask about there is no previous answer: the next plan starts without the old summary.
        if (!_controller.HasSections)
        {
            _summary = null;
        }
        else if (result is not null)
        {
            _summary = PlanSummary.Of(result);
        }

        return true;
    }

    private ShownMarks MarksShown() =>
        _open && _edit is { } edit
            ? new(Marks is not null, edit.Marked, edit.CanUndo, edit.CanRedo, edit.Rejection, LostMarks, Erase)
            {
                Walls = Walls?.Marked,
                Demolition = DemolitionOutcome,
            }
            : default;

    // What the panel shows that comes from the marks, to tell whether a frame changed it.
    private readonly record struct ShownMarks(
        bool Rules, IReadOnlyList<long> Marked, bool CanUndo, bool CanRedo, ReasonCode? Rejection, int LostMarks,
        EraseSummary? Erase)
    {
        public IReadOnlyList<WallId>? Walls { get; init; }

        public TextKey? Demolition { get; init; }
    }
}
