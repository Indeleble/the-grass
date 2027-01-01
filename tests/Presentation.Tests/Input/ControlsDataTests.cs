using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Presentation.Tests.Input;

/// <summary>The default bindings of the global and camera contexts, written as data (render-del-terreno-y-camara 006a).</summary>
public sealed class ControlsDataTests : IDisposable
{
    private readonly DirectoryInfo _copy = Directory.CreateTempSubdirectory("thegrass-controls-");

    public void Dispose() => _copy.Delete(recursive: true);

    // CA-29 and CA-29b on the real data, without keyboard layouts (006b).
    [Fact]
    public void BaseData_Controls_PassTheBindingValidator()
    {
        var data = LoadBase();

        var faults = BindingValidator.Validate(CatalogueOf(data), BindingsOf(data), []);

        Assert.Empty(faults);
    }

    [Fact]
    public void BaseData_Controls_HaveTheKeysOfRule19ForGlobalAndCamera()
    {
        var bindings = BindingsOf(LoadBase());

        Assert.Contains(new InputBinding("pause_toggle", "global", "Space"), bindings);
        Assert.Contains(new InputBinding("speed_3", "global", "Digit3"), bindings);
        Assert.Contains(new InputBinding("quick_save", "global", "KeyS", Modifiers: KeyModifiers.Ctrl), bindings);
        Assert.Contains(new InputBinding("pan_forward", "camera", "KeyW", Gesture: InputGesture.Hold), bindings);
        Assert.Contains(new InputBinding("orbit", "camera", "mouse_middle", Gesture: InputGesture.Drag), bindings);
        Assert.Contains(new InputBinding("zoom_wheel", "camera", "mouse_wheel", Gesture: InputGesture.Wheel), bindings);
    }

    [Fact]
    public void BaseData_Controls_HaveOneSpeedKeyPerSpeedOfTheClock()
    {
        var loaded = BaseGameContent.LoadWithPresentation(RepositoryData.Find());
        var speeds = BaseGameContent.Time(loaded).Presentation.Speeds.Count;

        var speedActions = LoadBase().Actions.Count(action => action.Id.StartsWith("speed_", StringComparison.Ordinal));

        Assert.Equal(speeds, speedActions);
    }

    // The data of a mistake: a key that does not exist, named by file and action.
    [Fact]
    public void Load_UnknownKey_FailsNamingTheFileAndTheAction()
    {
        Rewrite("\"input\": \"KeyW\"", "\"input\": \"Banana\"");

        var failure = Assert.Throws<ContentLoadException>(() => BaseGameContent.LoadWithPresentation(_copy.FullName));

        var error = Assert.Single(failure.Errors);
        Assert.Equal(ControlsBinding.DataPath, error.File);
        Assert.Contains("pan_forward", error.Reason, StringComparison.Ordinal);
        Assert.Contains("Banana", error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Controls_StayOutOfTheHashOfTheData()
    {
        var before = BaseGameContent.Load(RepositoryData.Find()).Hash;
        Rewrite("\"id\": \"camera\", \"level\": 2", "\"id\": \"camera\", \"level\": 3");

        Assert.Equal(before, BaseGameContent.Load(_copy.FullName).Hash);
    }

    // CA-H019b-8a
    [Fact]
    public void BaseData_Controls_CarryTheGestureThresholds()
    {
        var data = LoadBase();

        Assert.Equal(6m, data.DragThresholdPx);
        Assert.Equal(0.35m, data.DoubleClickIntervalS);
    }

    // CA-H019b-8b
    [Theory]
    [InlineData("\"drag_threshold_px\": 6", "\"drag_threshold_px\": 0", "drag_threshold_px")]
    [InlineData("\"double_click_interval_s\": 0.35", "\"double_click_interval_s\": -1", "double_click_interval_s")]
    [InlineData("\"drag_threshold_px\": 6,", "", "drag_threshold_px")]
    [InlineData("\"double_click_interval_s\": 0.35,", "", "double_click_interval_s")]
    public void Load_ThresholdNotPositiveOrMissing_FailsNamingTheField(string from, string to, string field)
    {
        Rewrite(from, to);

        var failure = Assert.Throws<ContentLoadException>(() => BaseGameContent.LoadWithPresentation(_copy.FullName));

        Assert.All(failure.Errors, error => Assert.Equal(ControlsBinding.DataPath, error.File));
        Assert.Contains(failure.Errors, error => error.Reason.Contains(field, StringComparison.Ordinal)
            || error.Key.Contains(field, StringComparison.Ordinal));
    }

    // CA-H019b-8c
    [Fact]
    public void GestureThresholds_StayOutOfTheHashOfTheData()
    {
        var before = BaseGameContent.Load(RepositoryData.Find()).Hash;
        Rewrite("\"drag_threshold_px\": 6", "\"drag_threshold_px\": 9");

        Assert.Equal(before, BaseGameContent.Load(_copy.FullName).Hash);
    }

    // CA-H017a0-2
    [Fact]
    public void Load_DuplicateProfileId_FailsNamingTheProfile()
    {
        Rewrite(
            "{ \"id\": \"no_tool\", \"contexts\": [\"global\", \"camera\"] },",
            "{ \"id\": \"no_tool\", \"contexts\": [\"global\", \"camera\"] },\n        { \"id\": \"no_tool\", \"contexts\": [\"global\"] },");

        var failure = Assert.Throws<ContentLoadException>(() => BaseGameContent.LoadWithPresentation(_copy.FullName));

        Assert.All(failure.Errors, error => Assert.Equal(ControlsBinding.DataPath, error.File));
        Assert.Contains(failure.Errors, error => error.Reason.Contains("no_tool", StringComparison.Ordinal)
            || error.Key.Contains("no_tool", StringComparison.Ordinal));
    }

    // CA-H017a0-2
    [Fact]
    public void Load_ProfileWithUnknownContext_FailsNamingTheProfile()
    {
        Rewrite("{ \"id\": \"no_tool\", \"contexts\": [\"global\", \"camera\"] }", "{ \"id\": \"no_tool\", \"contexts\": [\"global\", \"ghost\"] }");

        var failure = Assert.Throws<ContentLoadException>(() => BaseGameContent.LoadWithPresentation(_copy.FullName));

        Assert.All(failure.Errors, error => Assert.Equal(ControlsBinding.DataPath, error.File));
        Assert.Contains(failure.Errors, error => error.Reason.Contains("no_tool", StringComparison.Ordinal)
            || error.Key.Contains("no_tool", StringComparison.Ordinal));
    }

    // CA-H044-1: the validator of the start-up cannot take a repeated context, so the load names it.
    [Fact]
    public void Load_DuplicateContextId_FailsNamingTheContext()
    {
        Rewrite(
            "{ \"id\": \"camera\", \"level\": 2 },",
            "{ \"id\": \"camera\", \"level\": 2 },\n        { \"id\": \"camera\", \"level\": 2 },");

        var failure = Assert.Throws<ContentLoadException>(() => BaseGameContent.LoadWithPresentation(_copy.FullName));

        var error = Assert.Single(failure.Errors);
        Assert.Equal(ControlsBinding.DataPath, error.File);
        Assert.Contains("context 'camera' is declared twice", error.Reason, StringComparison.Ordinal);
    }

    private static ControlsData LoadBase() =>
        BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find()));

    // The conversion that Game does: Content does not reference Presentation.
    private static ActionCatalogue CatalogueOf(ControlsData data) => new(
        [.. data.Actions.Select(action => new ActionDefinition(action.Id, action.HasButton))],
        [.. data.Contexts.Select(context => new InputContext(context.Id, context.Level))],
        [.. data.Profiles.Select(profile => new InputProfile(profile.Id, profile.Contexts))],
        data.Inputs.ToHashSet());

    private static InputBinding[] BindingsOf(ControlsData data) =>
    [
        .. data.Bindings.Select(binding => new InputBinding(
            binding.Action,
            binding.Context,
            binding.Input,
            KeyBasis.Position,
            binding.Modifiers.Aggregate(KeyModifiers.None, (all, name) => all | Enum.Parse<KeyModifiers>(name, ignoreCase: true)),
            Enum.Parse<InputGesture>(binding.Gesture.Replace("_", string.Empty, StringComparison.Ordinal), ignoreCase: true))),
    ];

    private void Rewrite(string from, string to)
    {
        DataCopy.Of(RepositoryData.Find(), _copy.FullName);
        var path = Path.Combine(_copy.FullName, ControlsBinding.DataPath);
        var text = File.ReadAllText(path);
        Assert.Contains(from, text, StringComparison.Ordinal);
        File.WriteAllText(path, text.Replace(from, to, StringComparison.Ordinal));
    }
}
