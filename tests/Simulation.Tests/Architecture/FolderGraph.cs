using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>The files of one folder of an assembly that use types of another.</summary>
internal sealed record FolderUse(string Assembly, string From, string To, IReadOnlyList<string> Files);

/// <summary>Which folder of an assembly uses which, and the circles they make.</summary>
internal static class FolderGraph
{
    private const string BaselinePath = "tests/Simulation.Tests/Architecture/folder-cycles-baseline.txt";

    // A rule of the test, not a design value of the game: World/Terrain is a folder of its own.
    private const int Levels = 2;

    // A partial method whose body a source generator writes in the build: its signature still binds.
    private const string Unwritten = "CS8795";

    private const string WhenMoved =
        "If a file only changed folder, with no new use, move its count from the line of its old folder to this one.";

    private const string WhenClosed =
        "If it was already there, the one just added closed the circle: remove that one.";

    /// <summary>The folder of a file, from its path within the assembly: its namespace says nothing.</summary>
    public static string FolderOf(string path)
    {
        var folders = path.Split('/')[..^1];

        return folders.Length == 0 ? "(root)" : string.Join('/', folders.Take(Levels));
    }

    public static IReadOnlyList<FolderUse> Uses(string assembly, IReadOnlyList<CodeFile> sources)
    {
        var compilation = TypeUses.Compile(assembly, sources);

        return compilation.SyntaxTrees
            .SelectMany(tree => TypeUses.Of(compilation, tree))
            .SelectMany(use => FoldersOf(use.Type)
                .Select(to => (From: FolderOf(use.File), To: to, use.File)))
            .Where(use => use.From != use.To)
            .GroupBy(use => (use.From, use.To))
            .OrderBy(group => group.Key.From, StringComparer.Ordinal)
            .ThenBy(group => group.Key.To, StringComparer.Ordinal)
            .Select(group => new FolderUse(
                assembly,
                group.Key.From,
                group.Key.To,
                group.Select(use => use.File).Distinct().Order(StringComparer.Ordinal).ToList()))
            .ToList();
    }

    public static IReadOnlyList<string> BindingErrors(string assembly, IReadOnlyList<CodeFile> sources) =>
        TypeUses.Compile(assembly, sources).GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error && diagnostic.Id != Unwritten)
            .Select(diagnostic => diagnostic.ToString())
            .ToList();

    /// <summary>The groups of folders that all reach each other, each one and the list of them in order.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Cycles(IEnumerable<(string From, string To)> edges)
    {
        var next = edges.ToLookup(edge => edge.From, edge => edge.To, StringComparer.Ordinal);
        var reached = next.ToDictionary(group => group.Key, group => Reached(next, group.Key), StringComparer.Ordinal);

        return reached.Keys
            .Where(folder => reached[folder].Contains(folder))
            .Order(StringComparer.Ordinal)
            .Select(folder => reached[folder]
                .Where(other => reached.TryGetValue(other, out var back) && back.Contains(folder))
                .Order(StringComparer.Ordinal)
                .ToList())
            .DistinctBy(cycle => cycle[0])
            .ToList<IReadOnlyList<string>>();
    }

    /// <summary>The uses whose two folders are in the same circle, each assembly on its own.</summary>
    public static IReadOnlyList<FolderUse> Crossings(IReadOnlyList<FolderUse> uses) => uses
        .GroupBy(use => use.Assembly)
        .SelectMany(assembly =>
        {
            var cycles = Cycles(assembly.Select(use => (use.From, use.To)));

            return assembly.Where(use => cycles.Any(cycle => cycle.Contains(use.From) && cycle.Contains(use.To)));
        })
        .ToList();

    /// <summary>What is wrong: a use inside a circle that is new or has other files than recorded, and a bad line.</summary>
    public static IReadOnlyList<string> Compare(IEnumerable<string> baseline, IReadOnlyList<FolderUse> crossings)
    {
        var failures = new List<string>();
        var recorded = BaselineLines.Read(BaselinePath, baseline, failures);

        foreach (var crossing in crossings)
        {
            int? figure = recorded.Remove(Id(crossing), out var found) ? found : null;

            if (crossing.Files.Count != figure)
            {
                failures.Add(Failure(crossing, figure));
            }
        }

        failures.AddRange(recorded.Select(line =>
            $"{BaselinePath}: \"{line.Key} {line.Value}\": the use is gone or in no circle. Delete the line."));

        return failures;
    }

    private static string Failure(FolderUse crossing, int? figure)
    {
        var line = string.Create(CultureInfo.InvariantCulture, $"{Id(crossing)} {crossing.Files.Count}");
        var found = $"\"{line}\" ({string.Join(", ", crossing.Files)})";

        if (figure is null)
        {
            return $"{found}: {crossing.From} uses {crossing.To} inside a circle of folders. "
                + $"Remove the use if it is new: {BaselinePath} takes no new uses. {WhenClosed} {WhenMoved}";
        }

        return crossing.Files.Count > figure
            ? $"{found}: up from {figure} files in {BaselinePath}. Remove the new use. {WhenMoved}"
            : $"{found}: down from {figure} files. Keep what was gained: write that line in {BaselinePath}.";
    }

    private static string Id(FolderUse use) => $"{use.Assembly} {use.From} -> {use.To}";

    // The parts of a partial type may be in several folders: using it is using them all,
    // also from one of them.
    private static IEnumerable<string> FoldersOf(INamedTypeSymbol type) => type.DeclaringSyntaxReferences
        .Select(reference => FolderOf(reference.SyntaxTree.FilePath))
        .Distinct();

    private static HashSet<string> Reached(ILookup<string, string> next, string start)
    {
        var reached = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>(next[start]);

        while (pending.TryPop(out var folder))
        {
            if (reached.Add(folder))
            {
                foreach (var other in next[folder])
                {
                    pending.Push(other);
                }
            }
        }

        return reached;
    }

    /// <summary>
    /// The types each source uses, as the compiler binds it: those it names, those of the members it uses and those
    /// it creates. Comments and texts use none, nor does an expression use the types that only pass through it.
    /// </summary>
    private static class TypeUses
    {
        private static readonly CSharpParseOptions Options =
            CSharpParseOptions.Default.WithPreprocessorSymbols("DEBUG", "TOOLS", "GODOT");

        public static CSharpCompilation Compile(string assembly, IReadOnlyList<CodeFile> sources)
        {
            // The assembly being read is left out: its types must be those of the sources.
            var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Where(file => Path.GetFileName(file) != $"TheGrass.{assembly}.dll")
                .Select(file => MetadataReference.CreateFromFile(file));

            return CSharpCompilation.Create(
                $"TheGrass.{assembly}",
                sources.Select(source => CSharpSyntaxTree.ParseText(source.Text, Options, source.Path)),
                references,
                new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    nullableContextOptions: NullableContextOptions.Enable,
                    allowUnsafe: true));
        }

        public static IEnumerable<(string File, INamedTypeSymbol Type)> Of(CSharpCompilation compilation, SyntaxTree tree)
        {
            var model = compilation.GetSemanticModel(tree);

            return tree.GetRoot().DescendantNodes()
                .SelectMany(node => node switch
                {
                    SimpleNameSyntax name => Named(model.GetSymbolInfo(name)),
                    ImplicitObjectCreationExpressionSyntax creation when model.GetTypeInfo(creation).Type is { } type =>
                        Parts(type),
                    _ => [],
                })
                .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
                .Select(type => (tree.FilePath, type.OriginalDefinition));
        }

        private static IEnumerable<INamedTypeSymbol> Named(SymbolInfo info) =>
            (info.Symbol ?? info.CandidateSymbols.FirstOrDefault()) switch
            {
                IAliasSymbol { Target: ITypeSymbol target } => Parts(target),
                ITypeSymbol type => Parts(type),
                IMethodSymbol { MethodKind: MethodKind.ReducedExtension or MethodKind.Constructor } method =>
                    Parts(method.ContainingType),
                // The arguments of the type only pass through: "slots.Count" uses the list and not what it holds.
                IMethodSymbol or IPropertySymbol or IFieldSymbol or IEventSymbol
                    when info.Symbol?.ContainingType is { } type => [type],
                _ => [],
            };

        // A "var" names no type and still uses it, with those of its elements and arguments.
        private static IEnumerable<INamedTypeSymbol> Parts(ITypeSymbol type) => type switch
        {
            IArrayTypeSymbol array => Parts(array.ElementType),
            INamedTypeSymbol named => named.TypeArguments.SelectMany(Parts).Prepend(named),
            _ => [],
        };
    }
}
