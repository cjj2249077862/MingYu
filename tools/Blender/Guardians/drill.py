"""Weapon drills. Numbered contact frames are shared with GuardMotion.cs."""
from dataclasses import replace
from specter import key


def cut(p,f):
    # Load the knife on the right. Step through the bell at frame 46.
    ready=replace(p,waist=(.05,-.043,.747),ribs=(24,22,9),head=(3,-4,-5),
                  fist_r=(.874,-.206,1.265),fist_l=(-.223,.852,1.098),weapon=(93,52,11))
    draw=replace(p,waist=(.087,-.081,.826),hips=(27,5,0),ribs=(38,9,9),
                 fist_r=(.62,-.213,1.956),fist_l=(-.146,.766,1.21),
                 elbow_r=(1,-.4,-.24),weapon=(127,39,4),swing=(26,12,-5))
    rush=replace(draw,waist=(0,0,.921),ribs=(-11,14,0),
                 boot_l=(-.322,.369,.127,-14,-7),fist_r=(.84,.627,1.754),
                 fist_l=(-.642,.398,.973),weapon=(54,52,0))
    hit=replace(p,waist=(0,.144,.762),hips=(-29,4,0),ribs=(-42,27,1),head=(0,-3,5),
                boot_r=(.28,-.19,0,31,23),boot_l=(-.28,.512,0,-17,0),
                fist_r=(.194,1.136,1.091),fist_l=(-.789,-.069,.756),
                weapon=(-13,99,-8),swing=(-37,17,0))
    fall=replace(hit,waist=(-.037,.09,.748),ribs=(-59,34,-6),fist_r=(-.34,.785,.758),
                 weapon=(-58,111,-13),fist_l=(-.715,-.18,.793))
    return key(f,[(0,p),(12,ready),(32,draw),(40,draw),(43,rush),(46,hit),(52,fall),(73,p)])


def thrust(p,f):
    aim=replace(p,waist=(0,-.065,.895),hips=(27,0,0),ribs=(27,7,2),
                fist_r=(.357,-.196,1.184),weapon=(-27,78,67),support=.931,
                boot_r=(.371,-.326,0,35,0),boot_l=(-.293,.302,0,-11,0),
                swing=(8,12,0))
    load=replace(aim,waist=(.035,-.131,.813),ribs=(37,8,5),head=(0,-8,3),
                 fist_r=(.44,-.327,1.208),weapon=(-10,91,67),swing=(-12,-3,-4))
    hit=replace(aim,hips=(-17,10,0),ribs=(-23,22,4),head=(0,-3,2),
                waist=(0,.123,.795),boot_r=(.264,-.273,0,21,18),boot_l=(-.248,.546,0,-4,0),
                fist_r=(.045,.51,1.24),support=.35,weapon=(1,90,67),swing=(13,29,-8))
    out=replace(hit,ribs=(-14,13,0),waist=(0,.081,.85),fist_r=(.147,.223,1.164),
                support=.713,weapon=(-4,93,67),swing=(-5,-13,5))
    return key(f,[(0,p),(21,aim),(44,load),(56,load),(62,hit),(68,hit),(77,out),(89,p)])


def invoke(p,f):
    circle=replace(p,waist=(0,0,1.05),ribs=(28,-8,-7),head=(0,6,1),
                   fist_r=(.271,.489,1.477),fist_l=(-.132,.542,1.64),
                   weapon=(112,36,-47),swing=(0,-16,0))
    cast=replace(p,waist=(0,0,1.14),ribs=(13,-9,-5),head=(3,-12,0),
                 fist_r=(.702,.144,1.973),fist_l=(-.678,.561,1.793),
                 boot_r=(.231,-.12,.203,12,26),boot_l=(-.16,.081,.207,-16,21),
                 weapon=(33,8,-34),swing=(15,15,0))
    strike=replace(p,waist=(0,0,.834),ribs=(-33,25,9),head=(0,-4,4),
                   fist_r=(.447,.871,1.259),fist_l=(-.127,.654,.776),
                   weapon=(7,53,-24),swing=(-25,29,0))
    return key(f,[(0,p),(21,circle),(47,cast),(57,cast),(67,strike),(75,strike),(95,p)])
