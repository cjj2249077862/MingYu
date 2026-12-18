"""Body shells, flexible lining, articulated boots, hands and sleeves."""
import skeleton as sk
from forge import *


def coat(g,hues,width=1.,depth=1.,neck=BLACK):
    def joint(i,j):
        return ('Hips',{'Hips':.41,'Spine':.59},'Spine',
                {'Spine':.48,'Chest':.52},'Chest','Chest','Chest')[i]
    g.lathe(joint,[(z,w*width,d*depth) for z,w,d in
            [(1.012,.253,.205),(1.142,.228,.161),(1.255,.239,.179),
             (1.353,.289,.211),(1.474,.356,.209),(1.583,.344,.178),(1.66,.197,.164)]],
            hues,SILK,10,shape=.77)
    g.tube('Neck',(0,0,1.582),(0,0,1.86),.126 if neck==CHALK else .145,neck,INK,8)


def belt(g,main,metal,width=1.,gem=False):
    y=.221*width
    for z,h,color,finish in [(1.086,.176,main,SILK),(1.109,.083,BLACK,INK)]:
        g.band('Hips',z,.292*width,y,h,color,finish)
    if gem:
        g.hoop('Hips',(0,y+.022,1.111),X,Z,.09,.024,metal)
        g.bead('Hips',(0,y+.017,1.111),.069,PLUM,IRON)
    else:
        g.box('Hips',(0,y,1.109),(.2,.053,.121),metal,METAL,.23)
        g.box('Hips',(0,y+.03,1.109),(.139,.02,.078),main,IRON,.09)


def legs(g, pants, shoe, metal, bulk=1, shin=TIN):
    for s,side in SIDES:
        hip,knee,ankle=sk.leg(s)
        a,b='Thigh_'+side,'Shin_'+side
        g.sweep(a,[(*hip,.149*bulk,.151*bulk),(*hip.lerp(knee,.58),.17*bulk,.172*bulk),
                   (*hip.lerp(knee,.88),.138*bulk,.142*bulk),
                   (*(knee-Z*.046),.108*bulk,.103*bulk)], [pants,pants,BLACK],SILK,X,8,.86)
        g.tube(b,knee+.044*Z,ankle,.105*bulk,COAL,INK,8,tip=.087*bulk)
        g.tube(b,knee.lerp(ankle,.153),ankle.lerp(knee,.239),.134*bulk,shin,IRON,8,tip=.102*bulk)
        for t in (.141,.77):
            top=knee.lerp(ankle,t-.054)
            g.tube(b,top,knee.lerp(ankle,t+.033),(.156-t*.041)*bulk,metal,METAL,8)
        g.local(ankle-.146*Z)
        g.boot(side,shoe,metal,bulk)
        g.local()


def arms(g,robe,glove,metal,bulk=1.,bare=False,gauntlet=False,open_left=False):
    for s,side in SIDES:
        a='Upper_'+side
        b='Fore_'+side
        c='Hand_'+side
        shoulder,elbow,wrist=sk.arm(s)
        g.sweep(a,[(*(shoulder+Z*.019),.129*bulk,.135*bulk),(*shoulder.lerp(elbow,.45),.145*bulk,.124*bulk),
                   (*shoulder.lerp(elbow,.79),.106*bulk,.115*bulk),(*(elbow-Z*.044),.089*bulk,.10*bulk)],
                [robe,robe,COAL],SILK,X,7)
        g.tube(b,elbow+Z*.032,wrist-Z*.036,.099*bulk,glove,IRON,8,tip=.075*bulk)
        g.tube(b,elbow.lerp(wrist,.186),elbow.lerp(wrist,.882),.124*bulk,
               robe if gauntlet else COAL,IRON,8,tip=.103*bulk)
        for start,end in [(.156,.301),(.79,.893)]:
            g.tube(b,elbow.lerp(wrist,start),elbow.lerp(wrist,end),
                   (.14-start*.028)*bulk,metal,METAL,8)
        if bare:
            g.tube(a,shoulder.lerp(elbow,.52),shoulder.lerp(elbow,.653),.149*bulk,metal,METAL,7)
        origin=wrist-Z*.093
        g.local(origin)
        g.lathe(c,[(-.109*bulk,.086*bulk,.076*bulk),(-.063*bulk,.105*bulk,.104*bulk),
                   (.067*bulk,.102*bulk,.104*bulk),(.127*bulk,.07*bulk,.083*bulk)], [BLACK,glove,glove],
                INK,7,shape=.65)
        g.sweep(c,[(-s*.059,.011,.073,.046,.05),(-s*.101,.091,.009,.047,.044),
                   (-s*.052,.123,-.039,.033,.032)],COAL,IRON,X,5)
        for j in range(3):
            if s<0 and open_left:
                x=.059*(j-1)
                g.sweep(c,[(x,.043,-.059,.035,.04),(x*1.54,.037,-.149-.032*(j%2),.028,.029),
                           (x*1.68,.086,-.206,.011,.01)],glove,INK,X,5)
            else:
                x=(j-1)*.059*bulk
                g.tube(c,(x,.087*bulk,.038*bulk),(x,.08*bulk,-.086*bulk),.037*bulk,
                       COAL,INK,5,tip=.032*bulk)
        g.local()


def pad(g,s,side,level,base,trim,mult=1.,stud=True):
    shoulder=sk.arm(s)[0]
    j='Pauldron_'+side
    g.local(shoulder+V((s*.084,0,-.094*level))*mult,turn(Y,s*(.431-.052*level)))
    a=(.216-level*.018)*mult
    b=(.237-level*.009)*mult
    g.lathe(j,[(-.04,a,b),(-.015,a*1.026,b*1.014),(.082,a*.862,b*.858),(.126,a*.545,b*.501)],
            [trim,base,base],IRON,8,phase=pi/8,shape=.65)
    if stud:
        for f in (-1,1):
            g.rivet(j,(s*a*.46,f*b*.948,.034),.034*mult,GILT,Y*f)
    g.local()


def skirt(g,base,trim,height=.47,width=1.,count=8,stud=True,bands=1):
    for i in range(count):
        a=(i+.5)*tau/count
        s=1 if sin(a)>0 else -1
        u=V((sin(a),cos(a),0))
        v=V((cos(a),-sin(a),0))
        leg='Thigh_R' if s==1 else 'Thigh_L'
        def joints(row,point):
            t=.34*row/3
            return {'Hips':1-t,leg:t}
        for band in reversed(range(bands)):
            t=band/bands
            r=V((.265*u.x,.2*u.y,0))*width + u*t*.165
            root=r+Z*(1.066-t*height)
            a0=(.254*width+.16*t)*pi/count
            a1=a0+(.183/bands)*pi/count
            g.panel(joints,root,u,v,a0,a1,height/bands+.033,.161/bands,
                    [base,base,trim],.018)
            if stud:
                g.rivet(leg if band>1 else 'Hips',root+u*(.059+.092/bands)-Z*.086,.025,GOLD,u)


def imp(g):
    coat(g,[BLACK,PLUM,0x663258,0x71305b,PLUM,BLACK])
    legs(g,BLACK,COAL,BRASS,.92,COAL)
    belt(g,0x582137,GOLD)
    arms(g,0x563155,COAL,BRASS,.94,True,open_left=True)
    skirt(g,0x763754,WINE,.206,1.02,8,False)
    g.lathe('Hips',[(.811,.381,.306),(1.067,.241,.223)],0x55213a,SILK,10)
    pad(g,1,'R',0,0x9f653e,GOLD,1.03)
    pad(g,1,'R',1,0x815038,GOLD,1.02)
    g.local(V(sk.arm(1)[0])+V((.091,0,.022)),turn(Y,.53))
    for s in (-1,1):
        for k in range(2):
            offset=(k-.34)*.15
            g.box('Pauldron_R',(offset,s*(.186-.008*k),.069),(.145,.101,.064),0xaf713c,METAL,.23)
            g.rivet('Pauldron_R',(offset,s*.19,.108),.031,GILT,Z)
    g.local()
    for s,side in SIDES:
        knee,ankle=sk.leg(s)[1:]
        for k in (.39,.65):
            g.tube('Shin_'+side,knee.lerp(ankle,k),knee.lerp(ankle,k+.077),
                   .122 if k<.5 else .112,0x84542f,METAL,8)
        shoulder,elbow,wrist=sk.arm(s)
        g.tube('Fore_'+side,elbow.lerp(wrist,.54),elbow.lerp(wrist,.63),.122,0x543751,IRON,8)
    g.lathe('Chest',[(1.467,.228,.21,.041),(1.604,.376,.321),
            (1.727,.341,.334),(1.775,.28,.243)], [WINE,RED,WINE],SILK,9)
    g.relief('Chest',[(-.29,1.647),(.02,1.561,.03),(.277,1.699),(.067,1.408,.024)],.227,.06,WINE,SILK)
    for s in (-1,1):
        g.sweep('Fly',[(s*.158,-.124,1.569,.184,.047),(s*.253,-.35,1.213,.23,.043),
                       (s*.34,-.53,.832,.211,.036),(s*.495,-.758,.494,.021,.014)],
                [0x462438,0x43213c,0x33172e],SILK,X,5,.5)
        g.sweep('Fly',[(0,-.226,1.677,.078,.05),(.08*s,-.465,1.716,.094,.034),
                       (.115*s,-.706,1.636+.127*s,.087,.03),
                       (.42*s,-1.117,1.536+.16*s,.006,.007)], [RED,WINE,RED], SILK,X,5,.58)


def watch(g):
    navy,deep=0x294466,0x203249
    coat(g,[BLACK,navy,navy,deep,navy,COAL],1.12,1.12)
    legs(g,0x202035,COAL,BRASS,1.07,deep)
    arms(g,deep,COAL,TIN,1.04)
    for s,side in SIDES:
        pad(g,s,side,0,0x383850,TIN,1.12)
        pad(g,s,side,1,navy,STEEL)
        g.local(sk.arm(s)[0]+V((s*.084,0,0))*1.12,turn(Y,s*.431))
        g.lathe('Pauldron_'+side,[(-.045,.249,.269),(-.015,.254,.275)],TIN,IRON,8,phase=pi/8,shape=.67)
        g.local()
        for k in range(2):
            g.rivet('Chest',(s*.165,.213,1.306+.126*k),.034,GILT)
    for s in (-1,1):
        g.chain('Chest',[(s*.283,.121,1.33),(s*.215,.18,1.29),(0,.226,1.244)],.026,TIN,IRON,5)
        g.sweep('Chest',[(s*.013,.196,1.421,.023,.026),(s*.158,.258,1.57,.071,.049),
                    (s*.274,.018,1.736,.069,.05)],0x1f182c,INK,X,5)
    g.lathe('Chest',[(1.451,.234,.21),(1.596,.36,.282),(1.709,.295,.233)], [BLACK,COAL],INK,9)
    skirt(g,navy,TIN,.478,1.13,8,True,2)
    belt(g,BRASS,GOLD,1.13)
    g.lathe('Hips',[(.597,.374,.29),(.961,.317,.244)],BLACK,INK,9)


def diviner(g):
    coat(g,[PLUM,PLUM,PLUM,0x643671,0x421c4e,0x492355],.92,.93)
    belt(g,0xa42751,GOLD,1.01,True)
    arms(g,PLUM,COAL,BRASS,.88,open_left=True)
    g.lathe('Chest',[(1.347,.157,.20),(1.596,.354,.286),(1.779,.221,.196)],
            [0x511e5b,0x4c2256],SILK,8)
    for s,side in SIDES:
        g.sweep('Chest',[(.001,.237,1.248,.01,.016),(.105*s,.224,1.481,.04,.027),
                        (.267*s,.061,1.665,.052,.03)],BRASS,METAL,X,5)
        g.sweep('Fore_'+side,[(*sk.arm(s)[1],.13,.14),
                         (.531*s,-.002,1.081,.173,.179),(.558*s,.07,.952,.211,.216),
                         (.555*s,.087,.912,.216,.22),(.555*s,.087,.904,.178,.187),
                         (.555*s,.067,.879,.155,.153)], [0x53245d,PLUM,GILT,GOLD,0x21152d],SILK,X,8)
        cuff='Cuff_'+side
        g.sweep(cuff,[(.546*s,.07,.967,.16,.104),(.573*s,.014,.83,.183,.097),
                      (.61*s,.009,.566,.153,.072),(.69*s,-.102,.206,.014,.03)],
                [PLUM,0x552465,0x3d1b47],SILK,X,6,.54)
        g.sweep(cuff,[(.647*s,.133,.898,.029,.022),(.719*s,.071,.799,.024,.019),
                      (.746*s,.044,.563,.017,.017),(.721*s,-.076,.28,.009,.011)],GOLD,METAL,X,4)
        g.sweep('Hips',[(s*.044,.243,1.005,.046,.022),(s*.059,.312,.774,.054,.018),
                 (s*.096,.398,.465+.079*s,.051,.011)],0x982542,SILK,X,5)
    for i in range(10):
        a=(i+.5)*tau/10
        u=V((sin(a),cos(a),0))
        v=V((cos(a),-sin(a),0))
        h=.538+.076*(i%3)+.087*(1-u.y)
        root=V((u.x*.247,u.y*.193,1.045))
        g.panel('Hips',root,u,v,.092,.153,h,.218,[PLUM,0x612571,0x883977],.133)
        g.sweep('Thigh_R' if u.x>0 else 'Thigh_L',
                [(*(root-Z*.112),.133,.037),(*(root+u*.11-Z*.482),.138,.049),
                 (*(root+u*.175-Z*(.892+.047*(i%3))-Y*.17),.01,.012)],
                0x361b4c,SILK,v,5)
