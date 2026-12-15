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

/// <summary>The keyboard layouts, written as data (render-del-terreno-y-camara 006b).</summary>
public sealed class KeyboardLayoutDataTests : IDisposable
{
    private static readonly string[] LayoutIds = ["qwerty", "azerty", "qwertz"];

    private readonly DirectoryInfo _copy = Directory.CreateTempSubdirectory("thegrass-layouts-");

    public void Dispose() => _copy.Delete(recursive: true);

    [Fact]
    public void BaseData_HasQwertyAzertyAndQwertz()
    {
        var ids = LoadLayouts().Select(layout => layout.Id);

        Assert.Equal(LayoutIds, ids.OrderBy(id => Array.IndexOf(LayoutIds, id)));
    }

    // Each letter is written by one physical key, so that a letter binding is never ambiguous.
    [Fact]
    public void BaseData_EveryLayoutWritesEachLetterOnOnePhysicalKey()
    {
        foreach (var layout in LoadLayouts())
        {
            var letters = layout.LettersByPhysicalKey.Values.OrderBy(letter => letter, StringComparer.Ordinal);

            Assert.Equal(Enumerable.Range('a', 26).Select(code => ((char)code).ToString()), letters);
        }
    }

    [Fact]
    public void BaseData_LayoutsPlaceTheKeysWhereThePlayerExpectsThem()
    {
        var layouts = LoadLayouts().ToDictionary(layout => layout.Id, layout => layout.LettersByPhysicalKey);

        Assert.Equal("w", layouts["qwerty"]["KeyW"]);
        Assert.Equal("z", layouts["azerty"]["KeyW"]);
        Assert.Equal("a", layouts["azerty"]["KeyQ"]);
        Assert.Equal("m", layouts["azerty"]["Semicolon"]);
        Assert.Equal("z", layouts["qwertz"]["KeyY"]);
        Assert.Equal("y", layouts["qwertz"]["KeyZ"]);
    }

    // CA-34c on the real data: the assignment of 006a is by position, so it holds on every layout.
    [Fact]
    public void BaseData_Controls_PassTheBindingValidatorWithTheThreeLayouts()
    {
        var controls = BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find()));
        var catalogue = new ActionCatalogue(
            [.. controls.Actions.Select(action => new ActionDefinition(action.Id, action.HasButton))],
            [.. controls.Contexts.Select(context => new InputContext(context.Id, context.Level))],
            [.. controls.Profiles.Select(profile => new InputProfile(profile.Id, profile.Contexts))],
            controls.Inputs.ToHashSet());
        var bindings = controls.Bindings
            .Select(binding => new InputBinding(
                binding.Action,
                binding.Context,
                binding.Input,
                KeyBasis.Position,
                binding.Modifiers.Aggregate(KeyModifiers.None, (all, name) => all | Enum.Parse<KeyModifiers>(name, ignoreCase: true)),
                Enum.Parse<InputGesture>(binding.Gesture.Replace("_", string.Empty, StringComparison.Ordinal), ignoreCase: true)))
            .ToList();
        var layouts = LoadLayouts().Select(layout => new KeyboardLayout(layout.Id, layout.LettersByPhysicalKey)).ToList();

        var faults = BindingValidator.Validate(catalogue, bindings, layouts);

        Assert.Empty(faults);
    }

    [Fact]
    public void Layouts_StayOutOfTheHashOfTheData()
    {
        var before = BaseGameContent.Load(RepositoryData.Find()).Hash;
        Rewrite("\"KeyW\": \"z\"", "\"KeyW\": \"w\", \"Digit1\": \"x\"");

        Assert.Equal(before, BaseGameContent.Load(_copy.FullName).Hash);
    }

    // The data of a mistake: a letter that is not a letter, named by file.
    [Fact]
    public void Load_LetterThatIsNotALetter_FailsNamingTheFile()
    {
        Rewrite("\"KeyW\": \"z\"", "\"KeyW\": \"zz\"");

        var failure = Assert.Throws<ContentLoadException>(() => BaseGameContent.LoadWithPresentation(_copy.FullName));

        Assert.Contains(failure.Errors, error => error.File == KeyboardLayoutBinding.DataPath);
    }

    private static KeyboardLayoutData[] LoadLayouts() =>
        [.. BaseGameContent.KeyboardLayouts(BaseGameContent.LoadWithPresentation(RepositoryData.Find()))];

    private void Rewrite(string from, string to)
    {
        DataCopy.Of(RepositoryData.Find(), _copy.FullName);
        var path = Path.Combine(_copy.FullName, KeyboardLayoutBinding.DataPath);
        var text = File.ReadAllText(path);
        Assert.Contains(from, text, StringComparison.Ordinal);
        File.WriteAllText(path, text.Replace(from, to, StringComparison.Ordinal));
    }
}
