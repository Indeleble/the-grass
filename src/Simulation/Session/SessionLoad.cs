using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <param name="Result">How the load ended.</param>
/// <param name="Session">The loaded game, or null if the load did not end well.</param>
public sealed record SessionLoadResult(LoadResult Result, GameSession? Session);

/// <summary>Loads a saved game by mounting it with the root (ADR-0029 D2).</summary>
public static class SessionLoad
{
    /// <remarks>
    /// The mods of the request must be new instances: they are initialised before the save is known to load, so those
    /// of the game being played would be left tied to a world that may be thrown away. A mounting that fails, such as
    /// a mod that throws while it starts, throws instead of giving a result.
    /// </remarks>
    /// <param name="request">
    /// What the host hands for the game of a header: its mods and the valley of its seed (ADR-0029 D2, D15).
    /// </param>
    /// <param name="decisions">What the player chooses if the mods differ, and whether to enter with a different <c>data/</c>; without it any difference in mods or data refuses the load.</param>
    public static SessionLoadResult Load(
        Stream save, Func<SaveHeader, SessionRequest> request, ContentAliasTable aliases,
        ILoadDecisions? decisions = null)
    {
        var contentIds = new ContentIdResolver(aliases);
        SessionRequest? asked = null;
        GameSession? session = null;
        var result = WorldLoader.Load(
            save,
            _ =>
            {
                Register(contentIds, asked!);
                session = GameSession.Build(asked!);
                return session.World;
            },
            contentIds,
            file =>
            {
                asked = OfTheSave(request(file.Header), file.Header);
                return SidesRefusal(file, asked.Terrain.Shape)
                    ?? ClockRefusal(file, ref asked)
                    ?? ModsRefusal(file, ref asked, decisions);
            });

        if (result.Status != LoadStatus.Loaded)
        {
            return new SessionLoadResult(result, Session: null);
        }

        session!.Deliver();
        return new SessionLoadResult(result, session);
    }

    private static LoadResult? SidesRefusal(SaveFile file, GridShape shape)
    {
        var header = file.Header;
        var same = header.MapSideCells == shape.WidthCells
            && header.MapSideCells == shape.HeightCells
            && header.ChunkSideCells == shape.ChunkSideCells;

        return same
            ? null
            : new LoadResult(
                LoadStatus.Damaged,
                file,
                $"The save has a map side of {header.MapSideCells} cells and a chunk side of " +
                $"{header.ChunkSideCells}; the terrain of this run has a map side of {shape.WidthCells} by " +
                $"{shape.HeightCells} and a chunk side of {shape.ChunkSideCells}.");
    }

    // Puts in the request the time of the save: the step of its header and the calendar of its clock.
    private static LoadResult? ClockRefusal(SaveFile file, ref SessionRequest request)
    {
        var data = SessionBase.TableOf<WorldTimeParameters>(request.Content).Get(0);
        var clock = file.StateSections.FirstOrDefault(section => section.SystemId == SimulationWorld.ClockSystemId);
        try
        {
            if (clock?.StateVersion != SimulationWorld.ClockStateVersion)
            {
                throw new InvalidDataException("This game reads another version of the clock.");
            }

            var (daysPerSeason, startSecondOfDay) = SimulationWorld.SavedCalendar(clock.State);
            var time = data with
            {
                WorldStepSeconds = file.Header.WorldStepSeconds,
                DaysPerSeason = daysPerSeason,
                StartSecondOfDay = startSecondOfDay,
            };

            // Built only to reject a time no calendar can follow, or a wait of the water of a day of it or longer.
            _ = new DeferredDayState(time, request.DeferredDelaySteps);
            request = request with { SavedTime = time };
            return null;
        }
        catch (Exception error) when (error is InvalidDataException or ArgumentOutOfRangeException)
        {
            return new LoadResult(
                LoadStatus.Damaged, file, $"The calendar of the save cannot be loaded: {error.Message}")
            {
                Section = SimulationWorld.ClockSystemId,
            };
        }
    }

    // Leaves in the request the mods of the save only, as ADR-0012 D12 asks.
    private static LoadResult? ModsRefusal(SaveFile file, ref SessionRequest request, ILoadDecisions? decisions)
    {
        var saved = file.Header.Mods;
        var report = ModSetCheck.Compare(saved, Present(saved, request.Mods));
        var goesOn = decisions is null
            ? !report.Blocked && report.Notices.Count == 0
            : ModSetCheck.Accept(report, decisions);
        if (!goesOn)
        {
            return new LoadResult(LoadStatus.ModsDiffer, file, "The mods are not those of the save.")
            {
                Mods = report,
            };
        }

        if (!ModSetCheck.AcceptData(file.Header, request.Content, report, decisions ?? RefusesEverything.Instance))
        {
            return new LoadResult(
                LoadStatus.DataDiffers, file,
                $"The data of the save ({file.Header.DataHash}) is not that of this run ({request.Content.Hash}).");
        }

        var used = report.LoadSet.Select(mod => mod.Id).ToHashSet(StringComparer.Ordinal);
        request = request with { Mods = [.. request.Mods.Where(mod => used.Contains(mod.Id))] };
        return null;
    }

    // Stands for the player when the host gives no way to ask: a difference is then a refusal.
    private sealed class RefusesEverything : ILoadDecisions
    {
        public static readonly RefusesEverything Instance = new();

        public bool EnterWithModDifferences(ModSetReport report) => false;

        public bool EnterWithChangedData(string savedHash, string currentHash) => false;
    }

    // The order of the request is not that of the player, so it is compared in the order of the save. A loaded mod
    // has no fingerprint until there is a mod loader (ADR-0021 D9), so the saved one is taken as its own.
    private static List<PresentMod> Present(IReadOnlyList<SavedMod> saved, IReadOnlyList<LoadedMod> mods)
    {
        var places = saved.Select((mod, place) => (mod.Id, place)).ToDictionary(
            entry => entry.Id, entry => entry.place, StringComparer.Ordinal);

        return [.. mods
            .OrderBy(mod => places.GetValueOrDefault(mod.Id, saved.Count))
            .Select(mod => new PresentMod(
                mod.Id,
                mod.Version,
                places.TryGetValue(mod.Id, out var place) ? saved[place].Fingerprint : default))];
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
        contentIds.Register("road_types", SessionBase.TableOf<RoadType>(request.Content));
        contentIds.Register("ditch_types", SessionBase.TableOf<DitchType>(request.Content));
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
