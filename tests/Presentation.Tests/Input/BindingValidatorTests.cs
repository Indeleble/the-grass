using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Presentation.Input;
using Xunit;

namespace TheGrass.Presentation.Tests.Input;

// The start-up validation of the base bindings (camera and controls, rules 15, 16 and 20).
public class BindingValidatorTests
{
    private static readonly ActionCatalogue Catalogue = new(
        [
            new("pause"), new("move_forward"), new("move_back"), new("select"), new("follow"), new("stop_follow"),
            new("toggle_magnet"), new("plan_mode"), new("move_node"), new("undo"), new("slow_speed"),
            new("tools_mark", HasButton: true), new("terrain_mark", HasButton: true), new("back", HasButton: true),
            new("open_menu", HasButton: true),
        ],
        [
            new("global", 1), new("camera", 2), new("selection", 3), new("tools", 3), new("terrain", 3),
            new("draw", 4), new("edit", 4), new("bridge", 4),
        ],
        [
            new("no_tool", ["global", "camera", "selection"]),
            new("terrain_tool", ["global", "camera", "tools", "terrain"]),
            new("roads_draw", ["global", "camera", "tools", "draw"]),
            new("roads_edit", ["global", "camera", "tools", "edit"]),
            new("roads_bridge", ["global", "camera", "tools", "bridge"]),
        ],
        new HashSet<string>
        {
            "Space", "KeyW", "KeyS", "Digit1", "mouse_left", "Escape", "g", "i", "m", "z", "k", "w", "r", "x",
            "KeyZ", "KeyY", "KeyG", "KeyI", "KeyM", "KeyR", "KeyK",
        });

    private static readonly KeyboardLayout Qwerty = Layout("qwerty", ("KeyW", "w"), ("KeyZ", "z"), ("KeyY", "y"));
    private static readonly KeyboardLayout Azerty = Layout("azerty", ("KeyW", "z"), ("KeyZ", "w"), ("KeyY", "y"));
    private static readonly KeyboardLayout Qwertz = Layout("qwertz", ("KeyW", "w"), ("KeyZ", "y"), ("KeyY", "z"));

    private static readonly KeyboardLayout[] Layouts = [Qwerty, Azerty, Qwertz];

    [Fact]
    public void Validate_TheBaseBindings_HaveNoFaults()
    {
        Assert.Empty(BindingValidator.Validate(Catalogue, Base(), Layouts));
    }

    [Fact]
    public void Validate_TheSameInputInTwoActionsOfTheSameLevelAndProfile_NamesBothActionsAndTheKey()
    {
        var bindings = Base().Concat([
            new InputBinding("tools_mark", "tools", "m", KeyBasis.Letter),
            new InputBinding("terrain_mark", "terrain", "m", KeyBasis.Letter),
        ]).ToArray();

        var faults = BindingValidator.Validate(Catalogue, bindings, Layouts);

        var fault = Assert.Single(faults);
        Assert.Contains("tools_mark", fault, StringComparison.Ordinal);
        Assert.Contains("terrain_mark", fault, StringComparison.Ordinal);
        Assert.Contains("'m'", fault, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_TheSameInputInContextsThatNeverShareAProfile_IsValid()
    {
        // 'm' is already in draw and edit, and 'i' in draw and bridge, in the base bindings.
        Assert.Empty(BindingValidator.Validate(Catalogue, Base(), Layouts));
        Assert.Contains(Base(), binding => binding is { Context: "draw", Input: "m" });
        Assert.Contains(Base(), binding => binding is { Context: "edit", Input: "m" });
        Assert.Contains(Base(), binding => binding is { Context: "bridge", Input: "i" });
    }

    [Fact]
    public void Validate_TheSameActionInTwoContextsOfAProfile_IsNotAConflict()
    {
        var bindings = Base().Concat([
            new InputBinding("back", "tools", "Escape"),
            new InputBinding("back", "terrain", "Escape"),
        ]).ToArray();

        Assert.Empty(BindingValidator.Validate(Catalogue, bindings, Layouts));
    }

    [Fact]
    public void Validate_AnInputInALowerLevelThanAnother_IsNotAConflict()
    {
        // 'g' follows in selection (3) and stops following in camera (2): the upper level covers the lower one.
        Assert.Empty(BindingValidator.Validate(Catalogue, Base(), Layouts));
        Assert.Contains(Base(), binding => binding is { Action: "follow", Input: "g" });
        Assert.Contains(Base(), binding => binding is { Action: "stop_follow", Input: "g" });
    }

    [Theory]
    [InlineData(KeyModifiers.Ctrl, InputGesture.Press)]
    [InlineData(KeyModifiers.Shift, InputGesture.Press)]
    [InlineData(KeyModifiers.None, InputGesture.Hold)]
    public void Validate_AnotherModifierOrGesture_IsAnotherIdentity(KeyModifiers modifiers, InputGesture gesture)
    {
        var bindings = Base().Concat([
            new InputBinding("tools_mark", "tools", "r", KeyBasis.Letter),
            new InputBinding("terrain_mark", "terrain", "r", KeyBasis.Letter, modifiers, gesture),
        ]).ToArray();

        Assert.Empty(BindingValidator.Validate(Catalogue, bindings, Layouts));
    }

    [Fact]
    public void Validate_AnActionWithoutBindingOrButton_NamesTheAction()
    {
        var bindings = Base().Where(binding => binding.Action != "slow_speed").ToArray();

        var fault = Assert.Single(BindingValidator.Validate(Catalogue, bindings, Layouts));

        Assert.Contains("slow_speed", fault, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_AnActionWithAButtonAndNoBinding_IsValid()
    {
        Assert.DoesNotContain(Base(), binding => binding.Action == "open_menu");
        Assert.Empty(BindingValidator.Validate(Catalogue, Base(), Layouts));
    }

    [Fact]
    public void Validate_AnUnknownContext_NamesTheActionAndTheContext()
    {
        var bindings = Base().Append(new InputBinding("tools_mark", "nowhere", "k", KeyBasis.Letter)).ToArray();

        var fault = Assert.Single(BindingValidator.Validate(Catalogue, bindings, Layouts));

        Assert.Contains("tools_mark", fault, StringComparison.Ordinal);
        Assert.Contains("nowhere", fault, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_AnUnknownInput_NamesTheActionAndTheInput()
    {
        var bindings = Base().Append(new InputBinding("tools_mark", "tools", "KeyNowhere")).ToArray();

        var fault = Assert.Single(BindingValidator.Validate(Catalogue, bindings, Layouts));

        Assert.Contains("tools_mark", fault, StringComparison.Ordinal);
        Assert.Contains("KeyNowhere", fault, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_AnUnknownAction_NamesTheActionAndTheInput()
    {
        var bindings = Base().Append(new InputBinding("ghost_action", "tools", "k", KeyBasis.Letter)).ToArray();

        var fault = Assert.Single(BindingValidator.Validate(Catalogue, bindings, Layouts));

        Assert.Contains("ghost_action", fault, StringComparison.Ordinal);
        Assert.Contains("'k'", fault, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_APositionalKeyAndALetterOnTheSamePhysicalKeyOfALayout_NamesTheLayoutAndBothActions()
    {
        // In AZERTY the letter 'z' is on the physical key W.
        var bindings = Base().Append(new InputBinding("tools_mark", "camera", "z", KeyBasis.Letter)).ToArray();

        var fault = Assert.Single(BindingValidator.Validate(Catalogue, bindings, Layouts));

        Assert.Contains("azerty", fault, StringComparison.Ordinal);
        Assert.Contains("move_forward", fault, StringComparison.Ordinal);
        Assert.Contains("tools_mark", fault, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_ThatCollisionInTheLayoutsThatDoNotHaveIt_IsValid()
    {
        var bindings = Base().Append(new InputBinding("tools_mark", "camera", "z", KeyBasis.Letter)).ToArray();

        Assert.Empty(BindingValidator.Validate(Catalogue, bindings, [Qwerty, Qwertz]));
    }

    [Fact]
    public void Validate_CtrlZAndMovementOnTheSamePhysicalKey_AreNotACollision()
    {
        // The 'undo' of the base bindings is Ctrl+Z: in AZERTY it is on the physical key of W, with Ctrl.
        Assert.Contains(Base(), binding => binding is { Action: "undo", Modifiers: KeyModifiers.Ctrl });
        Assert.Empty(BindingValidator.Validate(Catalogue, Base(), [Azerty]));
    }

    [Fact]
    public void Validate_ALetterThatAKeyboardLayoutDoesNotHave_NamesTheLayoutAndTheAction()
    {
        // 'x' is a known input that no key of the three layouts writes.
        var bindings = Base().Append(new InputBinding("tools_mark", "tools", "x", KeyBasis.Letter)).ToArray();

        var faults = BindingValidator.Validate(Catalogue, bindings, Layouts);

        Assert.Equal(Layouts.Length, faults.Count);
        Assert.All(faults, fault => Assert.Contains("tools_mark", fault, StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_APhysicalKeyThatIsNotAnInput_NamesTheLayoutAndTheKey()
    {
        var layout = Layout("odd", ("KeyNowhere", "q"), ("KeyZ", "z"));

        var fault = Assert.Single(BindingValidator.Validate(Catalogue, Base(), [layout]));

        Assert.Contains("odd", fault, StringComparison.Ordinal);
        Assert.Contains("KeyNowhere", fault, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_ALetterOnTwoPhysicalKeys_NamesTheLayoutAndBothKeys()
    {
        var layout = Layout("twice", ("KeyW", "w"), ("KeyZ", "z"), ("KeyY", "z"));

        var fault = Assert.Single(BindingValidator.Validate(Catalogue, Base(), [layout]));

        Assert.Contains("twice", fault, StringComparison.Ordinal);
        Assert.Contains("KeyZ", fault, StringComparison.Ordinal);
        Assert.Contains("KeyY", fault, StringComparison.Ordinal);
    }

    [Fact]
    public void ThrowIfInvalid_WithFaults_ThrowsAndListsThemAll()
    {
        var bindings = Base().Concat([
            new InputBinding("tools_mark", "tools", "m", KeyBasis.Letter),
            new InputBinding("terrain_mark", "terrain", "m", KeyBasis.Letter),
            new InputBinding("ghost_action", "tools", "k", KeyBasis.Letter),
        ]).ToArray();

        var failure = Assert.Throws<InvalidOperationException>(
            () => BindingValidator.ThrowIfInvalid(Catalogue, bindings, Layouts));

        Assert.Contains("terrain_mark", failure.Message, StringComparison.Ordinal);
        Assert.Contains("ghost_action", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ThrowIfInvalid_WithoutFaults_DoesNotThrow()
    {
        BindingValidator.ThrowIfInvalid(Catalogue, Base(), Layouts);
    }

    // CA-32: the assignment is fixed in the MVP, so nothing public changes it while the game runs.
    [Fact]
    public void TheInputTypes_HaveNoPublicWayToChangeTheAssignment()
    {
        var publicTypes = typeof(InputBinding).Assembly.GetTypes()
            .Where(type => type.IsPublic && type.Namespace == typeof(InputBinding).Namespace)
            .ToList();
        Assert.NotEmpty(publicTypes);

        var writers = publicTypes
            .SelectMany(type => type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(member => IsAWriter(member))
            .Select(member => $"{member.DeclaringType!.Name}.{member.Name}")
            .ToList();

        Assert.Empty(writers);
    }

    private static bool IsAWriter(MemberInfo member) => member switch
    {
        PropertyInfo property => property.SetMethod is { IsPublic: true } setter
            && !setter.ReturnParameter.GetRequiredCustomModifiers().Any(modifier => modifier.Name == "IsExternalInit"),
        MethodInfo method => !method.IsSpecialName
            && method.DeclaringType!.Name != nameof(BindingValidator)
            && method.Name is var name
            && (name.StartsWith("Set", StringComparison.Ordinal) || name.StartsWith("Rebind", StringComparison.Ordinal)
                || name.StartsWith("Remap", StringComparison.Ordinal) || name.StartsWith("Assign", StringComparison.Ordinal)
                || name.StartsWith("Replace", StringComparison.Ordinal)),
        _ => false,
    };

    private static KeyboardLayout Layout(string name, params (string Physical, string Letter)[] keys) =>
        new(name, keys.ToDictionary(key => key.Physical, key => key.Letter)
            .Concat(new Dictionary<string, string> { ["KeyG"] = "g", ["KeyI"] = "i", ["KeyM"] = "m", ["KeyS"] = "s", ["KeyR"] = "r", ["KeyK"] = "k" })
            .ToDictionary(pair => pair.Key, pair => pair.Value));

    // The base bindings: valid on their own in every layout.
    private static InputBinding[] Base() =>
    [
        new("pause", "global", "Space"),
        new("slow_speed", "global", "Digit1"),
        new("move_forward", "camera", "KeyW"),
        new("move_back", "camera", "KeyS"),
        new("stop_follow", "camera", "g", KeyBasis.Letter),
        new("select", "selection", "mouse_left", Gesture: InputGesture.Click),
        new("follow", "selection", "g", KeyBasis.Letter),
        new("undo", "tools", "z", KeyBasis.Letter, KeyModifiers.Ctrl),
        new("plan_mode", "draw", "m", KeyBasis.Letter),
        new("move_node", "edit", "m", KeyBasis.Letter),
        new("toggle_magnet", "draw", "i", KeyBasis.Letter),
        new("toggle_magnet", "bridge", "i", KeyBasis.Letter),
    ];
}
