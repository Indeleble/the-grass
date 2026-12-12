using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Session;

/// <summary>Says whether a request can create a game, without changing anything (inicio-y-fin, cases 1 and 2).</summary>
/// <param name="offeredMapSizeM">The only map size offered, which the generation parameters of data/ set.</param>
public sealed class CreationValidator(int offeredMapSizeM)
{
    /// <summary>The seed is empty or only white space: no hidden seed replaces it.</summary>
    public static ReasonCode BlankSeed => new(1);

    public static ReasonCode MapSizeNotOffered => new(2);

    /// <returns><see cref="ReasonCode.None"/> if the request can create a game; otherwise why it cannot.</returns>
    public ReasonCode Validate(CreationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Seed))
        {
            return BlankSeed;
        }

        return request.MapSizeM == offeredMapSizeM ? ReasonCode.None : MapSizeNotOffered;
    }
}
