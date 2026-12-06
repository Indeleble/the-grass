// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
using Godot;

namespace SpikeGodot;

/// <summary>Saves the current viewport as PNG after a few frames (so the scene is drawn). Needs a real renderer: not available headless.</summary>
public static class Capture
{
    public static async Task SaveAfterFrames(Node host, string path, int frames = 4)
    {
        for (int i = 0; i < frames; i++) await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        var img = host.GetViewport().GetTexture().GetImage();
        string dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))!;
        System.IO.Directory.CreateDirectory(dir);
        img.SavePng(path);
    }
}
