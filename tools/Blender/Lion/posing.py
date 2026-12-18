"""Animation controls in model space. Bake the solutions into plain local joint rotations."""
from dataclasses import dataclass, fields
from math import sin, cos, radians, sqrt, atan2, tau
from mathutils import Matrix, Quaternion
from geometry import X, Y, Z, V, ZERO, unit, turn
import skeleton as sk

IDENTITY = Matrix.Identity(3)


def clamp(n, a=0, b=1):
    return min(b, max(a,n))


def ease(a, b, t):
    q = clamp((t-a)/(b-a))
    return q*q*(3-2*q)


def lerp(a, b, t):
    if isinstance(a, tuple):
        return tuple(lerp(x,y,t) for x,y in zip(a,b))
    return a*(1-t)+b*t


@dataclass
class Pose:
    # Angles in degrees. Positive yaw turns to anatomical right, positive pitch bends forward.
    waist: tuple = (0, 0, .993)
    hips: tuple = (6, 0, 0)
    ribs: tuple = (1, 4, 0)
    head: tuple = (0, -2, 0)
    # Sole center at ankle, minimum clearance, yaw, toe-down pitch.
    boot_r: tuple = (.291, -.097, 0, 15, 0)
    boot_l: tuple = (-.293, .109, 0, -13, 0)
    # Targets are the inside of a clenched fist, rather than the wrist.
    fist_r: tuple = (.607, .29, .916)
    fist_l: tuple = (-.544, .286, .916)
    elbow_r: tuple = (.94, -.77, -.58)
    elbow_l: tuple = (-.94, -.77, -.58)
    # Yaw of trailing streamers, elevation, wave amplitude and phase.
    cloth: tuple = (37, -21, .4, 0)
    flare: float = 0

    def toward(self, other, amount):
        return Pose(**{k.name: lerp(getattr(self,k.name),getattr(other,k.name),amount)
                       for k in fields(self)})


def frame(yaw, bend=0, lean=0):
    return turn(Z,-radians(yaw)) @ turn(Y,radians(lean)) @ turn(X,-radians(bend))


def match(a, b):
    return unit(a).rotation_difference(unit(b)).to_matrix()


def ankle_goal(boot):
    x,y,h,yaw,pitch = boot
    axis = frame(yaw,pitch)
    # The sole pivots at the toe on push-off and at the heel on touchdown.
    height = max(.304*sin(radians(pitch)), -.152*sin(radians(pitch)))
    return V((x,y,h + .146*cos(radians(pitch))+height)), axis


def ik(start, goal, pole, a, b):
    offset = goal - start
    d = clamp(offset.length, abs(a-b)+.0002, a+b-.0002)
    n = offset.normalized()
    along = (d*d+a*a-b*b)/(2*d)
    bend = (pole - n*pole.dot(n)).normalized()
    if bend.length_squared < .8:
        raise ValueError("Undefined pole in two bone chain")
    return start + n*along + bend*sqrt(max(0,a*a-along*along)), start+n*d


class Rig:
    def __init__(self, rig):
        self.rest = rig.data.bones
        self.parents = {b.name: b.parent.name if b.parent else None for b in self.rest}
        self.axes = {b.name: b.matrix_local.to_3x3() for b in self.rest}
        self.points = {b.name: b.head_local.copy() for b in self.rest}
        self.xyz, self.rot = {}, {}

    def start(self,name):
        parent = self.parents[name]
        return self.xyz[parent]+self.rot[parent] @ (self.points[name]-self.points[parent])

    def place(self, name, axis, p=None):
        self.rot[name] = axis
        self.xyz[name] = p if p is not None else self.start(name)

    def local(self,name):
        # Convert absolute model-space swings to deltas from the parent-relative bind pose.
        parent = self.parents[name]
        relative = self.rot[parent].transposed() @ self.rot[name] if parent else self.rot[name]
        axes = self.axes[name]
        return (axes.transposed() @ relative @ axes).to_quaternion().normalized()

    def stance(self, p):
        self.place('Root', IDENTITY, ZERO)
        hips = frame(*p.hips)
        feet = {1:ankle_goal(p.boot_r),-1:ankle_goal(p.boot_l)}
        waist = V(p.waist)
        # Lower both hips together if either planted foot needs a longer leg.
        for s, side in sk.SIDES:
            hip, knee, ankle = sk.leg(s)
            origin = waist + hips @ (hip-self.points['Hips'])
            offset = origin - feet[s][0]
            reach = (knee-hip).length + (ankle-knee).length - .0008
            if offset.length > reach:
                waist.z -= max(0,offset.z-sqrt(max(.03,reach*reach-offset.x**2-offset.y**2)))
        self.place('Hips', hips, waist)
        self.place('Spine', frame(*lerp(p.hips,p.ribs,.54)))
        self.place('Chest', frame(*p.ribs))
        self.place('Neck', frame(*lerp(p.ribs,p.head,.76)))
        self.place('Head', frame(*p.head))
        for s, side in sk.SIDES:
            hip, knee, ankle = sk.leg(s)
            thigh = 'Thigh_'+side
            origin = self.start(thigh)
            target, boot = feet[s]
            yaw = (p.boot_r if s>0 else p.boot_l)[3]*.77 + p.hips[0]*.23
            facing = frame(yaw)
            pole = facing @ V((s*.27,1,0))
            joint, end = ik(origin, target, pole, (knee-hip).length, (ankle-knee).length)
            self.place(thigh, match(facing @ (knee-hip),joint-origin) @ facing)
            self.place('Shin_'+side, match(facing @ (ankle-knee),end-joint) @ facing)
            self.place('Boot_'+side, boot)

    def limb(self,p,s,side):
        shoulder, elbow, wrist = sk.arm(s)
        hand = V(p.fist_r if s>0 else p.fist_l)
        pole = V(p.elbow_r if s>0 else p.elbow_l)
        chest = self.rot['Chest']
        base = 'Shoulder_'+side
        start = self.start(base)
        rest = chest @ (shoulder-self.points[base])
        # Clavicles reach first. Keep the face of the lion above the upper arm.
        reach = clamp(((hand-start).length-.49)*.72,.09,.43)
        movement = unit(rest).rotation_difference(unit(hand-start))
        partial = Quaternion().slerp(movement, reach).to_matrix()
        self.place(base,partial @ chest)
        top = self.start('Upper_'+side)
        lift = clamp((hand.z-top.z)*60,0,39)
        pad = Quaternion().slerp(movement,reach*.64).to_matrix() @ chest
        self.place('Pauldron_'+side,pad @ frame(0,-lift*.5,-s*lift))
        # Forearm and hand point in one direction but retain separate wrist controls.
        a, b = (elbow-shoulder).length, (wrist-elbow).length
        if (hand-top).length < .347:
            hand = top + unit(hand-top)*.347
        joint, end = ik(top,hand,pole,a,b+.093)
        # Swing the reference axis forward on the way overhead. The solver's
        # shortest rotation then never has to choose between opposite vectors.
        lift = clamp((hand.z-top.z+.16)*111,0,100)
        outward = frame(p.ribs[0]*.45,-lift)
        up = match(outward @ (elbow-shoulder),joint-top) @ outward
        # Parallel transport along the upper arm so the fist cannot flip as the
        # forearm travels through vertical at the top of an overhead swing.
        fore = match(joint-top,end-joint) @ up @ match(wrist-elbow,elbow-shoulder)
        palm = fore @ match(-Z,wrist-elbow)
        self.place('Upper_'+side,up)
        self.place('Fore_'+side,fore)
        self.place('Hand_'+side,palm)
        self.place('Grip_'+side,palm)

    def silk(self,p):
        yaw,rise,strength,t = p.cloth
        for s,side in sk.SIDES:
            for i in range(sk.RIBBON_SEGMENTS):
                f = (i+.5)/sk.RIBBON_SEGMENTS
                phase = t*tau-5.12*f+.87*s
                direction = radians(yaw*(.45+.55*clamp(f*3))+s*(11+3*f)+strength*19*sin(phase))
                slope = radians(rise + 7*s + (13-18*f) + strength*13*cos(phase))
                tangent = V((sin(direction)*cos(slope),-cos(direction)*cos(slope),sin(slope)))
                axis = sk.ribbon(s,i+1)-sk.ribbon(s,i)
                roll = radians(s*12+strength*23*sin(phase-.7))
                self.place(f'Silk_{side}{i}', turn(tangent,roll) @ match(axis,tangent))

    def armor(self,p):
        hips = self.rot['Hips']
        legs = {}
        for s,side in sk.SIDES:
            base = self.xyz['Thigh_'+side]
            legs[s] = [hips.transposed() @ (self.xyz[n+side]-base) for n in ('Shin_', 'Boot_')]
        def spread(azimuth):
            toward = sk.radial(azimuth)
            s = 1 if sin(azimuth)>0 else -1
            knee,ankle = legs[s]
            amount = max(atan2(toward.dot(knee),max(.02,-knee.z))-.225,
                         atan2(toward.dot(ankle),max(.02,-ankle.z))-.31)
            return clamp(amount*.56,0,.77)+p.flare*.039
        angles = [spread(sk.skirt(i)[0]) for i in range(sk.SKIRT_SEGMENTS)]
        for i,amount in enumerate(angles):
            a,name,_ = sk.skirt(i)
            extension = max(amount,angles[i-1]*.38,angles[(i+1)%len(angles)]*.38)
            self.place(name,hips @ turn(sk.radial(a).cross(Z),extension))
        self.place('Tabard',hips @ turn(X,-.62*max(angles[3],angles[4])-.025*p.flare))

    def solve(self, pose):
        self.stance(pose)
        for s,side in sk.SIDES:
            self.limb(pose,s,side)
        self.armor(pose)
        self.silk(pose)
        return self
