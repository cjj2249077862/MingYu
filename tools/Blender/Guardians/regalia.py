"""The nameless temple guardian. Winged armor, belt guardian and loose ribbons."""
from forge import *
import garments as clothes
import skeleton as sk
import lotus

ONYX,MIDNIGHT,INK_BLUE=0x292438,0x15152a,0x403853
CORD,SCARLET,SCAB=0x921b36,0xd43240,0x53132b
BURNISHED=0xcc782d
FIRE_EDGE=0xed4421


def lion(g):
    # A tiny ring-holding animal clasps the sash.
    j='Hips'
    g.local((0,.437,1.116))
    g.tube(j,(0,-.173,0),(0,-.029,0),.105,BRASS,METAL,8)
    g.lathe(j,[(-.086,.091,.061),(-.035,.143,.078),(.033,.152,.096),(.112,.084,.052)],
            [BRASS,GOLD,GOLD],METAL,9,shape=.66)
    for s in (-1,1):
        g.sweep(j,[(s*.061,.016,.031,.071,.062),(s*.127,-.002,.043,.048,.042),
                   (s*.167,.001,.108,.013,.022)],GOLD,METAL,Y,6)
        g.relief(j,[(s*.018,.016),(s*.117,.054),(s*.086,-.018),(s*.033,-.029)],
                 .078,.027,SHADOW,INK)
        g.sweep(j,[(s*.007,.094,.023,.026,.023),(s*.068,.103,.068,.035,.023),
                   (s*.129,.07,.089,.015,.014)],GILT,METAL,Y,6)
        g.bead(j,(s*.062,.101,.008),.017,GLOW,LIGHT)
        g.bead(j,(s*.041,.094,-.038),.036,GILT)
        g.tube(j,(s*.047,.084,-.054),(s*.05,.097,-.1),.024,IVORY,PORCELAIN,6,tip=.003)
    g.gem(j,(0,.113,-.02),(.039,.037,.026),BRASS,METAL,8,4)
    g.hoop(j,(0,.088,-.142),X,Z,.118,.023,GILT,METAL,16,6)
    g.local()


def greaves(g):
    clothes.legs(g,MIDNIGHT,BLACK,GOLD,1.185,ONYX)
    g.lathe('Hips',[(.664,.416,.343),(.921,.377,.286),(1.074,.312,.215)],
            [MIDNIGHT,ONYX],SILK,12,shape=.83)
    for i in range(8):
        a,j,r=sk.skirt(i)
        u,v=sk.radial(a),V((cos(a),-sin(a),0))
        # Two rows of overlapping iron tassets with gold return edges.
        for z,w,h,d in [(.801,.186,.42,.133),(.977,.15,.52,.146),(1.042,.164,.221,.115)]:
            f=1.05-z
            root=r+(z-r.z)*Z+u*(.045+.24*f)
            g.panel(j,root,u,v,w,w*1.36,h,d,[MIDNIGHT,ONYX,GOLD],.021)
            if z>.89:
                for sign in (-1,1):
                    p=root+v*w*sign+u*.033
                    tip=p+v*w*.36*sign+u*d-Z*h
                    g.tube(j,p,tip,.014,GOLD,METAL,5)
            if z<.845:
                g.rivet(j,root+.134*u-Z*.299,.027,GOLD,u)
    g.band('Hips',1.092,.367,.303,.122,MIDNIGHT,INK,12)
    g.band('Hips',1.124,.383,.315,.077,GOLD,METAL,12)
    g.band('Hips',1.047,.376,.309,.021,BRASS,METAL,12)
    # A front flap has its own bone. End the lining at a pronounced point.
    j='Tabard'
    center=V((0,.352,1.014))
    g.panel(j,center,Y,X,.142,.199,.692,.329,[WINE,CORD,GOLD],.081)
    g.panel(j,center+Y*.053,Y,X,.116,.141,.606,.285,[SCAB,WINE,GOLD],.057)
    for s in (-1,1):
        p=center+s*.132*X+Y*.079
        q=p+s*.045*X+Y*.307-Z*.565
        g.sweep(j,[(*p,.052,.018),(*p.lerp(q,.51),.051,.024),(*q,.055,.017)],
                [ONYX,INK_BLUE],IRON,X,6,.33)
        for t in (.54,.839):
            g.rivet(j,p.lerp(q,t)+Y*.029,.036,GILT)
        g.chain(j,[center+X*.142*s+.046*Y,center+s*.206*X+Y*.366-.69*Z,
                   center+Y*.377-.77*Z],.019,GOLD)
    for s,side in SIDES:
        knee=sk.leg(s)[1]
        g.tube('Shin_'+side,knee-Z*.269,knee-Z*.319,.146,GOLD,METAL,8)
        g.sweep('Hips',[(s*.121,.32,1.11,.032,.023),(s*.241,.33,.978,.052,.023),
                         (s*.461,.257,.832,.064,.031),(s*.512,.052,.724,.053,.034),
                         (s*.495,-.203,.691,.065,.037)],[SCAB,RED,CORD,WINE],SILK,Z,6)
    lion(g)


def cuirass(g):
    clothes.coat(g,[BLACK,ONYX,MIDNIGHT,ONYX,ONYX,BLACK],1.327,1.303)
    j='Chest'
    g.lathe(j,[(1.304,.357,.239),(1.456,.426,.273),(1.577,.417,.267),(1.658,.324,.249),
               (1.707,.284,.238)], [MIDNIGHT,ONYX,INK_BLUE,MIDNIGHT],IRON,12,shape=.72)
    g.lathe(j,[(1.58,.32,.209),(1.656,.343,.26),(1.683,.328,.267),
               (1.758,.285,.239)],[MIDNIGHT,SCAB,BLACK],INK,12)
    for s,k in SIDES:
        for y,sign in ((.277,1),(-.248,-1)):
            for z,z2 in ((1.471,1.591),(1.395,1.315)):
                g.sweep(j,[(s*.041,y,z,.028,.028),(s*.209,y+.012*sign,z*.57+.43*z2,.036,.023),
                            (s*.338,y*.803,z2,.034,.033),(s*.399,y*.498,z2+.019,.028,.023)],
                        [BRASS,GOLD,GOLD],METAL,Z,5,.63)
        g.sweep(j,[(s*.086,.215,1.636,.063,.02),(s*.228,.244,1.561,.073,.041),
                  (s*.33,.164,1.728,.094,.039),(s*.318,-.137,1.691,.079,.034),
                  (s*.23,-.258,1.482,.084,.026)],[WINE,CORD,SCARLET,WINE],SILK,X,6)
        for sy in (-1,1):
            base=V((s*.343,.268*sy,1.568))
            g.tube(j,base-Y*sy*.082,base+Y*sy*.039,.112,GOLD,METAL,10,tip=.103)
            g.hoop(j,base+Y*sy*.041,X,Z,.086,.018,GILT)
            g.tube(j,base+Y*sy*.039,base+Y*sy*.054,.066,BRASS,METAL,10)
            g.gem(j,base+Y*sy*.065,(.05,.044,.05),GILT,METAL,8,5)
    # Raised concentric front and rear sun seals.
    for sy in (-1,1):
        center=V((0,.263*sy,1.444))
        u=sy*Y
        for r,a,b,c in [(.204,-.031,.052,BRASS),(.214,.051,.077,GOLD),
                        (.166,.077,.095,BRASS),(.149,.093,.118,GOLD)]:
            g.tube(j,center+u*a,center+u*b,r,c,METAL,16,tip=r-.006)
        g.hoop(j,center+u*.102,X,Z,.148,.011,GILT,METAL,20)
        g.gem(j,center+u*.118,(.087,.042,.087),GILT,METAL,12,5)


def shoulder(g,s,k):
    j='Pauldron_'+k
    base=sk.arm(s)[0]+V((s*.081,-.004,.051))
    g.local(base,turn(Y,s*.145))
    g.lathe(j,[(-.209,.221,.273),(-.08,.264,.295),(.074,.234,.256),(.126,.143,.184)],
            [MIDNIGHT,BRASS,ONYX],IRON,9,shape=.74)
    # Gilded wing feathers with a folded outer ridge.
    for level in (2,1,0):
        length=(.416,.421,.337)[level]
        z=.094-.136*level
        tint=(GILT,GOLD,BURNISHED)[level]
        rows=[]
        for t,h,w in ((-.19,-.035,.231),(.24,-.003,.323),(.66,.004,.286),(.9,.064,.157),(1,.15,.014)):
            center=V((s*t*length,-.047*t,z+h-.041*level*t))
            size=1-.77*max(0,t)**3
            rows.append([center+Y*(a*w)+Z*b*size for a,b in
                         ((-1,-.022),(-.956,.012),(0,.071),(.956,.012),(1,-.022),(.164,-.089),(-.44,-.062))])
        g.surface(j,rows,[BRASS,tint,tint,GOLD],METAL)
        for sy in (-1,1):
            g.chain(j,[rows[i][1 if sy<0 else 3] for i in range(1,5)],
                    .012,GILT if level!=2 else GOLD)
    for sy in (-1,1):
        g.sweep(j,[(-s*.107,sy*.152,.033,.087,.072),(-s*.081,sy*.16,.149,.079,.071),
                   (s*.051,sy*.138,.204,.069,.052),(s*.118,sy*.14,.276,.047,.039),
                   (s*.133,sy*.12,.365,.003,.004)],[BRASS,BURNISHED,GOLD,GILT],METAL,Y,7)
    g.local()


def sleeves(g):
    clothes.arms(g,ONYX,BLACK,GOLD,1.258,gauntlet=True)
    for s,k in SIDES:
        a,b,c=sk.arm(s)
        shoulder(g,s,k)
        j='Fore_'+k
        g.tube(j,b.lerp(c,.33),b.lerp(c,.716),.153,0x452c37,IRON,9,tip=.136)
        g.tube(j,b.lerp(c,.704),b.lerp(c,.791),.14,BRASS,METAL,9)
        g.tube(j,b.lerp(c,.143),b.lerp(c,.192),.176,GILT,METAL,9)
        g.tube(j,b.lerp(c,.879),b.lerp(c,.917),.149,GILT,METAL,9)
        g.local(c-.093*Z)
        g.box('Hand_'+k,(s*.096,.001,.004),(.087,.229,.186),ONYX,IRON,.27)
        g.jewel('Hand_'+k,(0,.127,.026),.073,.054,GOLD)
        g.local()
        # The two ends of each sash follow separate joints, allowing a delayed curl.
        def ribbon(index,_):
            key='Cord_'+k
            return [key+'0',key+'0',{key+'0':.23,key+'1':.77},key+'1',
                    {key+'1':.27,key+'2':.73},key+'2',key+'2'][index]
        g.sweep(ribbon,[(s*.336,.277,1.582,.061,.034),(s*.38,.286,1.402,.054,.032),
                        (s*.517,.32,1.215,.061,.023),(s*.594,.329,.954,.059,.024),
                        (s*.573,.224,.761,.073,.028),(s*.709,.167,.518,.069,.031),
                        (s*.828,.255,.304,.009,.012)],
                [SCAB,CORD,RED,CORD,WINE,RED],SILK,X,6,.39)
        g.sweep('Fly',[(s*.19,-.181,1.836,.099,.064),(s*.254,-.329,1.532,.137,.051),
                       (s*.397,-.451,1.119,.098,.027),(s*.464,-.529,.749,.089,.037),
                       (s*.641,-.614,.497,.005,.012)], [SCAB,WINE,CORD,SCAB],SILK,X,7)


def dress(g):
    greaves(g)
    cuirass(g)
    sleeves(g)
    lotus.mask(g)
    lotus.diadem(g)


def greatsword(g):
    # A forward-facing single edge, with one row of warm rivets on each flat.
    j='Weapon'
    g.lathe(j,[(-.369,.079,.084),(-.327,.104,.107),(-.286,.086,.089),
               (-.236,.051,.053),(.224,.051,.053),(.25,.092,.094)],
            [GOLD,GILT,BRASS,BLACK,GOLD],METAL,9)
    for i in range(5):
        g.band(j,-.203+i*.089,.056,.059,.018,0x61313a,IRON,8)
    g.box(j,(0,0,.224),(.216,.523,.109),GOLD,METAL,.22)
    g.box(j,(0,0,.284),(.171,.415,.077),BRASS,METAL,.16)
    for s in (-1,1):
        g.box(j,(0,s*.226,.242),(.237,.132,.131),GOLD,METAL,.28)
        g.rivet(j,(s*.103,0,.228),.068,GILT,s*X)
    rows=[]
    for z,y,w in ((.301,0,.188),(.416,0,.196),(1.841,-.004,.174),
                  (2.021,.029,.142),(2.16,.002,.008)):
        t=.057 if z<2.12 else .009
        rows.append([V((t*x,y+v*w,z)) for x,v in [(-.82,-1),(-1,-.79),(-1,.591),
                     (-.09,1),(.09,1),(1,.591),(1,-.79),(.82,-1)]])
    g.surface(j,rows,0x3c2733,IRON)
    g.surface(j,[[row[2]-.003*X,row[3]-.003*X,row[4]+.003*X,row[5]+.003*X] for row in rows],
              [0xff5e24,FIRE_EDGE,FIRE_EDGE,0xffb148],LIGHT)
    g.surface(j,[[row[6]+.002*X,row[7]+.002*X,row[0]-.002*X,row[1]-.002*X] for row in rows],
              0x76617a,IRON)
    for s in (-1,1):
        for i in range(5):
            p=V((s*.059,-.021,.497+.242*i))
            g.rivet(j,p,.046,GOLD,X*s)
        g.tube(j,(s*.057,-.023,1.57),(s*.057,-.023,1.996),.012,GOLD,METAL,6,tip=.001)
