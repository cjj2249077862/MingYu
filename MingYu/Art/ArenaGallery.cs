using Godot;
using System.Collections.Generic;

// Bake each visited floor once. New runs reuse its static mesh and lamps.
sealed class ArenaGallery(Node3D root)
{
    readonly record struct Floor(Node3D Node, IReadOnlyList<Vector3> Lamps, IReadOnlyList<Vector3> Steam, ImageTexture Glow,
        IReadOnlyList<Node3D> Breakables);
    // A fixed-size drill and the campaign street use the same shops
    // around two different rectangles. Never reuse the wrong perimeter.
    readonly Dictionary<Battlefield, Floor> floors = new();
    Node3D visible;
    Battlefield active;
    public IReadOnlyList<Vector3> Lights { get; private set; } = [];
    public IReadOnlyList<Vector3> Steam { get; private set; } = [];
    public IReadOnlyList<Node3D> Breakables { get; private set; } = [];

    public void Show(Battlefield field)
    {
        if (visible != null && field == active) return;
        if (visible != null) visible.Visible = false;
        active = field;
        if (!floors.TryGetValue(active, out var floor))
        {
            var node = new Node3D { Name = active.Site.ToString() };
            root.AddChild(node);
            var scene = new Arena(node, field);
            floor = new(node, scene.Lights, scene.Steam, StreetLight.Bake(scene.Lights), scene.BreakableNodes);
            floors.Add(active, floor);
        }
        visible = floor.Node;
        visible.Visible = true;
        Lights = floor.Lamps;
        Steam = floor.Steam;
        Breakables = floor.Breakables;
        StreetLight.Switch(active.Site, floor.Glow);
    }

    public void SyncBreakables(Battle battle)
    {
        for (int i = 0; i < Breakables.Count; i++)
            Breakables[i].Visible = i < battle.Breakables.Count && battle.Breakables[i].Alive;
    }
}
