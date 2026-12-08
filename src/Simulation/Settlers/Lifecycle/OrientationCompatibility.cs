namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// Who may pair with whom by sex and orientation (ciclo-de-vida, rule 12). Both lists of values are closed,
/// so this is behaviour and not data.
/// </summary>
public static class OrientationCompatibility
{
    /// <summary>True if each of the two admits the other.</summary>
    public static bool AreCompatible(
        Sex firstSex, Orientation firstOrientation, Sex secondSex, Orientation secondOrientation) =>
        Admits(firstOrientation, firstSex, secondSex) && Admits(secondOrientation, secondSex, firstSex);

    private static bool Admits(Orientation orientation, Sex own, Sex other) => orientation switch
    {
        Orientation.Heterosexual => own != other,
        Orientation.Homosexual => own == other,
        _ => true,
    };
}
