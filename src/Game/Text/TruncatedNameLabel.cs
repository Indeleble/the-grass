using Godot;

namespace TheGrass.Game.Text;

/// <summary>
/// A proper name on one line: cut with an ellipsis when it does not fit, whole in its tooltip (idioma-y-textos,
/// edge cases 11 and 12). A name is never translated.
/// </summary>
public partial class TruncatedNameLabel : Label
{
    public TruncatedNameLabel()
    {
        AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        AutowrapMode = TextServer.AutowrapMode.Off;
        ClipText = true;

        // A label lets the mouse through by default, and then it shows no tooltip.
        MouseFilter = MouseFilterEnum.Stop;
    }

    public void ShowName(string name)
    {
        Text = name;
        TooltipText = name;
    }
}
