"""Rest layout shared by the skin builder and the action baker. Units are rig-local."""
from math import sin, cos, pi
import bpy
from geometry import V, X, Y, Z, ZERO, unit

HIP = 1.036
BELT = 1.156
BREAST = 1.344
NECK = 1.654
HEAD = 1.779
TOP = 2.382
SIDES = ((-1, 'L'), (1, 'R'))
RIBBON_SEGMENTS = 6
SKIRT_SEGMENTS = 8


def radial(a):
    return V((sin(a), cos(a), 0))


def skirt(index):
    a = (index+.5)*2*pi/SKIRT_SEGMENTS
    return a, 'Plate%02d' % index, V((.325*sin(a), .256*cos(a), 1.074))


def ribbon(s, i):
    t = i/RIBBON_SEGMENTS
    return V((s*(.060+.39*t), -.288 - t*(1.82-.11*s), 1.718-.243*t))


def leg(s):
    return V((s*.175, 0, HIP)), V((s*.219, .069, .567)), V((s*.239, -.007, .146))


def arm(s):
    return V((s*.376, .006, 1.579)), V((s*.488, -.017, 1.247)), V((s*.557, .078, .934))


def make_armature(collection):
    armature = bpy.data.armatures.new('BronzeLion')
    obj = bpy.data.objects.new('Warden', armature)
    collection.objects.link(obj)
    obj.show_in_front = False
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    armature.display_type = 'OCTAHEDRAL'
    bpy.ops.object.mode_set(mode='EDIT')

    def add(name, parent, head, tail):
        b = armature.edit_bones.new(name)
        b.head, b.tail = head, tail
        if parent:
            b.parent = armature.edit_bones[parent]
        b.use_deform = name != 'Root'

    add('Root', None, ZERO, Y*.34)
    add('Hips', 'Root', Z*HIP, Z*BELT)
    add('Spine', 'Hips', Z*BELT, Z*BREAST)
    add('Chest', 'Spine', Z*BREAST, Z*NECK)
    add('Neck', 'Chest', Z*NECK, Z*HEAD)
    add('Head', 'Neck', Z*HEAD, Z*2.244)
    for s, side in SIDES:
        hip, knee, ankle = leg(s)
        shoulder, elbow, wrist = arm(s)
        add('Thigh_'+side, 'Hips', hip, knee)
        add('Shin_'+side, 'Thigh_'+side, knee, ankle)
        add('Boot_'+side, 'Shin_'+side, ankle, ankle+Y*.194)
        add('Shoulder_'+side, 'Chest', V((s*.134, 0, 1.579)), shoulder)
        add('Pauldron_'+side, 'Shoulder_'+side, shoulder, shoulder + X*(s*.205))
        add('Upper_'+side, 'Shoulder_'+side, shoulder, elbow)
        add('Fore_'+side, 'Upper_'+side, elbow, wrist)
        add('Hand_'+side, 'Fore_'+side, wrist, wrist-Z*.152)
        # Grip is the inside of a closed hand. Export these as plain joints, not leaf helpers.
        add('Grip_'+side, 'Hand_'+side, wrist-Z*.093, wrist-Z*.093+Y*.095)
        parent = 'Chest'
        for i in range(RIBBON_SEGMENTS):
            name = f'Silk_{side}{i}'
            add(name, parent, ribbon(s, i), ribbon(s, i+1))
            parent = name
    for i in range(SKIRT_SEGMENTS):
        _, name, p = skirt(i)
        add(name, 'Hips', p, p-Z*.413)
    add('Tabard', 'Hips', V((0, -.217, 1.043)), V((0, -.392, .475)))
    bpy.ops.object.mode_set(mode='OBJECT')
    for label, stems in (('Body', ['Hips','Root','Spine','Chest','Neck','Head']),
                         ('Upper limbs', ['Shoulder','Upper','Fore','Hand','Grip','Pauldron']),
                         ('Lower limbs', ['Boot','Shin','Thigh']),
                         ('Armor plates', ['Plate','Tabard']), ('Silk', ['Silk'])):
        group = armature.collections.new(label)
        for b in armature.bones:
            if any(b.name.startswith(p) for p in stems):
                group.assign(b)
    return obj
