namespace TheGrass.Presentation.Tools;

/// <summary>
/// The ghost of the plan (story 046, rule 11): the road the click on the resolved point would make, from the last
/// point of the stroke in progress to that point, with its joins to what is built and what it changes of it.
/// </summary>
/// <param name="Mark">The part from the last point to the resolved point, "calculating" until the query arrives.</param>
/// <param name="Pieces">The pieces of the plan with the ghost in it, as the click would make them.</param>
public sealed record PlanGhost(PlanMark Mark, PlanPieceSet Pieces);
