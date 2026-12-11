using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>The rules ADR-0003 (D1, D6) sets for command types and for who may write another owner's state.</summary>
internal static class CommandRulesScanner
{
    public static IEnumerable<Type> CommandTypes(IEnumerable<Type> types) => throw new NotImplementedException();

    /// <returns>One <c>Type.Member: reason</c> per broken rule.</returns>
    public static IEnumerable<string> CommandViolations(Type command) => throw new NotImplementedException();

    /// <returns>One <c>Type(parameter)</c> per write interface given to a type that is not a handler.</returns>
    public static IEnumerable<string> WriteAccessViolations(Type type) => throw new NotImplementedException();

    /// <summary>A closed registry with every one of <paramref name="commands"/>, as each declares itself.</summary>
    public static CommandTypeRegistry RegistryOf(IEnumerable<Type> commands) => throw new NotImplementedException();

    public static IEnumerable<string> TerrainStageIds(CommandTypeRegistry registry) =>
        throw new NotImplementedException();
}
