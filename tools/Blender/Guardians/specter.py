"""Share the Lion hand/foot IK math. Each exported rig retains its own bind data."""
from dataclasses import dataclass, fields, replace
from math import radians, degrees, acos, sin, cos, tau
import bpy
from geometry import V, X, Y, Z, turn, ZERO
import skeleton as sk
from posing import Pose, Rig, frame, lerp, ease, match, clamp
from armsmith import LENGTH
import lotus

NAMES={'Blade':'刀鬼','Pike':'枪卫','Caster':'投符鬼','Elite':'巡街统领','Weaver':'傀儡戏师','King':'无面天王'}


@dataclass
class Beat(Pose):
    # Weapon yaw, forward pitch and roll along its blade.
    weapon: tuple = (7,48,0)
    support: float = 0
    swing: tuple = (0,0,0)
    free: tuple = (0,0,0)
    wheel: tuple = (0,0,0)
    fan: float = 1.
    slide: float = 0.
    plant: float = 0.

    def toward(self, other, amount):
        return Beat(**{f.name:lerp(getattr(self,f.name),getattr(other,f.name),amount)
                       for f in fields(self)})


def key(t, keys):
    for (a,u),(b,v) in zip(keys,keys[1:]):
        if t <= b:
            return u.toward(v,ease(a,b,t))
    return keys[-1][1]


def make(collection,role):
    rig=sk.make_armature(collection)
    rig.name=role
    rig.data.name=role+' • '+NAMES[role]
    bpy.ops.object.mode_set(mode='EDIT')
    joints=rig.data.edit_bones
    for b in list(joints)[::-1]:
        if b.name.startswith('Silk_') or (b.name.startswith(('Plate','Tabard'))
                                       and role not in ('Elite','Weaver','King')):
            joints.remove(b)

    def add(name,parent,base,tail):
        b=joints.new(name)
        b.head,b.tail=base,tail
        b.parent=joints[parent]
        b.use_deform=True
    grip=joints['Grip_R'].head.copy()
    add('Weapon','Grip_R',grip,grip+Z*LENGTH[role])
    if 'Tabard' in joints:
        joints['Tabard'].head=(0,.236,1.054)
        joints['Tabard'].tail=(0,.433,.364)
    if role=='Blade':
        add('Fly','Chest',(0,-.164,1.594),(0,-.71,1.047))
    elif role=='Caster':
        for side in ('L','R'):
            joints.remove(joints['Pauldron_'+side])
            point=joints['Hand_'+side].head.copy()
            add('Cuff_'+side,'Fore_'+side,point,point-Z*.46)
        add('Fly','Head',(0,.041,2.06),(0,.041,1.65))
    elif role=='Weaver':
        add('Fly','Head',(0,-.174,2.103),(0,-.366,1.365))
        for s,k in sk.SIDES:
            wrist=sk.arm(s)[2]
            p=wrist+V((s*.166,-.462,-.392))
            add('Cuff_'+k,'Fore_'+k,wrist,wrist-.517*Z)
            add('Sash_'+k,'Cuff_'+k,p,p+V((-s*.25,-.28,-.57)))
            add('Drop_'+k,'Head',(s*.258,.151,1.98),(s*.279,.187,1.62))
            top=(s*.519,-.19,2.819)
            add('Plume_'+k,'Head',(s*.124,-.043,2.157),top)
            add('Tip_'+k,'Plume_'+k,top,(s*.918,-.631,1.911))
        for k in range(9):
            axis=turn(Y,radians((k-4)*13))@Z
            add('Rib%d'%k,'Weapon',grip,grip+axis*1.15)
    elif role=='King':
        add('Fly','Head',(0,-.048,1.957),(0,-.404,1.233))
        for s,k in sk.SIDES:
            points=[(s*.336,.277,1.582),(s*.517,.32,1.215),
                    (s*.573,.224,.761),(s*.828,.255,.304)]
            for i in range(3):
                key='Cord_'+k
                add(key+str(i),'Chest' if not i else key+str(i-1),points[i],points[i+1])
        c=lotus.WHEEL
        add('Wheel','Root',c,c+.26*Y)
        add('Rotor','Wheel',c,c+.51*Y)
        for i in range(lotus.SECTORS):
            u=lotus.radial(i*tau/lotus.SECTORS)
            add('Ray%02d'%i,'Rotor',c+u*lotus.RADIUS,c+u*.977)
    else:
        add('Fly','Head',(0,-.056,2.477),(0,-.531,2.322))
    bpy.ops.object.mode_set(mode='OBJECT')
    details=rig.data.collections.new('Props')
    for b in rig.data.bones:
        if not b.collections:
            details.assign(b)
    return rig


class Animator(Rig):
    def __init__(self,rig):
        super().__init__(rig)
        self.role=rig.name

    def place(self,name,axis,p=None):
        if name.startswith('Pauldron_') and name not in self.axes:
            return
        super().place(name,axis,p)

    def solve(self,p):
        self.stance(p)
        self.limb(p,1,'R')
        right=self.xyz['Grip_R']
        yaw,pitch,twist=p.weapon
        if self.role=='King':
            # Clamp a downward swing to the floor. The grounded poses can
            # still move the chest while the full blade stays in contact.
            stop=degrees(acos(clamp((.017-right.z)/(LENGTH['King']-p.slide),-.999,.999)))
            pitch=lerp(min(stop,pitch),stop,p.plant)
        axis=frame(yaw,pitch) @ turn(Z,radians(twist))
        if p.support>.01:
            target=right+axis@Z*p.support
            left=replace(p,fist_l=tuple(target))
            self.limb(left,-1,'L')
            # The support hand slides slightly along the shaft on a full reach.
            # Keep both palms on the same line as the weapon.
            desired=self.xyz['Grip_L']-right
            if desired.length>.19:
                axis=match(axis@Z,desired) @ axis
        else:
            self.limb(p,-1,'L')
        self.place('Weapon',axis,right-axis@Z*p.slide)
        self.place('Fly',self.rot[self.parents['Fly']]@frame(*p.swing))
        if 'Tabard' in self.axes:
            self.armor(p)
            # Tabard is in front, unlike the lion's rear skirt.
            hips=self.rot['Hips']
            drape=max((hips.transposed()@(self.xyz['Shin_'+k]-self.xyz['Thigh_'+k])).y for k in ('L','R'))
            self.place('Tabard',hips @ frame(0,-max(0,drape-.13)*71-p.flare,-p.swing[0]*.24))
        for s,side in sk.SIDES:
            if 'Cuff_'+side not in self.axes:
                continue
            lift=clamp((self.xyz['Grip_'+side].z-1.33)*24,-8,20)
            self.place('Cuff_'+side,frame(0,-13-p.swing[1]*.52-lift,-16*s+p.swing[0]*.33))
        if self.role=='Weaver':
            self.perform(p)
        elif self.role=='King':
            self.court(p)
        return self

    def court(self,p):
        yaw,dip,roll=p.swing
        for s,k in sk.SIDES:
            for i in range(3):
                axis=frame(p.ribs[0]*(.96-i*.21)+yaw*.71,clamp(-p.ribs[1]*.27-dip*(.64+i*.29),-53,20),
                           roll*(.45+.22*i)-s*p.flare*(.6+.45*i))
                self.place('Cord_'+k+str(i),axis)
        # The wheel floats behind the shoulders, following the fall of the
        # head, but counter-rotating as the torso twists into a sword cut.
        spin,rake,burst=p.wheel
        axis=frame(.41*p.ribs[0],rake) @ turn(Y,radians(spin))
        d=self.xyz['Head']-self.points['Head']
        c=lotus.WHEEL+V((d.x*.82,d.y*.41,d.z*.76))
        self.place('Wheel',axis,c)
        self.place('Rotor',axis)
        for i in range(lotus.SECTORS):
            sign=1 if i%2==0 else -1
            theta=tau*i/lotus.SECTORS
            r=lotus.radial(theta)
            tilt=turn(r,.52*sign*burst) @ turn(Y,burst*(.22*sign+.26))
            shift=r*(.206+.077*sign)*burst + Y*(sign*.081*burst)
            j='Ray%02d'%i
            self.place(j,axis @ tilt,self.start(j)+axis @ shift)

    def perform(self,p):
        yaw,nod,roll=p.swing
        for s,k in sk.SIDES:
            lift=clamp((self.xyz['Grip_'+k].z-1.62)*17,-11,14)
            self.place('Cuff_'+k,frame(-s*12+yaw*.76,8-nod*.61-lift,-10*s+roll*.68))
            self.place('Sash_'+k,self.rot['Cuff_'+k]@frame(yaw*.91,nod*.53,roll*.5))
            self.place('Drop_'+k,frame(yaw,-nod*.38,-s*5+roll*.47))
            plume=self.rot['Head']@frame(.33*yaw,nod*.5,s*nod*.29+roll*.41)
            self.place('Plume_'+k,plume)
            self.place('Tip_'+k,plume@frame(yaw*.53,nod*.55,-s*nod*.28+roll*.42))
        for k in range(9):
            self.place('Rib%d'%k,self.rot['Weapon']@turn(Y,radians((k-4)*13*(p.fan-1))))
