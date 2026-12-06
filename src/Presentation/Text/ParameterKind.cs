namespace TheGrass.Presentation.Text;

/// <summary>
/// What a message parameter stands for. The composer delivers <c>X_gender</c> only for content and
/// <c>X_sex</c> only for a single settler; a group of settlers delivers neither (ADR-0027 D5).
/// </summary>
public enum ParameterKind
{
    Plain,
    Content,
    Settler,
    SettlerGroup,
}
