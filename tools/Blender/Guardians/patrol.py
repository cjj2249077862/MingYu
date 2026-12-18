"""Ready stances and distance-driven travel cycles."""
from math import sin,cos,pi,tau
from dataclasses import replace
from specter import Beat
from posing import ease


def ready(role):
    if role=='Blade':
        return Beat(waist=(0,0,.842),hips=(-11,7,0),ribs=(-15,21,3),head=(0,-8,2),
                    boot_r=(.43,-.123,0,24,0),boot_l=(-.373,.239,0,-16,0),
                    fist_r=(.756,.46,.807),fist_l=(-.658,.648,.969),
                    elbow_r=(.94,-.482,-.16),elbow_l=(-.96,-.43,-.23),
                    weapon=(-46,109,0))
    if role=='Pike':
        return Beat(waist=(0,0,.984),hips=(13,0,0),ribs=(16,2,-2),head=(0,-7,0),
                    boot_r=(.264,-.189,0,22,0),boot_l=(-.262,.196,0,-8,0),
                    fist_r=(.45,.353,1.115),fist_l=(-.334,.567,1.714),
                    weapon=(-62,48,68),support=1.032,elbow_r=(.76,-.49,-.61))
    if role=='Caster':
        return Beat(waist=(0,0,1.023),hips=(1,2,4),ribs=(-6,-3,1),head=(0,-6,-2),
                    boot_r=(.188,-.131,.056,8,19),boot_l=(-.163,.096,.136,14,24),
                    fist_r=(.733,.344,1.327),fist_l=(-.681,.546,1.354),
                    weapon=(67,4,48),elbow_l=(-.74,-.64,-.926))
    if role=='Elite':
        return Beat(waist=(0,0,.87),hips=(7,4,1),ribs=(12,9,1),head=(0,-6,-3),
                    boot_r=(.45,-.146,0,27,0),boot_l=(-.393,.276,0,-11,0),
                    fist_r=(.58,.48,1.007),fist_l=(-.33,.589,1.268),
                    elbow_r=(1,-.83,-.36),weapon=(-77,72,-6),support=.972)
    if role=='Weaver':
        return Beat(waist=(0,0,1.017),hips=(21,3,-7),ribs=(-8,-4,5),head=(1,-3,5),
                    boot_r=(.446,-.158,0,43,0),boot_l=(-.238,.202,0,6,2),
                    fist_r=(1.088,.249,1.356),fist_l=(-.932,.396,1.816),
                    weapon=(70,23,61),elbow_l=(-.79,-.31,-1.12))
    if role=='King':
        return Beat(waist=(0,0,.977),hips=(-4,1,-2),ribs=(-7,1,-4),head=(-7,-5,0),
                    boot_r=(.387,.18,0,16,0),boot_l=(-.38,-.198,0,-29,0),
                    fist_r=(.748,.603,1.516),fist_l=(-.682,.231,1.023),
                    weapon=(41,132,57),elbow_r=(.96,-.486,-.72))
    raise KeyError(role)


def add(v,delta):
    return tuple(x+y for x,y in zip(v,delta))


def breathe(p,t,role):
    a=t*tau
    pulse = sin(a)
    drag = sin(a-.82)
    caster=role=='Caster'
    return replace(p,waist=add(p.waist,(.008*drag,0,(.017 if not caster else .063)*pulse)),
                   ribs=add(p.ribs,(.68*drag,-1.33*pulse,0)),head=add(p.head,(1.06*drag,1.46*drag,.91*pulse)),
                   fist_r=add(p.fist_r,(.009*drag,.012*pulse,.032*drag)),
                   fist_l=add(p.fist_l,(0,.016*drag,.06*drag if caster else -.021*pulse)),
                   weapon=add(p.weapon,(1.23*drag,1.64*pulse,1.06*pulse)),
                   swing=(6.6*drag,3.62*pulse,1.25*drag), cloth=(0,0,.27,t))


def travel(p,t,role,dx,dy):
    a=t*tau
    stride=sin(a)
    lift=sin(a*2)
    size=.395 if role=='Blade' else .367
    h = .231 if role=='Blade' else .171
    floaty = role=='Caster'
    if floaty:
        return replace(breathe(p,t,role),waist=(0,0,1.08+.037*lift),hips=(7*stride,6,0),
                       boot_r=(.183,-.153-.085*stride,.132,12,34),
                       boot_l=(-.166,-.117+.085*stride,.233,-7,40),
                       ribs=(-5,7*dy,7*dx),swing=(5*stride,7*dy+5*lift,5*dx))
    def foot(s):
        bend=max(0.,cos(a)*s)
        phase=stride*s
        yaw=s*10+22*dx
        x=s*(.304 if dx else .219)
        return (x+size*dx*phase*.73,dy*size*phase,
                h*bend**1.42,yaw,bend*(19-17*phase)*dy)
    if role=='Weaver':
        h,size=.097,.294
    natural=role=='Blade'
    strength=.25 if natural else .049
    return replace(p,boot_r=foot(1),boot_l=foot(-1),hips=(p.hips[0]+11*stride,3,3*stride),
                   waist=(.057*stride,0,p.waist[2]-.061-.047*cos(a*2)),
                   ribs=add(p.ribs,(-9*stride,dy*7,4*stride+dx*7)),
                   head=add(p.head,(3*stride,2*lift,3*stride)),
                   fist_r=add(p.fist_r,(.086*stride,-strength*stride,.078*lift)),
                   fist_l=add(p.fist_l,(-.076*stride,strength*stride,-.068*lift)),
                   weapon=add(p.weapon,(9*stride,6*lift,3*stride)),
                   swing=(12*stride,8*dy+8*lift,5*stride),cloth=(0,0,.58,t))
