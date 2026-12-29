#if TOOLS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace TheGrass.Game.Terrain.Trial;

/// <summary>
/// The GPU meter of the trial (story obras-hidraulicas 017a), with <c>-- --dug-gpu</c>: the time of the frame less that of
/// a frame with nothing in 3D, at 1920 × 1080 and without vsync, over four views and with one part of the ground left out
/// at a time. The trial has no grass and no roads: their cost is measured in the valley. The sizes are those of the
/// protocol of the story, not of the game. <c>--dug-gpu-view=</c> keeps the views whose name contains that. It quits when done.
/// </summary>
public sealed partial class DugTrial
{
    private const string GpuArgument = "--dug-gpu";
    private const string GpuViewArgument = "--dug-gpu-view=";
    private const int GpuPasses = 3;
    private const int GpuFrames = 300;
    private const int GpuSettleFrames = 90;

    private static readonly Vector2I GpuSize = new(1920, 1080);

    // At 150 m from what is looked at; the last two are near a crossing and along the ground.
    private static readonly (string Name, Vector3 Eye, Vector3 Target, bool IsDug)[] GpuViews =
    [
        ("150 m, no trenches", new Vector3(110, 106, 206), new Vector3(110, 0, 100), false),
        ("150 m, trenches", new Vector3(110, 106, 206), new Vector3(110, 0, 100), true),
        ("near the crossing", new Vector3(223, 12, 128), new Vector3(223, 0, 111), true),
        ("low", new Vector3(20, 6, 62), new Vector3(90, 0, 62), true),
    ];

    // With --dug-ditches: ditches every 4 m over the whole screen, and the framing at 150 m of the rest of them.
    private static readonly (string Name, Vector3 Eye, Vector3 Target, bool IsDug)[] GpuDitchViews =
    [
        ("150 m, ditches", new Vector3(450, 106, 176), new Vector3(450, 0, 70), true),
        ("dense ditches at 40 m", new Vector3(450, 34, 100), new Vector3(450, 1, 70), true),
        ("dense ditches at 10 m", new Vector3(450, 10, 84), new Vector3(450, 1, 70), true),
        ("dense ditches, low", new Vector3(402, 4, 68), new Vector3(450, 1, 70), true),
    ];

    private static bool HasArgument(string argument) => OS.GetCmdlineUserArgs().Contains(argument);

    private async Task MeasureGpu()
    {
        SetUpGpuWindow();
        var ground = _view.SurfaceMaterial;
        var chunkSide = ground.Call("get_shader_param", "dug_chunk_side_m");
        var parts = Parts(ground, chunkSide);
        var only = Argument(GpuViewArgument) ?? string.Empty;
        var views = (HasArgument(DitchesArgument) ? [.. GpuViews, .. GpuDitchViews] : GpuViews)
            .Where(view => view.Name.Contains(only, StringComparison.Ordinal)).ToArray();

        var medians = new Dictionary<(string View, string Part), List<double>>();
        for (var pass = 1; pass <= GpuPasses; pass++)
        {
            foreach (var view in views)
            {
                _camera.Position = view.Eye;
                _camera.LookAt(view.Target);
                _camera.CullMask = 0;
                var empty = await GpuSeries();
                _camera.CullMask = uint.MaxValue;
                ground.Call("set_shader_param", "dug_chunk_side_m", view.IsDug ? chunkSide : 0.0f);
                foreach (var (name, set) in parts)
                {
                    if (!view.IsDug && name != "everything")
                    {
                        continue;
                    }

                    set(true);
                    var series = await GpuSeries();
                    set(false);
                    var median = series.Median - empty.Median;
                    medians.TryAdd((view.Name, name), []);
                    medians[(view.Name, name)].Add(median);
                    GD.Print(string.Create(
                        CultureInfo.InvariantCulture,
                        $"dug gpu: pass {pass}, {view.Name}, {name}: median {median:F3} ms, p95 {series.P95 - empty.Median:F3} ms (empty {empty.Median:F3})"));
                }
            }
        }

        foreach (var ((view, part), values) in medians)
        {
            values.Sort();
            GD.Print(string.Create(
                CultureInfo.InvariantCulture,
                $"dug gpu: {view}, {part}: {values[values.Count / 2]:F3} ms (passes {values[0]:F3} to {values[^1]:F3})"));
        }

        GetTree().Quit();
    }

    // Each part of the ground that can be left out: true leaves it out and false puts it back.
    private List<(string Name, Action<bool> Set)> Parts(GodotObject ground, Variant chunkSide)
    {
        var shader = ground.Get("shader_override").As<Shader>();
        List<(string Name, Action<bool> Set)> parts =
        [
            ("everything", _ => { }),
            ("without carving", off => ground.Call("set_shader_param", "dug_chunk_side_m", off ? 0.0f : chunkSide)),
            ("without writing depth", off => ground.Set("shader_override", off ? WithoutDepth(shader) : shader)),
            ("without shadows", off => _sun.ShadowEnabled = !off),
        ];
        if (HasArgument(DitchesArgument))
        {
            var ditchSide = ground.Call("get_shader_param", "ditch_chunk_side_m");
            void SetDitches(bool off) => ground.Call("set_shader_param", "ditch_chunk_side_m", off ? 0.0f : ditchSide);
            parts.Add(("without ditches", SetDitches));
            parts.Add(("without ditches or shadows", off =>
            {
                SetDitches(off);
                _sun.ShadowEnabled = !off;
            }
            ));
        }

        return parts;
    }

    private void SetUpGpuWindow()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        var window = GetWindow();
        window.Borderless = true;
        window.Position = DisplayServer.ScreenGetPosition(window.CurrentScreen);
        window.Size = GpuSize;
        // A screen too small for the window still draws the 3D at that size.
        GetViewport().Scaling3DScale = GpuSize.X / GetViewport().GetVisibleRect().Size.X;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        GD.Print($"dug gpu: view {GetViewport().GetVisibleRect().Size}, 3D scale {GetViewport().Scaling3DScale}, {RenderingServer.GetVideoAdapterName()}");
    }

    private async Task<(double Median, double P95)> GpuSeries()
    {
        await Frames(GpuSettleFrames);
        var viewport = GetViewport().GetViewportRid();
        var times = new double[GpuFrames];
        for (var frame = 0; frame < GpuFrames; frame++)
        {
            await Frames(1);
            times[frame] = RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport);
        }

        Array.Sort(times);
        return (times[GpuFrames / 2], times[GpuFrames * 95 / 100]);
    }

    // Only to tell what writing the depth costs: what is dug is then drawn at the depth of the uploaded ground.
    private static Shader WithoutDepth(Shader shader) => new()
    {
        Code = shader.Code.Replace("DEPTH = FRAGCOORD.z;", string.Empty, StringComparison.Ordinal)
            .Replace("DEPTH = clip.z / clip.w;", string.Empty, StringComparison.Ordinal),
    };
}
#endif
