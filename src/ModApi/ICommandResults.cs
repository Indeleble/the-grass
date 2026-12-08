namespace TheGrass.ModApi;

/// <summary>
/// Names one command of one mod (ADR-0021 D7). It carries the id of the mod, so that it can be kept in the saved
/// state of the mod. A call that fails sends nothing and the mod has to drop its tickets: their sequence numbers
/// are given to the next commands sent.
/// </summary>
public readonly record struct ModCommandTicket(string ModId, long Sequence);

/// <summary>
/// What applying a command of the mod gave (ADR-0003 D5). <paramref name="ReasonId"/> is the stable text id of
/// the rejection, empty when the command applied; a rejection carries a result value of 0.
/// </summary>
public readonly record struct ModCommandResult(bool Applied, string ReasonId, long ResultValue);

/// <summary>The results of the commands of this mod. Like every service, only valid inside a call of the host.</summary>
public interface ICommandResults
{
    /// <summary>
    /// True only during the step in which the command was applied. False for a command of another mod and for
    /// one that was never sent.
    /// </summary>
    bool TryGet(ModCommandTicket ticket, out ModCommandResult result);
}
