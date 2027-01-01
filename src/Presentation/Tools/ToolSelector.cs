using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;

namespace TheGrass.Presentation.Tools;

/// <summary>What the selector asks of the plan of a tool, without knowing its shape.</summary>
public interface IToolPlanSlot
{
    bool HasContent { get; }

    /// <summary>Takes one step of the back chain of rule 2b.</summary>
    /// <returns>False if the plan had nothing to step back from.</returns>
    bool TryStepBack();

    void ReleaseSelectionAndGesture();

    void FinishStroke();
}

/// <summary>What asked to go back: the right click never leaves a tool (rule 2b).</summary>
public enum BackTrigger
{
    Escape,
    RightClick,
}

/// <summary>Which tool and sub-tool are active, and with them which input profile (rules 2, 7 and 9).</summary>
public sealed class ToolSelector
{
    /// <summary>The input profile when no tool is open; the camera alone listens with it.</summary>
    public const string NoToolProfileId = "no_tool";

    // The ids of behaviour of the keys that open a tool, as the controls of data/ declare them.
    private const string RoadsAction = "tool_roads";
    private const string TerrainAction = "tool_terrain";

    private static readonly IReadOnlyList<SubTool> RoadSubTools =
        [SubTool.Draw, SubTool.Edit, SubTool.Path, SubTool.Footbridge];

    private static readonly IReadOnlyList<SubTool> TerrainSubTools =
        [SubTool.Level, SubTool.Excavate, SubTool.Fill, SubTool.SlopedPlane, SubTool.Terrace, SubTool.Wall];

    private static readonly IReadOnlyList<SubTool> DitchSubTools = [SubTool.Ditch];

    // The one place that says which sub-tools do nothing yet (story 152): whoever makes one takes it out of here.
    private static readonly HashSet<SubTool> NotMadeYet = new HashSet<SubTool>
    {
        SubTool.Path, SubTool.Level, SubTool.SlopedPlane, SubTool.Terrace,
    };

    private static readonly TextKey NotMadeYetKey = new("tools.disabled.not_available_yet");

    private readonly IToolPlanSlot _roads;
    private readonly IToolPlanSlot _terrain;
    private readonly IToolPlanSlot _ditches;
    private readonly ToolOptions _roadOptions = new(FirstAvailableOf(RoadSubTools));
    private readonly ToolOptions _terrainOptions = new(FirstAvailableOf(TerrainSubTools));
    private readonly ToolOptions _ditchOptions = new(FirstAvailableOf(DitchSubTools));
    private readonly Dictionary<string, InputProfile> _profiles;
    private readonly Dictionary<ToolKind, IPlanModes> _planModes = [];

    /// <param name="profiles">The profiles of the input catalogue; every one a tool can need must be there.</param>
    /// <param name="ditches">Without it the plan of ditches is empty.</param>
    public ToolSelector(
        IToolPlanSlot roads, IToolPlanSlot terrain, IReadOnlyList<InputProfile> profiles,
        IToolPlanSlot? ditches = null)
    {
        ArgumentNullException.ThrowIfNull(roads);
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(profiles);

        _roads = roads;
        _terrain = terrain;
        _ditches = ditches ?? new NoPlan();
        _profiles = profiles.ToDictionary(profile => profile.Id, StringComparer.Ordinal);
        var missing = RoadSubTools.Concat(TerrainSubTools).Concat(DitchSubTools).Select(ProfileIdOf).Prepend(NoToolProfileId)
            .Where(id => !_profiles.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            throw new ArgumentException($"Missing input profiles: {string.Join(", ", missing)}.", nameof(profiles));
        }
    }

    /// <summary>Null when no tool is open.</summary>
    public ToolKind? Active { get; private set; }

    /// <summary>Null when no tool is open.</summary>
    public SubTool? ActiveSubTool => Active is { } tool ? Options(tool).SubTool : null;

    public InputProfile ActiveProfile =>
        _profiles[ActiveSubTool is { } subTool ? ProfileIdOf(subTool) : NoToolProfileId];

    /// <summary>The sub-tools of a tool; the n-th of the list is number n.</summary>
    public static IReadOnlyList<SubTool> SubToolsOf(ToolKind tool) => tool switch
    {
        ToolKind.Roads => RoadSubTools,
        ToolKind.Terrain => TerrainSubTools,
        ToolKind.Ditches => DitchSubTools,
        _ => throw Unknown(tool),
    };

    /// <summary>Why the sub-tool cannot be chosen; null if it can.</summary>
    public static TextKey? DisabledReasonOf(SubTool subTool) => NotMadeYet.Contains(subTool) ? NotMadeYetKey : null;

    public ToolOptions Options(ToolKind tool) => tool switch
    {
        ToolKind.Roads => _roadOptions,
        ToolKind.Terrain => _terrainOptions,
        ToolKind.Ditches => _ditchOptions,
        _ => throw Unknown(tool),
    };

    /// <summary>
    /// The modes in plan of the open tool. With none open, or one that offered none, those of the roads, which say they
    /// have no mode out of drawing roads; null if the roads offered none either.
    /// </summary>
    public IPlanModes? PlanModes =>
        _planModes.GetValueOrDefault(Active ?? ToolKind.Roads) ?? _planModes.GetValueOrDefault(ToolKind.Roads);

    internal void Offer(ToolKind tool, IPlanModes modes) => _planModes[tool] = modes;

    public bool HasPendingPlan(ToolKind tool) => PlanOf(tool).HasContent;

    public void Select(ToolKind tool)
    {
        if (Active is { } previous && previous != tool)
        {
            PlanOf(previous).ReleaseSelectionAndGesture();
        }

        Active = tool;
    }

    /// <summary>
    /// Opens the tool whose key this is, as its button does; which key that is belongs to the controls of data/.
    /// </summary>
    /// <param name="keyboardTaken">A dialog is open or a text field has the keyboard (camera and controls, rule 15).</param>
    /// <returns>Whether the press opened a tool, or kept open the one it names.</returns>
    public bool OpenByKey(ActionResolver keys, KeyPress press, bool keyboardTaken)
    {
        ArgumentNullException.ThrowIfNull(keys);
        // Choosing a tool has no condition (table of rule 2), and whatever else could win the key is left to win it.
        if (keyboardTaken
            || !keys.TryResolve(ActiveProfile, press, InputGesture.Press, Unconditioned.Instance, out var action))
        {
            return false;
        }

        ToolKind? tool = action switch
        {
            RoadsAction => ToolKind.Roads,
            TerrainAction => ToolKind.Terrain,
            _ => null,
        };
        if (tool is { } opened)
        {
            Select(opened);
        }

        return tool is not null;
    }

    /// <summary>
    /// The condition of "choose sub-tool n", counting from 1: the active tool has it and it can be chosen.
    /// </summary>
    public bool HasSubTool(int number) =>
        Active is { } tool && number >= 1 && number <= SubToolsOf(tool).Count
        && DisabledReasonOf(SubToolsOf(tool)[number - 1]) is null;

    /// <returns>False if the active tool has no sub-tool with that number that can be chosen.</returns>
    public bool SelectSubTool(int number)
    {
        if (!HasSubTool(number))
        {
            return false;
        }

        var tool = Active!.Value;
        var chosen = SubToolsOf(tool)[number - 1];
        if (chosen != Options(tool).SubTool)
        {
            PlanOf(tool).ReleaseSelectionAndGesture();
            PlanOf(tool).FinishStroke();
            Options(tool).SubTool = chosen;
        }

        return true;
    }

    /// <summary>
    /// An armed gesture of the open tool is dropped and nothing else happens. Without one, both triggers step back,
    /// undoing points too (rule 2b, story 081b); only Escape leaves the tool, and only when its plan has nothing to step
    /// back from.
    /// </summary>
    public void Back(BackTrigger trigger)
    {
        if (Active is not { } tool || PlanModes?.TryCancelGesture() == true)
        {
            return;
        }

        if (!PlanOf(tool).TryStepBack() && trigger == BackTrigger.Escape)
        {
            Exit();
        }
    }

    /// <summary>Leaves the tools; every plan stays as it is (rule 7).</summary>
    public void Exit()
    {
        if (Active is not { } tool)
        {
            return;
        }

        PlanOf(tool).ReleaseSelectionAndGesture();
        _roadOptions.RestoreSafeguards();
        _terrainOptions.RestoreSafeguards();
        _ditchOptions.RestoreSafeguards();
        Active = null;
    }

    private IToolPlanSlot PlanOf(ToolKind tool) => tool switch
    {
        ToolKind.Roads => _roads,
        ToolKind.Terrain => _terrain,
        ToolKind.Ditches => _ditches,
        _ => throw Unknown(tool),
    };

    private static ArgumentOutOfRangeException Unknown(ToolKind tool) => new(nameof(tool), tool, "Unknown tool.");

    private static SubTool FirstAvailableOf(IReadOnlyList<SubTool> subTools) =>
        subTools.First(subTool => DisabledReasonOf(subTool) is null);

    // The ids the profiles are declared with in the input data.
    private static string ProfileIdOf(SubTool subTool) => subTool switch
    {
        SubTool.Draw => "roads_draw",
        SubTool.Edit => "roads_edit",
        SubTool.Path => "roads_path",
        SubTool.Footbridge => "roads_footbridge",
        SubTool.Level => "terrain_level",
        SubTool.Excavate => "terrain_excavate",
        SubTool.Fill => "terrain_fill",
        SubTool.SlopedPlane => "terrain_sloped_plane",
        SubTool.Terrace => "terrain_terrace",
        SubTool.Wall => "terrain_wall",
        SubTool.Ditch => "ditches_ditch",
        _ => throw new ArgumentOutOfRangeException(nameof(subTool), subTool, "Unknown sub-tool."),
    };

    private sealed class NoPlan : IToolPlanSlot
    {
        public bool HasContent => false;

        public bool TryStepBack() => false;

        public void ReleaseSelectionAndGesture()
        {
        }

        public void FinishStroke()
        {
        }
    }
}
