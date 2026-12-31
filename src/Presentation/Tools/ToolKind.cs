namespace TheGrass.Presentation.Tools;

/// <summary>The drawing tools of the base game; the extension adds its own (herramientas, extension.md).</summary>
public enum ToolKind
{
    Roads,
    Terrain,
    Ditches,
}

/// <summary>
/// The sub-tools of every tool (rules 10 and 17); which tool has each and its number there are in
/// <see cref="ToolSelector.SubToolsOf"/>.
/// </summary>
public enum SubTool
{
    Draw,
    Edit,
    Path,
    Footbridge,
    Level,
    Excavate,
    Fill,
    SlopedPlane,
    Terrace,
    Wall,
    Ditch,
}
