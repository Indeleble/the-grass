using Godot;

namespace TheGrass.Game.Text;

/// <summary>The language of the player's system, as the engine writes it ('es_ES').</summary>
public static class SystemLocaleProvider
{
    public static string Read() => OS.GetLocale();
}
