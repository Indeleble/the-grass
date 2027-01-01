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
    private static readonly string[] CheckedOperators =
    [
        "N.C.operator +(C, C) 31", "N.C.operator checked +(C, C) 32",
        "N.C.explicit operator int(C) 33", "N.C.explicit operator checked int(C) 34",
    ];

    private static readonly string[] RepeatedFunctions =
    [
        "N.C.M()/L(int, int, int, int, int) 5", "N.C.M()/L(int, int, int, int, int)#2 5",
        "N.C.F/=>(int, int, int, int, int) 5", "N.C.F/=>(int, int, int, int, int)#2 5",
    ];

    private static readonly string[] NamedInTheFailure = ["a.cs", "N.C.M()", "31", "30"];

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

    [Theory]
    [InlineData("System.Action F = () =>", "N.C.F/=>()")]
    [InlineData("System.Action F = delegate", "N.C.F/=>()")]
    [InlineData("System.Action P { get; } = () =>", "N.C.P/=>()")]
    public void LambdaOfAnInitialiser_OverThirtyLines_Fails(string declaration, string key)
    {
        Assert.Empty(Scan(InClass(Block(declaration, 30, ";"))));

        Assert.Equal(key, Assert.Single(Scan(InClass(Block(declaration, 31, ";")))).Key);
    }

    [Theory]
    [InlineData("void M()", "")]
    [InlineData("System.Action M = () =>", ";")]
    public void LambdaInsideAMeasuredBody_CountsOnlyInThatBody(string signature, string end)
    {
        var member = $"{signature}\n{{\n{Block("System.Action f = () =>", 31, ";")}}}{end}\n";

        Assert.Equal(34, Assert.Single(Scan(InClass(member))).Measure);
    }

    [Fact]
    public void TopLevelStatements_OverThirtyLines_Fail()
    {
        Assert.Empty(Scan("using System;\n" + string.Concat(Enumerable.Repeat(";\n", 30)) + "class C { }"));

        var offence = Assert.Single(Scan(string.Concat(Enumerable.Repeat(";\n", 31))));

        Assert.Equal(("<top-level a.cs>", 31), (offence.Key, offence.Measure));
    }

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
    [InlineData("int this[{0}] => 0;")]
    [InlineData("delegate void D({0});")]
    [InlineData("object f = ({0}) => 0;")]
    [InlineData("void M() {{ var f = ({0}) => 0; }}")]
    [InlineData("object f = delegate({0}) {{ }};")]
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
            "<top-level a.cs>/L(int, int, int, int, int)",
            Assert.Single(Scan($"void L({Parameters(5)}) {{ }}")).Key);

    [Fact]
    public void Key_OfADelegate_IsItsFullNameWithParameterTypes() =>
        Assert.Equal(
            "N.D`1(int, int, int, int, int)",
            Assert.Single(Scan($"namespace N; delegate void D<T>({Parameters(5)});")).Key);

    [Fact]
    public void Key_OfACheckedOperator_IsItsOwn()
    {
        var operators = Block("public static C operator +(C a, C b)", 31)
            + Block("public static C operator checked +(C a, C b)", 32)
            + Block("public static explicit operator int(C a)", 33)
            + Block("public static explicit operator checked int(C a)", 34);

        Assert.Equal(CheckedOperators, Scan(InClass(operators)).Select(Line));
    }

    [Fact]
    public void Key_OfARepeatedLocalFunctionOrLambda_IsNumbered()
    {
        var repeated = $"void M() {{ {{ void L({Parameters(5)}) {{ }} }} {{ void L({Parameters(5)}) {{ }} }} }}\n"
            + $"object[] F = [({Parameters(5)}) => 0, ({Parameters(5)}) => 1];\n";

        Assert.Equal(RepeatedFunctions, Scan(InClass(repeated)).Select(Line));
    }

    [Fact]
    public void FileClasses_OfTheSameNameInTwoFiles_DoNotAddUp()
    {
        Assert.Empty(CodeSizeScanner.Scan(
            [new("a.cs", "file " + FileClass(200)), new("b.cs", "file " + FileClass(200))]));

        Assert.Equal("C@a.cs", Assert.Single(CodeSizeScanner.Scan([new("deep/a.cs", "file " + FileClass(301))])).Key);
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

    private static string InClass(string members) => $"namespace N;\n\nclass C\n{{\n{members}}}\n";

    private static string Method(int lines) => Block("void M()", lines);

    /// <summary>A member of the given number of lines, from its signature to its closing brace.</summary>
    private static string Block(string signature, int lines, string end = "") =>
        $"{signature}\n{{\n{string.Concat(Enumerable.Repeat(";\n", lines - 3))}}}{end}\n";

    private static string FileClass(int lines) => $"class C\n{{\n{new string('\n', lines - 3)}}}\n";

    private static string Line(SizeOffence offence) => $"{offence.Key} {offence.Measure}";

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
