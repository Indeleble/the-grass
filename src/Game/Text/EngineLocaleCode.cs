using System;

namespace TheGrass.Game.Text;

/// <summary>The engine writes 'pt_BR' where .NET and the catalogue write 'pt-BR' (ADR-0027, notes of 2026-12-06).</summary>
public static class EngineLocaleCode
{
    public static string ToEngine(string language) => throw new NotImplementedException();

    public static string FromEngine(string locale) => throw new NotImplementedException();
}
