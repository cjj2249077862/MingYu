"""Check the baked king's cutting edge against his costume and crown, in Blender."""
from pathlib import Path
import sys
import bpy
from mathutils.bvhtree import BVHTree


def inspect(source=None):
    # Default is the published project. An optional path after `--` checks a
    # staged build before it is allowed to replace the published asset.
    source = Path(source) if source else Path(__file__).resolve().parents[3] / 'art-source/ghost-market/King.blend'
    bpy.ops.wm.open_mainfile(filepath=str(source), load_ui=False, use_scripts=False)
    rig = bpy.data.objects['King']
    body, halo, sword = [bpy.data.objects[n] for n in ('Costume', 'Halo', 'Implement')]
    rest = rig.data.bones['Weapon']
    axis = (rest.tail_local-rest.head_local).normalized()
    # The first blade row spans 0.301 to 0.416. Omit the hilt, crossguard and
    # grip, which are intentionally in contact with the fingers.
    along = [(v.co-rest.head_local).dot(axis) for v in sword.data.vertices]
    blade = {p.index for p in sword.data.polygons if max(along[i] for i in p.vertices) > .39}
    assert blade and len(blade) < len(sword.data.polygons)
    assert all(part.matrix_world == sword.matrix_world for part in (body,halo))
    scene = bpy.context.scene
    samples = 0
    for take in bpy.data.actions:
        rig.animation_data.action = None
        for joint in rig.pose.bones:
            joint.matrix_basis.identity()
        rig.animation_data.action = take
        start, end = map(int,take.frame_range)
        for tick in range(start,end+1):
            scene.frame_set(tick)
            deps = bpy.context.evaluated_depsgraph_get()
            weapon = BVHTree.FromObject(sword,deps)
            for part in (body,halo):
                other = BVHTree.FromObject(part,deps)
                pairs = [(i,j) for i,j in weapon.overlap(other) if i in blade]
                assert not pairs, (take.name,tick,part.name,pairs[:3])
            assert rig.pose.bones['Weapon'].tail.z >= -.001, (take.name,tick,'point below floor')
            samples += 1
        print('SWORD',take.name,end-start+1,'frames clear',flush=True)
    print('SWORD PASS',len(bpy.data.actions),'actions',samples,'frames',len(blade),'blade faces')


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    inspect(args[0] if args else None)
