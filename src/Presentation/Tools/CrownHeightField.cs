namespace TheGrass.Presentation.Tools;

/// <summary>The two crowns of a free wall (terraforming, rule 9a).</summary>
public enum CrownMode
{
    FollowsTerrain,
    Flat,
}

/// <summary>
/// The height and crown level field of a free wall (tools, rule 23). The player fixes one of the two and the other
/// follows from the highest base of the line. Everything is in the units of the terrain's elevation.
/// </summary>
public sealed class CrownHeightField
{
    private int? _writtenHeight;

    // Set while the level is what the player fixed last; a change of line then moves the height instead.
    private int? _fixedCrown;

    public CrownMode Mode { get; private set; } = CrownMode.FollowsTerrain;

    /// <summary>The highest base under the drawn line, or null while there is no line.</summary>
    public int? HighestBaseUnits { get; set; }

    /// <summary>With the level fixed it may be zero or less.</summary>
    public int? HeightUnits => _fixedCrown is { } crown ? crown - HighestBaseUnits : _writtenHeight;

    /// <summary>Null when the crown follows the terrain.</summary>
    public int? CrownUnits => Mode == CrownMode.Flat ? _fixedCrown ?? HighestBaseUnits + _writtenHeight : null;

    public void SetMode(CrownMode mode)
    {
        if (mode == CrownMode.FollowsTerrain && _fixedCrown is not null)
        {
            // Following the terrain only takes a height, and a wall needs one above zero.
            _writtenHeight = HeightUnits is > 0 and var shown ? shown : _writtenHeight;
            _fixedCrown = null;
        }

        Mode = mode;
    }

    public void WriteHeight(int units)
    {
        _writtenHeight = units;
        _fixedCrown = null;
    }

    /// <returns>False while the crown follows the terrain, which has no single level.</returns>
    public bool TryWriteCrown(int units)
    {
        if (Mode != CrownMode.Flat)
        {
            return false;
        }

        _fixedCrown = units;
        return true;
    }

    /// <summary>The eyedropper of the target level: it sets the level and makes the top flat.</summary>
    public void TakeSample(PointElevationSample sample)
    {
        Mode = CrownMode.Flat;
        _fixedCrown = sample.Units;
    }
}
