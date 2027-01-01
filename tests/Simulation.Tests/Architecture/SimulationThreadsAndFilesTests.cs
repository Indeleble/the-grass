using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>
/// The simulation starts no thread and opens no file, save the types listed here, each with the ADR that asks for
/// it. Locks, atomics and cancellation are not threads and are free.
/// </summary>
public class SimulationThreadsAndFilesTests
{
    // An entry that stops matching fails, so the lists can only shrink.
    private static readonly (string Type, string Reason)[] AcceptedThreads =
    [
        ("TheGrass.Simulation.Loop.PartitionRunner", "the partitions of a phase run on its own threads (ADR-0002 D6)"),
        ("TheGrass.Simulation.Water.PooledPartitionRunner", "the partitions of the water run on the pool (ADR-0002 D6)"),
        ("TheGrass.Simulation.Loop.ThreadedSimulationRunner", "the steps run on a thread of their own (ADR-0002 D7)"),
        ("TheGrass.Simulation.MapGeneration.ReliefStep", "each chunk of relief is a pure function (ADR-0009 D6)"),
        ("TheGrass.Simulation.Publication.BetweenStepsView", "publishes between steps, off the caller (ADR-0024 D5)"),
    ];

    private static readonly (string Type, string Reason)[] AcceptedFiles = [];

    [Fact]
    public void Simulation_StartsNoThreadBeyondTheAcceptedTypes() =>
        AssertOnlyAccepted(Threads(), AcceptedThreads);

    [Fact]
    public void Simulation_OpensNoFileBeyondTheAcceptedTypes() => AssertOnlyAccepted(Files(), AcceptedFiles);

    [Theory]
    [InlineData(nameof(ThreadFixture.NewThread), "System.Threading.Thread")]
    [InlineData(nameof(ThreadFixture.Pool), "System.Threading.ThreadPool")]
    [InlineData(nameof(ThreadFixture.InParallel), "System.Threading.Tasks.Parallel")]
    [InlineData(nameof(ThreadFixture.InATask), "System.Threading.Tasks.Task")]
    [InlineData(nameof(ThreadFixture.Timed), "System.Threading.Timer")]
    [InlineData(nameof(ThreadFixture.Linq), "System.Linq.ParallelEnumerable")]
    public void ASampleThatRunsOnAnotherThread_IsReported(string method, string api)
    {
        var found = ForbiddenApiScanner.ScanThreads(typeof(ThreadFixture).Assembly);

        Assert.Contains(found, use => use.TypeName == typeof(ThreadFixture).FullName && use.MemberName == method
            && use.Api.StartsWith(api, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(nameof(FileFixture.Read), "System.IO.File")]
    [InlineData(nameof(FileFixture.Folder), "System.IO.Directory")]
    [InlineData(nameof(FileFixture.Open), "System.IO.FileStream")]
    [InlineData(nameof(FileFixture.Write), "System.IO.StreamWriter")]
    [InlineData(nameof(FileFixture.Temporary), "System.IO.Path.GetTempFileName")]
    public void ASampleThatReachesTheDisk_IsReported(string method, string api)
    {
        var found = ForbiddenApiScanner.ScanFiles(typeof(FileFixture).Assembly);

        Assert.Contains(found, use => use.TypeName == typeof(FileFixture).FullName && use.MemberName == method
            && use.Api == api);
    }

    [Fact]
    public void ASampleWithLocksAtomicsStreamsInMemoryAndPathText_IsNotReported()
    {
        var assembly = typeof(AllowedSynchronisationFixture).Assembly;

        var found = ForbiddenApiScanner.ScanThreads(assembly)
            .Concat(ForbiddenApiScanner.ScanFiles(assembly))
            .Where(use => use.TypeName == typeof(AllowedSynchronisationFixture).FullName);

        Assert.Empty(found);
    }

    private static IReadOnlyList<ForbiddenUse> Threads() =>
        ForbiddenApiScanner.ScanThreads(System.Reflection.Assembly.Load("TheGrass.Simulation"));

    private static IReadOnlyList<ForbiddenUse> Files() =>
        ForbiddenApiScanner.ScanFiles(System.Reflection.Assembly.Load("TheGrass.Simulation"));

    // Lambdas and closures belong to the type that wrote them.
    private static void AssertOnlyAccepted(IReadOnlyList<ForbiddenUse> found, (string Type, string Reason)[] accepted)
    {
        var byType = found.ToLookup(use => use.TypeName.Split('+')[0]);

        var unexpected = byType.Where(uses => accepted.All(entry => entry.Type != uses.Key)).SelectMany(uses => uses);
        var stale = accepted.Where(entry => !byType.Contains(entry.Type)).Select(entry => $"stale: {entry.Type}");

        var failures = unexpected.Select(use => use.ToString()).Concat(stale).ToList();
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }
}

internal static class ThreadFixture
{
    public static Thread NewThread() => new(static () => { });

    public static bool Pool() => ThreadPool.QueueUserWorkItem(static _ => { });

    public static void InParallel() => Parallel.For(0, 1, static _ => { });

    public static Task InATask() => Task.Run(static () => { });

    public static Timer Timed() => new(static _ => { });

    public static int[] Linq(int[] values) => [.. values.AsParallel()];
}

internal static class FileFixture
{
    public static string Read(string path) => File.ReadAllText(path);

    public static bool Folder(string path) => Directory.Exists(path);

    public static void Open(string path) => new FileStream(path, FileMode.Open).Dispose();

    public static void Write(string path) => new StreamWriter(path).Dispose();

    public static string Temporary() => Path.GetTempFileName();
}

internal static class AllowedSynchronisationFixture
{
    public static int Guarded(object gate, ref int counter, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        lock (gate)
        {
            return Interlocked.Increment(ref counter);
        }
    }

    public static string Joined(string folder, string name)
    {
        using var memory = new MemoryStream();
        return Path.Combine(folder, name);
    }
}
