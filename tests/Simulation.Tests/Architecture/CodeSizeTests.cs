using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>Nothing new goes over the size limits, and what was over does not grow (calidad-de-codigo 001).</summary>
public sealed class CodeSizeTests
{
    private const string BaselineFile = "size-baseline.txt";
    private const string Package = "Microsoft.CodeAnalysis";

    private static readonly string[] Measured = ["src", "tools"];
    private static readonly string[] ProjectFiles = ["*.csproj", "*.props", "*.targets"];
    private static readonly string[] NamedInTheFailure = ["a.cs", "N.C.M()", "31", "30"];
    private static readonly string[] Written =
        ["class-lines Z 301", "method-lines B 32", "method-lines b 31", "parameters B 5"];

    // CA-H001-1, 2, 3 and 6
    [Fact]
    public void SourceAndTools_StayWithinTheLimitsOrTheBaseline()
    {
        var root = RepositoryRoot();
        var sources = Measured
            .SelectMany(folder => Directory.EnumerateFiles(
                Path.Combine(root, folder), "*.cs", SearchOption.AllDirectories))
            .Select(file => new CodeFile(Relative(root, file), File.ReadAllText(file)))
            .Where(CodeSizeScanner.IsScanned)
            .ToList();
        var baseline = File.ReadAllLines(
            Path.Combine(root, "tests", "Simulation.Tests", "Architecture", BaselineFile));

        var failures = SizeBaseline.Compare(baseline, CodeSizeScanner.Scan(sources));

        Assert.NotEmpty(sources);
        Assert.True(failures.Count == 0, string.Join('\n', failures));
    }

    // CA-H001-1 and 5
    [Fact]
    public void Method_OfThirtyLines_Passes() => Assert.Empty(Scan(InClass(Method(30))));

    [Fact]
    public void Method_OfThirtyOneLines_FailsNamingFileMethodMeasureAndLimit()
    {
        var failure = Assert.Single(SizeBaseline.Compare([], Scan(InClass(Method(31)))));

        Assert.All(
            NamedInTheFailure,
            part => Assert.Contains(part, failure, StringComparison.Ordinal));
    }

    [Fact]
    public void Method_DocCommentsAndAttributes_AreNotCounted()
    {
        var decorated = "/// <summary>\n/// Text.\n/// </summary>\n[System.Obsolete]\n[System.CLSCompliant(false)]\n"
            + Method(30);

        Assert.Empty(Scan(InClass(decorated)));
    }

    [Theory]
    [InlineData("public C()", "N.C..ctor()")]
    [InlineData("public static C operator +(C a, C b)", "N.C.operator +(C, C)")]
    [InlineData("public int P", "N.C.P.get")]
    public void OtherBodies_OverThirtyLines_Fail(string signature, string key)
    {
        var member = signature.EndsWith('P')
            ? $"{signature}\n{{\n{Block("get", 31)}}}\n"
            : Block(signature, 31);

        Assert.Equal(key, Assert.Single(Scan(InClass(member))).Key);
    }

    [Fact]
    public void ExpressionBodiedMethod_OfThirtyOneLines_Fails()
    {
        var method = "int M() => 0\n" + string.Concat(Enumerable.Repeat("+ 1\n", 29)) + ";\n";

        Assert.Equal(31, Assert.Single(Scan(InClass(method))).Measure);
    }

    [Fact]
    public void Method_InsideAConditionalDirective_IsMeasured() =>
        Assert.Single(Scan(InClass($"#if TOOLS\n{Method(31)}#endif\n")));

    // CA-H001-2 and 5
    [Fact]
    public void Class_OfThreeHundredLines_Passes() => Assert.Empty(Scan(ClassOf(300)));

    [Fact]
    public void Class_OfThreeHundredAndOneLines_Fails()
    {
        var offence = Assert.Single(Scan(ClassOf(301)));

        Assert.Equal(
            (SizeKind.ClassLines, "N.C", 301), (offence.Kind, offence.Key, offence.Measure));
    }

    [Fact]
    public void Class_DocCommentsAndAttributesOfItsMembers_AreNotCounted()
    {
        var decorated = string.Concat(Enumerable.Repeat("/// <summary>x</summary>\n[System.Obsolete]\nint f;\n", 10));

        Assert.Empty(Scan(ClassOf(300, decorated)));
    }

    [Fact]
    public void PartialClass_InTwoTexts_AddsUp()
    {
        var offence = Assert.Single(CodeSizeScanner.Scan(
            [new("a.cs", ClassOf(151, partial: true)), new("b.cs", ClassOf(150, partial: true))]));

        Assert.Equal((301, "a.cs, b.cs"), (offence.Measure, string.Join(", ", offence.Files)));
    }

    [Theory]
    [InlineData("void M({0}) {{ }}")]
    [InlineData("public C({0}) {{ }}")]
    [InlineData("void M() {{ void L({0}) {{ }} }}")]
    public void Signature_OfFourParameters_PassesAndOfFiveFails(string member)
    {
        Assert.Empty(Scan(InClass(string.Format(null, member, Parameters(4)))));

        var offence = Assert.Single(Scan(InClass(string.Format(null, member, Parameters(5)))));

        Assert.Equal((SizeKind.Parameters, 5), (offence.Kind, offence.Measure));
    }

    [Theory]
    [InlineData("class")]
    [InlineData("struct")]
    public void PrimaryConstructor_OfFiveParameters_Fails(string type)
    {
        Assert.Empty(Scan($"{type} C({Parameters(4)}) {{ }}"));

        Assert.Equal("C..ctor(int, int, int, int, int)", Assert.Single(Scan($"{type} C({Parameters(5)}) {{ }}")).Key);
    }

    [Theory]
    [InlineData("record")]
    [InlineData("record class")]
    [InlineData("readonly record struct")]
    public void PositionalRecord_IsNotALongSignature(string type) =>
        Assert.Empty(Scan($"{type} C({Parameters(9)});"));

    // CA-H001-4
    [Fact]
    public void Key_IsTheFullNameWithParameterTypes_WhereverTheCodeIs()
    {
        const string Code = "namespace N.M { class O<T> { class I { "
            + "void F<U>(ref int a, out U b, System.Collections.Generic.List<T> c, T d, int e) { } } } }";

        var here = Assert.Single(CodeSizeScanner.Scan([new("a.cs", Code)]));
        var moved = Assert.Single(CodeSizeScanner.Scan([new("deep/b.cs", "\n\n\n" + Code)]));

        Assert.Equal("N.M.O`1.I.F`1(ref int, out U, System.Collections.Generic.List<T>, T, int)", here.Key);
        Assert.Equal(here.Key, moved.Key);
    }

    [Fact]
    public void LocalFunction_OfATopLevelProgram_IsMeasured() =>
        Assert.Equal(
            "<top-level>/L(int, int, int, int, int)",
            Assert.Single(Scan($"void L({Parameters(5)}) {{ }}")).Key);

    // CA-H001-3
    [Fact]
    public void Baseline_WithTheSameFigure_Passes() =>
        Assert.Empty(SizeBaseline.Compare(["method-lines N.C.M() 31"], Offences(31)));

    [Fact]
    public void Baseline_Outgrown_Fails() =>
        Assert.Contains("32", Assert.Single(SizeBaseline.Compare(["method-lines N.C.M() 31"], Offences(32))),
            StringComparison.Ordinal);

    [Fact]
    public void Baseline_ShrunkButStillOver_Passes() =>
        Assert.Empty(SizeBaseline.Compare(["method-lines N.C.M() 40"], Offences(31)));

    [Theory]
    [InlineData("method-lines N.C.Gone() 31")]
    [InlineData("parameters N.C.M() 5")]
    public void Baseline_LineThatNoLongerApplies_Fails(string line) =>
        Assert.Contains(line, Assert.Single(SizeBaseline.Compare(["method-lines N.C.M() 31", line], Offences(31))),
            StringComparison.Ordinal);

    [Theory]
    [InlineData("method-lines N.C.M()")]
    [InlineData("method-lines N.C.M() 31")]
    public void Baseline_MalformedOrRepeatedLine_Fails(string line) =>
        Assert.Single(SizeBaseline.Compare(["method-lines N.C.M() 31", line], Offences(31)));

    [Fact]
    public void Baseline_IsWrittenInAStableOrder()
    {
        SizeOffence[] offences =
        [
            new(SizeKind.Parameters, "B", 5, []),
            new(SizeKind.MethodLines, "b", 31, []),
            new(SizeKind.MethodLines, "B", 32, []),
            new(SizeKind.ClassLines, "Z", 301, []),
        ];

        Assert.Equal(Written, SizeBaseline.Format(offences));
    }

    // CA-H001-6
    [Theory]
    [InlineData("src/Game/bin/Debug/A.cs", "")]
    [InlineData("src/Game/obj/A.cs", "")]
    [InlineData("src/Game/.godot/mono/A.cs", "")]
    [InlineData("src/Game/A.g.cs", "")]
    [InlineData("src/Game/A.generated.cs", "")]
    [InlineData("src/Game/A.Designer.cs", "")]
    [InlineData("src/Game/A.cs", "// <auto-generated/>\n")]
    public void BuildOutputAndGeneratedCode_AreNotScanned(string path, string text) =>
        Assert.False(CodeSizeScanner.IsScanned(new(path, text)));

    // CA-H001-7
    [Fact]
    public void RoslynPackage_IsReferencedOnlyByTestProjects()
    {
        var root = RepositoryRoot();
        var referencing = ProjectFiles
            .SelectMany(pattern => Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories))
            .Select(file => Relative(root, file))
            .Where(file => !file.Split('/').Any(part => part is "bin" or "obj" or ".claude" or ".godot"))
            .Where(file => XDocument.Load(Path.Combine(root, file)).Descendants()
                .Any(element => ((string?)element.Attribute("Include"))?
                    .StartsWith(Package, StringComparison.OrdinalIgnoreCase) == true
                    && element.Name.LocalName.StartsWith("Package", StringComparison.Ordinal)))
            .ToList();

        Assert.NotEmpty(referencing);
        Assert.All(referencing, file => Assert.StartsWith("tests/", file, StringComparison.Ordinal));
    }

    private static IReadOnlyList<SizeOffence> Scan(string code) => CodeSizeScanner.Scan([new("a.cs", code)]);

    private static IReadOnlyList<SizeOffence> Offences(int lines) => Scan(InClass(Method(lines)));

    private static string InClass(string members) => $"namespace N;\n\nclass C\n{{\n{members}}}\n";

    private static string Method(int lines) => Block("void M()", lines);

    /// <summary>A member of the given number of lines, from its signature to its closing brace.</summary>
    private static string Block(string signature, int lines) =>
        $"{signature}\n{{\n{string.Concat(Enumerable.Repeat(";\n", lines - 3))}}}\n";

    private static string ClassOf(int lines, string members = "", bool partial = false)
    {
        // The declaration and both braces, and the one line each decorated field counts for.
        var own = 3 + members.Split("int f;").Length - 1;
        var filling = string.Concat(Enumerable.Repeat("\n", lines - own));

        return $"namespace N;\n\n{(partial ? "partial " : string.Empty)}class C\n{{\n{members}{filling}}}\n";
    }

    private static string Parameters(int count) =>
        string.Join(", ", Enumerable.Range(0, count).Select(index => $"int p{index}"));

    private static string Relative(string root, string file) => Path.GetRelativePath(root, file).Replace('\\', '/');

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "TheGrass.sln")))
        {
            directory = directory.Parent ?? throw new InvalidOperationException("TheGrass.sln was not found.");
        }

        return directory.FullName;
    }
}
