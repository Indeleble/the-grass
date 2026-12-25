using System;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

// The fields of the blocks of looks of the drawing tools data, whose schema has already checked every one of them.
internal static class PlanViewFields
{
    // Read as decimal so that '0.1' is exactly that text and not a nearby binary value, then widened.
    public static double Number(JsonObject values, string name) => (double)values[name]!.GetValue<decimal>();

    public static int Whole(JsonObject values, string name) => (int)values[name]!.GetValue<decimal>();

    public static TerrainColour Colour(JsonObject values, string name)
    {
        var channels = Convert.FromHexString(values[name]!.GetValue<string>().AsSpan(1));
        return new TerrainColour(channels[0], channels[1], channels[2]);
    }
}
