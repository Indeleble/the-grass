using System;
using System.Collections.Generic;
using System.Linq;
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
public readonly record struct DitchFinding(string Reason, FaceIndex? Face = null, int? Place = null, int? Segment = null);

/// <summary>
/// Applies <see cref="BuildDitchCommand"/>: the ditch is registered and its canals are placed on the faces of the
/// grid in the same step, without works (D129). The order is taken whole or not at all, and no cell changes its
/// elevation. The result value is the id of the new ditch.
/// </summary>
public sealed class BuildDitchHandler(
    Ditches ditches, IContentTable<DitchType> types, ITerrainReader terrain, ITerrainEditor editor,
    DitchFaceUse faces)
    : ICommandHandler<BuildDitchCommand>
{
    // Openings are thousandths (ADR-0020 D1): a new ditch has no gate, so it is fully open.
    private const ushort FullyOpen = 1_000;

    public CommandResult Validate(in BuildDitchCommand command, in CommandContext context)
    {
        var reason = Work(command).Reason;

        return reason is null
            ? new(true, ReasonCode.None)
            : new(false, DitchReasons.CodeOf(reason));
    }

    public long Apply(in BuildDitchCommand command, in CommandContext context)
    {
        var (_, chain, edit) = Work(command);
        editor.Apply(edit);
        var stroke = BuildDitches.StrokeOf(command);

        return ditches.Add(stroke, command.TypeId, command.Profile, command.Slope, command.Pins, chain!).Value;
    }

    // Why the order cannot be taken, or else the faces and the edit that digs them.
    private Dig Work(in BuildDitchCommand command)
    {
        if (ReasonToRefuseOrder(command) is { } refused)
        {
            return new(refused);
        }

        var stroke = BuildDitches.StrokeOf(command);
        var chain = ChainOf(stroke);
        if (ReasonToRefuse(chain, command) is { } wrong)
        {
            return new(wrong);
        }

        var faceGrounds = GroundsOf(chain);
        Elevation[] runGrounds = [.. faceGrounds];
        if (!TryOpenMouths(stroke, chain, command.Profile, runGrounds))
        {
            return new(DitchReasons.MouthWithoutHole);
        }

        // [PREGUNTA: CA-05 says that the earlier stretches are kept; a command is atomic, so the whole trace is
        // refused until the user decides.]
        // F1 reads the section of the ditch from the type, so it is given the one the player chose.
        var profile = command.Profile;
        var chosen = types.Get(command.TypeId) with { WidthCm = profile.WidthCm, DepthUnits = profile.DepthUnits };
        var beds = DitchBed.Resolve(chain, runGrounds, faceGrounds, chosen, command.Slope, command.Pins);
        if (beds.Reason is not null)
        {
            return new(beds.Reason);
        }

        var edit = TerrainEdit.ChannelPlacement(RowsOf(chain, profile, beds.BedUnits));

        return editor.CanApply(edit, out _) ? new(null, chain, edit) : new(DitchReasons.RefusedByTheGround);
    }

    // What can be told before resolving the faces; DitchBed and the registry would throw for some of it.
    private string? ReasonToRefuseOrder(in BuildDitchCommand command)
    {
        if (!types.Contains(command.TypeId))
        {
            return DitchReasons.UnknownType;
        }

        if (command.Slope.Numerator < 0)
        {
            return DitchReasons.NegativeSlope;
        }

        if (command.Pins is not ([] or [{ Face: 0 }]) || command.Points.Any(point => point.HeightTenthMm is not null))
        {
            return DitchReasons.FixedBedsUnsupported;
        }

        if (ReasonToRefuseSection(command.Profile, types.Get(command.TypeId)) is { } section)
        {
            return section;
        }

        return BendsTooTight(BuildDitches.StrokeOf(command), types.Get(command.TypeId).MinCurveRadiusMm)
            ? DitchReasons.CurveTooTight
            : null;
    }

    private static string? ReasonToRefuseSection(DitchProfile profile, DitchType type)
    {
        if (profile.WidthCm < type.MinWidthCm || profile.WidthCm > type.MaxWidthCm)
        {
            return DitchReasons.WidthOutOfRange;
        }

        return profile.DepthUnits < type.MinDepthUnits || profile.DepthUnits > type.MaxChosenDepthUnits
            ? DitchReasons.DepthOutOfRange
            : null;
    }

    private ChannelChain ChainOf(Stroke stroke)
    {
        try
        {
            return GridResolve.ResolveChannel(stroke, terrain.Shape.WidthCells, terrain.Shape.HeightCells, faces);
        }
        catch (ArgumentException)
        {
            // An arc may bend past what a position can hold, which is far outside the map.
            return new ChannelChain([], 0, ChannelFault.OutsideMap);
        }
    }

    private static bool BendsTooTight(Stroke stroke, int minRadiusMm)
    {
        var points = stroke.Points;
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var sagitta = stroke.Primitives[i].SagittaMm;
            if (!ArcRadius.IsAtLeast(points[i].Position, points[i + 1].Position, sagitta, minRadiusMm))
            {
                return true;
            }
        }

        return false;
    }

    private string? ReasonToRefuse(ChannelChain chain, in BuildDitchCommand command)
    {
        if (chain.Fault != ChannelFault.None)
        {
            return ReasonOf(chain);
        }

        if (chain.Faces.Count == 0)
        {
            return DitchReasons.WithoutFaces;
        }

        if (!command.Faces.SequenceEqual(chain.Faces.Select(face => face.Face)))
        {
            return DitchReasons.FacesMismatch;
        }

        return ReasonOfLengths(chain);
    }

    // The water counts lengths in cm: it takes no face that rounds to none, nor one its record cannot hold.
    // [PREGUNTA: the recommended option is applied.] A longer face is refused, not cut to 511 cm, which would change
    // its slope.
    private static string? ReasonOfLengths(ChannelChain chain)
    {
        if (chain.Faces.Any(face => face.LengthMm < ChannelQuantisation.MinLengthMm))
        {
            return DitchReasons.FaceTooShort;
        }

        return chain.Faces.Any(face => face.LengthMm > GpuChannelRecords.MaxLengthMm) ? DitchReasons.FaceTooLong : null;
    }

    private string ReasonOf(ChannelChain chain) => chain.Fault switch
    {
        ChannelFault.OutsideMap => DitchReasons.OutsideMap,
        ChannelFault.FaceHasChannel => DitchReasons.FaceHasChannel,
        ChannelFault.FaceOccupied => faces.WhyOccupied(chain.FaultFace!.Value) ?? DitchReasons.FaceOccupied,
        ChannelFault.FaceTooLong => DitchReasons.FaceTooLong,
        _ => throw new ArgumentOutOfRangeException(nameof(chain), chain.Fault, "Not a fault of a chain."),
    };

    // In a mouth the ditch runs on the land, the inner cell of its end face (rule 3). False if the outer cell of a
    // mouth is not lower than that: there is no hole to open into. Neither the water nor an unmarked end is looked at.
    private bool TryOpenMouths(Stroke stroke, ChannelChain chain, DitchProfile profile, Elevation[] runGrounds)
    {
        var start = GridResolve.StartCellOf(GridResolve.PolylineOf(stroke), terrain.Shape.WidthCells);
        var end = chain.Faces.Aggregate(start, (cell, face) => Across(face.Face, cell));

        return (!profile.OpensAtStart || TryOpen(chain.Faces[0].Face, start, out runGrounds[0]))
            && (!profile.OpensAtEnd || TryOpen(chain.Faces[^1].Face, end, out runGrounds[^1]));
    }

    private bool TryOpen(FaceIndex face, CellIndex outer, out Elevation land)
    {
        land = terrain.Surface(Across(face, outer));

        return terrain.Surface(outer).Units < land.Units;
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

    private readonly record struct Dig(string? Reason, ChannelChain? Chain = null, TerrainEdit Edit = default);
}
