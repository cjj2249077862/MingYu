"""Validate exactly what the runtime receives, including non-deforming grip sockets."""
import json
import struct
from math import isclose
from actions import CLIPS


def verify(path, rig, collection):
    with path.open('rb') as binary:
        magic, version, size, json_length, kind = struct.unpack('<4sIII4s',binary.read(20))
        assert (magic,version,kind) == (b'glTF',2,b'JSON') and size == path.stat().st_size
        data = json.loads(binary.read(json_length))
    joints = {data['nodes'][i]['name'] for skin in data['skins'] for i in skin['joints']}
    assert joints == set(rig.data.bones.keys()), 'Missing skeleton joints'
    required = {'POSITION','NORMAL','TEXCOORD_0','COLOR_0','JOINTS_0','WEIGHTS_0'}
    assert not data.get('cameras') and not data.get('images')
    assert len(data['meshes']) == sum(o.type=='MESH' for o in collection.objects)
    for mesh in data['meshes']:
        for part in mesh['primitives']:
            assert required.issubset(part['attributes']), mesh['name']
    takes = {a['name']:a for a in data['animations']}
    assert len(takes) == len(CLIPS)
    for clip in CLIPS:
        take = takes[clip.name]
        end = max(data['accessors'][s['input']]['max'][0] for s in take['samplers'])
        assert isclose(end,clip.last/60,abs_tol=.00001), (clip.name,end)
        for channel in take['channels']:
            target = channel['target']
            name = data['nodes'][target['node']]['name']
            assert name in joints and name != 'Root', (clip.name,name)
            if target['path']=='translation':
                assert name=='Hips', (clip.name,name,'extra position track')
    print('LION VERIFIED',len(takes),'takes,',len(joints),'joints,',size,'bytes')
