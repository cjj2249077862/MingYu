using System;
using Godot;

// Local play also works on a clean checkout. The imported path can be
// checked in an isolated editor project before a release build is needed.
static class ArtSource
{
    public static readonly bool Imported = !OS.HasFeature("editor") ||
        Array.IndexOf(OS.GetCmdlineUserArgs(),"--qa-imported") >= 0;

    public static Node Actor(string path) =>
        Imported ? GD.Load<PackedScene>(path).Instantiate() : Read(path);

    public static PackedScene Prefab(string path)
    {
        if (Imported) return GD.Load<PackedScene>(path);
        var actor = Read(path);
        try
        {
            var prefab = new PackedScene();
            if (prefab.Pack(actor) != Error.Ok) throw new InvalidOperationException($"Cannot prepare {path}");
            return prefab;
        }
        finally { actor.Free(); }
    }

    static Node Read(string path)
    {
        using var source = new GltfDocument();
        using var state = new GltfState();
        var result = source.AppendFromFile(path,state);
        if (result != Error.Ok)
            throw new InvalidOperationException($"Cannot load {path} ({result}). Check Git LFS.");
        return source.GenerateScene(state,60);
    }
}
