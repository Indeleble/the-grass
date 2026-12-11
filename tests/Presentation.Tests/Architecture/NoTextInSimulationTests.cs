using System;
using System.Linq;
using System.Reflection;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Loop;
using Xunit;

namespace TheGrass.Presentation.Tests.Architecture;

// A state or a saved game cannot hold a translated text if what writes them cannot reach the translator.
public class NoTextInSimulationTests
{
    private static readonly string[] TextAssemblies = ["TheGrass.Presentation", "MessageFormat"];

    [Theory]
    [InlineData(typeof(SimulationWorld))]
    [InlineData(typeof(Mass))]
    public void SimulationAndModApi_DoNotReferenceThePresentationOrTheIcuLibrary(Type typeInTheAssembly)
    {
        Assert.DoesNotContain(ReferencesOf(typeInTheAssembly.Assembly), IsAboutText);
    }

    // Guards the names above: if the library were renamed, the test before would pass without looking.
    [Fact]
    public void Presentation_ReferencesTheIcuLibraryByTheNameThisTestLooksFor()
    {
        Assert.Contains(ReferencesOf(typeof(TextCatalogue).Assembly), IsAboutText);
    }

    private static string[] ReferencesOf(Assembly assembly) =>
        [.. assembly.GetReferencedAssemblies().Select(reference => reference.Name ?? string.Empty)];

    private static bool IsAboutText(string assemblyName) =>
        TextAssemblies.Any(text => assemblyName.Contains(text, StringComparison.Ordinal));
}
