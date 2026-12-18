"""Kinetic reactions are additive to real in-game translation, never root motion."""
from math import sin,pi
from dataclasses import replace
from specter import key
from patrol import add


def swipe(p,f,side):
    # A short twist is already legible on the frame hit stop begins.
    def load(q):
        return replace(p,waist=add(p.waist,(side*.061*q,0,-.1*q)),hips=(11*side*q,6,4*side*q),
                       ribs=add(p.ribs,(43*side*q,-14*q,19*side*q)),
                       head=(-19*side*q,-11*q,12*side*q),
                       fist_r=add(p.fist_r,(-side*.32*q,-.19*q,.34*q)),
                       fist_l=add(p.fist_l,(-side*.32*q,-.24*q,.16*q)),
                       weapon=add(p.weapon,(-31*side*q,-29*q,21*q)),
                       swing=(-34*side*q,13*q,15*side*q))
    return key(f,[(0,load(.51)),(4,load(1)),(9,load(.76)),(17,p)])


def stagger(p,f,kind):
    hit=replace(p,waist=(0,-.03,.793),ribs=(13,-25,-11),head=(-14,-31,5),
                fist_r=(.899,-.086,1.566),fist_l=(-.93,.073,1.623),
                weapon=(68,42,9),swing=(-12,-35,26))
    if kind=='Crush':
        hit=replace(p,waist=(0,0,.523),hips=(2,14,-11),ribs=(11,57,8),head=(-9,17,-17),
                    fist_r=(.681,.683,.45),fist_l=(-.573,.422,.383),weapon=(71,83,-18),
                    swing=(-24,48,-15),boot_r=(.39,-.263,0,26,24))
    elif kind=='Catch':
        hit=replace(p,waist=(0,-.064,.84),ribs=(12,38,4),head=(-9,-15,-9),
                    fist_r=(.93,.054,.91),fist_l=(-.934,.013,.974),weapon=(94,72,10),
                    swing=(-17,38,0),boot_r=(.21,-.386,.128,14,47),boot_l=(-.19,-.35,.042,-9,33))
    elif kind=='Repelled':
        hit=replace(hit,ribs=(31,-18,-15),fist_r=(.75,.173,1.867),
                    fist_l=(-.363,.479,1.36),weapon=(71,50,5),support=min(.76,p.support))
    elif kind=='Brace':
        hit=replace(p,ribs=(29,22,2),head=(0,12,-5),waist=(0,0,.731),
                    fist_r=(.478,-.074,.847),weapon=(-21,79,0),swing=(7,37,0))
    elif kind=='Struck':
        hit=replace(p,waist=(0,-.071,.864),ribs=(-19,29,-14),head=(-5,8,3),
                    fist_r=(.518,.423,.822),fist_l=(-.51,.51,.917),swing=(6,26,0))
    recover=replace(hit,waist=add(hit.waist,(0,-.052,.067)),ribs=add(hit.ribs,(4,7,5)),
                    head=add(hit.head,(2,-7,-5)),swing=(9,3,-7))
    return key(f,[(0,p.toward(hit,.52)),(5,hit),(13,recover),(24,p)])


def collapse(p,f,mode):
    # Game motion supplies the ballistic arc. Pelvis and feet keep their own
    # follow-through so oblique flights don't all have the same silhouette.
    a = replace(p,waist=(0,0,.73),ribs=(21,-26,-19),head=(-19,-32,14),
                fist_r=(.844,.19,1.56),fist_l=(-.82,.13,1.479),
                boot_l=(-.29,.209,.138,-6,0),boot_r=(.429,-.117,.202,35,16),
                weapon=(67,38,17),swing=(-30,-41,-28),support=0)
    b=replace(a,hips=(-16,-7,-3),ribs=(-23,-39,-16),fist_r=(.76,-.176,1.747),
              fist_l=(-.83,-.34,1.824),boot_l=(-.31,.365,.367,10,12),boot_r=(.31,.426,.138,28,11),
              weapon=(114,64,0),swing=(12,-44,-26))
    if mode=='Fold':
        a=replace(a,ribs=(-13,47,0),head=(-19,29,0),waist=(0,0,.62),
                  fist_r=(.673,.73,.562),fist_l=(-.679,.545,.687),swing=(-8,30,-16))
        b=replace(b,ribs=(9,56,-3),head=(-28,37,-10),fist_r=(.235,.868,.832),
                  fist_l=(-.136,.95,.774),boot_r=(.22,.487,.47,26,3),weapon=(65,94,12))
    elif mode=='Spin':
        b=replace(b,hips=(34,-9,11),ribs=(65,11,-38),head=(-33,-2,-33),
                  fist_l=(-.11,1.032,1.243),fist_r=(.578,-.262,.808),
                  boot_l=(-.474,.076,.462,-36,-14),boot_r=(.203,-.463,.13,47,28),
                  weapon=(146,102,38),swing=(35,-23,37))
    c=replace(b,waist=(0,0,.653),ribs=add(b.ribs,(-16,12,7)),head=add(b.head,(8,9,6)),
              fist_l=(-.563,.215,1.032),boot_l=(-.29,.434,.166,4,13),swing=(-12,12,-18))
    return key(f,[(0,replace(p.toward(a,.61),support=0)),(5,a),(15,b),(31,c)])
