using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Game.Tools;

/// <summary>
/// The plan of a road on the ground (story 018a-1): a greybox strip of the width of the road along each stroke, resting
/// on the relief. It is rebuilt only when the plan changes, never every frame. It shows no validity (story 018a-2).
/// </summary>
public partial class PlanDrawing : MeshInstance3D
{
    private const double MillimetresPerMetre = 1000;

    // Technical values of the greybox: the strip floats a little over the ground so it does not flicker against it,
    // and it is a flat colour with no light.
    private const float LiftOverGroundM = 0.08f;
    private static readonly Color StripColour = new(0.85f, 0.8f, 0.55f, 0.85f);

    private readonly ImmediateMesh _mesh = new();
    private readonly List<Vector2> _samples = [];
    private TerrainHeightSampler _ground = null!;
    private float _widthM;
    private float _stepM;

    public override void _Ready()
    {
        Mesh = _mesh;
        MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = StripColour,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        CastShadow = ShadowCastingSetting.Off;
    }

    /// <param name="ground">The relief the strip rests on.</param>
    /// <param name="widthM">The width of the road.</param>
    /// <param name="stepM">How far apart the strip is sampled along a stroke, so it follows the slope.</param>
    public void Attach(TerrainHeightSampler ground, float widthM, float stepM)
    {
        _ground = ground;
        _widthM = widthM;
        _stepM = stepM;
    }

    /// <summary>Draws again the strokes and the one being drawn.</summary>
    public void Redraw(ToolPlan plan)
    {
        _mesh.ClearSurfaces();
        foreach (var stroke in plan.Strokes)
        {
            DrawStroke(stroke.Points);
        }

        DrawStroke(plan.CurrentStroke);
    }

    private void DrawStroke(IReadOnlyList<Mm2> points)
    {
        if (points.Count < 2)
        {
            return;
        }

        Sample(points);
        _mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        for (var index = 0; index < _samples.Count; index++)
        {
            var side = SideOf(index) * (_widthM / 2);
            AddVertex(_samples[index] - side);
            AddVertex(_samples[index] + side);
        }

        _mesh.SurfaceEnd();
    }

    // The points of the stroke with more in between, in metres.
    private void Sample(IReadOnlyList<Mm2> points)
    {
        _samples.Clear();
        _samples.Add(MetresOf(points[0]));
        for (var index = 1; index < points.Count; index++)
        {
            var (from, to) = (MetresOf(points[index - 1]), MetresOf(points[index]));
            var parts = Math.Max(1, (int)Math.Ceiling(from.DistanceTo(to) / _stepM));
            for (var part = 1; part <= parts; part++)
            {
                _samples.Add(from.Lerp(to, (float)part / parts));
            }
        }
    }

    // The unit vector across the stroke at a sample, from the direction between its neighbours.
    private Vector2 SideOf(int index)
    {
        var along = _samples[Math.Min(index + 1, _samples.Count - 1)] - _samples[Math.Max(index - 1, 0)];
        var direction = along.Normalized();
        return new Vector2(-direction.Y, direction.X);
    }

    private void AddVertex(Vector2 point) => _mesh.SurfaceAddVertex(
        new Vector3(point.X, _ground.HeightAt(new WorldPoint(point.X, point.Y)) + LiftOverGroundM, point.Y));

    private static Vector2 MetresOf(Mm2 point) =>
        new((float)(point.X / MillimetresPerMetre), (float)(point.Z / MillimetresPerMetre));
}
