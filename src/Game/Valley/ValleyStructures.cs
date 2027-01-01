using Godot;
using TheGrass.Content;
using TheGrass.Game.Terrain;
using TheGrass.Game.Tools;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.Valley;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace TheGrass.Game.Valley;

/// <summary>What <see cref="ValleyStructures"/> reads of the valley: the walls and the roads the publications bring, the
/// replica whose chunks move the ground and the ground itself.</summary>
internal sealed record StructureSources(
    BuiltWalls Walls, ValleyRoadField Roads, ViewMirror Mirror, TerrainHeightSampler Ground);

/// <summary>
/// What stands on the ground of the valley: the built walls and the footbridges. It also lays again, when a work moves
/// the ground, what the plan of the terrain tool stands on it. Composition only: no rules.
/// </summary>
public partial class ValleyStructures : Node3D
{
    private readonly BuiltWallsNode _builtWalls = new();
    private readonly Terrain.FootbridgeView _footbridges = new();
    // All null until mounted.
    private StructureSources? _sources;
    private BuiltWallSight _wallSight = null!;
    private FootbridgeSight _footbridgeSight = null!;
    private ReliefListener _planOnGround = null!;

    public override void _Ready()
    {
        AddChild(_builtWalls);
        AddChild(_footbridges);
    }

    internal void Mount(HostedGame game, MountedTools tools, StructureSources sources)
    {
        _sources = sources;
        _wallSight = new BuiltWallSight(sources.Walls, game.TerrainLayout, tools.WallGround)
        {
            Demolition = tools.Demolition,
        };
        _builtWalls.Attach(_wallSight, BaseGameContent.DrawingTool(game.Content).PlanView);
        _footbridgeSight = FootbridgeSightOf(game, sources.Ground);
        // The terrain plan and the elevation of a wall stand on the ground: they are laid on it again when a work moves
        // it (story 088d3b2), and so are the built walls, which only mind the chunks around them (story 088d4b).
        var (sight, walls) = (tools.Sight, tools.Walls);
        _planOnGround = new ReliefListener(() =>
        {
            sight.GroundChanged();
            walls.Refresh();
        });
        sources.Mirror.ChunkApplied += LayOnNewGround;
    }

    /// <summary>Called once a frame, after the publications, which bring the ground and what stands on it.</summary>
    /// <param name="groundIsBuilt">The walls and the footbridges stand on the ground, so they wait for it.</param>
    public void Frame(bool groundIsBuilt)
    {
        if (!groundIsBuilt || _sources is null)
        {
            return;
        }

        _builtWalls.Frame();
        if (_footbridgeSight.TakeDrawing(_sources.Roads.Network) is { } meshes)
        {
            _footbridges.Show(meshes);
        }
    }

    public override void _ExitTree()
    {
        if (_sources is not null)
        {
            _sources.Mirror.ChunkApplied -= LayOnNewGround;
        }
    }

    private void LayOnNewGround(LayerId layer, int chunk)
    {
        _wallSight.OnChunkApplied(layer, chunk);
        _footbridgeSight.OnChunkApplied(layer, chunk);
        _planOnGround.OnChunkApplied(layer, chunk);
    }

    private FootbridgeSight FootbridgeSightOf(HostedGame game, TerrainHeightSampler ground)
    {
        var look = BaseGameContent.TerrainView(game.Content).Footbridge;
        _footbridges.Attach(Color.Color8(look.Colour.Red, look.Colour.Green, look.Colour.Blue));
        var shape = new FootbridgeShape(look.DeckThicknessMm, look.PierSideMm);

        return new FootbridgeSight(game.Session.RoadPlanning.Rules.Footbridge?.TypeId, shape, ground.HeightAt);
    }
}
