using System;
using System.Collections.Generic;
using TheGrass.Content;
using TheGrass.Game.Text;
using TheGrass.Game.Tools;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace TheGrass.Game.Valley;

/// <summary>
/// Mounts the ditch tool of the valley (story obras-hidraulicas 016a): its plan and feed, then its node once the camera
/// knows the ground. Composition only, as <see cref="ValleyTools"/>, which owns it.
/// </summary>
internal sealed class ValleyDitchTool(
    HostedGame game, CameraNode camera, GameTexts texts, ToolSelectorBar toolBar, PreviewWorker worker)
{
    // The spacing of the terrain strokes: the ditches have no value of their own in data/ and are drawn at the same
    // scale. A point closer than that to the one before is not placed.
    private readonly ToolPlan _plan = new(BaseGameContent.DrawingTool(game.Content).MinTerrainPointSpacingMm);

    // Set by the feed, which is chained before the node is mounted.
    private DitchOptions? _options;
    private DitchToolFeed? _feed;

    public ToolPlan Plan => _plan;

    /// <summary>The link of the ditches in the chain of publications, over the view given.</summary>
    public DitchToolFeed FeedUnder(ISimulationView view, CaptureBuilder capture)
    {
        // The limits of a ditch are those of its type, and the steps of its options those of the drawing tools data.
        var ditch = BaseGameContent.ToolDitch(game.Content);
        var drawing = BaseGameContent.DrawingTool(game.Content);
        var options = _options = new DitchOptions(
            _plan,
            DitchPlanController.LimitsOf(ditch.Types.Get(ditch.TypeId)),
            new DitchSteps(
                drawing.DitchWidthStepM, drawing.DitchDepthStepM, drawing.DitchIntakeStepM,
                drawing.DitchSlopeStepMPerM, drawing.MaxDitchSlopeMPerM));
        var shape = game.RoadWorld.Shape;
        var world = new DitchToolWorld(ditch.EvaluatorWith(game.Session.RoadPlanning.Rules), shape)
        {
            NewExecutor = () => new ThreadPreviewExecutor(worker),
        };
        var controller = new DitchPlanController(
            new DitchTool(_plan, options, ditch.TypeId), capture,
            new OrderTracker(game.Session.PlayerInbox), world);
        return _feed = new DitchToolFeed(view, controller);
    }

    /// <summary>Adds the node of the tool next to that of the terrain.</summary>
    public void Mount(
        TerrainHeightSampler ground, ToolSelector selector, DialogInputGuard dialogGuard, TerrainToolNode terrainNode,
        ActionResolver keys)
    {
        var node = new DitchToolNode { Name = "DitchTool" };
        terrainNode.AddSibling(node);
        var setup = SetupOf(ground, selector, keys);
        node.Attach(setup);
        node.DialogGuard = dialogGuard;
        toolBar.Panel.AddDitchOptions(_options!, setup.Sight);
    }

    // The input opens no arc: the evaluator opens it to the radius of the type, and so the ditch is told as adjusted
    // and what was drawn stays under it (rule 32 of the extension).
    private RoadCurves CurvesOf()
    {
        var curves = RoadCurves.Of(game.Session.RoadPlanning.Rules, game.TerrainLayout);
        return curves with { Limits = curves.Limits with { MinRadiusMm = 0 } };
    }

    private DitchToolSetup SetupOf(TerrainHeightSampler ground, ToolSelector selector, ActionResolver keys)
    {
        var layout = game.TerrainLayout;
        var settings = CameraDataConversion.SettingsOf(BaseGameContent.Camera(game.Content));
        var drawing = BaseGameContent.DrawingTool(game.Content);
        var quantities = new QuantityFormatter(
            texts.Catalogue, texts.Startup.Metadata, new HashSet<string>(StringComparer.Ordinal) { "m", "%" });
        return new DitchToolSetup(
            camera, new TerrainPicker(ground, layout, settings.MinGrazingAngleDeg), settings.ViewDistanceM, selector,
            _plan, _feed!, toolBar.Panel, ground, (float)layout.CellSideMetres, worker, drawing.PlanView,
            new DitchSight(_feed!, _options!, game.RoadWorld.Shape, texts.Catalogue, quantities), drawing.TrenchView, camera.FlyTo,
            CurvesOf(), keys);
    }
}
