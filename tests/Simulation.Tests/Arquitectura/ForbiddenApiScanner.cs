using System;
using System.Collections.Generic;
using System.Reflection;

namespace TheGrass.Simulation.Tests.Arquitectura;

internal enum ForbiddenUseKind
{
    TypeDeclaration,
    Field,
    ReturnType,
    Parameter,
    Local,
    Instruction,
}

internal sealed record ForbiddenUse(string TypeName, string MemberName, ForbiddenUseKind Kind, string Api);

internal static class ForbiddenApiScanner
{
    public static IReadOnlyList<string> ProductionFloatStorageExemptions => throw new NotImplementedException();

    public static IReadOnlyList<ForbiddenUse> Scan(Assembly assembly, IReadOnlyCollection<string> floatStorageExemptions)
    {
        throw new NotImplementedException();
    }
}
