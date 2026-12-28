using System;
using System.Linq;
using TheGrass.Content;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Input;

namespace TheGrass.Game;

/// <summary>
/// Validates the controls at start-up, as the content is (camera and controls, rules 16 and 20).
/// No engine types: tests compile this file.
/// </summary>
public static class ControlsBootstrap
{
    /// <exception cref="ContentLoadException">The controls or a keyboard layout have a fault: all at once.</exception>
    public static void Validate(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);

        var controls = ControlsDataConversion.Convert(BaseGameContent.Controls(loaded));
        var layouts = BaseGameContent.KeyboardLayouts(loaded)
            .Select(layout => new KeyboardLayout(layout.Id, layout.LettersByPhysicalKey))
            .ToList();
        var ofLayouts = BindingValidator.LayoutFaults(controls.Catalogue, layouts);
        var ofControls = BindingValidator.Validate(controls.Catalogue, controls.Bindings, layouts).Except(ofLayouts);
        ContentError[] errors =
        [
            .. ofControls.Select(fault => new ContentError(ControlsBinding.DataPath, null, ControlsBinding.Name, fault)),
            .. ofLayouts.Select(
                fault => new ContentError(KeyboardLayoutBinding.DataPath, null, KeyboardLayoutBinding.Name, fault)),
        ];
        if (errors.Length > 0)
        {
            throw new ContentLoadException(errors);
        }
    }
}
