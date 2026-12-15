using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace TheGrass.Presentation.Tests.Architecture;

/// <summary>Only the Terrain3D adapter names a Terrain3D type; the rest of the game goes through 'ITerrainView' (ADR-0017 D1).</summary>
public partial class Terrain3DIsolationTests
{
    private const string AdapterFile = "src/Game/Terrain/Terrain3DView.cs";
    private const string AddonFolder = "src/Game/addons/";
    private const string AdapterType = "Terrain3DView";

    [GeneratedRegex(@"\bTerrain3D\w*")]
    private static partial Regex TerrainNames();

    [Fact]
    public void TheAdapterAndItsInterface_Exist()
    {
        var shown = SourceTree.Files("*.cs", "Game").Select(file => file.Shown).ToList();

        Assert.Contains(AdapterFile, shown);
        Assert.Contains("src/Game/Terrain/ITerrainView.cs", shown);
    }

    [Fact]
    public void NoFileOfGameOutsideTheAdapterAndTheAddon_NamesATerrain3DType()
    {
        var findings = SourceTree.Files("*.cs", "Game")
            .SelectMany(file => Scan(file.Shown, File.ReadAllText(file.Path)))
            .ToList();

        Assert.True(findings.Count == 0, string.Join(Environment.NewLine, findings));
    }

    [Fact]
    public void ASampleThatNamesTheNodeAndTheData_GivesBothWithFileAndLine()
    {
        const string Source = "var a = 1;\nvar node = new Terrain3D();\nTerrain3DData data = null;";

        var findings = Scan("src/Game/Ui/Map.cs", Source);

        Assert.Equal(2, findings.Count);
        Assert.StartsWith("src/Game/Ui/Map.cs:2:", findings[0], StringComparison.Ordinal);
        Assert.StartsWith("src/Game/Ui/Map.cs:3:", findings[1], StringComparison.Ordinal);
    }

    [Fact]
    public void TheNameOfTheAdapter_IsAllowedForWhoeverInstantiatesIt()
    {
        Assert.Empty(Scan("src/Game/Valley/Boot.cs", "ITerrainView view = new Terrain3DView();"));
    }

    [Fact]
    public void TheAdapterAndTheAddon_MayNameAnything()
    {
        Assert.Empty(Scan(AdapterFile, "var node = ClassDB.Instantiate(\"Terrain3D\");"));
        Assert.Empty(Scan(AddonFolder + "terrain_3d/Wrapper.cs", "class Terrain3DRegion {}"));
    }

    private static List<string> Scan(string file, string text)
    {
        if (file == AdapterFile || file.StartsWith(AddonFolder, StringComparison.Ordinal))
        {
            return [];
        }

        return [.. text.Split('\n')
            .Select((line, index) => (line, number: index + 1))
            .Where(entry => TerrainNames().Matches(entry.line).Any(match => match.Value != AdapterType))
            .Select(entry => $"{file}:{entry.number}: {entry.line.Trim()}")];
    }
}
