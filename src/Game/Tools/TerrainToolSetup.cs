using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>What the terrain tool node needs of the valley.</summary>
/// <param name="Camera">The camera whose rays the cursor is cast through.</param>
/// <param name="Picker">Finds the ground under a ray.</param>
/// <param name="ReachM">How far along the ray the ground is looked for.</param>
/// <param name="Selector">Says whether the terrain tool is the active one, and with which sub-tool.</param>
/// <param name="Plan">The plan of the terrain tool.</param>
/// <param name="Keys">What the keys of height and width change with each sub-tool.</param>
/// <param name="Sight">What is shown of the plan.</param>
/// <param name="Walls">What is shown of the elevation of a wall plan.</param>
/// <param name="Ground">The relief the plan is drawn on.</param>
/// <param name="SampleStepM">The longest edge of the triangles of the plan, so they follow the relief.</param>
/// <param name="Worker">Where the triangles of the plan are worked out: the worker of the valley.</param>
/// <param name="Resolver">Resolves the keys of height and width with the profile of the active sub-tool.</param>
/// <param name="Dialog">While it is open no key changes the trench or the level (camera and controls, rule 15).</param>
/// <param name="Feed">Carries the plan to its evaluation and its confirmation.</param>
/// <param name="Panel">The panel of the tools, shared with the roads.</param>
/// <param name="Look">How the plan looks, as data/ says.</param>
/// <param name="TextLook">How the warnings and the size next to the cursor look, as data/ says.</param>
public sealed record TerrainToolSetup(
    Camera3D Camera,
    TerrainPicker Picker,
    double ReachM,
    ToolSelector Selector,
    ToolPlan Plan,
    TerrainToolKeys Keys,
    TrenchSight Sight,
    WallSight Walls,
    TerrainHeightSampler Ground,
    float SampleStepM,
    PreviewWorker Worker,
    ActionResolver Resolver,
    IModalDialog Dialog,
    TerrainToolFeed Feed,
    ToolPanel Panel,
    PlanViewParameters Look,
    TrenchViewParameters TextLook);
