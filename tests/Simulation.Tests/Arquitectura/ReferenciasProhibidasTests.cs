using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace TheGrass.Simulation.Tests.Arquitectura;

public class ReferenciasProhibidasTests
{
    private const string Simulation = "TheGrass.Simulation";
    private const string ModApi = "TheGrass.ModApi";
    private const string Presentation = "TheGrass.Presentation";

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
        [Presentation] = ForbiddenForAll,
    };

    // ModApi takes no external packages: these framework assemblies are all it may reference.
    private static readonly string[] AllowedForModApi = ["System.Runtime", "System.Collections", "System.Memory"];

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
        var found = FindReferences(typeof(ReferenciasProhibidasTests).Assembly, ["System.Runtime"]);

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
