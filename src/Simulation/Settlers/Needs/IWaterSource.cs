using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>What a settler draws from a cell, as asked to hydrology.</summary>
/// <param name="Units">In units of 0.1 l, scaled by k (ADR-0004).</param>
public readonly record struct WaterWithdrawal(long Cell, SettlerId Settler, long Units);

/// <summary>What hydrology served of a withdrawal, in units of 0.1 l; nothing when the cell was empty.</summary>
public readonly record struct WaterServed(SettlerId Settler, long Units);

/// <summary>
/// The water of hydrology, which only commands change. A withdrawal is never rejected: when a cell cannot
/// give everyone what was asked, each gets the same fraction, and the answer comes back some water steps
/// later (ADR-0020 D7).
/// </summary>
public interface IWaterSource
{
    void Withdraw(in WaterWithdrawal withdrawal);

    /// <param name="cell">The cell that receives it.</param>
    /// <param name="units">In units of 0.1 l.</param>
    void Deposit(long cell, long units);
}

/// <summary>Where each settler lives.</summary>
public interface IHomeCellSource
{
    long HomeCellOf(SettlerId settler);
}

/// <summary>The settlers that go to drink.</summary>
public interface IDrinkers
{
    PlacedSource? PlaceOf(SettlerId settler);

    /// <summary>Hydrology has answered what the settler drank, even if nothing.</summary>
    void WaterAnswered(SettlerId settler);
}
