namespace TheGrass.Simulation.Geometry;

/// <summary>A line or an arc of a stroke, walked towards the joint where it meets the next one.</summary>
/// <param name="SagittaMm">Of that way of walking it: the other way round it is the opposite.</param>
internal readonly record struct JointWay(Mm2 From, Mm2 Joint, int SagittaMm)
{
    /// <summary>A line or arc of a stroke walked towards its end or, the other way round, towards its start.</summary>
    public static JointWay Of(Stroke stroke, int primitive, bool toItsEnd)
    {
        var (start, end) = (stroke.Points[primitive].Position, stroke.Points[primitive + 1].Position);
        var sagitta = stroke.Primitives[primitive].SagittaMm;

        return toItsEnd ? new(start, end, sagitta) : new(end, start, -sagitta);
    }

    /// <summary>
    /// How it arrives at the joint, in fractions of a millimetre: a line whole; an arc along its tangent and a quarter of
    /// its chord long, for a turn times that is the sagitta it amounts to (<see cref="Biarc.ArrivesAlong"/>).
    /// </summary>
    public Leg Arriving()
    {
        var chord = SubMmVector.Between(From, Joint);
        if (SagittaMm == 0)
        {
            return new(chord.X, chord.Z);
        }

        var tangent = Tangent.AtEndOf(From, Joint, SagittaMm);
        var reach = chord.Length() / 4;

        return new(Along(new(1, 0)), Along(new(0, 1)));

        long Along(SubMmVector axis) => (long)Exact.Rounded(tangent.Ahead(axis) * reach, tangent.Length());
    }
}
