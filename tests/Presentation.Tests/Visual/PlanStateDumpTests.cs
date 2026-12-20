using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Visual;

/// <summary>CA-H064-3: the state of the plan after a scenario, as JSON, compared with the expected numbers without images.</summary>
public class PlanStateDumpTests
{
    private const string JunctionAngle = "tools.reason.junction_angle";
    private const string NotBuildable = "tools.class.not_buildable";
    private const string Buildable = "tools.class.buildable";

    private static readonly PlanStateSnapshot TwoParts = new(
        [PlanMarkClass.Buildable, PlanMarkClass.Buildable, PlanMarkClass.NotBuildable],
        [
            new PlanPartState(PlanMarkClass.Buildable, [Buildable]),
            new PlanPartState(PlanMarkClass.NotBuildable, [NotBuildable, JunctionAngle]),
        ],
        null);

    [Fact]
    public void TheSnapshot_HasOnePartPerMarkWithItsClassAndTexts()
    {
        var marks = new[]
        {
            new PlanMark(PlanMarkClass.Unknown, [new TextKey("tools.status.calculating")], [Vector2.Zero, Vector2.One]),
            new PlanMark(PlanMarkClass.NotBuildable, [new TextKey(NotBuildable), new TextKey(JunctionAngle)], [Vector2.Zero, Vector2.One]),
        };

        var state = PlanStateDump.Of(marks, PlanPieceSet.Empty, null);

        Assert.Equal(
            [
                new PlanPartState(PlanMarkClass.Unknown, ["tools.status.calculating"]),
                new PlanPartState(PlanMarkClass.NotBuildable, [NotBuildable, JunctionAngle]),
            ],
            state.Parts,
            (a, b) => a.Class == b.Class && a.Texts.SequenceEqual(b.Texts));
    }

    [Fact]
    public void TheSnapshot_CountsThePiecesWithTheirClassesAndKeepsTheCutFailure()
    {
        var pieces = PlanPieceSet.Empty with
        {
            Pieces = [new PlanPiece(PlanMarkClass.Adjusted, []), new PlanPiece(PlanMarkClass.Unknown, [])],
        };

        var state = PlanStateDump.Of([], pieces, "ring too small");

        Assert.Equal([PlanMarkClass.Adjusted, PlanMarkClass.Unknown], state.PieceClasses);
        Assert.Equal(2, state.Pieces);
        Assert.True(state.CutFailed);
        Assert.Equal("ring too small", state.CutFailure);
    }

    [Fact]
    public void TheJson_NamesThePiecesThePartsAndTheCut()
    {
        using var json = JsonDocument.Parse(PlanStateDump.ToJson(TwoParts));
        var root = json.RootElement;

        Assert.Equal(3, root.GetProperty("pieces").GetInt32());
        Assert.Equal(["Buildable", "Buildable", "NotBuildable"], root.GetProperty("piece_classes").EnumerateArray().Select(c => c.GetString()));
        var second = root.GetProperty("parts")[1];
        Assert.Equal("NotBuildable", second.GetProperty("class").GetString());
        Assert.Equal([NotBuildable, JunctionAngle], second.GetProperty("texts").EnumerateArray().Select(t => t.GetString()));
        Assert.False(root.GetProperty("cut_failed").GetBoolean());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("cut_failure").ValueKind);
    }

    [Fact]
    public void TheJson_IsTheSameForTheSameState()
    {
        Assert.Equal(PlanStateDump.ToJson(TwoParts), PlanStateDump.ToJson(TwoParts with { }));
    }

    [Fact]
    public void AnExpectationThatMatches_GivesNoMismatch()
    {
        const string Expected = """
            { "pieces": 3, "parts": ["Buildable", "NotBuildable"], "reasons": ["tools.reason.junction_angle"], "cut_failed": false }
            """;

        Assert.Empty(PlanStateDump.Mismatches(TwoParts, Expected));
    }

    [Fact]
    public void OnlyWhatTheExpectationNames_IsCompared()
    {
        Assert.Empty(PlanStateDump.Mismatches(TwoParts, """{ "cut_failed": false }"""));
    }

    [Fact]
    public void AWrongCountOfPieces_IsToldWithBothValues()
    {
        var mismatch = Assert.Single(PlanStateDump.Mismatches(TwoParts, """{ "pieces": 2 }"""));

        Assert.Equal("pieces: expected 2, got 3", mismatch);
    }

    [Fact]
    public void WrongClassesOfTheParts_AreToldInOrder()
    {
        var mismatch = Assert.Single(PlanStateDump.Mismatches(TwoParts, """{ "parts": ["Buildable", "Adjusted"] }"""));

        Assert.Equal("parts: expected [Buildable, Adjusted], got [Buildable, NotBuildable]", mismatch);
    }

    [Fact]
    public void TheReasons_AreComparedAsASetOfTheReasonKeys()
    {
        var mismatch = Assert.Single(PlanStateDump.Mismatches(TwoParts, """{ "reasons": ["tools.reason.overlap"] }"""));

        Assert.Equal("reasons: expected [tools.reason.overlap], got [tools.reason.junction_angle]", mismatch);
    }

    [Fact]
    public void AnUnexpectedCutFailure_IsTold()
    {
        var failed = TwoParts with { CutFailure = "ring too small" };

        var mismatch = Assert.Single(PlanStateDump.Mismatches(failed, """{ "cut_failed": false }"""));

        Assert.Equal("cut_failed: expected false, got true (ring too small)", mismatch);
    }

    [Fact]
    public void AnExpectationThatIsNotJson_IsAFormatError()
    {
        Assert.Throws<FormatException>(() => PlanStateDump.Mismatches(TwoParts, "{ \"pieces\": "));
    }

    [Fact]
    public void AnUnknownKeyOfTheExpectation_IsAMismatchNotIgnored()
    {
        var mismatch = Assert.Single(PlanStateDump.Mismatches(TwoParts, """{ "piezas": 3 }"""));

        Assert.Equal("unknown expectation 'piezas'", mismatch);
    }
}
