namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// Which relatives may not pair: ancestors, descendants and siblings (ciclo-de-vida, rule 13). It is read from
/// the parents of the sheets; nothing about kinship is stored.
/// </summary>
public static class KinshipCheck
{
    public static bool ForbidsPairing(SettlerTable settlers, in SettlerRecord first, in SettlerRecord second) =>
        AreSiblings(first, second)
        || (first.BirthCounter < second.BirthCounter
            ? IsAncestor(settlers, first, second)
            : IsAncestor(settlers, second, first));

    // Sharing one parent is enough; the absent parents of two founders are not a shared one.
    private static bool AreSiblings(in SettlerRecord first, in SettlerRecord second) =>
        (first.Mother != default && first.Mother == second.Mother)
        || (first.Father != default && first.Father == second.Father);

    private static bool IsAncestor(SettlerTable settlers, in SettlerRecord ancestor, in SettlerRecord descendant) =>
        descendant.Mother == ancestor.Id
        || descendant.Father == ancestor.Id
        || IsAncestorThrough(settlers, ancestor, descendant.Mother)
        || IsAncestorThrough(settlers, ancestor, descendant.Father);

    // A parent is always born before their child, so a line that reaches a sheet no younger than the sought
    // ancestor cannot lead to them. This bounds the walk by the age gap, however many generations there are.
    private static bool IsAncestorThrough(SettlerTable settlers, in SettlerRecord ancestor, SettlerId parent) =>
        settlers.TryGet(parent, out var record)
        && record.BirthCounter > ancestor.BirthCounter
        && IsAncestor(settlers, ancestor, record);
}
