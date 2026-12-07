using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Tests.Architecture;

internal static class ModApiReaderRules
{
    public static IReadOnlyList<Type> Readers(IEnumerable<Type> types) => throw new NotImplementedException();

    public static IReadOnlyList<string> ReaderViolations(Type reader) => throw new NotImplementedException();

    public static IReadOnlyList<string> LifecycleViolations(Type type) => throw new NotImplementedException();
}
