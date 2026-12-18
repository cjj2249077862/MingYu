using Godot;

enum Role { Hero, Blade, Pike, Caster, Elite, King, Lantern, Weaver }

// One set of shared meshes per silhouette. Only articulated transforms,
// cloth and the chain change at runtime.
sealed class Costume
{
    public readonly ArrayMesh Chest, Head, Weapon, Boot, Shin, Arm, Glove, Thigh, Shadow;
    public readonly float Size;

    public Costume(Role role)
    {
        bool hero = role == Role.Hero;
        bool armor = role is Role.Elite or Role.King or Role.Pike;
        int robe = role switch {
            Role.Hero => 0x302b3a, Role.King => 0x272439, Role.Caster => 0x57244a,
            Role.Weaver => 0x9d224d, Role.Elite => 0x3a2730, Role.Pike => 0x28283b, _ => 0x40354b
        };
        Size = role switch {
            Role.Hero => 1.39f, Role.King => 2.32f, Role.Pike => 1.31f,
            Role.Elite => 1.52f, Role.Weaver => 1.51f, _ => 1.14f
        };
        Shadow = ContactShadow.Mesh;
        var torso = new Shapes();
        var head = new Shapes();
        if (hero)
        {
            BellKeeper.Jacket(torso);
            BellKeeper.Head(head);
        }
        else
        {
            MaskedGuards.Uniform(torso, role, robe, armor);
            MaskedGuards.Face(head, role);
            Weapon = GuardWeapons.Make(role);
        }
        Chest = torso.Bake();
        Head = head.Bake();
        Arm = BodyParts.Arm(hero, armor, robe);
        Glove = BodyParts.Bracer(hero, armor);
        Thigh = BodyParts.Breeches(robe);
        Shin = BodyParts.Gaiter(hero || armor);
        Boot = BodyParts.Boot(hero || armor);
    }
}
