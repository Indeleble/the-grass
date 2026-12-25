using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>CA-H050d-1: two reasons that can answer the same question never share a code.</summary>
public class TerrainRejectionCodesTests
{
    // Each of these answers only its own commands, so it numbers from 1. Any other family, also a new one, is read
    // together with the reasons of a work order.
    private static readonly Type[] AnsweringAlone =
        [typeof(CancelWorkOrderRejections), typeof(SegmentRejections), typeof(StockpileRejections)];

    private static IEnumerable<(string Name, ReasonCode Code)> ReasonsOf(Type family) =>
        family.GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(property => property.PropertyType == typeof(ReasonCode))
            .Select(property => ($"{family.Name}.{property.Name}", (ReasonCode)property.GetValue(null)!));

    private static IEnumerable<Type> Families() =>
        typeof(WorkOrderRejections).Assembly.GetTypes().Where(type =>
            type.Namespace == typeof(WorkOrderRejections).Namespace
            && type.Name.EndsWith("Rejections", StringComparison.Ordinal));

    private static string[] SharedCodes(IEnumerable<Type> families) =>
        families.SelectMany(ReasonsOf)
            .GroupBy(reason => reason.Code.Id)
            .Where(group => group.Count() > 1)
            .Select(group => $"{group.Key}: {string.Join(", ", group.Select(reason => reason.Name).Order())}")
            .ToArray();

    [Fact]
    public void ReasonsReadTogether_HaveDifferentCodes() =>
        Assert.Empty(SharedCodes(Families().Except(AnsweringAlone)));

    [Fact]
    public void AFamilyThatAnswersAlone_DoesNotRepeatACode() =>
        Assert.All(AnsweringAlone, family => Assert.Empty(SharedCodes([family])));

    [Fact]
    public void AReasonOfExtraction_HasNoIdOfAWorkOrder() =>
        Assert.All(
            ReasonsOf(typeof(ExtractionRejections)),
            reason => Assert.Null(WorkOrderRejections.IdOf(reason.Code)));
}
