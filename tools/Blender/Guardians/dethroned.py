"""Heavy reactions, broken stance, recovery and the king's last bow."""
from math import sin,cos,tau
from dataclasses import replace
from specter import key
from judgment import hew,reverse
from patrol import add


def repel(p,f,second=False):
    start=reverse(p,35) if second else hew(p,66)
    block=replace(start,waist=(.018,-.046,.894),hips=(3,1,-1),ribs=(13,-12,-4),
                  head=(-8,-18,-4),fist_r=(.696,.427,1.928),
                  fist_l=(-.814,.073,1.056),weapon=(63,61,24),
                  swing=(42,-2,17),wheel=(21,-23,.449),slide=0)
    if second:
        block=replace(block,hips=(-34,4,1),ribs=(-49,-5,6),head=(-16,-8,11),
                      fist_r=(-.173,.672,1.782),fist_l=(-.583,-.241,.935),
                      weapon=(-77,43,65),swing=(-28,-8,14))
    drag=replace(block,waist=(0,-.094,.877),ribs=add(block.ribs,(12,8,4)),
                 head=(-8,-7,3),weapon=add(block.weapon,(9,-11,4)),
                 swing=(4,-33,7),wheel=(13,-1,.206))
    return key(f,[(0,start),(4,block),(11,drag),(23,p)])


def recoil_pose(p,gold):
    a=replace(p,ribs=(19,-17,-7),hips=(11,-7,-1),waist=(.014,-.076,.911),
              head=(-9,-17,-6),fist_r=(.841,.359,1.593),fist_l=(-.774,.113,1.416),
              weapon=(82,78,29),swing=(-16,2,-24),wheel=(-6,-23,.213),
              boot_r=(.416,.004,0,38,0),boot_l=(-.309,-.33,0,-16,8),flare=5)
    if gold:
        a=replace(a,ribs=(29,-34,-17),hips=(13,-8,-6),head=(2,-36,-7),
                  fist_r=(.907,.063,1.762),fist_l=(-.686,.024,1.826),
                  weapon=(79,62,42),swing=(-36,-17,-32),wheel=(16,-32,.874),
                  boot_r=(.481,.13,.136,23,-12),flare=11)
    return a


def echo(p,f,gold):
    high=recoil_pose(p,gold)
    start=p.toward(high,.74)
    drag=replace(high,waist=(.067,-.132,.822),head=(11,-6,6),
                 ribs=add(high.ribs,(6,22,6)),swing=(4,-44,-18),wheel=(-31,-13,.561))
    sink=replace(p,waist=(.046,-.078,.746),hips=(13,7,7),ribs=(23,18,7),
                 fist_r=(.721,.124,.969),weapon=(71,111,-19),head=(-14,11,-9),
                 swing=(31,5,24),wheel=(-18,4,.223),flare=5)
    return key(f,[(0,start),(4,high),(8,drag),(14,sink),(21,p)])


def kneel(p,t=0):
    a=sin(tau*t)
    b=cos(tau*t)
    return replace(p,waist=(-.059,-.041,.573),hips=(7,8,-6),
                   ribs=(2,39+2.6*a,11),head=(7+3*a,37+4*b,9),
                   fist_r=(.669,.564,.446),fist_l=(-.368,.547,.575),
                   elbow_r=(.87,-.47,-.09),elbow_l=(-.87,-.16,.03),
                   boot_r=(.223,-.38,0,-18,75),boot_l=(-.385,.317,0,-15,0),
                   weapon=(29,109,64),plant=1,swing=(5*a,23+5*b,9),
                   wheel=(-21+4*b,18+2*a,1.27+.058*a),flare=9)


def sink(p,f,heavy):
    first=echo(p,0,True) if heavy else replace(p,waist=(0,.07,.893),ribs=(-19,6,3),
                                               weapon=(12,99,7),fist_r=(.472,.651,1.244))
    hit=replace(recoil_pose(p,heavy),wheel=(29,-31,.932))
    load=replace(p,waist=(-.078,-.064,.774),hips=(5,8,-8),ribs=(24,-6,-8),
                 head=(11,-13,9),fist_r=(.843,.194,1.194),fist_l=(-.671,.313,1.239),
                 elbow_r=(.91,-.55,-.26),weapon=(79,82,41),
                 boot_r=(.401,-.365,.073,19,37),boot_l=(-.366,.283,0,-11,0),
                 swing=(14,-16,9),wheel=(61,-22,1.255),flare=9)
    falling=replace(load,waist=(-.051,-.052,.634),ribs=(13,13,3),head=(4,8,6),
                    boot_r=(.261,-.41,0,-10,63),fist_r=(.834,.32,.934),
                    fist_l=(-.467,.509,.916),weapon=(49,94,57),
                    wheel=(29,-5,1.517),swing=(31,11,4),flare=14)
    # Keep the point clear until the exact sword-drop event at 300 ms.
    last=replace(falling.toward(kneel(p),.79),weapon=(33,98,63),plant=.12)
    return key(f,[(0,first),(4,hit),(10,load),(14,falling),(17,last),(18,kneel(p))])


def rise(p,f):
    look=replace(kneel(p),ribs=(4,29,5),head=(1,4,-3),
                 swing=(2,-9,11),wheel=(-9,4,.893))
    stand=replace(p,waist=(-.049,0,.797),hips=(9,11,7),ribs=(6,27,9),
                  boot_r=(.33,-.159,.096,21,31),boot_l=(-.375,.297,0,-16,0),
                  fist_r=(.606,.594,.791),fist_l=(-.593,.331,.866),
                  weapon=(42,104,41),plant=1,swing=(-13,24,-11),wheel=(14,-14,.321))
    return key(f,[(0,kneel(p)),(6,look),(12,stand),(19,p)])


def last_bow(p,f):
    a=replace(recoil_pose(p,True),wheel=(46,-31,1.159))
    b=replace(kneel(p),waist=(-.075,-.028,.51),head=(9,3,7),ribs=(3,19,8),
              weapon=(53,113,11),wheel=(74,4,1.783),flare=13)
    end=replace(b,waist=(0,0,.438),hips=(9,19,3),ribs=(12,66,4),head=(7,68,21),
                fist_r=(.781,.479,.216),fist_l=(-.386,.609,.167),weapon=(21,94,78),
                boot_l=(-.288,-.391,0,21,66),swing=(21,-16,14),wheel=(103,49,2.446))
    return key(f,[(0,p.toward(a,.57)),(6,a),(17,b),(24,end),(31,replace(end,wheel=(137,65,3.4)))])
