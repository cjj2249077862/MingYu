using Godot;
using System;
using System.Collections.Generic;

// One collection of immutable meshes and clips per enemy type. A live actor
// only owns a player, pose, sockets and shadow. Inactive rigs are reusable.
sealed class GuardModel
{
    public readonly Role Role;
    public readonly float Scale, TipLength, Clearance;
    readonly PackedScene scene;
    PatrolMesh compact;
    bool checkedSkin;
    readonly Stack<GuardRig> resting = new();
    public static readonly Role[] Roster = [Role.Blade,Role.Pike,Role.Caster,Role.Elite,Role.Weaver,Role.King];

    public GuardModel(Role role)
    {
        Role = role;
        (Scale, TipLength, Clearance) = role switch
        {
            Role.Blade => (1.025f, 1.076f, .81f),
            Role.Pike => (1.31f, 2.465f, .87f),
            Role.Caster => (1.175f, 1.256f, .68f),
            Role.Elite => (1.52f, 2.201f, 1.054f),
            Role.Weaver => (1.51f, 1.15f, 1.176f),
            Role.King => (2.13f, 2.16f, 1.27f),
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };
        scene = ArtSource.Prefab($"res://Art/Guardians/{role}.glb");
    }

    public PatrolSkin Skin(Skeleton3D rig,MeshInstance3D[] parts)
    {
        if (Role is not (Role.Blade or Role.Pike or Role.Caster)) return null;
        if (!checkedSkin)
        {
            // If a future model needs more influences, keep Godot's native skin.
            try { compact = new(rig,parts); }
            catch (InvalidOperationException ex)
            {
                GD.PushWarning($"Using native skin for {Role}. {ex.Message}");
            }
            checkedSkin = true;
        }
        return compact == null ? null : new PatrolSkin(rig,compact,parts);
    }

    public GuardRig Take(Node3D root)
    {
        if (!resting.TryPop(out var actor))
            actor = new GuardRig(root, this, scene.Instantiate<Node3D>());
        actor.Reset();
        return actor;
    }

    public void Put(GuardRig actor)
    {
        actor.Root.Visible = false;
        resting.Push(actor);
    }
}
