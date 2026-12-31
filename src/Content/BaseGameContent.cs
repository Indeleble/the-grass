using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Content;

/// <summary>The size of the region of an open tool and of its columns, without naming the simulation's records.</summary>
/// <param name="MarginChunks">How many chunks around the plan are published.</param>
/// <param name="ColumnFillDepths">How many fills deep a published column may be.</param>
public sealed record ToolRegionData(int MarginChunks, int ColumnFillDepths);

/// <summary>The material of a new free wall, without naming the simulation's records.</summary>
/// <param name="Material">Its place among the wall materials of the terraforming, which the evaluator takes.</param>
/// <param name="MaxHeightM">The tallest wall it holds.</param>
public sealed record ToolWallData(int Material, double MaxHeightM);

/// <summary>The ditches the player may trace.</summary>
/// <param name="Types">Every ditch type.</param>
/// <param name="TypeId">The one the ditch tool traces.</param>
public sealed record ToolDitchData(IContentTable<DitchType> Types, int TypeId)
{
    /// <summary>The evaluator of the owner over these types: built here, as the game does not name it.</summary>
    public DitchPlanEvaluator EvaluatorWith(IRoadRulesReader roadRules) => new(Types, roadRules);
}

/// <summary>The data of the base game and every check on it, listed only here (ADR-0029 D1).</summary>
public static class BaseGameContent
{
    // The id of an entry of data/, not a balance value: the one ditch of the base game, which the tool traces while
    // the player has no way to choose another.
    private const string ToolDitchTypeId = "earth";

    /// <returns>The content of the base game, ready for the simulation.</returns>
    /// <exception cref="ContentLoadException">
    /// The folder has errors, among them a data file that no binding of this list reads.
    /// </exception>
    public static ContentSet Load(string dataFolder) => LoadWithPresentation(dataFolder).Content;

    /// <returns>The content of the base game with the presentation data of the load, which the host reads.</returns>
    /// <exception cref="ContentLoadException">As in <see cref="Load"/>.</exception>
    public static LoadedContent LoadWithPresentation(string dataFolder) =>
        new ContentLoader(dataFolder, Tables(), Validators(), parameters: Parameters()).LoadWithMods();

    /// <returns>What the presentation needs to time the game, without naming the simulation's records.</returns>
    public static TimeData Time(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var world = Only<WorldTimeParameters>(loaded.Content, WorldTimeBinding.Name);
        var bands = Presentation<DayBand>(loaded, DayBandsBinding.Name);
        var presentation = Presentation<TimePresentation>(loaded, TimePresentationBinding.Name);
        return new TimeData(
            presentation.Get(presentation.IdOf(TimePresentationBinding.EntryId)),
            [.. Enumerable.Range(0, bands.Count).Select(bands.Get)],
            world.WorldStepSeconds,
            world.MaxStepsPerSecond);
    }

    /// <returns>How the terrain is drawn, which only the presentation reads.</returns>
    public static TerrainView TerrainView(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var view = Presentation<TerrainView>(loaded, TerrainViewBinding.Name);
        return view.Get(view.IdOf(TerrainViewBinding.EntryId));
    }

    /// <returns>How the water is drawn.</returns>
    public static WaterViewParameters WaterView(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var view = Presentation<WaterViewParameters>(loaded, WaterViewBinding.Name);
        return view.Get(view.IdOf(WaterViewBinding.EntryId));
    }

    /// <returns>How the games are recorded, which only the host reads.</returns>
    public static RecordingParameters Recording(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var recording = Presentation<RecordingParameters>(loaded, RecordingBinding.Name);
        return recording.Get(recording.IdOf(RecordingBinding.EntryId));
    }

    /// <returns>The camera parameters, which the presentation converts and validates.</returns>
    public static CameraParameters Camera(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var camera = Presentation<CameraParameters>(loaded, CameraBinding.Name);
        return camera.Get(camera.IdOf(CameraBinding.EntryId));
    }

    /// <returns>The parameters of the snap and of the guides, which the drawing tools read.</returns>
    public static DrawingToolParameters DrawingTool(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var drawing = Presentation<DrawingToolParameters>(loaded, DrawingToolBinding.Name);
        return drawing.Get(drawing.IdOf(DrawingToolBinding.EntryId));
    }

    /// <returns>The default controls, which the presentation converts and validates.</returns>
    public static ControlsData Controls(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var controls = Presentation<ControlsData>(loaded, ControlsBinding.Name);
        return controls.Get(controls.IdOf(ControlsBinding.EntryId));
    }

    /// <returns>The keyboard layouts, which the presentation converts.</returns>
    public static IReadOnlyList<KeyboardLayoutData> KeyboardLayouts(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var layouts = Presentation<KeyboardLayoutData>(loaded, KeyboardLayoutBinding.Name);
        return [.. Enumerable.Range(0, layouts.Count).Select(layouts.Get)];
    }

    /// <returns>What the replica of a tool's region needs, read from the same parameters the publisher reads.</returns>
    public static ToolRegionData ToolRegion(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var terraforming = Only<TerraformingParameters>(loaded.Content, TerraformingBinding.Name);
        return new ToolRegionData(terraforming.ToolRegionMarginChunks, terraforming.ColumnFillsDepthMax);
    }

    /// <returns>The material of <c>default_wall_material</c> and the tallest wall it holds.</returns>
    public static ToolWallData ToolWall(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var materials = Only<TerraformingParameters>(loaded.Content, TerraformingBinding.Name).WallMaterials;

        // The cross check of the drawing tools has already turned down a material that is none of these.
        var wanted = DrawingTool(loaded).DefaultWallMaterial;
        var (material, index) = materials.Select((wall, place) => (wall, place)).Single(m => m.wall.ResourceId == wanted);
        return new ToolWallData(index, material.MaxWallHeightM);
    }

    /// <returns>The ditch types and the one the tool traces.</returns>
    public static ToolDitchData ToolDitch(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var types = (IContentTable<DitchType>)loaded.Content.Tables[DitchTypeBinding.Name];
        return new ToolDitchData(types, types.IdOf(ToolDitchTypeId));
    }

    private static IContentTable<T> Presentation<T>(LoadedContent loaded, string table) =>
        (IContentTable<T>)loaded.Presentation.Tables[table];

    /// <returns>
    /// The request of a new game, with what only data/ says, so that no host reads it on its own.
    /// </returns>
    // The size of the map is the only one data/ offers, so the creation cannot turn it down.
    public static NewGameRequest NewGame(ContentSet content, string seed) => new(
        content,
        seed,
        Only<MapGenerationData>(content, MapGenerationBinding.Name).River.MapSizeM,
        Only<WaterCoreParameters>(content, WaterCoreBinding.Name).ReadDelaySteps);

    private static T Only<T>(ContentSet content, string table)
        where T : class, IContentRecord
    {
        var records = (IContentTable<T>)content.Tables[table];
        return records.Get(records.IdOf(table));
    }

    /// <returns>The tables of the base game, so that whoever loads it with a check of its own lists none by hand.</returns>
    public static IReadOnlyList<TableBinding> Tables() =>
    [
        SubstrateBinding.Table,
        SpeciesBinding.Table,
        RoadTypeBinding.Table,
        RoadSurfaceBinding.Table,
        DitchTypeBinding.Table,
        .. ResourceCatalogBinding.Tables,
        ResourceCatalogBinding.ReturnForms,
        DayBandsBinding.Table,
        TimePresentationBinding.Table,
        TerrainViewBinding.Table,
        WaterViewBinding.Table,
        CameraBinding.Table,
        ControlsBinding.Table,
        KeyboardLayoutBinding.Table,
        DrawingToolBinding.Table,
        RecordingBinding.Table,
    ];

    /// <returns>The parameter files of the base game, as in <see cref="Tables"/>.</returns>
    public static IReadOnlyList<ParameterBinding> Parameters() =>
    [
        WorldTimeBinding.Parameters,
        LifecycleBinding.Parameters(),
        LifecycleBinding.Names,
        NeedsDefinitionValidator.Needs,
        NeedsDefinitionValidator.Schedule,
        TextBinding.Parameters,
        RoadJunctionBinding.Parameters,
        WaterCoreBinding.Parameters,
        MapGenerationBinding.Parameters,
        RoadLimitsBinding.Parameters,
        RoadMovementBinding.Parameters,
        TerraformingBinding.Parameters,
        HydrologyBinding.Parameters,
        VegetationBinding.Parameters,
    ];

    // Those the parameter files bring along are not listed: the loader takes them from their bindings.
    /// <returns>The cross validators of the base game, as in <see cref="Tables"/>.</returns>
    public static IReadOnlyList<ICrossValidator> Validators() =>
    [
        new ResourceCrossValidator(),
        new RoadTypeValidator(),
        new RoadSurfaceValidator(),
        DitchTypeBinding.Validator,
        DayBandsBinding.Validator,
        SubstrateHydraulicsBinding.Validator,
        TerrainViewBinding.Validator,
        ControlsBinding.Validator,
        DrawingToolBinding.Validator,
    ];
}
