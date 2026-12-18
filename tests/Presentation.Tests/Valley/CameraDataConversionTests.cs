using System.Linq;
using TheGrass.Content;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Camera;
using Xunit;

namespace TheGrass.Presentation.Tests.Valley;

/// <summary>CA-H019b-9a: every parameter of the data reaches the settings.</summary>
public sealed class CameraDataConversionTests
{
    [Fact]
    public void SettingsOf_CopiesEveryParameterByName()
    {
        var data = ValleyFixtures.CameraData;

        var settings = CameraDataConversion.SettingsOf(data);

        var dataProperties = typeof(CameraParameters).GetProperties().Where(property => property.Name != "EqualityContract").ToArray();
        var settingsProperties = typeof(CameraSettings).GetProperties().Where(property => property.Name != "EqualityContract").ToArray();
        Assert.Equal(
            dataProperties.Select(property => property.Name).Order(),
            settingsProperties.Select(property => property.Name).Order());
        foreach (var property in dataProperties)
        {
            var converted = typeof(CameraSettings).GetProperty(property.Name)!.GetValue(settings);
            Assert.True(
                Equals(property.GetValue(data), converted),
                $"{property.Name}: data {property.GetValue(data)}, settings {converted}");
        }
    }
}
