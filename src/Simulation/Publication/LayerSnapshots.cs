namespace TheGrass.Simulation.Publication;

/// <summary>The immutable picture of a daily layer, with the step it was built in (ADR-0010 D5).</summary>
public abstract class LayerSnapshot : SharedSnapshot
{
    protected LayerSnapshot(LayerId layer, long originStep)
    {
        Layer = layer;
        OriginStep = originStep;
    }

    public LayerId Layer { get; }

    public long OriginStep { get; }
}

/// <summary>The owner of a daily layer. Building a picture reads its state and changes none.</summary>
public interface IDailyLayerSource
{
    LayerId Layer { get; }

    LayerSnapshot Build(long originStep);
}
