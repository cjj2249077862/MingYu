"""Dao Ma Dan-inspired stage costume, detachable headdress and water sleeves."""
from forge import *
import garments as clothes
import skeleton as sk

H='Head'
CLARET=0x691a3b
ROSE,BLOSSOM,FUCHSIA=0xe62d59,0xff6178,0xa42147
MOSS,APPLE,CELADON=0x184e42,0x388f74,0x96e2bb
CREAM=0xffddb1
HAIR=0x1c1426


def plum(g,j,c,r,hue,stone):
    for i in range(6):
        a=tau*i/6
        g.gem(j,V(c)+V((sin(a),0,cos(a)))*r*.61,(.34*r,.36*r,r*.51),
              hue,METAL,6,3,rot=turn(Y,a))
    g.bead(j,V(c)+Y*r*.41,r*.474,stone,PORCELAIN,8)


def face(g):
    g.lathe(H,[(1.743,.182,.172,-.068),(1.867,.236,.221,-.038),
               (2.086,.241,.222,-.044),(2.209,.181,.184,-.041),
               (2.269,.097,.116,-.093)],HAIR,INK,12)
    g.lathe(H,[(1.731,.029,.029,.206),(1.781,.085,.091,.168),
               (1.868,.153,.153,.118),(1.973,.188,.17,.103),
               (2.104,.191,.161,.083),(2.179,.129,.126,.058)],
            [CHALK,IVORY,PEARL,PEARL,IVORY],PORCELAIN,12,shape=.83)
    g.relief(H,[(-.014,1.922),(.014,1.922),(.026,1.85),
                (0,1.839),(-.026,1.85)],.262,.038,CHALK,PORCELAIN,.71)
    g.relief(H,[(-.046,1.818),(-.012,1.824),(0,1.819),(.012,1.824),(.046,1.818),
                (0,1.794)],.259,.016,0x981437,PORCELAIN,.31)
    g.relief(H,[(-.078,2.121),(.089,2.109),(.016,2.004)],.256,.013,HAIR,INK,.15)
    for s in (-1,1):
        g.local((0,.296,1.931),turn(Z,-s*.314))
        def brush(outline,y,d,hue):
            g.relief(H,[(x*s,z) for x,z in outline],y,d,hue,PORCELAIN)
        brush([(.026,-.034),(.064,.05),(.151,.101),(.192,.157),(.168,.028),
               (.109,-.048),(.039,-.033)],-.044,.061,ROSE)
        brush([(.023,-.031),(.066,.017),(.143,.039),(.183,.072),(.147,.003),
               (.101,-.026)],.018,.009,SHADOW)
        brush([(.043,.053),(.118,.13),(.172,.151),(.146,.123)],-.033,.038,BLACK)
        g.local()
        g.sweep(H,[(s*.119,.129,2.159,.073,.067),(s*.181,.12,2.037,.072,.076),
                   (s*.197,.099,1.872,.058,.074),(s*.234,.054,1.756,.037,.056),
                   (s*.197,.018,1.693,.009,.013)],HAIR,INK,X,6)
    g.lathe(H,[(2.01,.236,.253,.019),(2.078,.249,.256,.012),
               (2.189,.21,.206),(2.258,.086,.106)],[HAIR,MOSS,APPLE],SILK,12)
    g.chain(H,[(-.252,.091,1.981),(-.174,.242,2.082),(0,.278,2.116),
               (.174,.242,2.082),(.252,.091,1.981)],.026,GOLD)
    plum(g,H,(0,.278,2.16),.086,GILT,CELADON)
    g.gem(H,(0,.091,2.345),(.116,.113,.115),BLOSSOM,SILK,10,6)
    for s,side in SIDES:
        for i in range(2):
            c=V((s*(.184+i*.122),.14-i*.091,2.23-i*.125))
            g.tube(H,(0,0,2.133),c,.037,GOLD,METAL,6)
            g.gem(H,c,(.09,.094,.094),ROSE if i else BLOSSOM,SILK,9,5)
        plum(g,H,(.246*s,.163,1.992),.078,GOLD,BRASS)
        d='Drop_'+side
        g.tube(d,(s*.258,.151,1.98),(s*.273,.165,1.836),.013,GILT,METAL,5)
        g.bead(d,(s*.273,.165,1.847),.035,GOLD)
        g.sweep(d,[(s*.273,.165,1.824,.022,.019),(s*.278,.166,1.795,.029,.028),
                   (s*.279,.182,1.641,.056,.049),(s*.279,.187,1.62,.06,.05)],
                [GILT,APPLE,CELADON],SILK,X,7)
        feather(g,s,side)
    g.sweep('Fly',[(0,-.174,2.103,.12,.091),(.053,-.234,1.912,.168,.092),
                   (-.023,-.293,1.62,.144,.072),(.083,-.366,1.365,.087,.053),
                   (.097,-.462,1.279,.009,.012)],HAIR,INK,X,7)


def feather(g,s,side):
    path=[]
    pigment=[]
    for i in range(22):
        t=i/21
        x=s*(.124+.794*t)
        y=-.043-.49*t*t
        z=2.157+.773*sin(t*pi)-.127*t*t
        width=.038+.011*sin(t*pi)-.037*t**6
        path.append((x,y,z,width,width*.456))
        pigment.append(GOLD if i%3==1 and i<17 else HAIR if i%3==0 else COAL)
    def weights(k,_):
        a,b='Plume_'+side,'Tip_'+side
        if k<=8: return a
        if k>=13: return b
        t=(k-8)/5
        return {a:1-t,b:t}
    g.sweep(weights,path,pigment[:-1],SILK,X,5,.61)


def silk(g,s,side):
    a,b,c=sk.arm(s)
    j='Pauldron_'+side
    g.local(a+V((-.058*s,0,-.016)),turn(Y,s*.539))
    g.lathe(j,[(-.037,.186,.221),(-.01,.198,.227),(.068,.156,.176),
               (.082,.145,.165)],[FUCHSIA,RED,WINE],SILK,8,phase=pi/8)
    g.lathe(j,[(.063,.171,.194),(.111,.164,.185),(.119,.137,.155)],
            [GOLD,APPLE],METAL,8,shape=.69)
    g.local()
    # The forearm directs the mouth of the sleeve. The remaining silk
    # swings independently from the wrist, ending in a pointed pink streamer.
    j='Fore_'+side
    g.sweep(j,[(*b,.086,.087),(*b.lerp(c,.52),.11,.102),
               (*b.lerp(c,.82),.157,.15),(*b.lerp(c,.934),.167,.16),
               (*b.lerp(c,.961),.112,.109)],[FUCHSIA,RED,GOLD,CLARET],SILK,X,9)
    g.local(c)
    d='Cuff_'+side
    g.sweep(d,[(0,0,.063,.131,.12),(s*.019,-.036,-.093,.156,.099),
               (s*.052,-.071,-.396,.18,.066),(s*.023,-.15,-.533,.174,.044),
               (s*.003,-.187,-.575,.172,.033)],[RED,ROSE,FUCHSIA,CREAM],SILK,X,6,.48)
    g.chain(d,[(s*.089,.092,.038),(s*.122,.049,-.114),(s*.188,-.028,-.38),
               (s*.146,-.14,-.563)],.017,GILT)
    g.sweep(d,[(s*.126,.039,-.269,.024,.021),(-s*.005,.021,-.351,.024,.02),
               (-s*.013,-.032,-.467,.024,.018),(s*.079,-.031,-.456,.023,.018),
               (s*.069,.002,-.396,.02,.016)],CREAM,SILK,X,5)
    def cloth(i,_):
        k='Sash_'+side
        if i<2:return d
        if i==2:return {d:.33,k:.67}
        return k
    g.sweep(cloth,[(-s*.048,-.066,-.072,.089,.031),(s*.02,-.264,-.239,.071,.025),
                   (s*.231,-.484,-.392,.109,.021),(s*.316,-.633,-.612,.119,.022),
                   (s*.191,-.734,-.858,.119,.024),(s*.001,-.677,-1.136,.007,.012)],
            [ROSE,BLOSSOM,BLOSSOM,ROSE,BLOSSOM],SILK,X,5,.42)
    g.local()


def skirt(g):
    for i in range(8):
        angle,j,_=sk.skirt(i)
        u=sk.radial(angle)
        v=V((u.y,-u.x,0))
        f=.04*(1-u.y)
        path=[]
        for z,r,w in [(1.073,.216,.118),(.833,.357,.178),(.444,.533,.252),(.184-f,.663,.311)]:
            p=V((u.x*r,.815*u.y*r,z))
            path.append([p-v*w-u*.056,p-v*w,p-v*w*.527+u*.043,p+v*w*.343+u*.071,p+v*w,p+v*w-u*.056])
        paint=0x3e1834 if i in (2,5) else FUCHSIA if i%2==0 else RED
        g.surface(j,path,paint,SILK)
        g.panel(j,V((u.x*.257,.185*u.y,1.043)),u,v,.098,.207,.222+f,.187,
                [WINE,ROSE,GOLD],.019)
    t='Tabard'
    g.local((0,.067,0))
    g.sweep(t,[(0,.236,1.11,.083,.024),(0,.422,.841,.116,.027),
               (0,.55,.49,.139,.029),(0,.598,.31,.145,.033),(0,.618,.278,.148,.031)],
            [APPLE,MOSS,APPLE,GILT],SILK,X,8,.43)
    for s in (-1,1):
        g.chain(t,[(s*.071,.286,1.105),(s*.106,.439,.824),(s*.143,.634,.30)],.015,GILT)
        g.chain(t,[(s*.101,.62,.457),(s*.026,.625,.459),(s*.026,.637,.366),
                   (s*.07,.641,.369)],.012,CREAM)
    g.hoop(t,(0,.519,.759),X,Z,.082,.026,CELADON,PORCELAIN)
    g.tube(t,(0,.392,.991),(0,.447,.852),.011,GOLD,METAL,5)
    g.bead(t,(0,.511,.684),.028,GILT)
    g.tube(t,(0,.536,.658),(0,.611,.503),.021,GOLD,SILK,7,tip=.042)
    g.local()


def dress(g):
    clothes.coat(g,HAIR,.84,.81,CHALK)
    clothes.legs(g,FUCHSIA,COAL,GOLD,.72,HAIR)
    clothes.arms(g,FUCHSIA,HAIR,WINE,.78,open_left=True)
    for s,side in SIDES:
        silk(g,s,side)
        g.sweep('Chest',[(.171*s,-.108,1.611,.048,.038),(.162*s,.103,1.676,.046,.047),
                         (.119*s,.153,1.576,.04,.028),(-s*.042,.193,1.473,.035,.021),
                         (-s*.196,.101,1.383,.035,.02)],ROSE if s==-1 else GOLD,SILK,X,5)
    g.band('Hips',1.096,.254,.198,.133,CLARET,SILK)
    g.band('Hips',1.121,.27,.219,.058,GOLD,METAL)
    plum(g,'Hips',(0,.242,1.125),.097,CELADON,GOLD)
    g.lathe('Spine',[(1.143,.217,.173),(1.329,.219,.165),(1.36,.237,.183)],
            [BLACK,GOLD],IRON,10,shape=.82)
    skirt(g)
    face(g)


def fan(g):
    # Pleats are shared by neighboring ribs. Closing the nine joints never
    # separates the painted fan leaf or alters the location of the pivot.
    g.tube('Weapon',(0,0,-.124),(0,0,.157),.029,BLACK,IRON,7)
    g.bead('Weapon',(0,0,0),.056,GILT)
    angles=[radians(i*6.5) for i in range(-8,9)]
    def hinge(_row,i):
        if i%2==0:
            return 'Rib%d'%(i//2)
        return {'Rib%d'%(i//2):.5,'Rib%d'%(i//2+1):.5}
    for k,a in enumerate(angles[::2]):
        axis=V((sin(a),0,cos(a)))
        j='Rib%d'%k
        g.tube(j,axis*.033,axis*(1.15 if k in (0,8) else .408),.018,
               GOLD if k in (0,8) else BLACK,IRON,5,tip=.014)
        g.tube(j,axis*.182,axis*.286,.019,GOLD,METAL,5)
    radii=(.377,.409,.491,.639,.706,1.11,1.15)
    rows=[]
    for r in radii:
        front=[V((sin(a)*r,(-.026 if i%2 else .018)*r,cos(a)*r)) for i,a in enumerate(angles)]
        rows.append(front+[p-.021*Y for p in reversed(front)])
    g.surface(lambda k,i:hinge(k,min(i,33-i)),rows,[GOLD,CLARET,CREAM,RED,0xbc1c38,GILT],SILK,
              caps=False)
    for i in (1,3,5,7):
        a=angles[2*i]
        u=V((sin(a),0,cos(a)))
        j='Rib%d'%i
        g.bead(j,u*.874+Y*.014,.045,GILT)
        g.tube(j,u*.744+Y*.014,u*.988+Y*.019,.014,GILT,METAL,4,tip=.004)
