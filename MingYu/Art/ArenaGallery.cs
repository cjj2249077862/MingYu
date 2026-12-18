using Godot;
using System.Collections.Generic;

// Bake each visited floor once. New runs reuse its static mesh and lamps.
sealed class ArenaGallery(Node3D root)
{
    readonly record struct Floor(Node3D Node, IReadOnlyList<Vector3> Lamps, IReadOnlyList<Vector3> Steam, ImageTexture Glow);
    readonly Dictionary<Site, Floor> floors = new();
    Node3D visible;
    Site active;
    public IReadOnlyList<Vector3> Lights { get; private set; } = [];
    public IReadOnlyList<Vector3> Steam { get; private set; } = [];

    public void Show(Battlefield field)
    {
        if (visible != null && field.Site == active) return;
        if (visible != null) visible.Visible = false;
        active = field.Site;
        if (!floors.TryGetValue(active, out var floor))
        {
            var node = new Node3D { Name = active.ToString() };
            root.AddChild(node);
            var scene = new Arena(node, field);
            floor = new(node, scene.Lights, scene.Steam, StreetLight.Bake(scene.Lights));
            floors.Add(active, floor);
        }
        visible = floor.Node;
        visible.Visible = true;
        Lights = floor.Lamps;
        Steam = floor.Steam;
        StreetLight.Switch(active, floor.Glow);
    }
}
