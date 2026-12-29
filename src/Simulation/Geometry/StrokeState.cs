using System;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Geometry;

/// <summary>A stroke as it is hashed and saved by whoever owns one.</summary>
internal static class StrokeState
{
    public static void Write(ICanonicalWriter writer, Stroke stroke)
    {
        writer.WriteCount(stroke.Points.Length);
        foreach (var point in stroke.Points)
        {
            writer.Write(point.Position.X);
            writer.Write(point.Position.Z);
            writer.Write((byte)point.Anchor.Kind);
            writer.Write(point.Anchor.EntityId);
            writer.Write(point.HeightTenthMm.HasValue);
            writer.Write(point.HeightTenthMm.GetValueOrDefault());
        }

        foreach (var primitive in stroke.Primitives)
        {
            writer.Write(primitive.SagittaMm);
        }
    }

    /// <exception cref="ArgumentException">What was read is not a stroke.</exception>
    public static Stroke Read(ICanonicalReader reader)
    {
        var points = new StrokePoint[reader.ReadCount()];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = ReadPoint(reader);
        }

        var primitives = new Primitive[Math.Max(0, points.Length - 1)];
        for (var i = 0; i < primitives.Length; i++)
        {
            primitives[i] = new(reader.ReadInt32());
        }

        return new Stroke(points, primitives);
    }

    private static StrokePoint ReadPoint(ICanonicalReader reader)
    {
        var position = new Mm2(reader.ReadInt32(), reader.ReadInt32());
        var kind = (AnchorKind)reader.ReadByte();
        var entityId = reader.ReadInt64();
        var hasHeight = reader.ReadBoolean();
        var height = reader.ReadInt32();
        if (!hasHeight && height != 0)
        {
            throw new ArgumentException("a point without a height has one");
        }

        return new(position, new Anchor(kind, entityId), hasHeight ? height : null);
    }
}
