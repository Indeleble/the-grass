using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

public class ForbiddenReferencesTests
{
    private const string Simulation = "TheGrass.Simulation";
    private const string ModApi = "TheGrass.ModApi";
    private const string Presentation = "TheGrass.Presentation";
    private const string Content = "TheGrass.Content";
    private const string WaterGpu = "TheGrass.WaterGpu";
    private const string SimCli = "TheGrass.SimCli";

    // Arch and Friflo are the ECS libraries ruled out by ADR-0006.
    private static readonly string[] ForbiddenForAll =
    [
        "GodotSharp", "GodotSharpEditor", "TheGrass.Content", "TheGrass.Game",
        "JsonSchema.Net", "Arch", "Friflo",
    ];

    // The "never" column of the reference table in the control manifest.
    private static readonly Dictionary<string, string[]> ForbiddenByAssembly = new()
    {
        [Simulation] = [.. ForbiddenForAll, Presentation, "TheGrass.WaterGpu"],
        [ModApi] = [.. ForbiddenForAll, Presentation, Simulation],
        [Presentation] = [.. ForbiddenForAll, "TheGrass.WaterGpu"],
    };

    // ModApi takes no external packages: these framework assemblies are all it may reference.
    private static readonly string[] AllowedForModApi = ["System.Runtime", "System.Collections", "System.Memory"];

    // The «may reference» column of the same table, by exact name, for the assemblies that hold it whole.
    private static readonly Dictionary<string, string[]> AllowedByAssembly = new()
    {
        // JsonPointer.Net comes with JsonSchema.Net, the one approved package (ADR-0007).
        [Content] =
        [
            "TheGrass.Simulation", "TheGrass.ModApi", "JsonSchema.Net", "JsonPointer.Net", "System.Runtime",
            "System.Collections", "System.Collections.Immutable", "System.Linq", "System.Memory",
            "System.Runtime.InteropServices", "System.Runtime.Numerics", "System.Security.Cryptography",
            "System.Text.Encoding.Extensions", "System.Text.Json", "System.Text.RegularExpressions",
            "System.Threading",
        ],
        [WaterGpu] =
        [
            "TheGrass.Simulation", "GodotSharp", "System.Runtime", "System.Collections", "System.Linq",
            "System.Memory", "System.Threading",
        ],

        // Presentation only to prepare the seed (ADR-0009 D7); the assembly list cannot tell what it is used for.
        [SimCli] =
        [
            "TheGrass.Simulation", "TheGrass.Content", "TheGrass.Presentation", "TheGrass.ModApi", "System.Runtime",
            "System.Collections", "System.Collections.Immutable", "System.Console", "System.Linq",
            "System.Text.Encoding.Extensions",
        ],
    };

    [Theory]
    [InlineData(Content)]
    [InlineData(WaterGpu)]
    [InlineData(SimCli)]
    public void Assembly_OnlyReferencesItsAllowedAssemblies(string assemblyName)
    {
        var found = FindOutsideAllowList(ReferenceNames(Assembly.Load(assemblyName)), AllowedByAssembly[assemblyName]);

        Assert.True(found.Count == 0, string.Join(", ", found));
    }

    [Theory]
    [InlineData(Content, "TheGrass.Presentation")]
    [InlineData(Content, "TheGrass.WaterGpu")]
    [InlineData(Content, "GodotSharp")]
    [InlineData(WaterGpu, "TheGrass.Content")]
    [InlineData(WaterGpu, "TheGrass.Presentation")]
    [InlineData(SimCli, "TheGrass.WaterGpu")]
    [InlineData(SimCli, "GodotSharp")]
    public void AReferenceOutsideItsList_IsReported(string assemblyName, string reference)
    {
        var allowed = AllowedByAssembly[assemblyName];

        var found = FindOutsideAllowList([.. allowed, reference], allowed);

        Assert.NotEmpty(allowed);
        Assert.Equal([reference], found);
    }

    [Theory]
    [InlineData(Simulation)]
    [InlineData(ModApi)]
    [InlineData(Presentation)]
    public void Ensamblado_NoReferenciaNadaProhibido(string assemblyName)
    {
        var assembly = Assembly.Load(assemblyName);

        var found = FindReferences(assembly, ForbiddenByAssembly[assemblyName]);

        Assert.Empty(found);
    }

    [Theory]
    [InlineData(Simulation, "GodotSharp")]
    [InlineData(Simulation, "GodotSharpEditor")]
    [InlineData(Simulation, "TheGrass.Presentation")]
    [InlineData(Simulation, "TheGrass.Content")]
    [InlineData(Simulation, "TheGrass.Game")]
    [InlineData(Simulation, "TheGrass.WaterGpu")]
    [InlineData(Simulation, "JsonSchema.Net")]
    [InlineData(Simulation, "Arch")]
    [InlineData(Simulation, "Arch.System")]
    [InlineData(Simulation, "Friflo.Engine.ECS")]
    [InlineData(ModApi, "GodotSharp")]
    [InlineData(ModApi, "GodotSharpEditor")]
    [InlineData(ModApi, "TheGrass.Simulation")]
    [InlineData(ModApi, "TheGrass.Presentation")]
    [InlineData(ModApi, "TheGrass.Content")]
    [InlineData(ModApi, "TheGrass.Game")]
    [InlineData(ModApi, "JsonSchema.Net")]
    [InlineData(ModApi, "Arch")]
    [InlineData(ModApi, "Arch.System")]
    [InlineData(ModApi, "Friflo.Engine.ECS")]
    [InlineData(Presentation, "GodotSharp")]
    [InlineData(Presentation, "GodotSharpEditor")]
    [InlineData(Presentation, "TheGrass.Content")]
    [InlineData(Presentation, "TheGrass.Game")]
    [InlineData(Presentation, "TheGrass.WaterGpu")]
    [InlineData(Presentation, "JsonSchema.Net")]
    [InlineData(Presentation, "Arch")]
    [InlineData(Presentation, "Friflo.Engine.ECS")]
    public void ReferenciaVetada_SeDetecta(string assemblyName, string reference)
    {
        var found = FindForbidden([reference], ForbiddenByAssembly[assemblyName]);

        Assert.Equal([reference], found);
    }

    [Theory]
    [InlineData(Simulation, "TheGrass.ModApi")]
    [InlineData(Simulation, "System.Runtime")]
    [InlineData(Simulation, "Architecture")]
    [InlineData(ModApi, "System.Runtime")]
    [InlineData(Presentation, "TheGrass.Simulation")]
    [InlineData(Presentation, "TheGrass.ModApi")]
    public void ReferenciaPermitida_NoSeMarca(string assemblyName, string reference)
    {
        var found = FindForbidden([reference], ForbiddenByAssembly[assemblyName]);

        Assert.Empty(found);
    }

    [Fact]
    public void Comprobador_DetectaUnaReferenciaReal()
    {
        var found = FindReferences(typeof(ForbiddenReferencesTests).Assembly, ["System.Runtime"]);

        Assert.Contains("System.Runtime", found);
    }

    [Fact]
    public void ModApi_SoloReferenciaEnsambladosPermitidos()
    {
        var found = FindOutsideAllowList(ReferenceNames(Assembly.Load(ModApi)), AllowedForModApi);

        Assert.Empty(found);
    }

    // A framework name does not open its whole family: System.Reactive is a package.
    [Theory]
    [InlineData("Newtonsoft.Json")]
    [InlineData("System.Reactive")]
    [InlineData("System.Runtime.Caching")]
    [InlineData("TheGrass.Simulation")]
    public void ReferenciaFueraDeLaLista_SeMarca(string reference)
    {
        var found = FindOutsideAllowList(["System.Runtime", reference], AllowedForModApi);

        Assert.Equal([reference], found);
    }

    // Exact names, unlike the banned families.
    private static List<string> FindOutsideAllowList(IEnumerable<string> references, IEnumerable<string> allowedNames) =>
        references.Except(allowedNames, StringComparer.Ordinal).ToList();

    private static IEnumerable<string> ReferenceNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(reference => reference.Name ?? string.Empty);

    private static List<string> FindReferences(Assembly assembly, IEnumerable<string> forbiddenNames) =>
        FindForbidden(ReferenceNames(assembly), forbiddenNames);

    private static List<string> FindForbidden(IEnumerable<string> references, IEnumerable<string> forbiddenNames)
    {
        return references.Where(name => forbiddenNames.Any(forbidden => IsInFamily(name, forbidden))).ToList();
    }

    // A forbidden name also covers its companion assemblies, such as Arch.System.
    private static bool IsInFamily(string name, string family) =>
        name == family || name.StartsWith($"{family}.", StringComparison.Ordinal);
}
