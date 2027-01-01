using System.Collections.Immutable;

namespace TheGrass.Presentation.Tools;

/// <summary>The region a tool asked the replica for and the one the last publication taken was built for: the chunks
/// of one that are not in the other are still on their way. Both are sorted.</summary>
internal sealed class PlanRegion
{
    private ImmutableArray<int> _asked = [];
    private ImmutableArray<int> _served = [];

    /// <summary>Whether the latest publication was built with all the chunks asked.</summary>
    public bool HasArrived => Covers(_asked);

    /// <summary>Keeps the region the plan needs now.</summary>
    /// <returns>That same region.</returns>
    public ImmutableArray<int> Ask(ImmutableArray<int> region) => _asked = region;

    /// <summary>The view took a publication built for those chunks.</summary>
    public void Serve(ImmutableArray<int> builtFor) => _served = builtFor.IsDefault ? [] : builtFor;

    /// <summary>Whether the latest publication was built with all those chunks.</summary>
    public bool Covers(ImmutableArray<int> region)
    {
        // Both are sorted, so a single pass is enough.
        var served = 0;
        foreach (var chunk in region)
        {
            while (served < _served.Length && _served[served] < chunk)
            {
                served++;
            }

            if (served == _served.Length || _served[served] != chunk)
            {
                return false;
            }
        }

        return true;
    }
}
