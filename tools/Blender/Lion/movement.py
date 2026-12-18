"""Looping locomotion and sustained poses, authored at 60 frames per second."""
from math import sin, cos, tau
from posing import Pose, ease, lerp


def idle(t):
    a = t*tau/2.4
    breath = -cos(a)
    return Pose(waist=(.011*sin(a),0,.991+.008*breath),hips=(6,.9,0),
                ribs=(3+1.9*sin(a),4-1.3*breath,-1),
                head=(-1.3*sin(a),-4+.85*cos(a-.6),0),
                fist_r=(.632+.009*sin(a),.404+.012*sin(a),1.183+.016*breath),
                fist_l=(-.56,.247-.013*sin(a),.932+.019*breath),
                cloth=(32+4*sin(a),-26+5*cos(a),.44,t/2.4))


def ready(t):
    return idle(t).toward(Pose(waist=(.025,-.044,.94),hips=(13,3,0),ribs=(-9,9,-6),
        head=(-6,-7,-1),boot_r=(.35,-.196,0,22,0),boot_l=(-.36,.21,0,-10,0),
        fist_l=(-.619,.157,1.11),fist_r=(.29,.758,1.255),elbow_r=(1,-.28,-.71),
        cloth=(39,-8,.78,t/2.4)),.88+.068*sin(t*tau/2.4))


def step(t):
    # Stance occupies 34% of a full stride. Move the planted sole back linearly.
    if t < .34:
        return (.366-2.156*t,0,0)
    knots = [(.34,(-.367,0,0)),(.455,(-.594,.033,46)),(.59,(-.46,.153,65)),
             (.70,(-.08,.188,33)),(.81,(.308,.204,3)),(.92,(.482,.071,-9)),(1,(.366,0,0))]
    for (a,pa),(b,pb) in zip(knots,knots[1:]):
        if t<=b:
            return lerp(pa,pb,(t-a)/(b-a))


def run(t,dx=0,dy=1):
    phase = t/.5
    a = tau*(phase+.073)
    side = cos(a)
    hop = cos(2*(a+.14))
    lead = dy if dx==0 else 0
    def foot(s):
        d,h,b = step((phase+(.5 if s < 0 else 0))%1)
        x = s*(.165 if dx==0 else .296)+d*dx*.76
        y = d*dy + (.068*s*dx if dx else 0)
        return (x,y,h if dy==1 else h*.62,s*6+dx*18,b if dy==1 else b*.14)
    return Pose(waist=(.034*side,.002,.902+.056*hop),hips=(-16*lead*side+dx*24,8*dy,dx*6),
         ribs=(16*lead*side+dx*10,24*dy+3,5*side+dx*15),head=(2*side,4*dy,dx*5),
         boot_r=foot(1),boot_l=foot(-1),
         fist_r=(.59+.065*side+dx*.09,-.239-.214*side*lead,.97+.048*hop),
         fist_l=(-.414+.085*side*lead+dx*.18,.315+.419*side*lead,1.326+.251*side*lead),
         elbow_r=(.68,-.89,-.41),elbow_l=(-.42,-1,-.94),
         cloth=(dx*65+5,-6+4*hop,1,phase),flare=.6)


def march(t,dx=0,dy=1):
    # Bent-knee half steps beneath the independently held guard and charge poses.
    cycle = t/.7
    def foot(s):
        a = (cycle + (.5 if s<0 else 0))%1
        f = 0 if a <= .52 else (a-.52)/.48
        amount = .263-1.012*a if a<=.52 else -.263+.526*ease(0,1,f)
        height = .125*sin(.5*tau*f)**2
        return (s*.314 + dx*amount, dy*amount - s*.061, height,
                s*17+dx*12, 13*sin(f*tau)*sin(f*tau*.5))
    return Pose(waist=(.018*cos(tau*cycle),-.027,.864),hips=(0,0,0),
                boot_r=foot(1),boot_l=foot(-1),flare=.39)


def dash(t):
    wind = ease(0,.045,t)
    fly = ease(.038,.158,t)
    p = Pose(waist=(-.036,.024,.679),hips=(21,23,-6),ribs=(26,49,-12),head=(3,11,-5),
             boot_r=(.296,-.622,.037,16,33),boot_l=(-.261,.482,0,-13,0),
             fist_r=(.51,-.616,.71),fist_l=(-.35,.885,1.104),elbow_l=(-.77,-1,-1),
             cloth=(1,10,1.04,t*2.7),flare=.95)
    return idle(0).toward(p,wind).toward(run(.02),fly*.74)


def stagger(t):
    p = Pose(waist=(.066,-.118,.841),hips=(-16,4,11),ribs=(-24,-19,17),head=(-19,-33,12),
             boot_r=(.377,-.338,0,21,8),boot_l=(-.266,.18,0,-6,-8),
             fist_r=(.797,.12,1.065),fist_l=(-.702,.087,1.411),
             cloth=(-16,-21,1,t*2.5),flare=.39)
    return p.toward(idle(.2),ease(.055,.40,t))


def brace(t):
    a = t*tau/1.2
    return Pose(waist=(-.043,-.058,.838+.009*sin(a)),hips=(24,8,-3),
        ribs=(17,13,-7),head=(1,-5,0),boot_r=(.387,-.376,0,33,0),
        boot_l=(-.322,.36,0,-6,0),fist_r=(.356,.516,.84+.015*sin(a)),
        fist_l=(-.067,.747,1.334+.017*sin(a)),elbow_r=(1,-.57,-.53),elbow_l=(-1,-.11,-.79),
        cloth=(22,-7,.82,t/1.2),flare=.4)


def deflect(t):
    p = brace(0)
    # Compress into the blow, then keep the bell between the blade and the face.
    recoil = Pose(waist=(.026,-.145,.775),hips=(14,4,3),ribs=(7,2,4),head=(-3,-6,1),
             boot_r=(.427,-.417,0,33,0),boot_l=(-.322,.36,0,-6,0),
             fist_r=(.327,.469,.881),fist_l=(-.07,.704,1.367),
             elbow_r=(1,-.84,-.8),elbow_l=(-1,-.29,-.85),cloth=(-9,5,1,0),flare=.84)
    p = recoil.toward(p,ease(.03,.295,t))
    p.cloth = (*p.cloth[:3],t*1.33)
    return p
