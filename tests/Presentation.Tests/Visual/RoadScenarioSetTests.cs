using System;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Visual;

/// <summary>CA-H064-2 and CA-H064-4: the scenarios and the tolerance of the visual check live in a data file.</summary>
public class RoadScenarioSetTests
{
    private const string Valid = """
        // The comments of JSONC are allowed.
        {
          "seed": "development",
          "image_tolerance": { "channel_threshold": 8, "max_differing_percent": 0.5 },
          "settle_frames": 30,
          "max_wait_frames": 600,
          "cameras": {
            "top": { "distance_m": 300, "yaw_deg": 0, "pitch_deg": 90 },
            "perspective": { "distance_m": 400, "yaw_deg": 30, "pitch_deg": 45 },
          },
          "scenarios": [
            {
              "id": "bend_90",
              "camera": "top",
              "pivot": [2048, 2048],
              "steps": [
                { "do": "click", "at": [2000, 2048] },
                { "do": "click", "at": [2048, 2048] },
                { "do": "double_click", "at": [2048, 2000] },
                { "do": "click_screen", "at": [640, 360] },
                { "do": "finish" },
                { "do": "undo" },
                { "do": "discard" },
                { "do": "wait", "frames": 12 },
              ],
            },
          ],
        }
        """;

    [Fact]
    public void AValidFile_GivesTheSeedTheToleranceAndTheSettleFrames()
    {
        var set = RoadScenarioSet.Read(Valid);

        Assert.Equal("development", set.Seed);
        Assert.Equal(new ImageTolerance(8, 0.5), set.Tolerance);
        Assert.Equal(30, set.SettleFrames);
        Assert.Equal(600, set.MaxWaitFrames);
    }

    [Fact]
    public void TryLoad_WhateverTheReadThrows_TellsTheProblemInsteadOfThrowing()
    {
        (RoadScenarioSet? Set, string? Problem) loaded = default;

        var thrown = Record.Exception(() => loaded = RoadScenarioSet.TryLoad(
            () => throw new UnauthorizedAccessException("access denied"), only: null));

        Assert.Null(thrown);
        Assert.Null(loaded.Set);
        Assert.Contains("access denied", loaded.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void TryLoad_AValidFile_GivesTheSetWithoutProblem()
    {
        var (set, problem) = RoadScenarioSet.TryLoad(() => Valid, only: "bend_90");

        Assert.Null(problem);
        Assert.Equal("bend_90", Assert.Single(set!.Scenarios).Id);
    }

    [Fact]
    public void TryLoad_AnUnknownScenario_IsAProblem()
    {
        var (set, problem) = RoadScenarioSet.TryLoad(() => Valid, only: "nope");

        Assert.Null(set);
        Assert.Contains("nope", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenario_TakesItsCameraFromTheNamedOne()
    {
        var scenario = Assert.Single(RoadScenarioSet.Read(Valid).Scenarios);

        Assert.Equal("bend_90", scenario.Id);
        Assert.Equal(new ScenarioCamera("top", 300, 0, 90), scenario.Camera);
        Assert.Equal((2048d, 2048d), (scenario.PivotX, scenario.PivotZ));
    }

    [Fact]
    public void TheSteps_AreReadInOrderWithTheirPointsAndFrames()
    {
        var steps = Assert.Single(RoadScenarioSet.Read(Valid).Scenarios).Steps;

        Assert.Equal(
            [
                new ScenarioStep(ScenarioStepKind.Click, 2000, 2048),
                new ScenarioStep(ScenarioStepKind.Click, 2048, 2048),
                new ScenarioStep(ScenarioStepKind.DoubleClick, 2048, 2000),
                new ScenarioStep(ScenarioStepKind.ClickScreen, 640, 360),
                new ScenarioStep(ScenarioStepKind.Finish),
                new ScenarioStep(ScenarioStepKind.Undo),
                new ScenarioStep(ScenarioStepKind.Discard),
                new ScenarioStep(ScenarioStepKind.Wait, Frames: 12),
            ],
            steps);
    }

    [Fact]
    public void TheTolerance_AcceptsUpToItsShareOfDifferingPixels()
    {
        var tolerance = new ImageTolerance(8, 0.5);

        Assert.True(tolerance.Accepts(0.5));
        Assert.False(tolerance.Accepts(0.51));
    }

    [Theory]
    [InlineData("\"camera\": \"top\"", "\"camera\": \"aerial\"", "unknown camera 'aerial'")]
    [InlineData("\"id\": \"bend_90\"", "\"id\": \"Bend 90\"", "'Bend 90' is not a valid id")]
    [InlineData("{ \"do\": \"finish\" }", "{ \"do\": \"jump\" }", "unknown step 'jump'")]
    [InlineData("{ \"do\": \"wait\", \"frames\": 12 }", "{ \"do\": \"wait\", \"frames\": 0 }", "frames must be positive")]
    [InlineData("{ \"do\": \"click\", \"at\": [2000, 2048] }", "{ \"do\": \"click\", \"at\": [2000] }", "'at' must be two numbers")]
    [InlineData("\"channel_threshold\": 8", "\"channel_threshold\": 256", "channel_threshold must be 0 to 255")]
    [InlineData("\"max_differing_percent\": 0.5", "\"max_differing_percent\": 101", "max_differing_percent must be 0 to 100")]
    [InlineData("\"pitch_deg\": 90", "\"pitch_deg\": 91", "pitch_deg must be above 0 and at most 90")]
    [InlineData("\"distance_m\": 300", "\"distance_m\": 0", "distance_m must be positive")]
    [InlineData("\"settle_frames\": 30", "\"settle_frames\": -1", "settle_frames must not be negative")]
    [InlineData("\"max_wait_frames\": 600", "\"max_wait_frames\": 0", "max_wait_frames must be positive")]
    [InlineData("\"seed\": \"development\"", "\"seed\": \" \"", "seed must not be empty")]
    public void ABrokenRule_IsToldWithWhereItIs(string original, string broken, string expected)
    {
        var error = Assert.Throws<FormatException>(() => RoadScenarioSet.Read(Valid.Replace(original, broken, StringComparison.Ordinal)));

        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoScenariosWithTheSameId_AreRejected()
    {
        var twice = Valid.Replace("\"scenarios\": [", "\"scenarios\": [ { \"id\": \"bend_90\", \"camera\": \"top\", \"pivot\": [0, 0], \"steps\": [ { \"do\": \"finish\" } ] },", StringComparison.Ordinal);

        var error = Assert.Throws<FormatException>(() => RoadScenarioSet.Read(twice));

        Assert.Contains("duplicate scenario id 'bend_90'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutSteps_IsRejected()
    {
        var empty = Valid.Replace("\"steps\": [", "\"steps\": [], \"unused\": [", StringComparison.Ordinal);

        var error = Assert.Throws<FormatException>(() => RoadScenarioSet.Read(empty));

        Assert.Contains("scenarios[0] 'bend_90': steps must not be empty", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryProblem_IsToldAtOnce()
    {
        var broken = Valid
            .Replace("\"camera\": \"top\"", "\"camera\": \"aerial\"", StringComparison.Ordinal)
            .Replace("\"settle_frames\": 30", "\"settle_frames\": -1", StringComparison.Ordinal);

        var error = Assert.Throws<FormatException>(() => RoadScenarioSet.Read(broken));

        Assert.Contains("unknown camera 'aerial'", error.Message, StringComparison.Ordinal);
        Assert.Contains("settle_frames must not be negative", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TextThatIsNotJson_IsAFormatError()
    {
        Assert.Throws<FormatException>(() => RoadScenarioSet.Read("{ \"seed\": "));
    }

    // Finding 5 of the independent review: tools/captura-caminos.ps1 asks for one scenario with --road-scenario=<id>.
    [Fact]
    public void TheArguments_GiveTheOneScenarioTheFolderAndTheApproval()
    {
        var options = RoadScenarioOptions.Parse(["--seed", "development", "--road-scenarios", "--road-scenario=bend_90", "--road-scenarios-out", "out", "--road-scenarios-approve"]);

        Assert.Equal(new RoadScenarioOptions(Requested: true, Only: "bend_90", Out: "out", Approve: true), options);
    }

    [Fact]
    public void WithoutTheirArguments_NothingIsAsked()
    {
        Assert.Equal(new RoadScenarioOptions(Requested: false, Only: null, Out: null, Approve: false), RoadScenarioOptions.Parse(["--seed", "development"]));
    }

    [Fact]
    public void OnlyOneScenario_KeepsThatOne()
    {
        var two = Valid.Replace("\"scenarios\": [", "\"scenarios\": [ { \"id\": \"other\", \"camera\": \"top\", \"pivot\": [0, 0], \"steps\": [ { \"do\": \"finish\" } ] },", StringComparison.Ordinal);

        var only = RoadScenarioSet.Read(two).Only("bend_90");

        Assert.Equal("bend_90", Assert.Single(only.Scenarios).Id);
    }

    [Fact]
    public void OnlyAnUnknownScenario_IsAFormatErrorThatNamesIt()
    {
        var error = Assert.Throws<FormatException>(() => RoadScenarioSet.Read(Valid).Only("bend_91"));

        Assert.Contains("unknown scenario 'bend_91'", error.Message, StringComparison.Ordinal);
    }

    // Request 8 of the user: the same drawing is captured again under the tilted camera of the game.
    [Fact]
    public void ASecondCamera_IsTakenFromTheNamedOne()
    {
        var withSecond = Valid.Replace("\"camera\": \"top\",", "\"camera\": \"top\", \"second_camera\": \"perspective\",", StringComparison.Ordinal);

        var scenario = Assert.Single(RoadScenarioSet.Read(withSecond).Scenarios);

        Assert.Equal(new ScenarioCamera("perspective", 400, 30, 45), scenario.SecondCamera);
    }

    [Fact]
    public void WithoutASecondCamera_ThereIsNone()
    {
        Assert.Null(Assert.Single(RoadScenarioSet.Read(Valid).Scenarios).SecondCamera);
    }

    [Fact]
    public void AnUnknownSecondCamera_IsRejected()
    {
        var withSecond = Valid.Replace("\"camera\": \"top\",", "\"camera\": \"top\", \"second_camera\": \"aerial\",", StringComparison.Ordinal);

        var error = Assert.Throws<FormatException>(() => RoadScenarioSet.Read(withSecond));

        Assert.Contains("unknown second_camera 'aerial'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingSection_IsNamed()
    {
        var error = Assert.Throws<FormatException>(() => RoadScenarioSet.Read("{}"));

        Assert.Contains("missing 'seed'", error.Message, StringComparison.Ordinal);
        Assert.Contains("missing 'scenarios'", error.Message, StringComparison.Ordinal);
    }
}
