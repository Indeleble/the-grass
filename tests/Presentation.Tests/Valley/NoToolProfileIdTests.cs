using System;
using System.Linq;
using System.Reflection;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Valley;

/// <summary>CA-H039-3: the profile of «no tool» is written in one place, so the camera and the selector cannot disagree.</summary>
public sealed class NoToolProfileIdTests
{
    private const string Literal = "no_tool";

    // CameraController is compiled into the test assembly, so the scan must skip the tests' own types.
    private const string TestsNamespace = "TheGrass.Presentation.Tests";

    [Fact]
    public void TheNoToolProfileId_IsDeclaredOnlyOnce()
    {
        var declarations = new[] { typeof(CameraController).Assembly, typeof(ToolSelector).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.FullName?.StartsWith(TestsNamespace, StringComparison.Ordinal) != true)
            .SelectMany(type => type.GetFields(
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Where(field => field.IsLiteral && field.FieldType == typeof(string)
                && string.Equals((string?)field.GetRawConstantValue(), Literal, StringComparison.Ordinal))
            .Select(field => $"{field.DeclaringType!.Name}.{field.Name}")
            .ToList();

        Assert.Equal(["ToolSelector.NoToolProfileId"], declarations);
    }

    [Fact]
    public void TheSharedConstant_IsPublicSoTheCameraCanUseIt() =>
        Assert.Equal(ToolSelector.NoToolProfileId, Literal);
}
