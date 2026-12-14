namespace TheGrass.Presentation.Tools;

/// <summary>The drawing tools of the base game; the extension adds its own (herramientas, extension.md).</summary>
public enum ToolKind
{
    Roads,
    Terrain,
}

/// <summary>The sub-tools of every tool, in the order of their number within it (rules 10 and 17).</summary>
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
}
