using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>One reason why a ditch cannot be dug as asked, and the part of the trace it is about.</summary>
/// <param name="Reason">One of <see cref="DitchReasons"/>.</param>
/// <param name="Face">The face at fault; none if the whole trace is.</param>
/// <param name="Place">Its place in the chain, if the chain was resolved.</param>
/// <param name="Segment">The primitive of the stroke at fault, for a curve.</param>
public readonly record struct DitchFinding(
    string Reason, FaceIndex? Face = null, int? Place = null, int? Segment = null);

/// <summary>The ground of one face of a trace and the bed it would get: today's data, never a warning.</summary>
public readonly record struct DitchBedLevel(FaceIndex Face, Elevation Ground, Elevation Bed);

/// <summary>
/// Applies <see cref="BuildDitchCommand"/>: each ditch is registered and its canals are placed on the faces of the
/// grid in the same step, without works (D129). The order is taken whole or not at all, and no cell changes its
/// elevation. The result value is the id of the first new ditch.
/// </summary>
public sealed class BuildDitchHandler(
    Ditches ditches, IContentTable<DitchType> types, ITerrainReader terrain, ITerrainEditor editor,
    DitchFaceUse faces)
    : ICommandHandler<BuildDitchCommand>
{
    private readonly DitchSurvey _survey = new(types, terrain, faces);

    public CommandResult Validate(in BuildDitchCommand command, in CommandContext context)
    {
        var (reason, trace, _) = Work(command);

        return reason is null
            ? new(true, ReasonCode.None)
            : new(false, DitchReasons.CodeOf(reason, trace));
    }

    // The grid takes each canal whatever the others are, so the edits that passed one by one pass one after another.
    public long Apply(in BuildDitchCommand command, in CommandContext context)
    {
        var digs = Work(command).Digs!;
        long? first = null;
        for (var i = 0; i < digs.Count; i++)
        {
            var (trace, (chain, edit)) = (command.Traces[i], digs[i]);
            editor.Apply(edit);
            var id = ditches.Add(
                BuildDitches.StrokeOf(trace), trace.TypeId, trace.Profile, trace.Slope, trace.Pins, chain);
            first ??= id.Value;
        }

        return first!.Value;
    }

    // Why the order cannot be taken and which trace says so, or else what digs each trace.
    private Verdict Work(in BuildDitchCommand command)
    {
        var taken = new HashSet<FaceIndex>();
        var digs = new List<Dig>(command.Traces.Length);
        for (var i = 0; i < command.Traces.Length; i++)
        {
            var survey = _survey.Examine(command.Traces[i], checksFaces: true, taken);
            if (survey.Findings.Count > 0)
            {
                return new(survey.Findings[0].Reason, i);
            }

            // [PREGUNTA: CA-05 says that the earlier stretches are kept; a command is atomic, so the whole plan is
            // refused until the user decides.]
            if (!editor.CanApply(survey.Edit, out _))
            {
                return new(DitchReasons.RefusedByTheGround, i);
            }

            digs.Add(new(survey.Chain!, survey.Edit));
            taken.UnionWith(command.Traces[i].Faces);
        }

        return new(null, 0, digs);
    }

    private readonly record struct Dig(ChannelChain Chain, TerrainEdit Edit);

    private readonly record struct Verdict(string? Reason, int Trace, List<Dig>? Digs = null);
}

/// <summary>What the canals of a command would be.</summary>
/// <param name="Findings">Every reason why they cannot be dug, the one the command is rejected with first.</param>
/// <param name="Levels">The ground and bed of each face; empty if they cannot be told.</param>
/// <param name="Edit">What digs them; only with no findings.</param>
internal sealed record DitchSurveyResult(
    IReadOnlyList<DitchFinding> Findings, ChannelChain? Chain, IReadOnlyList<DitchBedLevel> Levels, TerrainEdit Edit)
{
    /// <summary>The ground each face runs on, the land in a mouth, which depths are measured from; told even when the
    /// beds are refused, and empty if there is no chain.</summary>
    public IReadOnlyList<Elevation> RunGrounds { get; init; } = [];

    /// <summary>The earth the ditch takes out; zero when refused before the beds.</summary>
    public Volume Excavated { get; init; }
}

/// <summary>The rules of a traced ditch, implemented once for the command handler, on the terrain of the state, and
/// for the preview, on that of a capture (ADR-0020 D2).</summary>
internal sealed class DitchSurvey(IContentTable<DitchType> types, ITerrainReader terrain, DitchFaceUse faces)
{
    // Openings are thousandths (ADR-0020 D1): a new ditch has no gate, so it is fully open.
    private const ushort FullyOpen = 1_000;

    /// <param name="checksFaces">Whether the faces of the trace have to be those of its stroke; the preview has
    /// none yet.</param>
    /// <param name="taken">Faces of the earlier traces of the order, which the terrain does not show yet.</param>
    public DitchSurveyResult Examine(
        in DitchTraceOrder trace, bool checksFaces, IReadOnlySet<FaceIndex>? taken = null)
    {
        var findings = new List<DitchFinding>();
        if (!CanBeResolved(trace, findings))
        {
            return Refused(findings);
        }

        var type = types.Get(trace.TypeId);
        var isSectionAllowed = CheckSection(trace.Profile, type, findings);
        var stroke = BuildDitches.StrokeOf(trace);
        CheckBends(stroke, type.MinCurveRadiusMm, findings);
        var chain = ChainOf(stroke, taken);
        if (!CheckChain(chain, trace, checksFaces, findings))
        {
            return Refused(findings);
        }

        var faceGrounds = GroundsOf(chain);
        Elevation[] runGrounds = [.. faceGrounds];
        CheckMouths(stroke, chain, trace.Profile, runGrounds, findings);
        if (!isSectionAllowed)
        {
            return Refused(findings, runGrounds, chain);
        }

        // F1 reads the section of the ditch from the type, so it is given the one the player chose.
        var chosen = type with { WidthCm = trace.Profile.WidthCm, DepthUnits = trace.Profile.DepthUnits };
        var beds = DitchBed.Resolve(chain, runGrounds, faceGrounds, chosen, trace.Slope, trace.Pins);
        if (beds.Reason is { } reason)
        {
            findings.Add(FindingAt(chain, reason, beds.FaultFace ?? 0));
            return Refused(findings, runGrounds, chain);
        }

        CheckRecords(chain, beds.BedUnits, findings);
        DitchBedLevel[] levels =
        [
            .. chain.Faces.Select((face, i) => new DitchBedLevel(
                face.Face, faceGrounds[i], new Elevation(faceGrounds[i].Units - beds.BedUnits[i]))),
        ];

        var edit = findings.Count > 0
            ? default
            : TerrainEdit.ChannelPlacement(RowsOf(chain, trace.Profile, beds.BedUnits));

        return new(findings, chain, levels, edit) { RunGrounds = runGrounds, Excavated = beds.Excavated };
    }

    // With the chain once there are grounds along it, to name a face of it.
    private static DitchSurveyResult Refused(
        List<DitchFinding> findings, Elevation[]? runGrounds = null, ChannelChain? chain = null) =>
        new(findings, chain, [], default) { RunGrounds = runGrounds ?? [] };

    // What F1 and the registry would throw for.
    private bool CanBeResolved(in DitchTraceOrder trace, List<DitchFinding> findings)
    {
        if (!types.Contains(trace.TypeId))
        {
            findings.Add(new(DitchReasons.UnknownType));
            return false;
        }

        if (trace.Slope.Numerator < 0)
        {
            findings.Add(new(DitchReasons.NegativeSlope));
        }

        if (trace.Pins is not ([] or [{ Face: 0 }]) || trace.Points.Any(point => point.HeightTenthMm is not null))
        {
            findings.Add(new(DitchReasons.FixedBedsUnsupported));
        }

        return findings.Count == 0;
    }

    private static bool CheckSection(DitchProfile profile, DitchType type, List<DitchFinding> findings)
    {
        var isWidthAllowed = profile.WidthCm >= type.MinWidthCm && profile.WidthCm <= type.MaxWidthCm;
        if (!isWidthAllowed)
        {
            findings.Add(new(DitchReasons.WidthOutOfRange));
        }

        var isDepthAllowed =
            profile.DepthUnits >= type.MinDepthUnits && profile.DepthUnits <= type.MaxChosenDepthUnits;
        if (!isDepthAllowed)
        {
            findings.Add(new(DitchReasons.DepthOutOfRange));
        }

        return isWidthAllowed && isDepthAllowed;
    }

    private static void CheckBends(Stroke stroke, int minRadiusMm, List<DitchFinding> findings)
    {
        var points = stroke.Points;
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var sagitta = stroke.Primitives[i].SagittaMm;
            if (!ArcRadius.IsAtLeast(points[i].Position, points[i + 1].Position, sagitta, minRadiusMm))
            {
                findings.Add(new(DitchReasons.CurveTooTight, Segment: i));
            }
        }
    }

    private ChannelChain ChainOf(Stroke stroke, IReadOnlySet<FaceIndex>? taken)
    {
        try
        {
            IFaceReader use = taken is { Count: > 0 } ? new TakenFaces(faces, taken) : faces;

            return ChannelResolve.ResolveChannel(stroke, terrain.Shape.WidthCells, terrain.Shape.HeightCells, use);
        }
        catch (ArgumentException)
        {
            // An arc may bend past what a position can hold, which is far outside the map.
            return new ChannelChain([], 0, ChannelFault.OutsideMap);
        }
    }

    // False if there is no chain to measure a bed along.
    private bool CheckChain(
        ChannelChain chain, in DitchTraceOrder trace, bool checksFaces, List<DitchFinding> findings)
    {
        if (chain.Fault != ChannelFault.None)
        {
            findings.Add(new(ReasonOf(chain), chain.FaultFace));
            return false;
        }

        if (chain.Faces.Count == 0)
        {
            findings.Add(new(DitchReasons.WithoutFaces));
            return false;
        }

        if (checksFaces && !trace.Faces.SequenceEqual(chain.Faces.Select(face => face.Face)))
        {
            findings.Add(new(DitchReasons.FacesMismatch));
            return false;
        }

        CheckLengths(chain, findings);

        return true;
    }

    // The water counts lengths in cm: it takes no face that rounds to none, nor one its record cannot hold.
    // [PREGUNTA: the recommended option is applied.] A longer face is refused, not cut to 511 cm, which would change
    // its slope.
    private static void CheckLengths(ChannelChain chain, List<DitchFinding> findings)
    {
        var faces = chain.Faces;
        AddFirst(chain, findings, DitchReasons.FaceTooShort, i => faces[i].LengthMm < ChannelQuantisation.MinLengthMm);
        AddFirst(chain, findings, DitchReasons.FaceTooLong, i => faces[i].LengthMm > GpuChannelRecords.MaxLengthMm);
    }

    // What the editor of the terrain refuses for the depth of a canal, which the preview cannot ask it: the ditch
    // is deepest in the higher cell, down to a bed told from the lower one.
    private void CheckRecords(ChannelChain chain, IReadOnlyList<int> beds, List<DitchFinding> findings) =>
        AddFirst(chain, findings, DitchReasons.RefusedByTheGround, i =>
        {
            var (owner, neighbour) = faces.CellsOf(chain.Faces[i].Face);
            var step = Math.Abs((long)terrain.Effective(owner).Units - terrain.Effective(neighbour).Units);

            return beds[i] < GpuChannelRecords.MinBedUnits || step + beds[i] > GpuChannelRecords.MaxDitchDepthUnits;
        });

    private static void AddFirst(ChannelChain chain, List<DitchFinding> findings, string reason, Func<int, bool> fails)
    {
        for (var i = 0; i < chain.Faces.Count; i++)
        {
            if (fails(i))
            {
                findings.Add(FindingAt(chain, reason, i));
                return;
            }
        }
    }

    private static DitchFinding FindingAt(ChannelChain chain, string reason, int place) =>
        new(reason, chain.Faces[place].Face, place);

    private string ReasonOf(ChannelChain chain) => chain.Fault switch
    {
        ChannelFault.OutsideMap => DitchReasons.OutsideMap,
        ChannelFault.FaceHasChannel => DitchReasons.FaceHasChannel,
        ChannelFault.FaceOccupied => faces.WhyOccupied(chain.FaultFace!.Value) ?? DitchReasons.FaceOccupied,
        ChannelFault.FaceTooLong => DitchReasons.FaceTooLong,
        _ => throw new ArgumentOutOfRangeException(nameof(chain), chain.Fault, "Not a fault of a chain."),
    };

    // In a mouth the ditch runs on the land, the inner cell of its end face (rule 3). The outer cell of a mouth has
    // to be lower than that: else there is no hole to open into. Neither the water nor an unmarked end is looked at.
    private void CheckMouths(
        Stroke stroke, ChannelChain chain, DitchProfile profile, Elevation[] runGrounds, List<DitchFinding> findings)
    {
        var start = ChannelResolve.StartCellOf(GridResolve.PolylineOf(stroke), terrain.Shape.WidthCells);
        var end = chain.Faces.Aggregate(start, (cell, face) => Across(face.Face, cell));
        if (profile.OpensAtStart)
        {
            CheckMouth(chain, 0, start, runGrounds, findings);
        }

        if (profile.OpensAtEnd)
        {
            CheckMouth(chain, chain.Faces.Count - 1, end, runGrounds, findings);
        }
    }

    private void CheckMouth(
        ChannelChain chain, int place, CellIndex outer, Elevation[] runGrounds, List<DitchFinding> findings)
    {
        var land = terrain.Surface(Across(chain.Faces[place].Face, outer));
        if (terrain.Surface(outer).Units < land.Units)
        {
            runGrounds[place] = land;
        }
        else
        {
            findings.Add(FindingAt(chain, DitchReasons.MouthWithoutHole, place));
        }
    }

    private CellIndex Across(FaceIndex face, CellIndex from)
    {
        var (owner, neighbour) = faces.CellsOf(face);

        return from == owner ? neighbour : owner;
    }

    private List<Elevation> GroundsOf(ChannelChain chain) =>
    [
        .. chain.Faces.Select(face =>
        {
            var (owner, neighbour) = faces.CellsOf(face.Face);

            return DitchBed.GroundOf(terrain.Surface(owner), terrain.Surface(neighbour));
        }),
    ];

    private static FaceChannelRow[] RowsOf(ChannelChain chain, DitchProfile profile, IReadOnlyList<int> beds) =>
    [
        .. chain.Faces.Select((face, i) => new FaceChannelRow(
            face.Face, checked((ushort)profile.WidthCm), beds[i], face.LengthMm, FullyOpen, IsConduit: false,
            IsIntake: profile.IsMouth(i, chain.Faces.Count))),
    ];

    private sealed class TakenFaces(IFaceReader faces, IReadOnlySet<FaceIndex> taken) : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => taken.Contains(face) ? FaceUse.Channel : faces.UseOf(face);
    }
}
