using System;
using System.Numerics;
using TheGrass.Presentation.Camera;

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

    /// <returns>The distance along the view from the camera to the first cut with the ground; the longest one when the
    /// view does not meet it within that.</returns>
    public static double ViewDistanceM(TerrainPicker ground, Vector3 position, Vector3 direction, double maxM) =>
        ground.PointUnder(new CameraRay(position, direction), maxM) is { } point ? Vector3.Distance(position, point) : maxM;
}
