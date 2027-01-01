using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>The keys that open the tools, over the controls of the real data (herramientas-de-trazado 150).</summary>
public sealed class ToolSelectorKeysTests
{
    private static readonly ControlsData Data =
        BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find()));

    private readonly FakePlan _roads = new();
    private readonly FakePlan _terrain = new();
    private readonly ToolSelector _selector;
    private readonly ActionResolver _keys = ResolverOf(Data.Bindings);

    public ToolSelectorKeysTests() => _selector = new ToolSelector(
        _roads, _terrain, [.. Data.Profiles.Select(profile => new InputProfile(profile.Id, profile.Contexts))]);

    // CA-H150-1
    [Theory]
    [InlineData("KeyC", ToolKind.Roads)]
    [InlineData("KeyT", ToolKind.Terrain)]
    public void TheKeyOfATool_OpensItLikeItsButton(string key, ToolKind tool)
    {
        Assert.True(Press(key));

        Assert.Equal(tool, _selector.Active);
    }

    // CA-H150-1: the button of the open tool keeps it open, with its sub-tool, and so does its key.
    [Fact]
    public void TheKeyOfTheOpenTool_KeepsItAndItsSubTool()
    {
        _selector.Select(ToolKind.Terrain);
        _selector.SelectSubTool(2);
        var releases = _terrain.Releases;

        Press("KeyT");

        Assert.Equal(ToolKind.Terrain, _selector.Active);
        Assert.Equal(SubTool.Excavate, _selector.ActiveSubTool);
        Assert.Equal(releases, _terrain.Releases);
    }

    // CA-H150-1: from one tool to the other, as with the buttons.
    [Fact]
    public void TheKeyOfTheOtherTool_ReleasesThePlanLeft()
    {
        Press("KeyC");

        Press("KeyT");

        Assert.Equal(ToolKind.Terrain, _selector.Active);
        Assert.Equal(1, _roads.Releases);
    }

    // CA-H150-2
    [Fact]
    public void AReassignedKey_OpensTheToolAndTheOldOneNoLonger()
    {
        var keys = ResolverOf([.. Data.Bindings.Select(binding =>
            binding.Action == "tool_roads" ? binding with { Input = "KeyK" } : binding)]);

        Assert.False(_selector.OpenByKey(keys, new KeyPress("KeyC", "c"), keyboardTaken: false));
        Assert.Null(_selector.Active);
        Assert.True(_selector.OpenByKey(keys, new KeyPress("KeyK", "k"), keyboardTaken: false));
        Assert.Equal(ToolKind.Roads, _selector.Active);
    }

    // CA-H150-3: a dialog open or a text field with the keyboard.
    [Theory]
    [InlineData("KeyC")]
    [InlineData("KeyT")]
    public void WithTheKeyboardTaken_TheKeysDoNothing(string key)
    {
        Assert.False(_selector.OpenByKey(_keys, new KeyPress(key, string.Empty), keyboardTaken: true));

        Assert.Null(_selector.Active);
    }

    [Theory]
    [InlineData("KeyW", KeyModifiers.None)]
    [InlineData("Escape", KeyModifiers.None)]
    [InlineData("KeyC", KeyModifiers.Ctrl)]
    public void AnotherKey_OpensNothing(string key, KeyModifiers modifiers)
    {
        Assert.False(_selector.OpenByKey(_keys, new KeyPress(key, string.Empty, modifiers), keyboardTaken: false));

        Assert.Null(_selector.Active);
    }

    // Story obras-hidraulicas 015c: the tool is not mounted in the game yet, so no key of the data opens it.
    [Fact]
    public void NoKeyOfTheData_OpensTheDitches()
    {
        foreach (var binding in Data.Bindings)
        {
            var modifiers = binding.Modifiers.Aggregate(
                KeyModifiers.None, (all, name) => all | Enum.Parse<KeyModifiers>(name, true));

            _selector.OpenByKey(_keys, new KeyPress(binding.Input, string.Empty, modifiers), keyboardTaken: false);

            Assert.NotEqual(ToolKind.Ditches, _selector.Active);
        }
    }

    private bool Press(string key) => _selector.OpenByKey(_keys, new KeyPress(key, string.Empty), keyboardTaken: false);

    private static ActionResolver ResolverOf(IReadOnlyList<ControlBinding> bindings) => new(
        new ActionCatalogue(
            [.. Data.Actions.Select(action => new ActionDefinition(action.Id, action.HasButton))],
            [.. Data.Contexts.Select(context => new InputContext(context.Id, context.Level))],
            [.. Data.Profiles.Select(profile => new InputProfile(profile.Id, profile.Contexts))],
            Data.Inputs.ToHashSet(StringComparer.Ordinal)),
        [.. bindings.Where(binding => binding.Gesture == "press").Select(binding => new InputBinding(
            binding.Action,
            binding.Context,
            binding.Input,
            KeyBasis.Position,
            binding.Modifiers.Aggregate(KeyModifiers.None, (all, name) => all | Enum.Parse<KeyModifiers>(name, true))))],
        new HashSet<string>(StringComparer.Ordinal));

    private sealed class FakePlan : IToolPlanSlot
    {
        public int Releases { get; private set; }

        public bool HasContent => false;

        public bool TryStepBack() => false;

        public void ReleaseSelectionAndGesture() => Releases++;

        public void FinishStroke()
        {
        }
    }
}
