using System;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The channel edits of the input and what the twin keeps of them (obras hidráulicas 002; ADR-0020 D1): the twin
/// only stores the table until story 009 computes with it.
/// </summary>
public sealed class ChannelEditsTests
{
    private static readonly ChannelFace Ditch = new(50, 3_000, 200, 1_000, false);
    private static readonly GridShape Shape = new(8, 8, 4);

    [Fact]
    public void EditsOutOfOrder_Throw()
    {
        var error = Assert.Throws<ArgumentException>(() => new WaterStepInput
        {
            ChannelEdits = [new(new FaceIndex(9), Ditch), new(new FaceIndex(4), Ditch)],
        });

        Assert.Equal(nameof(WaterStepInput.ChannelEdits), error.ParamName);
    }

    [Fact]
    public void RepeatedFace_Throws()
    {
        var error = Assert.Throws<ArgumentException>(() => new WaterStepInput
        {
            ChannelEdits = [new(new FaceIndex(4), Ditch), ChannelEdit.Removal(new FaceIndex(4))],
        });

        Assert.Equal(nameof(WaterStepInput.ChannelEdits), error.ParamName);
    }

    [Fact]
    public void Twin_KeepsTheChannelsItReceives_AndForgetsTheRemovedOnes()
    {
        using var solver = NewSolver();
        var shut = Ditch with { OpeningPermille = 0 };

        Step(solver, 1, new(new FaceIndex(4), Ditch), new(new FaceIndex(9), shut));
        Step(solver, 2, ChannelEdit.Removal(new FaceIndex(4)));

        Assert.Equal(1, solver.ChannelCount);
        Assert.False(solver.TryGetChannel(new FaceIndex(4), out _));
        Assert.True(solver.TryGetChannel(new FaceIndex(9), out var kept));
        Assert.Equal(shut, kept);
    }

    // OH10, first half [PREGUNTA: aplicada la recomendada de ADR-0020 «Preguntas abiertas»]: the trench stays with
    // the gate shut, so its storage uses the nominal width and only the flow uses width × opening (F2).
    [Fact]
    public void Twin_KeepsTheNominalWidth_WhateverTheOpening()
    {
        using var solver = NewSolver();

        Step(solver, 1, new ChannelEdit(new FaceIndex(4), Ditch with { OpeningPermille = 0 }));

        Assert.True(solver.TryGetChannel(new FaceIndex(4), out var channel));
        Assert.Equal(Ditch.WidthCm, channel.WidthCm);
    }

    // The table comes with the state: the first input after a load sends every channel again.
    [Fact]
    public void Load_ForgetsTheChannels()
    {
        using var solver = NewSolver();
        Step(solver, 1, new ChannelEdit(new FaceIndex(4), Ditch));
        Assert.Equal(1, solver.ChannelCount);

        solver.Load(new WaterState(Shape));

        Assert.Equal(0, solver.ChannelCount);
    }

    [Fact]
    public void FaceBeyondTheMap_Throws()
    {
        using var solver = NewSolver();
        var input = new WaterStepInput { ChannelEdits = [new(new FaceIndex(Shape.FaceCount), Ditch)] };

        Assert.Throws<ArgumentOutOfRangeException>(() => solver.BeginStep(1, input, 1));
    }

    private static CpuWaterSolver NewSolver()
    {
        var bed = new Elevation[Shape.CellCount];
        Array.Fill(bed, new Elevation(100_000));
        var solver = new CpuWaterSolver(Shape, bed, WaterTestValley.Parameters, WaterTestValley.Runner);
        solver.Load(new WaterState(Shape));

        return solver;
    }

    private static void Step(CpuWaterSolver solver, long step, params ChannelEdit[] edits)
    {
        solver.BeginStep(step, new WaterStepInput { ChannelEdits = edits }, 1);
        solver.Advance(1);
    }
}
