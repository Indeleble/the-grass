using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>
/// Commands apply in phase 1 of a step and, only while a game is created, without one (ADR-0024 D2, criterion 5).
/// The clock and the random source are banned from the whole assembly by <see cref="ForbiddenClockAndRandomTests"/>.
/// </summary>
public class CreationApplyPointTests
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly Type[] Types = typeof(CommandQueue).Assembly.GetTypes();

    [Theory]
    [InlineData("CommandQueue.ApplyPending", "SimulationStep")]
    [InlineData("CommandQueue.ApplyWithoutAStep", "PendingCommandApplier")]
    [InlineData("PendingCommandApplier.Apply", "CreationContext")]
    [InlineData("CreationContext..ctor", "CreationOrchestrator`1")]
    public void ApplyingWithoutAStep_IsOnlyForTheCreation(string member, string callers)
    {
        Assert.Equal(callers, string.Join(' ', CallersOf(member)));
    }

    // ADR-0003 D10: a system or a mod is given its own sink, so that it cannot send as another.
    [Theory]
    [InlineData("CommandQueue.SinkForSystem", "CreationContext SessionProcesses SessionTerraforming SubscriberPhase")]
    [InlineData("CommandQueue.SinkForMod", "ModCommandBridge ModCommandScope ModHost SubscriberPhase")]
    public void ASinkByItsId_IsOnlyForWhoMountsTheGame(string member, string callers)
    {
        Assert.Equal(callers, string.Join(' ', CallersOf(member)));
    }

    private static string[] CallersOf(string member) => Types
        .SelectMany(type => type.GetMethods(Declared).Cast<MethodBase>().Concat(type.GetConstructors(Declared))
            .Where(method => Calls(method).Contains(member))
            .Select(_ => Outermost(type).Name))
        .Distinct()
        .Order(StringComparer.Ordinal)
        .ToArray();

    // A lambda or an iterator is compiled into a type nested in the one that wrote it.
    private static Type Outermost(Type type) => type.DeclaringType is { } outer ? Outermost(outer) : type;

    private static IEnumerable<string> Calls(MethodBase method)
    {
        var il = method.GetMethodBody()?.GetILAsByteArray() ?? [];
        var typeArguments = method.DeclaringType!.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
        var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;

        return IlReader.Read(il)
            .Where(instruction => instruction.Code.OperandType == System.Reflection.Emit.OperandType.InlineMethod)
            .Select(instruction => method.Module.ResolveMethod(instruction.Argument, typeArguments, methodArguments)!)
            .Select(called => $"{called.DeclaringType?.Name}.{called.Name}");
    }
}
