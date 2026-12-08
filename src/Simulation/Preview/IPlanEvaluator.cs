namespace TheGrass.Simulation.Preview;

/// <summary>
/// The rules of one plan type, implemented once by its owner and called both by the command handler, on the
/// readers of the state, and by the preview, on those of a capture (ADR-0016 D8). An evaluator keeps no state,
/// mutates nothing and receives only reading interfaces.
/// </summary>
public interface IPlanEvaluator<TPlan>
{
    /// <summary>Fills <paramref name="result"/>, which arrives empty.</summary>
    void Evaluate(in TPlan plan, IWorldReaders world, PlanEvaluation result);
}
