using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Where needs read the age of a settler: the life cycle owns it, needs never store it.</summary>
public interface ISettlerAgeSource
{
    Ratio AgeYearsOf(SettlerId settler);
}
