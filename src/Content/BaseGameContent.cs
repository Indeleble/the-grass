using System.Collections.Generic;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Session;

namespace TheGrass.Content;

/// <summary>The data of the base game and every check on it, listed only here (ADR-0029 D1).</summary>
public static class BaseGameContent
{
    /// <returns>The content of the base game, ready for the simulation.</returns>
    /// <exception cref="ContentLoadException">
    /// The folder has errors, among them a data file that no binding of this list reads.
    /// </exception>
    public static ContentSet Load(string dataFolder) =>
        new ContentLoader(dataFolder, Tables(), Validators(), parameters: Parameters()).Load();

    public static NewGameRequest NewGame(ContentSet content, string seed) => throw new System.NotImplementedException();

    private static IReadOnlyList<TableBinding> Tables() =>
    [
        SubstrateBinding.Table,
        SpeciesBinding.Table,
        RoadTypeBinding.Table,
        RoadSurfaceBinding.Table,
        .. ResourceCatalogBinding.Tables,
        ResourceCatalogBinding.ReturnForms,
        DayBandsBinding.Table,
    ];

    private static IReadOnlyList<ParameterBinding> Parameters() =>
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
    ];

    // Those the parameter files bring along are not listed: the loader takes them from their bindings.
    private static IReadOnlyList<ICrossValidator> Validators() =>
    [
        new ResourceCrossValidator(),
        new RoadTypeValidator(),
        new RoadSurfaceValidator(),
        DayBandsBinding.Validator,
    ];
}
