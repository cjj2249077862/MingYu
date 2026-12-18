"""The temple duel. Forward overhead cut, carried cut, backhand and quake."""
from dataclasses import replace
from math import sin,cos,tau
from specter import key
from patrol import add, breathe, travel


def throne(p,f):
    # The title holds a different guard so the sword does not cover the lion.
    phase=f/144*tau
    a,b=sin(phase),cos(phase)
    return replace(p,waist=(.005*a,0,.97+.013*b),hips=(13,1,-4),
                   ribs=(17,-2+1.7*a,-5),head=(5,-7+a,1.1*b),plant=1,
                   fist_r=(.779,.392,1.644),fist_l=(-.536,.41,1.111+.043*a),
                   weapon=(43,135,66),swing=(7*a,2*b,-6*b),wheel=(3*b,-4+2*a,0))


def alert(p,wrath):
    if not wrath:return p
    return replace(p,waist=(.031,-.011,.897),ribs=(24,12,4),hips=(12,5,4),
                   fist_l=(-.267,.776,1.197),fist_r=(.771,.085,1.389),
                   weapon=(93,96,-11),boot_l=(-.338,.301,0,-4,0),
                   boot_r=(.416,-.232,0,36,0),wheel=(-9,-13,.26),flare=5)


def wait(p,f,wrath):
    phase=f/144
    a,b=sin(tau*phase),cos(tau*phase)
    q=breathe(alert(p,wrath),phase,'King')
    return replace(q,wheel=add(q.wheel,(2.1*a,1.9*b,.026*(1+b))),
                   swing=(5.4*a,3.1*b,4.8*b))


def move(p,f,wrath):
    phase=f/48
    a,b=sin(tau*phase),cos(tau*phase)
    q=travel(alert(p,wrath),phase,'King',0,1)
    return replace(q,weapon=add(q.weapon,(0,-11-2*b,0)),wheel=(4*a,-6*b,.291 if wrath else 0),
                   swing=(9*a,14+7*b,7*b),flare=2+3*b)


def hew(p,f,linked=False,low=False):
    a=alert(p,linked)
    load=replace(a,waist=(.036,-.083,.86),hips=(21,6,1),ribs=(35,14,4),head=(4,-4,3),
                 fist_r=(.854,.079,1.226),fist_l=(-.254,.631,1.321),weapon=(102,103,21),
                 boot_l=(-.394,.304,0,-6,0),boot_r=(.402,-.233,0,33,0),
                 swing=(19,3,-9),wheel=(13,-9,.093),flare=3)
    # Open across the shoulder before lifting. A steep early backswing
    # leaves the frame when the lion fights underneath the king.
    rise=replace(load,ribs=(41,1,4),head=(-8,-7,-3),fist_r=(.832,.133,1.834),
                 fist_l=(-.327,.726,1.472),weapon=(112,86,19),swing=(17,17,-12),wheel=(20,-13,.177))
    peak=replace(load,waist=(.047,-.102,.964),hips=(17,2,5),ribs=(27,-14,7),head=(-7,-6,-6),
                 fist_r=(.542,.191,2.153),fist_l=(-.221,.717,1.424),weapon=(68,55,21),
                 boot_l=(-.337,.17,.178,-4,23),boot_r=(.362,-.198,0,38,4),
                 swing=(7,-9,-13),wheel=(31,-18,.38),flare=5)
    if linked:
        peak=replace(peak,weapon=(86,77,84),ribs=(42,-11,11),fist_r=(.685,-.008,2.066),
                     fist_l=(-.171,.771,1.251),swing=(22,-19,-26),wheel=(44,-14,.523))
    draw=replace(peak,ribs=(11,-3,6),fist_r=(.678,.533,1.966),fist_l=(-.459,.529,1.213),
                 weapon=(53,57 if not linked else 70,32),swing=(-11,16,7))
    if low:
        # Keep the blade visible by turning it across the shoulder
        # by the back rail. Keep the original exact contact pose.
        load=replace(load,fist_r=(.784,.113,1.098),weapon=(115,110,11))
        rise=replace(rise,waist=(-.051,.023,.762),hips=(26,1,7),
                     fist_r=(.825,.045,1.288),weapon=(135,117,18))
        peak=replace(peak,waist=(-.071,-.069,.808),hips=(22,3,1),
                     ribs=(49,4,6),head=(-14,-9,-3),fist_r=(.889,.083,1.443),
                     fist_l=(-.188,.692,1.38),weapon=(144,117,18),
                     wheel=(36,-12,.334),swing=(11,-7,-12))
        if linked:
            peak=replace(peak,weapon=(150,119,67),fist_r=(.892,-.075,1.369),
                         ribs=(52,-6,11),wheel=(54,-19,.485))
        draw=replace(draw,waist=(-.013,.014,.847),ribs=(19,-7,6),fist_r=(.882,.467,1.677),
                     fist_l=(-.538,.377,1.105),weapon=(94,92,46))
    hit=replace(p,waist=(-.032,.138,.807),hips=(-23,11,-6),ribs=(-34,22,3),head=(-6,-4,9),
                fist_r=(.769,.712,1.444),fist_l=(-.716,.155,.941),
                elbow_r=(1,-.46,-.94),weapon=(-22.213,110.291,6),slide=-.00945,swing=(-42,34,11),
                boot_r=(.387,.494,0,5,1),boot_l=(-.288,-.29,0,-23,26),
                wheel=(55,8,.292),flare=10)
    mid=replace(draw,ribs=(-26,13,3),hips=(-3,7,0),waist=(0,.029,.9),
                boot_l=(-.30,-.11,.106,-16,21),boot_r=(.376,.311,.099,19,6),
                fist_r=(.70,.689,1.562),elbow_r=(1,-.46,-.94),weapon=(26,77,43))
    through=replace(hit,ribs=(-51,34,3),head=(-14,3,11),waist=(-.057,.128,.741),
                    fist_r=(.120,.866,.753),fist_l=(-.797,-.201,1.005),
                    elbow_r=(1,-.56,-.64),weapon=(-27,112,-11),slide=0,plant=1,wheel=(63,5,.143),swing=(-31,43,5),flare=8)
    if linked:
        hit=replace(hit,weapon=(-22.213,110.291,63))
        through=replace(through,weapon=(-49,96,72),fist_r=(.002,.913,.921),swing=(-31,34,6),
                        plant=0,ribs=(-63,18,1),wheel=(76,11,.364),flare=13)
    drift=replace(through,swing=(16,-18,-6),wheel=(34,-9,.058),flare=1)
    reset=replace(a,ribs=(-12,11,0),waist=(0,0,.856),fist_r=(.702,.48,1.113),
                  weapon=(14 if not linked else 45,112,24),swing=(25,9,-13),wheel=(5,4,.049))
    return key(f,[(0,a),(16,load),(32,rise),(46,peak),(60,peak),(62,draw),(64,mid),(66,hit),
                  (72,through),(81,drift),(94,reset),(111,a)])


def reverse(p,f):
    a=alert(p,True)
    start=hew(p,69.6,True)
    wind=replace(start,waist=(-.05,.06,.832),hips=(-36,6,-4),ribs=(-74,12,3),head=(-23,-3,8),
                 fist_r=(-.364,.623,1.357),fist_l=(-.443,-.354,1.069),weapon=(-117,68,62),
                 elbow_r=(.77,.15,-.89),elbow_l=(-.30,-1,-.7),swing=(-33,-17,12),wheel=(86,-8,.418))
    aim=replace(wind,waist=(-.063,.028,.783),ribs=(-67,10,4),head=(-21,-7,1),
                fist_r=(-.514,.58,1.633),weapon=(-101,66,71),swing=(27,-14,-16),
                wheel=(69,-13,.573))
    release=replace(aim,ribs=(-53,9,5),hips=(-27,4,3),fist_r=(-.27,.674,1.605),
                    weapon=(-56,85,74),swing=(31,-11,-21))
    hit=replace(a,waist=(.023,.116,.836),hips=(-12,3,2),ribs=(-16,9,6),head=(-4,-3,1),
                fist_r=(.305,.431,1.207),weapon=(-6.54,98.5,89),slide=.128,fist_l=(-.791,.134,1.122),elbow_l=(-.30,-1,-.7),
                boot_l=(-.361,.361,0,-6,0),boot_r=(.413,-.117,0,21,12),
                swing=(42,17,-25),wheel=(39,-6,.391),flare=12)
    pass_=replace(hit,hips=(22,1,1),ribs=(49,11,-3),head=(13,-2,-6),
                  fist_r=(.927,.395,1.422),weapon=(74,89,102),slide=.024,fist_l=(.043,.773,1.36),
                  swing=(51,22,-15),wheel=(6,11,.213))
    hold=replace(pass_,ribs=(57,19,5),head=(7,5,-6),fist_r=(.751,-.103,1.186),
                 weapon=(121,101,107),slide=0,swing=(-4,11,26),wheel=(-5,6,.153))
    return key(f,[(0,start),(12,wind),(25,aim),(29,aim),(32,release),(35,hit),
                  (42,pass_),(51,hold),(84,a)])


def quake(p,f,low=False):
    # Both hands rise vertically. The wheel fans out and closes as the tip
    # meets the floor. Damage is the existing circle, not a sword hit.
    brace=replace(p,waist=(0,-.02,.791),hips=(0,7,0),ribs=(7,12,2),head=(0,9,-4),
                  fist_l=(-.202,.616,1.228),fist_r=(.242,.583,1.317),
                  weapon=(19,107,29),swing=(5,19,13),wheel=(-26,-9,.161),
                  boot_l=(-.443,.108,0,-31,0),boot_r=(.454,.132,0,28,0),flare=5)
    gather=replace(brace,ribs=(8,1,5),head=(0,-9,0),waist=(0,0,.905),
                   fist_r=(.629,.472,1.793),fist_l=(-.625,.462,1.746),weapon=(58,47,29),
                   wheel=(-45,-12,.368),swing=(16,2,-7))
    high=replace(brace,waist=(0,0,1.099),hips=(0,-4,0),ribs=(1,-21,2),head=(0,-33,-1),
                 fist_r=(.329,.267,2.329),fist_l=(-.298,.294,2.316),
                 weapon=(0,11,16),swing=(7,-43,8),wheel=(-92,-34,.774),
                 boot_l=(-.302,.064,0,-27,33),boot_r=(.298,.076,0,26,32),flare=13)
    fall=replace(high,waist=(0,0,.872),hips=(-3,11,0),ribs=(-8,18,3),head=(0,12,0),
                 fist_r=(.251,.816,1.637),fist_l=(-.216,.859,1.628),
                 weapon=(-3,69,4),swing=(-4,-37,-3),wheel=(-116,-8,.913))
    if low:
        # Bend the knees and hold both hands in front of the forehead.
        gather=replace(gather,waist=(0,0,.756),ribs=(4,7,4),
                       fist_r=(.431,.559,1.435),fist_l=(-.428,.557,1.414),weapon=(8,52,18))
        high=replace(high,waist=(0,.014,.757),hips=(1,-6,0),ribs=(2,-13,3),head=(1,-24,0),
                     fist_r=(.156,.427,1.761),fist_l=(-.231,.446,1.736),weapon=(0,-36,11),
                     boot_l=(-.411,.205,0,-34,0),boot_r=(.418,.016,0,32,0))
        fall=replace(fall,waist=(0,.017,.738),ribs=(-4,7,2),fist_r=(.219,.759,1.499),
                     fist_l=(-.232,.762,1.434),weapon=(-3,53,9))
    hit=replace(brace,waist=(0,.005,.559),hips=(-6,10,3),ribs=(-14,51,7),head=(-4,26,6),
                fist_r=(.177,.783,.644),fist_l=(-.143,.829,.648),
                weapon=(-5.024,107.219,0),plant=1,slide=.042,swing=(-9,31,-4),wheel=(-149,21,.046),
                boot_l=(-.425,.146,0,-23,0),boot_r=(.471,.159,0,34,0),flare=5)
    ring=replace(hit,waist=(0,.043,.646),head=(0,-1,1),ribs=(-7,32,3),
                 fist_r=(.146,.772,.676),fist_l=(-.379,.702,.781),
                 swing=(7,-4,20),wheel=(-164,-8,.32),flare=7)
    reset=replace(p,waist=(0,0,.827),ribs=(-13,19,2),fist_r=(.563,.621,1.24),
                  weapon=(17,114,-3),swing=(-14,22,4),wheel=(-71,14,.146))
    return key(f,[(0,p),(21,brace),(41,gather),(62,high),(77,high),(81,fall),
                  (84,hit),(91,hit),(102,ring),(120,reset),(143,p)])
