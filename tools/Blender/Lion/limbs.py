"""Skinned limbs under the rigid vambrace, knuckle plates and shoes."""
from math import cos, sin
from geometry import V, X, Y, Z, turn
from harness import GILT, IRON, DARK, BLUED, RIDGE, GOLD, EDGE, SUN, OXIDE
from skeleton import leg, arm, SIDES

GLOVE, HIDE, BIND = 0x27202f, 0x312633, 0x493747


def stroke(p, q):
    return (Z.rotation_difference((p-q).normalized())).to_matrix()


def legs(m):
    for s,side in SIDES:
        hip,knee,ankle = leg(s)
        thigh,shin,boot = 'Thigh_'+side,'Shin_'+side,'Boot_'+side
        m.local(knee,stroke(hip,knee))
        # Upper folds are shared with the hip, the lower two with the knee.
        m.lathe(lambda i,_: {0:{shin:.48,thigh:.52}, 1:{thigh:.78,shin:.22},
                              6:{thigh:.72,'Hips':.28}}.get(i,thigh),
                [(-.115,.113,.131),(-.06,.144,.132),(.04,.157,.166),(.114,.151,.168),
                 (.192,.17,.17),(.392,.164,.177),(.521,.154,.18)],
                [DARK,BLUED,0x292434,0x322a3d,0x302934,0x292437],11,11)
        m.local(ankle,stroke(knee,ankle))
        m.lathe(shin,[(-.019,.091,.102),(.108,.097,.098),(.238,.122,.129),
                      (.302,.117,.128),(.345,.105,.111),(.447,.111,.127)],
                [DARK,0x302b3c,HIDE,DARK,0x24202c],IRON,10)
        for h,w in [(.073,.123),(.222,.138)]:
            m.lathe(shin,[(h-.019,w-.006,w),(h-.012,w,w+.008),(h+.016,w,w+.008),
                          (h+.023,w-.004,w+.004)], [OXIDE,0xd18c42,SUN],GILT,12)
        # A square toe with separate outsole, brass welt and bevelled instep.
        m.local((ankle.x,ankle.y,0),turn(Z,-.094*s))
        m.lathe(boot,[(.004,.13,.204,.073),(.017,.138,.219,.077),
                      (.046,.138,.219,.077),(.076,.131,.215,.076),(.116,.127,.196,.063),
                      (.158,.122,.161,.03),(.174,.109,.11),(.209,.107,.102)],
                [0x100f1a,0x1a1823,0x382d32,HIDE,0x302835,0x453643,DARK],IRON,12,shape=.42)
        m.lathe(boot,[(.033,.135,.216,.074),(.047,.14,.222,.076),(.068,.139,.22,.076),
                      (.071,.13,.214,.074)], [OXIDE,EDGE,GOLD],GILT,12,shape=.42)
        m.box(boot,(0,.114,.141),(.233,.046,.051),DARK,IRON,.21,turn(X,-.266))
        m.box(boot,(0,.107,.166),(.172,.046,.024),EDGE,GILT,.22,turn(X,-.266))
    m.local()


def arms(m):
    for s,side in SIDES:
        shoulder,elbow,wrist = arm(s)
        upper,fore,hand = 'Upper_'+side,'Fore_'+side,'Hand_'+side
        m.local(elbow,stroke(shoulder,elbow))
        m.lathe(lambda i,_: {0:{upper:.5,fore:.5},1:{upper:.78,fore:.22},
                              6:{upper:.75,'Shoulder_'+side:.25}}.get(i,upper),
                [(-.055,.097,.102),(.005,.105,.112),(.121,.111,.123),(.130,.136,.139),
                 (.169,.141,.144),(.306,.139,.151),(.393,.113,.137)],
                [0xaf5a34,0xc07443,DARK,0x473849,DARK,BLUED],11,12)
        m.gem(upper,(0,.016,.335),(.134,.148,.146),DARK,IRON,10,6)
        m.local(wrist,stroke(elbow,wrist))
        m.lathe(fore,[(-.024,.075,.072),(.066,.076,.074),(.241,.108,.106),(.323,.094,.099),(.375,.082,.079)],
                [GLOVE,BIND,HIDE,0xb16842],IRON,11)
        if s>0:
            m.lathe(fore,[(.003,.096,.094),(.027,.104,.105),(.067,.099,.099),
                          (.232,.13,.133),(.246,.144,.147),(.303,.143,.144),(.331,.116,.121)],
                    [GOLD,OXIDE,0xce7931,EDGE,GOLD,SUN],GILT,10,phase=.30)
            # Long ridges along the facets of the bracer.
            for u in [-.82,.71,2.36]:
                axis = V((cos(u),sin(u),0))
                m.tube(fore,axis*.086+Z*.061,axis*.133+Z*.231,.013,SUN,GILT,5,tip=.017)
            m.gem(fore,(0,0,.33),(.102,.1,.101),EDGE,GILT,10,6)
        else:
            for k in range(4):
                a,w = .033+.067*k, .092+.012*k
                m.lathe(fore,[(a-.015,w-.009,w-.014),(a+.039,w+.007,w+.007),
                              (a+.053,w+.015,w+.015),(a+.068,w,w)],
                        [0x302637,0x413748,0x231c2c],IRON,10)
        m.local(wrist)
        # Fists close around grip locators, distinct thumb and curled phalanges.
        finish = GILT if s>0 else IRON
        palm,tip,crease = (GOLD,0xf8b650,OXIDE) if s>0 else (GLOVE,0x3e3345,0x191521)
        m.lathe(hand,[(-.154,.071,.081,.009),(-.107,.089,.11,.002),(-.043,.093,.099,.001),
                      (.028,.065,.076)], [crease,palm,palm],finish,10,shape=.54)
        for i in range(4):
            f = .070-i*.046
            h = -.133 + (.017 if i==3 else 0)
            m.box(hand,(.052*s,f,h+.016),(.097,.041,.075),palm,finish,.32)
            m.box(hand,(.004*s,f,h-.023),(.102,.041,.041),tip,finish,.29)
            m.gem(hand,(.089*s,f,h+.039),(.018,.019,.019),tip,finish,7,4)
        m.tube(hand,(-.052*s,.082,-.051),(-.082*s,.013,-.132),
               .041,palm,finish,8,tip=.036,edge=.009)
        m.gem(hand,(-.067*s,.074,-.071),(.042,.039,.044),tip,finish,7,4)
    m.local()
