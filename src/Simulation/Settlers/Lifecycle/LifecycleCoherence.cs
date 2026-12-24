using System.Collections.Generic;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// What the sheets and pregnancies of a saved section say about each other, which the steps take for granted:
/// conception, for one, reads each couple from the side of its lower id only.
/// </summary>
internal static class LifecycleCoherence
{
    /// <param name="sheets">The sheets in id order, from 1, with every id they name already in range.</param>
    /// <param name="pregnancies">The pregnancies under way, with their ids already in range.</param>
    public static void Require(IReadOnlyList<SavedSheet> sheets, IReadOnlyList<PregnancyRow> pregnancies)
    {
        foreach (var (sheet, _) in sheets)
        {
            RequirePartner(sheet, sheets);
        }

        foreach (var (mother, pregnancy) in pregnancies)
        {
            var carrying = SheetOf(sheets, mother);
            LifecycleStateCodec.Require(
                carrying.Sex == Sex.Female && carrying.State == LifecycleState.Alive,
                $"the mother {mother.Value} of a pregnancy is not a living woman");
            LifecycleStateCodec.Require(
                SheetOf(sheets, pregnancy.Father).Sex == Sex.Male,
                $"the father {pregnancy.Father.Value} of a pregnancy is not a man");
        }
    }

    // A dead sheet is frozen and may still name who has paired again since, so only the living must be named back.
    private static void RequirePartner(in SettlerRecord sheet, IReadOnlyList<SavedSheet> sheets)
    {
        if (sheet.Partner == default)
        {
            return;
        }

        LifecycleStateCodec.Require(sheet.Partner != sheet.Id, $"the settler {sheet.Id.Value} is its own partner");
        LifecycleStateCodec.Require(
            sheet.State != LifecycleState.Alive || SheetOf(sheets, sheet.Partner).Partner == sheet.Id,
            $"the partner of the settler {sheet.Id.Value} has another partner");
    }

    private static SettlerRecord SheetOf(IReadOnlyList<SavedSheet> sheets, SettlerId id) =>
        sheets[(int)id.Value - 1].Record;
}
