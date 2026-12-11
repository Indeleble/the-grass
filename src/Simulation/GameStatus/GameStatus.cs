namespace TheGrass.Simulation.Session;

/// <summary>
/// Where the game is (partida/inicio-y-fin, «Estados y transiciones»). The values are saved, so they do not change.
/// The folder is <c>GameStatus</c> but not the namespace, which would hide this type from the rest of the assembly.
/// </summary>
public enum GameStatus
{
    NoGame = 0,
    Creating = 1,
    InProgress = 2,
    Finished = 3,
}
