using System;
using System.Numerics;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The scale of the patterns of the drawing tools on the screen (herramientas-de-trazado, «Patrones a escala de
/// pantalla»): a line or a tile that would cover too few pixels is drawn wider, never its axis.
/// </summary>
public static class ScreenPattern
{
    /// <returns>The smallest power of two, never under one, with which a tile covers the smallest size on screen.</returns>
    public static double Scale(double metresPerPixel, double tileM, double minTilePx)
    {
        // With no size of a pixel there is nothing to widen for.
        if (!double.IsFinite(metresPerPixel))
        {
            return 1;
        }

        // Powers of two: the pattern does not slide as the camera moves, and a mesh is built again only on a step.
        var scale = 1.0;
        while (scale * tileM < minTilePx * metresPerPixel)
        {
            scale *= 2;
        }

        return scale;
    }

    /// <returns>The distance along the view from the camera to the ground plane; the longest one when the view does
    /// not meet it in front of the camera, or does beyond it.</returns>
    public static double ViewDistanceM(Vector3 position, Vector3 direction, double groundHeightM, double maxM)
    {
        if (direction.Y >= 0)
        {
            return maxM;
        }

        var distance = (groundHeightM - position.Y) / direction.Y;
        return distance < 0 ? maxM : Math.Min(distance, maxM);
    }
}
