using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Presentation.Tests.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Architecture;

/// <summary>No code of 'Game' or 'Presentation' writes a visible text or invents a key (CA-23, code).</summary>
public class NoLiteralsInCodeTests
{
    private const string SampleFile = "src/Game/Ui/Menu.cs";
    private const string MarkedLine = "label.Text = \"fps\"; // text-literal-ok: debug";

    private static readonly HashSet<string> Keys = new(StringComparer.Ordinal) { "ui.menu.start" };

    /// <summary>
    /// The creations of a key that the rule rejects today and that are accepted one by one. An entry that stops
    /// matching fails the test, so the list can only shrink.
    /// </summary>
    private static readonly (string File, string Expression)[] Accepted =
    [
        // 'TextKey' itself and the catalogue's dump of its own keys: the string comes from the PO files.
        ("src/Presentation/Text/TextKey.cs", "value"),
        ("src/Presentation/Text/TextCatalogue.cs", "key"),

        // The key of a reason of the evaluator: 'RoadToolInputReasonTextsTests' checks that every code has its text.
        ("src/Presentation/Tools/MagnetAnnouncement.cs", "$\"tools.reason.{code}\""),

        // The warnings of a failed start are in English until row P2 of the epic 'calidad-de-codigo' translates them.
        ("src/Game/SessionHost.cs", "warning"),
        ("src/Game/SessionHost.cs", "string.Join(' ', lines)"),
        ("src/Game/Text/GameTexts.cs", "string.Join(' ', errors)"),
    ];

    /// <summary>
    /// The marked debug texts someone has reviewed, as 'file: expression'. A mark that is not here fails, so a new one
    /// is seen in any run and not only in a detailed log.
    /// </summary>
    private static readonly string[] ReviewedDebugTexts = [];

    [Fact]
    public void Ca23_NoCodeOfGameOrPresentation_HasAHandWrittenTextOrAnUnknownKey()
    {
        var findings = ScanSources()
            .SelectMany(scan => scan.Findings)
            .Where(finding => !Accepted.Contains((finding.File, finding.Expression)))
            .ToList();

        Assert.True(findings.Count == 0, string.Join(Environment.NewLine, findings));
    }

    [Fact]
    public void EveryAcceptedCreation_StillExists()
    {
        var found = ScanSources()
            .SelectMany(scan => scan.Findings)
            .Select(finding => (finding.File, finding.Expression))
            .ToHashSet();

        var stale = Accepted.Where(entry => !found.Contains(entry)).ToList();

        Assert.True(stale.Count == 0, "Remove from 'Accepted': " + string.Join(", ", stale));
    }

    [Fact]
    public void TheDebugExceptions_AreListedForReview() =>
        Assert.Empty(DebugTextsToReview(ScanSources(), ReviewedDebugTexts));

    [Fact]
    public void ADebugExceptionOutsideTheReviewedList_IsReported()
    {
        var scan = SourceLiteralScanner.Scan("src/Game/Debug/Overlay.cs", MarkedLine, Keys);

        var found = Assert.Single(DebugTextsToReview([scan], []));

        Assert.StartsWith("src/Game/Debug/Overlay.cs: ", found, StringComparison.Ordinal);
        Assert.Empty(DebugTextsToReview([scan], [found]));
    }

    [Fact]
    public void AReviewedDebugTextThatNoLongerExists_IsReported() =>
        Assert.Equal(["stale"], DebugTextsToReview([], ["stale"]));

    [Fact]
    public void ASampleWithALiteralAConcatenationAndAValidKey_GivesExactlyTheTwoFailuresWithFileAndLine()
    {
        const string Source = """
            var start = new TextKey("ui.menu.start");
            button.Text = "Aceptar";
            var other = new TextKey("ui.menu." + name);
            """;

        var findings = Scan(Source).Findings;

        Assert.Equal([2, 3], findings.Select(finding => finding.Line));
        Assert.StartsWith($"{SampleFile}:2:", findings[0].ToString(), StringComparison.Ordinal);
        Assert.Contains("Aceptar", findings[0].ToString(), StringComparison.Ordinal);
        Assert.Contains("\"ui.menu.\" + name", findings[1].ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""label.Text = "Aceptar";""")]
    [InlineData("""label.Text = "ui.menu.start";""")]
    [InlineData("""label.Text = $"x {y}";""")]
    [InlineData("""label.Text = $"x {values["a"]}";""")]
    [InlineData("button.TooltipText = @\"Say \"\"yes\"\"\";")]
    [InlineData("""field.PlaceholderText = '"' + "Name";""")]
    [InlineData("""var window = new Window { Title = "Menu" };""")]
    [InlineData("""label.Text += " more";""")]
    [InlineData("""label.Text ??= "None";""")]
    [InlineData("""label.Text = open ? "Yes" : "No";""")]
    [InlineData("""label.Text = string.Join(separator, "a");""")]
    [InlineData("""label.Text = nameof(label);""")]
    [InlineData("var url = \"http://x\"; label.Text = \"a\";")]
    [InlineData("label.Text = \"\"\"\n    Two lines\n    \"\"\";")]
    public void ALiteralGivenToATextProperty_Fails(string source) => Assert.Single(Scan(source).Findings);

    [Theory]
    [InlineData("""menu.AddItem("Open", 1);""")]
    [InlineData("""menu.AddCheckItem("Grid");""")]
    [InlineData("""menu.AddRadioCheckItem("Grid");""")]
    [InlineData("""menu.SetItemText(0, "Open");""")]
    [InlineData("""menu.SetItemTooltip(0, "Opens it");""")]
    [InlineData("""label.SetText($"x {y}");""")]
    [InlineData("""tabs.SetTabTitle(0, "Roads");""")]
    [InlineData("""dialog.AddButton("Discard");""")]
    [InlineData("""dialog.AddCancelButton("Cancel");""")]
    [InlineData("""menu.AddSeparator("Tools");""")]
    [InlineData("""menu.AddIconItem(icon, "Open");""")]
    [InlineData("""menu.AddIconCheckItem(icon, "Grid");""")]
    [InlineData("""menu.AddIconRadioCheckItem(icon, "Grid");""")]
    [InlineData("""menu.AddMultistateItem("Speed", 3);""")]
    [InlineData("""menu.AddSubmenuItem("Recent", node);""")]
    [InlineData("""menu.AddSubmenuNodeItem("Recent", submenu);""")]
    [InlineData("""rich.AppendText("More");""")]
    [InlineData("""rich.AddText("More");""")]
    [InlineData("""tabs.AddTab("Roads");""")]
    [InlineData("""tabs.SetTabTooltip(0, "The roads");""")]
    [InlineData("""tree.SetColumnTitle(0, "Name");""")]
    [InlineData("""tree.SetColumnTitleTooltipText(0, "The name");""")]
    [InlineData("""item.SetTooltipText(0, "The name");""")]
    [InlineData("""item.SetSuffix(0, "metres");""")]
    [InlineData("""SetText("x");""")]
    public void ALiteralGivenToATextMethod_Fails(string source) => Assert.Single(Scan(source).Findings);

    [Theory]
    [InlineData("""menu.AddItem(catalogue.Text(new("ui.menu.start")), 1);""")]
    [InlineData("""menu.SetItemText(index, name);""")]
    public void ATextMethodWithoutAHandWrittenText_IsAccepted(string source) => Assert.Empty(Scan(source).Findings);

    [Theory]
    [InlineData("#region Player's texts\nlabel.Text = \"a\";\nvar initial = 'a';")]
    [InlineData("#region The 12\" ruler\nlabel.Text = \"a\";")]
    public void AnUnpairedQuoteInADirective_DoesNotHideTheNextLines(string source) =>
        Assert.Equal(2, Assert.Single(Scan(source).Findings).Line);

    [Theory]
    [InlineData("""// label.Text = "Aceptar";""")]
    [InlineData("""/* label.Text = "Aceptar"; */""")]
    [InlineData("""var help = "label.Text = \"a\"";""")]
    [InlineData("""label.Text = "";""")]
    [InlineData("""label.Text = string.Empty;""")]
    [InlineData("""label.Text = catalogue.Text(StartKey);""")]
    [InlineData("""label.Text = catalogue.Text(new TextKey("ui.menu.start"));""")]
    [InlineData("""if (label.Text == "a") { }""")]
    [InlineData("""var entry = new Entry(Text: "a");""")]
    [InlineData("""var name = nameof(Label.Text);""")]
    public void ACommentAnEmptyTextOrNoAssignment_IsAccepted(string source) => Assert.Empty(Scan(source).Findings);

    [Theory]
    [InlineData("""var k = new TextKey("ui.menu.missing");""")]
    [InlineData("""var k = new TextKey($"ui.{screen}.title");""")]
    [InlineData("""var k = new TextKey(name);""")]
    [InlineData("""var k = new TextKey(nameof(name));""")]
    [InlineData("""TextKey.TryCreate("ui." + screen, out var k);""")]
    [InlineData("""TextKey Missing = new("ui.menu.missing");""")]
    [InlineData("""TextKey Missing => new("ui.menu.missing");""")]
    [InlineData("""var t = catalogue.Text(new("ui.menu.missing"));""")]
    [InlineData("""const string Missing = "ui.menu.missing"; var k = new TextKey(Missing);""")]
    public void AKeyThatIsNotAKnownEnglishKey_Fails(string source) => Assert.Single(Scan(source).Findings);

    [Theory]
    [InlineData("""var k = new TextKey("ui.menu.start");""")]
    [InlineData("""TextKey Start = new("ui.menu.start");""")]
    [InlineData("""const string Start = "ui.menu.start"; var k = new TextKey(Start);""")]
    [InlineData("""var t = catalogue.Format(new("ui.menu.start"), arguments);""")]
    public void AnEnglishKeyWrittenOrNamedByAConstant_IsAccepted(string source) => Assert.Empty(Scan(source).Findings);

    // A bare 'new(…)' whose type is said further away: by the collection, the declaration or the member around it.
    [Theory]
    [InlineData("""TextKey[] keys = [new("ui.menu.start"), new("ui.menu.missing")];""")]
    [InlineData("""IReadOnlyList<TextKey> Keys = [new("ui.menu.missing")];""")]
    [InlineData("""Dictionary<int, TextKey> Keys = new() { [1] = new("ui.menu.missing") };""")]
    [InlineData("""var keys = new List<TextKey> { new("ui.menu.missing") };""")]
    [InlineData("""(string Name, TextKey Key)[] rows = [("a", new("ui.menu.missing"))];""")]
    [InlineData("""TextKey k = open ? new("ui.menu.start") : new("ui.menu.missing");""")]
    [InlineData("""TextKey k = open ? new("ui.menu.missing") : default;""")]
    [InlineData("""TextKey Of(int x) { return new("ui.menu.missing"); }""")]
    [InlineData("""TextKey? Of(int x) { if (x > 0) { return new("ui.menu.missing"); } return null; }""")]
    [InlineData("""static TextKey Of(int x) => new("ui.menu.missing");""")]
    [InlineData("""TextKey Of(int x) => x switch { 1 => new("ui.menu.missing"), _ => default };""")]
    [InlineData("""public TextKey Key { get; } = new("ui.menu.missing");""")]
    [InlineData("""TextKey Of(string code) => new($"ui.{code}");""")]
    [InlineData("""const string Missing = "ui.menu.missing"; TextKey[] keys = [new(Missing)];""")]
    public void AnUnknownKeyCreatedWhereTheTypeIsNotEvident_Fails(string source) => Assert.Single(Scan(source).Findings);

    [Theory]
    [InlineData("""TextKey[] keys = [new("ui.menu.start")];""")]
    [InlineData("""TextKey Of(int x) { return new("ui.menu.start"); }""")]
    [InlineData("""TextKey k = open ? new("ui.menu.start") : new("ui.menu.start");""")]
    [InlineData("""Uri Of(TextKey key) { return new("ui.menu.missing"); }""")]
    [InlineData("""Uri Of(TextKey key) => new("ui.menu.missing");""")]
    [InlineData("""TextKey Of() { Uri address = new("ui.menu.missing"); return default; }""")]
    [InlineData("""TextKey[] keys = []; Uri[] addresses = [new("ui.menu.missing")];""")]
    [InlineData("""class Menu : IShows<TextKey> { Uri[] addresses = [new("ui.menu.missing")]; }""")]
    [InlineData("""TextKey Of() { return default; } Uri To() { return new("ui.menu.missing"); }""")]
    public void ABareCreationOfSomethingElse_IsNotTakenForAKey(string source) => Assert.Empty(Scan(source).Findings);

    [Fact]
    public void AMarkedLineUnderADebugFolder_IsListedAsAnExceptionAndDoesNotFail()
    {
        const string Source = "label.Text = \"fps\"; // text-literal-ok: debug\nlabel.Text = \"unmarked\";";

        var scan = SourceLiteralScanner.Scan("src/Game/Debug/Overlay.cs", Source, Keys);

        Assert.Equal(1, Assert.Single(scan.DebugExceptions).Line);
        Assert.Equal(2, Assert.Single(scan.Findings).Line);
    }

    [Theory]
    [InlineData("src/Game/Ui/Menu.cs")]
    [InlineData("src/Game/Ui/DebugMenu.cs")]
    public void AMarkedLineOutsideADebugFolder_StillFails(string file)
    {
        var scan = SourceLiteralScanner.Scan(file, MarkedLine, Keys);

        Assert.Single(scan.Findings);
        Assert.Empty(scan.DebugExceptions);
    }

    [Theory]
    [InlineData("""OS.Alert("Something broke");""")]
    [InlineData("OS.Alert(warning);")]
    [InlineData("""OS.Alert(string.Join('\n', errors));""")]
    [InlineData("""OS.Alert(catalogue.Text(new("ui.menu.start")), "Error");""")]
    [InlineData("""OS.Alert(string.Format(pattern, name));""")]
    [InlineData("""OS.Alert(catalogue.Text(new("ui.menu.start")) + " Broken");""")]
    [InlineData("""OS.Alert(catalogue.Text(new("ui.menu.start")) + detail);""")]
    [InlineData("""OS.Alert(catalogue.Text(new("ui.menu.start")) + Describe(detail));""")]
    [InlineData("""OS.Alert(catalogue.Text(key) ?? "Broken");""")]
    public void AnAlertThatDoesNotComeFromTheCatalogue_Fails(string source) => Assert.Single(Scan(source).Findings);

    [Theory]
    [InlineData("""OS.Alert(catalogue.Text(new("ui.menu.start")));""")]
    [InlineData("""OS.Alert(_texts.Catalogue.Format(new("ui.menu.start"), arguments), _texts.Catalogue.Text(Title));""")]
    [InlineData("""// OS.Alert("old");""")]
    public void AnAlertFromTheCatalogue_IsAccepted(string source) => Assert.Empty(Scan(source).Findings);

    // The marks nobody has reviewed and the reviewed ones that are gone.
    private static List<string> DebugTextsToReview(IEnumerable<SourceScan> scans, string[] reviewed)
    {
        var marked = scans
            .SelectMany(scan => scan.DebugExceptions)
            .Select(exception => $"{exception.File}: {exception.Expression}")
            .ToList();
        return [.. marked.Except(reviewed), .. reviewed.Except(marked)];
    }

    private static SourceScan Scan(string source) => SourceLiteralScanner.Scan(SampleFile, source, Keys);

    private static List<SourceScan> ScanSources()
    {
        var keys = SourceTree.EnglishKeys();
        var files = SourceTree.Files("*.cs", "Game", "Presentation").ToList();
        Assert.NotEmpty(files);
        return [.. files.Select(file => SourceLiteralScanner.Scan(file.Shown, File.ReadAllText(file.Path), keys))];
    }
}

/// <summary>The real files under 'src' and the real English keys, read with the game's own PO reader.</summary>
internal static class SourceTree
{
    private static readonly string[] Generated = ["bin", "obj", ".godot"];

    public static HashSet<string> EnglishKeys() =>
        LocaleData.Base().Translated["en"].Select(entry => entry.Key).ToHashSet(StringComparer.Ordinal);

    public static IEnumerable<(string Path, string Shown)> Files(string pattern, params string[] assemblies)
    {
        var root = LocaleData.RepositoryRoot();
        return assemblies
            .SelectMany(assembly => Directory.EnumerateFiles(Path.Combine(root, "src", assembly), pattern, SearchOption.AllDirectories))
            .Select(path => (Path: path, Shown: Path.GetRelativePath(root, path).Replace('\\', '/')))
            .Where(file => !file.Shown.Split('/').Intersect(Generated).Any())
            .OrderBy(file => file.Shown, StringComparer.Ordinal);
    }
}
