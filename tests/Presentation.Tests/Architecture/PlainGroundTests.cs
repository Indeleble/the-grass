using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TheGrass.Presentation.Tests.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Architecture;

/// <summary>
/// TEMPORARY (story render-del-terreno-y-camara 046, C1): while the ground has one white texture, its shader does not blend
/// the materials of Terrain3D. With any other texture that shortcut would hide it without a word, so these tests fail the
/// day one arrives. Then delete the line '#define PLAIN_GROUND' of the shader, its '#else' branch and this file, and
/// measure the GPU again: the 0.25 to 0.42 ms the shortcut saves come back.
/// </summary>
public partial class PlainGroundTests
{
    private const string Shader = "src/Game/Terrain/terrain_surface.gdshader";
    private const string PlainAlbedo = "texture.Set(\"albedo_texture\", ImageTexture.CreateFromImage(plain));";
    private const string PlainFill = "plain.Fill(Colors.White);";
    private const string OneTexture = "Set(\"texture_list\", new Godot.Collections.Array<Resource> { texture });";
    private const string Remedy =
        "the ground is no longer one white texture: remove '#define PLAIN_GROUND' from terrain_surface.gdshader (story render 046)";

    private static readonly string[] SourcePatterns = ["*.cs", "*.tscn", "*.tres"];
    private static readonly string[] PlainLines = [PlainFill, PlainAlbedo, OneTexture];

    // Whatever gives Terrain3D a texture, in code or in a resource.
    [GeneratedRegex(@"\b(albedo_texture|normal_texture|texture_list|set_texture|set_texture_list|Terrain3DAssets|albedo_color)\b")]
    private static partial Regex TextureNames();

    [GeneratedRegex(@"^\s*#define PLAIN_GROUND\b", RegexOptions.Multiline)]
    private static partial Regex Shortcut();

    // CA-H046-2
    [Fact]
    public void TheShaderOfTheGround_SkipsTheMaterialsWhileTheTextureIsPlain()
    {
        var shader = File.ReadAllText(Path.Combine(LocaleData.RepositoryRoot(), Shader));

        Assert.Matches(Shortcut(), shader);
    }

    // CA-H046-3
    [Fact]
    public void WhileTheShaderSkipsTheMaterials_TheGroundHasOneWhiteTexture()
    {
        var shader = File.ReadAllText(Path.Combine(LocaleData.RepositoryRoot(), Shader));
        if (!Shortcut().IsMatch(shader))
        {
            return;
        }

        var sources = SourcePatterns
            .SelectMany(pattern => SourceTree.Files(pattern, "Game"))
            .Where(file => !file.Shown.StartsWith("src/Game/addons/", StringComparison.Ordinal))
            .Select(file => (file.Shown, Text: File.ReadAllText(file.Path)))
            .ToList();
        var faults = NotPlain(sources);

        Assert.True(faults.Count == 0, Remedy + Environment.NewLine + string.Join(Environment.NewLine, faults));
    }

    // CA-H046-3
    [Fact]
    public void ASampleWithOnlyTheWhiteTexture_IsPlain() => Assert.Empty(NotPlain([("View.cs", Plain)]));

    // CA-H046-3
    [Theory]
    [InlineData("{ texture });", "{ texture, sand });")]
    [InlineData("Colors.White", "Colors.Gray")]
    [InlineData("ImageTexture.CreateFromImage(plain)", "GD.Load<Texture2D>(path)")]
    [InlineData(PlainFill, PlainFill + "\nsand.Set(\"albedo_texture\", ImageTexture.CreateFromImage(earth));")]
    [InlineData(PlainFill, PlainFill + "\ntexture.Set(\"normal_texture\", bumps);")]
    [InlineData(PlainFill, PlainFill + "\nassets.Call(\"set_texture\", 1, sand);")]
    public void ASampleWithAnyOtherTexture_IsNotPlain(string plain, string other) =>
        Assert.NotEmpty(NotPlain([("View.cs", Plain.Replace(plain, other, StringComparison.Ordinal))]));

    // CA-H046-3
    [Fact]
    public void ATextureListInAResource_IsNotPlain() =>
        Assert.NotEmpty(NotPlain([("View.cs", Plain), ("ground.tres", "[gd_resource type=\"Terrain3DAssets\"]")]));

    private const string Plain = PlainFill + "\n" + PlainAlbedo + "\nassets." + OneTexture;

    private static List<string> NotPlain(IReadOnlyCollection<(string Shown, string Text)> sources)
    {
        var lines = sources
            .SelectMany(source => source.Text.Split('\n').Select((line, index) => (Where: $"{source.Shown}:{index + 1}", Line: line.Trim())))
            .ToList();
        var others = lines
            .Where(entry => TextureNames().IsMatch(entry.Line) && !IsPlain(entry.Line))
            .Select(entry => $"{entry.Where}: {entry.Line}");
        var missing = PlainLines
            .Select(line => (Line: line, Times: lines.Count(entry => entry.Line.EndsWith(line, StringComparison.Ordinal))))
            .Where(expected => expected.Times != 1)
            .Select(expected => $"expected once and found {expected.Times} times: {expected.Line}");

        return [.. others, .. missing];
    }

    private static bool IsPlain(string line) =>
        line == PlainAlbedo || line.EndsWith(OneTexture, StringComparison.Ordinal);
}
