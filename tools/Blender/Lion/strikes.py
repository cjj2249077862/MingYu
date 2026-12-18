"""Combat poses. These curves have no root motion and never trigger a hit."""
from math import sin, cos, pi
from posing import Pose, ease, lerp, clamp
from movement import idle, brace


def sweep(t, hand):
    first = hand>0
    sweep_end = .29 if first else .244
    wind = ease(0,.077,t)
    release = ease(.275 if first else .242,.365,t)
    sweep_phase = ease(.07,sweep_end,t)
    reach = sin(pi*sweep_phase)
    # The shoulder leads the long chain. Let the feet start the turn before the chest.
    angle = lerp(-1.76,1.74,ease(.07,sweep_end,t+.018))*hand
    rotation = lerp(-1,1,ease(.045,sweep_end-.011,t))*hand
    early = lerp(-1,1,ease(.024,sweep_end-.043,t))*hand
    a = angle*.77+.10
    h = lerp(1.214,.717,sweep_phase) if first else lerp(.717,1.247,sweep_phase)
    p = Pose(waist=(.117*early,.058*reach,.795-.039*reach),hips=(early*32,12,4*early),
             ribs=(rotation*63-24,17+4*reach,-hand*7+rotation*4),
             head=(rotation*21,2,-hand*4),boot_r=(.369,.524,0,16,-3*early),
             boot_l=(-.366,-.53,0,-47,9*reach),fist_r=(.944*sin(a),.964*cos(a)+.11,h),
             fist_l=(-.89*cos(rotation*.67),-.106-.42*rotation,1.157-.111*rotation),
             elbow_r=(.97,-.49,-1),elbow_l=(-.14,-1,-.4),
             cloth=(-22*rotation+hand*51,7,1.15,t*2.6),flare=.92)
    rest = idle(0)
    # Let the returning palm and ribbons finish to the side, ready for the next link.
    rest.fist_r = (.706 if first else .054,.454 if first else .55,.973)
    rest.ribs = (hand*28-10,8,-3)
    rest.cloth = (hand*23,-14,.63,t*2.6)
    return idle(0).toward(p,wind).toward(rest,release)


def charge(t):
    power = ease(.055,.70,t)
    wind = ease(0,.19,t)
    p = Pose(waist=(-.105,-.046,.84-.057*power),hips=(-28,7,-4),
        ribs=(-56,-5*power,-11),head=(-7,-5,0),
        boot_r=(.43,-.307,0,26,0),boot_l=(-.418,.29,0,-18,0),
        fist_r=(-.257,.384,1.518+.535*power),fist_l=(-.547,.234,1.371+.309*power),
        elbow_r=(.63,.89,-.21),elbow_l=(-1,.25,-.6),
        cloth=(50,2+12*power,1.08,t*1.7),flare=.55)
    return idle(0).toward(p,wind)


def hold(t):
    p = charge(.7)
    phase = 2*pi*t/.8
    p.ribs=(-56+1.8*sin(phase),-5-1.6*sin(phase),-11)
    p.fist_r=(-.257,.384,2.053+.024*sin(phase))
    p.cloth=(50,14,1.08,.7*1.7+t/.8)
    return p


def slam(t,heavy):
    contact, end = (.22,.54) if heavy else (.26,.52)
    apex = contact - (.132 if heavy else .121)
    wind = ease(0,apex,t)
    fall = clamp((t-apex)/(contact-apex))**2
    rest = ease(contact+.071,end,t)
    start = charge(.70) if heavy else sweep(.36,-1)
    # In the finisher the game adds the old ballistic jump to the model root.
    up = Pose(waist=(.013,-.033,1.022),hips=(2,-6,0),ribs=(-16,-18,1),head=(0,-12,0),
         boot_r=(.326,-.304,.045 if heavy else .124,15,26),
         boot_l=(-.275,.248,0 if heavy else .187,-8,9 if heavy else -6),
         fist_r=(.145,.213,2.287),fist_l=(-.152,.208,2.249),
         elbow_r=(1,.32,-.3),elbow_l=(-1,.32,-.3),cloth=(9,-36,1.2,t*2),flare=.72)
    hit = Pose(waist=(-.058,-.138,.674),hips=(-13,23,-6),ribs=(-29,54,2),head=(-3,19,-1),
         boot_r=(.367,-.793,0,30,22),boot_l=(-.253,.479,0,0,0),
         fist_r=(.101,.89,.858),fist_l=(-.96,-.249,1.031),
         elbow_r=(1,-.6,-.64),elbow_l=(-.14,-1,-.39),
         cloth=(22,24,1.25,t*2.2),flare=1)
    p = start.toward(up,wind).toward(hit,fall).toward(idle(0),rest)
    p.cloth = (*p.cloth[:3],t*2.2)
    return p


def pull(t):
    extend = ease(.006,.147,t)
    yank = ease(.153,.235,t)
    recover = ease(.228,.31,t)
    p = Pose(waist=(-.038,.087,.81),hips=(-9,17,0),ribs=(-41,36,7),head=(-2,7,-2),
         boot_r=(.296,-.387,0,16,14),boot_l=(-.336,.441,0,-9,0),
         fist_r=(.028,1.176,.926),fist_l=(-.675,-.016,1.112),
         elbow_r=(.96,-.22,-.66),cloth=(32,-4,1,t*2.6),flare=.82)
    back = Pose(waist=(.084,-.166,.79),hips=(26,0,6),ribs=(47,-21,7),head=(4,-2,4),
          boot_r=(.322,-.46,0,23,0),boot_l=(-.353,.414,0,-6,-12),
          fist_r=(.502,.138,1.004),fist_l=(-.082,.438,1.072),
          cloth=(-14,-4,1,t*2.6),flare=.54)
    return idle(0).toward(p,extend).toward(back,yank).toward(idle(0),recover)


def punch(t,kind):
    counter, big = kind=='Counter', kind=='Toll'
    contact = .15 if counter else .35 if big else .20
    end = .62 if big else .42
    set_time = .083 if counter else contact-.086
    wind = ease(0,set_time,t)
    drive = clamp((t-.067)/(.15-.067))**2 if counter else ease(contact-.088,contact,t)
    ease_out = ease(contact+(.044 if counter else .052),end,t)
    start = brace(0) if counter else idle(0)
    load = Pose(waist=(.078,-.106,.758 if big else .807),
         hips=(31,5,5),ribs=(59 if big else 45,-4,9),head=(5,-5,1),
         boot_r=(.438,-.409,0,43,0),boot_l=(-.325,.307,.071,-7,13),
         fist_r=(.694,-.444 if big else -.354,1.231),fist_l=(-.037,.736,1.347),
         elbow_r=(.881,-1,.27),elbow_l=(-1,-.64,-.6),
         cloth=(-34,5,1.09,t*2.2),flare=.89)
    # Left hand on the suspension ring, right knuckles meet the near wall of the bell.
    follow = ease(contact,contact+.05,t) if counter else 0
    hit = Pose(waist=(.015,-.244+.135*follow,.855),hips=(5,6,-2),ribs=(8-17*follow,7,-7),head=(-2,5,-3),
         boot_r=(.377,-.62,0,28,18),boot_l=(-.308,.294,0,-8,0),
         fist_r=(.146,.298+.25*follow,.923),fist_l=(-.13,.59+.23*follow,1.345),
         elbow_r=(.94,-.89,.35),elbow_l=(-1,-.46,-.39),
         cloth=(41,17,1.16,t*2.2),flare=.98)
    p = start.toward(load,wind).toward(hit,drive).toward(idle(0),ease_out)
    p.cloth = (*p.cloth[:3],t*2.2)
    return p
