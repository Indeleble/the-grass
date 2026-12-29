using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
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

    private static readonly string[] SourcePatterns = ["*.cs", "*.gd", "*.tscn", "*.tres"];
    private static readonly string[] PlainLines = [PlainFill, PlainAlbedo, OneTexture];

    // Whatever gives Terrain3D a texture, in code, in a script or in a resource: the properties and setters of Terrain3D
    // 1.x that carry one, and the replacement of its whole asset set. Reading it with Get("assets") is harmless.
    [GeneratedRegex(
        @"\b((set_)?(albedo_texture|normal_texture|albedo_color|texture_list)|set_texture_asset|set_assets|Terrain3DAssets)\b" +
        @"|\b(set|Set|set_deferred|SetDeferred)\(\s*&?""assets""" +
        @"|(^|\.)assets\s*=(?!=)")]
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
    [InlineData(PlainFill, PlainFill + "\nassets.Call(\"set_texture_asset\", 1, sand);")]
    [InlineData(PlainFill, PlainFill + "\nassets.Call(\"set_texture_list\", others);")]
    [InlineData(PlainFill, PlainFill + "\ntexture.Call(\"set_albedo_texture\", earth);")]
    [InlineData(PlainFill, PlainFill + "\ntexture.Call(\"set_normal_texture\", bumps);")]
    [InlineData(PlainFill, PlainFill + "\ntexture.Call(\"set_albedo_color\", Colors.Gray);")]
    [InlineData(PlainFill, PlainFill + "\nterrain.Call(\"set_assets\", others);")]
    [InlineData(PlainFill, PlainFill + "\nterrain.Set(\"assets\", others);")]
    [InlineData(PlainFill, PlainFill + "\nterrain.SetDeferred(\"assets\", others);")]
    public void ASampleWithAnyOtherTexture_IsNotPlain(string plain, string other) =>
        Assert.NotEmpty(NotPlain([("View.cs", Plain.Replace(plain, other, StringComparison.Ordinal))]));

    // CA-H046-3
    [Fact]
    public void ATextureListInAResource_IsNotPlain() =>
        Assert.NotEmpty(NotPlain([("View.cs", Plain), ("ground.tres", "[gd_resource type=\"Terrain3DAssets\"]")]));

    // CA-H046-3
    [Theory]
    [InlineData("terrain.assets = load(\"res://ground.res\")")]
    [InlineData("assets = preload(\"res://ground.res\")")]
    [InlineData("terrain.set(\"assets\", others)")]
    [InlineData("assets.set_texture_asset(1, sand)")]
    public void AScriptThatGivesTheGroundAnotherTexture_IsNotPlain(string line) =>
        Assert.NotEmpty(NotPlain([("View.cs", Plain), ("loader.gd", line)]));

    // CA-H046-3
    [Theory]
    [InlineData("View.cs")]
    [InlineData("valley.tscn")]
    [InlineData("ground.tres")]
    [InlineData("loader.gd")]
    public void EveryKindOfFileThatCanGiveATexture_IsRead(string file) =>
        Assert.Contains(SourcePatterns, pattern => FileSystemName.MatchesSimpleExpression(pattern, file));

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
