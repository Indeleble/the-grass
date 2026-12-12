using System;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <param name="Result">How the load ended.</param>
/// <param name="Session">The loaded game, or null if the load did not end well.</param>
public sealed record SessionLoadResult(LoadResult Result, GameSession? Session);

/// <summary>Loads a saved game by mounting it with the root (ADR-0029 D2).</summary>
public static class SessionLoad
{
    /// <param name="request">
    /// What the host hands for the game of a header: its mods and the valley of its seed (ADR-0029 D2, D15).
    /// </param>
    public static SessionLoadResult Load(
        Stream save, Func<SaveHeader, SessionRequest> request, ContentAliasTable aliases,
        ILoadDecisions? decisions = null)
    {
        var contentIds = new ContentIdResolver(aliases);
        GameSession? session = null;
        var result = WorldLoader.Load(
            save,
            file =>
            {
                var mounted = OfTheSave(request(file.Header), file.Header);
                Register(contentIds, mounted);
                session = GameSession.Build(mounted);
                return session.World;
            },
            contentIds);

        if (result.Status != LoadStatus.Loaded)
        {
            return new SessionLoadResult(result, Session: null);
        }

        session!.Deliver();
        return new SessionLoadResult(result, session);
    }

    // The saved values rule over those of the host (ADR-0012 D13).
    private static SessionRequest OfTheSave(SessionRequest request, SaveHeader header) => request with
    {
        Seed = header.SeedText,
        DeferredDelaySteps = header.WaterDelaySteps,
        CompletedSteps = header.Step,
        LoadsASave = true,
    };

    // Every table whose ids a section of the root writes.
    private static void Register(ContentIdResolver contentIds, SessionRequest request)
    {
        contentIds.Register("resources", SessionBase.TableOf<ResourceDefinition>(request.Content));
        contentIds.RegisterCodes("substrates", Substrates(request.Terrain));
        contentIds.RegisterCodes(LifecycleStateCodec.DeathCauseTable, textId =>
            DeathCauses.CodeOf(textId) is var code && code != DeathCauses.NoCode ? code : ContentRefColumn.None);
    }

    // The terrain numbers its substrates as its own list does.
    private static Func<string, int> Substrates(InitialTerrain terrain)
    {
        var ids = terrain.SubstrateIds.ToList();
        return textId => ids.IndexOf(textId) is var at && at >= 0 ? at : ContentRefColumn.None;
    }
}
