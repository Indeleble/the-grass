using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Tests.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>
/// The limits a straight stroke is rounded with are built in one place, so that what the tool colours is what the
/// evaluator checks and the command builds (story herramientas 058, TD-527).
/// </summary>
public sealed class StraightStrokeLimitsSourceTests
{
    private const string OnlyBuilder = "src/Simulation/Roads/RoadPlan.cs";

    // Every way of writing a construction: 'new X(', 'X name = new(' and a member 'X Name(...) => new(' or '{ return new('.
    private static readonly Regex Construction = new(
        @"\bnew\s+StraightStrokeLimits\s*\(|\bStraightStrokeLimits\??\s+\w+\s*=\s*new\s*\(" +
        @"|\bStraightStrokeLimits\s+\w+\s*\([^)]*\)\s*(?:=>|\{\s*return)\s*new\s*\(");

    private static readonly string Root = Directory.GetParent(DataFolderTests.Find())!.FullName;

    // CA-H058-1: the radius of the type and the tolerance and limits of the junctions, as RoadPlanLimits built them.
    [Fact]
    public void StrokeLimitsOf_EveryTypeOfData_IsTheRadiusOfTheTypeWithTheJunctionLimits()
    {
        var rules = GameSession.Build(SessionFixture.Request()).Roads.Rules;

        Assert.NotEmpty(rules.Types);
        for (var typeId = 0; typeId < rules.Types.Length; typeId++)
        {
            var expected = new StraightStrokeLimits(
                new CurveLimits(rules.Types[typeId].MinCurveRadiusMm, rules.JunctionShape.ToleranceMm),
                rules.JunctionLimits);
            Assert.Equal(expected, ((IRoadRulesReader)rules).StrokeLimitsOf(typeId));
        }
    }

    // CA-H058-2
    [Fact]
    public void StraightStrokeLimits_AreBuiltOnlyByTheRulesReader()
    {
        var builders = Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsBuildOutput(file) && Construction.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(Root, file).Replace('\\', '/'))
            .Order(System.StringComparer.Ordinal);

        Assert.Equal([OnlyBuilder], builders);
    }

    private static bool IsBuildOutput(string file) =>
        file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj" or ".godot");
}
