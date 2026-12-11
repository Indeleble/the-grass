using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class LanguageChangeTests
{
    private const int StepSeconds = 60;

    private static readonly TextKey Notice = new("notices.out_of_stock");
    private static readonly TextKey Welcome = new("notices.welcome");

    [Theory]
    [InlineData("en", "es")]
    [InlineData("es", "en")]
    public void Ca02_ChangingTheLanguage_RecomposesTheOpenNoticeAndKeepsBothHashes(string from, string to)
    {
        var catalogue = Catalogue();
        catalogue.SelectLanguage(from);
        var openNotice = new SampleViewModel(catalogue, OutOfStock(3));
        var world = World();
        new InlineSimulationRunner(world).Authorize(5);
        var stateHash = world.ComputeHash().Total;
        var dataHash = DataHash();

        catalogue.SelectLanguage(to);

        Assert.Equal([ExpectedNotice(to, 3)], openNotice.Lines);
        Assert.Equal(stateHash, world.ComputeHash().Total);
        Assert.Equal(dataHash, DataHash());
    }

    [Fact]
    public void SelectLanguage_AnotherLanguage_NotifiesOnceAfterTheCatalogueHasChanged()
    {
        var catalogue = Catalogue();
        var seen = new List<string>();
        catalogue.LanguageChanged += () => seen.Add($"{catalogue.Language}:{catalogue.Text(Welcome)}");

        catalogue.SelectLanguage("es");

        Assert.Equal(["es:Bienvenido"], seen);
    }

    [Fact]
    public void SelectLanguage_TheSameLanguageTwiceInARow_NotifiesOnlyTheChange()
    {
        var catalogue = Catalogue();
        var notifications = 0;
        catalogue.LanguageChanged += () => notifications++;

        catalogue.SelectLanguage("en");
        catalogue.SelectLanguage("es");
        catalogue.SelectLanguage("es");

        Assert.Equal(1, notifications);
    }

    [Fact]
    public void SelectLanguage_UnknownLanguage_ThrowsAndNotifiesNothing()
    {
        var catalogue = Catalogue();
        var notifications = 0;
        catalogue.LanguageChanged += () => notifications++;

        Assert.Throws<ArgumentException>(() => catalogue.SelectLanguage("fr"));

        Assert.Equal("en", catalogue.Language);
        Assert.Equal(0, notifications);
    }

    [Fact]
    public void SelectLanguage_SubscriberThatThrows_StillNotifiesTheOthersAndRecordsIt()
    {
        var catalogue = Catalogue();
        var notified = new List<string>();
        catalogue.LanguageChanged += () => notified.Add("first");
        catalogue.LanguageChanged += () => throw new InvalidOperationException("broken view");
        catalogue.LanguageChanged += () => notified.Add("last");

        catalogue.SelectLanguage("es");

        Assert.Equal(["first", "last"], notified);
        Assert.Equal("es", catalogue.Language);
        Assert.Equal("Bienvenido", catalogue.Text(Welcome));
        var diagnostic = Assert.Single(catalogue.Diagnostics);
        Assert.Equal(TextDiagnosticKind.SubscriberFailed, diagnostic.Kind);
        Assert.Contains("broken view", diagnostic.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectLanguage_SubscriberThatLeavesInsideTheNotification_DoesNotDisturbTheOthers()
    {
        var catalogue = Catalogue();
        var leaving = 0;
        var staying = 0;
        void Leave()
        {
            leaving++;
            catalogue.LanguageChanged -= Leave;
        }

        catalogue.LanguageChanged += Leave;
        catalogue.LanguageChanged += () => staying++;

        catalogue.SelectLanguage("es");
        catalogue.SelectLanguage("en");

        Assert.Equal(1, leaving);
        Assert.Equal(2, staying);
    }

    // CA-29 (mechanism): the sample model stands for the history of notices, which another epic creates.
    [Fact]
    public void Ca29_ViewModelWithSeveralEntries_RecomposesAllOfThem()
    {
        var catalogue = Catalogue();
        var history = new SampleViewModel(catalogue, new RecomposableText(Welcome), OutOfStock(1), OutOfStock(7));

        catalogue.SelectLanguage("es");

        Assert.Equal(["Bienvenido", ExpectedNotice("es", 1), ExpectedNotice("es", 7)], history.Lines);
    }

    [Fact]
    public void Recompose_GivesTheCurrentTextFromTheKeyAndTheArguments()
    {
        var catalogue = Catalogue();
        var notice = OutOfStock(2);

        var english = notice.Recompose(catalogue);
        catalogue.SelectLanguage("es");

        Assert.Equal(ExpectedNotice("en", 2), english);
        Assert.Equal(ExpectedNotice("es", 2), notice.Recompose(catalogue));
    }

    [Fact]
    public void RecomposableText_WithAnEmptyKey_Throws()
    {
        Assert.Throws<ArgumentException>(() => new RecomposableText(default));
    }

    private static RecomposableText OutOfStock(int count) => new(Notice, TextArguments.Of(("count", count)));

    private static string ExpectedNotice(string language, int count) => (language, count) switch
    {
        ("en", 1) => "1 shed is empty",
        ("en", _) => $"{count} sheds are empty",
        (_, 1) => "1 caseta está vacía",
        _ => $"{count} casetas están vacías",
    };

    private static TextCatalogue Catalogue() => new(
        new Dictionary<string, IReadOnlyList<TextEntry>>
        {
            ["en"] =
            [
                Entry(Welcome, "Welcome", "en"),
                Entry(Notice, "{count, plural, one {{count, number} shed is empty} other {{count, number} sheds are empty}}", "en"),
            ],
            ["es"] =
            [
                Entry(Welcome, "Bienvenido", "es"),
                Entry(Notice, "{count, plural, one {{count, number} caseta está vacía} other {{count, number} casetas están vacías}}", "es"),
            ],
        },
        [Metadata("en"), Metadata("es")]);

    private static TextEntry Entry(TextKey key, string text, string language) =>
        new(key.Value, text, "base", language + ".po", 1);

    private static LanguageMetadata Metadata(string code) => new(code, code, null, '.', ',', ["none"], ["one", "other"]);

    private static SimulationWorld World()
    {
        var types = new CommandTypeRegistry(StepSeconds);
        types.Close();
        var time = new WorldTimeParameters(StepSeconds, 2_400, 15, 6 * 3_600);
        var step = new SimulationStep(time, new CommandQueue(types, new EmitterTable([], [])), []);
        return new SimulationWorld(step, new CommandCodecs(types), []);
    }

    private static string DataHash()
    {
        var time = new WorldTimeParameters(StepSeconds, 2_400, 15, 6 * 3_600);
        var table = new ContentTable<WorldTimeParameters>(
            [new ContentEntry<WorldTimeParameters>("world_time", time, "base")]);
        return ContentSet.Create(new Dictionary<string, object> { ["world_time"] = table }, ["base"]).Hash;
    }

    private sealed class SampleViewModel
    {
        private readonly ITextCatalogue _catalogue;
        private readonly RecomposableText[] _entries;

        public SampleViewModel(ITextCatalogue catalogue, params RecomposableText[] entries)
        {
            _catalogue = catalogue;
            _entries = entries;
            Recompose();
            catalogue.LanguageChanged += Recompose;
        }

        public IReadOnlyList<string> Lines { get; private set; } = [];

        private void Recompose() => Lines = [.. _entries.Select(entry => entry.Recompose(_catalogue))];
    }
}
