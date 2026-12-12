using System;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <param name="Content">The content of the base game and of the data mods.</param>
/// <param name="SeedText">The normalised seed.</param>
/// <param name="Purposes">The registry of the game, as the root validates it.</param>
public sealed record ValleyRequest(ContentSet Content, string SeedText, int MapSizeM, RollPurposeRegistry Purposes);

/// <summary>
/// The valley of a seed, as the root takes it (ADR-0029 D15). It is the only place that mounts a generator for a
/// game, both to create one and to load it.
/// </summary>
public sealed record SessionValley(InitialTerrain Terrain, GeneratedMap Map)
{
    /// <exception cref="OperationCanceledException">The generation was cancelled.</exception>
    public static SessionValley Generate(
        ValleyRequest request, IProgress<MapGenerationProgress>? progress, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(request);
        var content = request.Content;
        var data = SessionBase.TableOf<MapGenerationData>(content).Get(0);
        var generator = MapGenerator.Create(
            request.Purposes,
            SessionBase.TableOf<RoadLimitParameters>(content).Get(0).MinNodeSpacingM,
            Strata(content),
            Plants(content));
        var map = generator.Generate(
            new MapGenerationRequest(request.SeedText, request.MapSizeM, data), progress, cancellation);
        return new SessionValley(TerrainHandOff.Of(map.Content!), map);
    }

    private static StrataParameters Strata(ContentSet content) => new(
        TextIds(SessionBase.TableOf<Substrate>(content)),
        SessionBase.TableOf<TerraformingParameters>(content).Get(0).TopLayerThicknessM);

    private static VegetationCatalogue Plants(ContentSet content)
    {
        var species = SessionBase.TableOf<PlantSpecies>(content);
        var time = SessionBase.TableOf<WorldTimeParameters>(content).Get(0);
        var calendar = new Calendar(time.WorldStepSeconds, time.DaysPerSeason, time.StartSecondOfDay);
        return new VegetationCatalogue(
            TextIds(species), [.. Enumerable.Range(0, species.Count).Select(species.Get)], calendar.Factor);
    }

    private static string[] TextIds<T>(IContentTable<T> table) =>
        [.. Enumerable.Range(0, table.Count).Select(table.TextIdOf)];
}
