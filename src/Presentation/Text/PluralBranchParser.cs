using Jeffijoe.MessageFormat.Formatting;
using Jeffijoe.MessageFormat.Parsing;

namespace TheGrass.Presentation.Text;

/// <summary>
/// Opens the keyed branches of a plural or select request. The library only exposes this step
/// (ParseArguments) to subclasses of BaseFormatter, so the validator reaches it through this class.
/// </summary>
internal sealed class PluralBranchParser : BaseFormatter
{
    public ParsedArguments Parse(FormatterRequest request) => ParseArguments(request);
}
