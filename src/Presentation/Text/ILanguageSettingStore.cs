namespace TheGrass.Presentation.Text;

/// <summary>
/// Port to the player's language setting. It belongs to the installation, never to a saved game
/// (ADR-0027 D3); the game layer implements it on the settings file.
/// </summary>
public interface ILanguageSettingStore
{
    /// <returns>The saved code as written, or null when the player never chose a language.</returns>
    string? Read();

    void Write(string language);

    void Clear();
}
