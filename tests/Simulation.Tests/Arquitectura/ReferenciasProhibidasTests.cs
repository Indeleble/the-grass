using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace TheGrass.Simulation.Tests.Arquitectura;

public class ReferenciasProhibidasTests
{
    private static readonly string[] GodotAssemblies = ["GodotSharp", "GodotSharpEditor"];

    [Theory]
    [InlineData("TheGrass.Simulation")]
    [InlineData("TheGrass.ModApi")]
    public void Ensamblado_NoReferenciaGodot(string assemblyName)
    {
        var assembly = Assembly.Load(assemblyName);

        var found = FindReferences(assembly, GodotAssemblies);

        Assert.Empty(found);
    }

    [Fact]
    public void Comprobador_DetectaUnaReferenciaProhibida()
    {
        var found = FindReferences(typeof(ReferenciasProhibidasTests).Assembly, ["System.Runtime"]);

        Assert.NotEmpty(found);
    }

    private static List<string> FindReferences(Assembly assembly, IEnumerable<string> forbiddenNames)
    {
        return assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => forbiddenNames.Contains(name))
            .ToList();
    }
}
