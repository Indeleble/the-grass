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

    // After a declaration 'X name': optional method parameters, an optional '{ get; }' or '{ get; init; }', and then
    // '=>', '=', '{ return' or '{ get =>' followed by a target-typed 'new('.
    private const string DeclaredAndBuilt =
        @"\??\s+\w+\s*(?:\([^)]*\)\s*)?(?:\{\s*get\s*;\s*(?:init\s*;\s*)?\}\s*)?" +
        @"(?:=>|=|\{\s*return\b|\{\s*get\s*=>)\s*new\s*\(";

    private static readonly Regex Construction = ConstructionOf("StraightStrokeLimits");

    // Every StraightStrokeLimits is built with a CurveLimits, so this also sees a target-typed 'new(...)' passed as an
    // argument, which no declaration of StraightStrokeLimits names.
    private static readonly Regex CurveConstruction = ConstructionOf("CurveLimits");

    private static readonly string Root = Directory.GetParent(DataFolderTests.Find())!.FullName;

    // Review M1 of r491: the four constructions in tests/ and the three forms the first expression did not see.
    [Theory]
    [InlineData("private static StraightStrokeLimits Limits => new(\n        new CurveLimits(Rules.Types[0].MinCurveRadiusMm, Rules.JunctionShape.ToleranceMm), Rules.JunctionLimits);")]
    [InlineData("private static StraightStrokeLimits LimitsOf(RoadPlanRules rules) => new(\n        new CurveLimits(rules.Types[0].MinCurveRadiusMm, rules.JunctionShape.ToleranceMm), rules.JunctionLimits);")]
    [InlineData("private static StraightStrokeLimits StrokeLimits => new(\n        new CurveLimits(MinRadiusMm, RoadRulesOfData.Rules.JunctionShape.ToleranceMm), RoadRulesOfData.Rules.JunctionLimits);")]
    [InlineData("public static StraightStrokeLimits Dirt { get; } = new(new CurveLimits(MinRadiusMm, ToleranceMm), Junctions);")]
    [InlineData("private StraightStrokeLimits Limits => new(curve, Junctions);")]
    [InlineData("public StraightStrokeLimits Dirt { get; } = new(curve, Junctions);")]
    [InlineData("var assembler = new RoadPlanAssembler(widthMm, 0, new(new CurveLimits(MinRadiusMm, ToleranceMm), Junctions));")]
    public void LimitsConstruction_EveryFormOfWritingIt_IsSeen(string sample) =>
        Assert.True(IsLimitsConstruction(sample), sample);

    // What the source holds besides constructions: parameters and the declarations of both records.
    [Theory]
    [InlineData("public static FittedStroke? Round(ReadOnlySpan<Mm2> points, int widthMm, StraightStrokeLimits limits)\n    {\n        var fit = new(points);")]
    [InlineData("public readonly record struct StraightStrokeLimits(CurveLimits Curve, JunctionLimits Junctions);")]
    [InlineData("public readonly record struct CurveLimits(int MinRadiusMm, int ToleranceMm);")]
    public void LimitsConstruction_UsesThatAreNotConstructions_AreNotSeen(string sample) =>
        Assert.False(IsLimitsConstruction(sample), sample);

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
    public void StraightStrokeLimits_AreBuiltOnlyByTheRulesReader() =>
        Assert.Equal([OnlyBuilder], SourceFilesMatching(Construction));

    // CA-H058-2, review M1 of r491: a second guard that does not depend on how the stroke limits are declared.
    [Fact]
    public void CurveLimits_AreBuiltOnlyByTheRulesReader() =>
        Assert.Equal([OnlyBuilder], SourceFilesMatching(CurveConstruction));

    // 'new Type(' or a member of the type that returns or is initialised with 'new('.
    private static Regex ConstructionOf(string type) => new($@"\bnew\s+{type}\s*\(|\b{type}{DeclaredAndBuilt}");

    private static bool IsLimitsConstruction(string source) =>
        Construction.IsMatch(source) || CurveConstruction.IsMatch(source);

    private static string[] SourceFilesMatching(Regex construction) =>
        [.. Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsBuildOutput(file) && construction.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(Root, file).Replace('\\', '/'))
            .Order(System.StringComparer.Ordinal)];

    private static bool IsBuildOutput(string file) =>
        file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj" or ".godot");
}
