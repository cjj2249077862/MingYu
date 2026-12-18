"""Linked attacks for the captain and ritual gestures for the opera stage."""
from dataclasses import replace
from specter import key
from patrol import add


def lunge(p,f):
    # Bail out to idle on interruption. The uninterrupted follow starts at
    # the held contact pose, including the far end of the spear shaft.
    coil=replace(p,ribs=(31,12,-4),hips=(16,3,4),head=(0,-4,2),
                 waist=(.068,-.075,.8),fist_r=(.483,-.137,1.323),support=.907,
                 weapon=(-37,61,-15),swing=(15,18,-6))
    set_=replace(coil,ribs=(43,16,-6),waist=(.083,-.135,.754),head=(-7,-8,-6),
                 fist_r=(.443,-.376,1.263),boot_r=(.403,-.302,0,39,0),
                 boot_l=(-.306,.357,0,-13,0),weapon=(-14,96,-23),support=.86,
                 swing=(-15,14,-6))
    hit=replace(p,hips=(-17,10,0),ribs=(-23,22,4),head=(0,-3,2),
                waist=(0,.219,.795),boot_r=(.264,-.177,0,21,18),boot_l=(-.248,.642,0,-4,0),
                fist_r=(.045,.606,1.24),support=.35,weapon=(1.199,90,-34),swing=(13,29,-8))
    recover=replace(p,waist=(.011,.076,.866),ribs=(-3,4,2),fist_r=(.358,.392,1.283),
                    weapon=(-19,88,24),swing=(-23,-6,5),support=.605)
    return key(f,[(0,p),(17,coil),(44,set_),(56,set_),(62,hit),(68,hit),(80,recover),(96,p)])


def backswing(p,f):
    start=lunge(p,62)
    twist=replace(p,hips=(26,7,3),ribs=(48,7,1),head=(0,1,-9),
                  waist=(.086,-.02,.817),fist_r=(.241,.308,1.552),
                  support=.568,weapon=(38,68,55),swing=(28,-4,0))
    aim=replace(twist,hips=(39,15,8),ribs=(61,2,10),head=(13,-9,-9),
                fist_r=(.417,.354,1.676),weapon=(84,63,68),support=.443,elbow_r=(1,-.28,-.75),
                boot_l=(-.343,.302,.108,7,13),swing=(41,-18,11))
    hit=replace(p,ribs=(30,11,-6),hips=(9,6,-3),head=(-3,3,8),waist=(0,.064,.793),
                boot_l=(-.373,.467,0,-13,0),boot_r=(.46,-.14,0,24,28),
                fist_r=(.45,.49,1.247),weapon=(-12.92,94,78),support=.391,slide=.2004,
                swing=(-23,13,-12))
    pass_=replace(hit,ribs=(-52,22,-6),hips=(-39,6,1),fist_r=(.211,.623,1.001),slide=.104,
                  weapon=(-74,98,98),support=.844,swing=(-37,19,-13))
    rest=replace(pass_,waist=(-.054,.011,.762),ribs=(-61,11,7),head=(-7,7,3),
                 fist_r=(.076,.485,.832),slide=.04,weapon=(-106,94,87),swing=(-17,-7,9))
    return key(f,[(0,start),(11,twist),(24,aim),(29,aim),(35,hit),(42,pass_),
                  (50,rest),(67,p)])


def cut_silk(p,f):
    # Hide the mask for the preparation, unfold the fan on the outgoing arc.
    veil=replace(p,ribs=(26,1,-9),head=(-6,-5,7),fist_r=(.224,.609,1.561),
                 fist_l=(-.673,.669,1.227),weapon=(19,12,-2),fan=.68,
                 swing=(19,11,-9))
    set_=replace(p,waist=(.064,-.105,.902),hips=(42,1,-4),ribs=(64,-9,8),
                 head=(16,-3,-9),boot_r=(.39,-.273,0,32,11),boot_l=(-.253,.279,0,9,0),
                 fist_r=(.792,.053,1.952),fist_l=(.044,.846,1.623),elbow_r=(1,-.44,-.66),
                 weapon=(114,54,93),swing=(36,-7,-17),fan=.21,flare=6)
    release=replace(set_,ribs=(21,3,2),hips=(12,4,1),fist_r=(.854,.48,1.849),
                    fist_l=(-.479,.62,1.063),weapon=(74,74,70),fan=.69,swing=(16,23,-31))
    hit=replace(p,ribs=(-42,18,4),hips=(-19,8,5),waist=(-.041,.219,.874),head=(-9,5,0),
                fist_r=(.224,1.066,1.266),fist_l=(-.96,-.061,1.401),weapon=(-11,99,16),
                boot_l=(-.24,.53,0,-14,1),boot_r=(.251,-.256,0,29,24),swing=(-51,12,18),flare=7)
    swing=replace(hit,ribs=(-82,24,9),hips=(-41,5,0),fist_r=(-.32,.768,1.009),
                  weapon=(-63,96,29),fist_l=(-.482,-.625,1.376),head=(-16,-8,8),
                  swing=(-68,23,16),flare=18)
    collect=replace(p,waist=(0,0,.885),ribs=(-31,13,7),head=(-8,3,0),
                    fist_r=(.069,.636,1.028),fist_l=(-.708,.267,1.589),
                    weapon=(-48,19,9),fan=.24,swing=(-9,-8,7),flare=8)
    return key(f,[(0,p),(16,veil),(43,set_),(53,set_),(55,release),(59,hit),
                  (65,swing),(80,collect),(94,p)])


def exchange(p,f):
    draw=replace(p,fist_r=(.397,.498,1.164),fist_l=(-.735,.396,1.913),
                 weapon=(23,33,-23),fan=.21,ribs=(23,-2,11),swing=(16,2,7))
    pull=replace(draw,waist=(0,0,1.076),ribs=(36,-13,14),head=(5,-18,11),
                 boot_l=(-.158,.013,.156,18,41),fist_l=(-.277,.422,2.128),
                 fist_r=(.493,.557,1.741),weapon=(68,39,23),fan=1,
                 swing=(26,13,8),flare=7)
    veil=replace(p,waist=(0,0,.935),ribs=(-31,8,-4),head=(-14,9,-6),
                 fist_l=(-.33,.77,1.194),fist_r=(.098,.572,1.493),weapon=(-33,17,-54),
                 swing=(-25,12,17),flare=13)
    return key(f,[(0,p),(12,draw),(38,pull),(46,pull),(59,veil),(66,veil),(86,p)])


def snip(p,f):
    draw=replace(p,waist=(0,0,.864),ribs=(-18,11,-7),head=(0,16,0),fan=.48,
                 fist_l=(-.374,.643,1.128),fist_r=(.433,.678,1.242),
                 weapon=(-17,58,18),swing=(-17,18,-4))
    high=replace(p,ribs=(-12,-11,-6),head=(-8,-27,-7),
                 fist_l=(-.584,.364,2.237),fist_r=(.463,.51,2.175),
                 weapon=(41,27,14),fan=.132,swing=(-24,-3,-7),flare=6)
    strike=replace(p,waist=(0,.037,.723),hips=(-9,1,5),ribs=(-32,37,-6),head=(-13,15,7),
                   boot_l=(-.312,.336,0,-29,4),boot_r=(.338,-.314,0,21,21),
                   fist_l=(-.487,.773,.618),fist_r=(.151,.768,1.048),weapon=(-66,122,8),
                   swing=(-39,38,2),flare=9)
    rest=replace(strike,ribs=(-16,27,6),head=(4,-4,8),fist_l=(-.677,.762,1.136),
                 fist_r=(.434,.655,1.261),weapon=(-44,74,8),fan=.27,swing=(16,-18,4))
    return key(f,[(0,p),(16,draw),(46,high),(67,high),(76,strike),(81,strike),(89,rest),(104,p)])
