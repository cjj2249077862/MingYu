"""Boar-faced street captain. Riveted lacquer, hanging plates and a split crest."""
from forge import *
import garments as clothes
import skeleton as sk

LACQUER,CLARET,OXBLOOD=0x993149,0x721e38,0x4a1627
H='Head'


def harness(g):
    clothes.coat(g,[CLARET,BLACK,BLACK,0x402838,COAL,BLACK],1.36,1.41)
    clothes.arms(g,CLARET,BLACK,GOLD,1.27,gauntlet=True)
    clothes.legs(g,COAL,BLACK,BRASS,1.26,CLARET)
    g.lathe('Chest',[(1.412,.385,.321),(1.58,.466,.322),(1.698,.398,.292),
                     (1.767,.329,.252)],[BLACK,0x312135,BLACK],INK,10,shape=.74)
    shield=[(-.36,1.35),(-.221,1.545),(.203,1.545),(.36,1.35),
            (.29,1.203),(0,1.164),(-.29,1.203)]
    g.relief('Chest',shield,.214,.146,GOLD,METAL,.186)
    g.relief('Chest',[(x*.852,1.35+(z-1.35)*.79) for x,z in shield],.349,.056,CLARET,IRON,.62)
    for s,side in SIDES:
        g.sweep('Chest',[(s*.18,.263,1.286,.052,.027),(s*.298,.29,1.529,.071,.056),
                         (s*.358,.125,1.676,.086,.041),(s*.343,-.124,1.678,.084,.058),
                         (s*.26,-.298,1.467,.076,.042),(s*.131,-.23,1.232,.055,.025)],
                [OXBLOOD,CLARET,CLARET,CLARET,OXBLOOD],IRON,X,6,.49)
        for sign in (-1,1):
            g.rivet('Chest',(s*.304,sign*.327,1.518),.043,GILT,Y*sign)
        j='Pauldron_'+side
        g.local(sk.arm(s)[0]+V((s*.14,0,.013)),turn(Y,s*.48))
        for i in (1,0):
            z=-.167*i
            g.lathe(j,[(z-.06,.286,.307),(z-.019,.31,.326),(z+.063,.309,.329),
                       (z+.152,.211,.242),(z+.159,.187,.21)],
                    [OXBLOOD,CLARET,LACQUER,CLARET],IRON,8,phase=pi/8,shape=.65)
        g.lathe(j,[(.003,.321,.346),(.064,.323,.348),(.07,.31,.334)],
                [GOLD,GILT],METAL,8,phase=pi/8,shape=.64)
        g.lathe(j,[(.138,.231,.262),(.18,.209,.242)],GOLD,METAL,8,phase=pi/8,shape=.67)
        g.lathe(j,[(.17,.183,.213),(.194,.167,.197),(.209,.116,.145)],
                [CLARET,LACQUER],IRON,8,phase=pi/8,shape=.62)
        g.rivet(j,(0,0,.209),.055,GILT,Z)
        for f in (-1,1):
            g.rivet(j,(0,f*.305,.106),.043,GILT,Y*f)
            for i in (-1,0,1):
                p=V((s*.161*i,f*(.292-.04*abs(i)),.023))
                g.sweep(j,[(*p,.044,.051),(*(p+V((s*.018,f*.054,-.065))),.042,.041),
                           (*(p+V((s*.033,f*.093,-.167+.023*i))),.003,.003)], [IVORY,CHALK],PORCELAIN,X,5)
        g.local()
        a,b,c=sk.arm(s)
        g.tube('Fore_'+side,b.lerp(c,.29),b.lerp(c,.35),.165,OXBLOOD,IRON,8)
        g.tube('Fore_'+side,b.lerp(c,.42),b.lerp(c,.51),.159,LACQUER,IRON,8)
        knee=sk.leg(s)[1]
        g.local(knee)
        g.relief('Shin_'+side,[(-.133,0),(0,.094),(.133,0),(.095,-.108),
                              (0,-.152),(-.095,-.108)],.102,.089,GOLD,METAL,.28)
        g.jewel('Shin_'+side,(0,.193,-.026),.087,.064,CLARET,IRON)
        g.local()


def skirt(g):
    g.band('Hips',1.088,.413,.337,.144,BLACK,INK)
    for z in (1.008,1.148):
        g.band('Hips',z,.414,.336,.023,BRASS)
    g.local((0,.105,0))
    for s,side in SIDES:
        for i in (0,1):
            g.rivet('Hips',(s*(.237+.132*i),.299-i*.112,1.084),.037,GOLD)
        g.sweep('Tabard',[(s*.186,.29,1.049,.026,.018),(s*.258,.441,.775,.023,.021),
                          (s*.26,.471,.745,.037,.029)],GOLD,METAL,X,6)
        g.tube('Tabard',(s*.26,.466,.734),(s*.262,.494,.531),.045,RED,SILK,7,tip=.086)
        g.tube('Tabard',(s*.26,.466,.76),(s*.262,.476,.707),.058,GOLD,METAL,7)
    g.local()
    g.box('Hips',(0,.341,1.086),(.282,.064,.176),GOLD,METAL,.23)
    g.box('Hips',(0,.378,1.086),(.189,.038,.103),BRASS,METAL,.17)
    g.hoop('Hips',(0,.481,1.015),X,Z,.098,.023,GILT,METAL,8)
    g.tube('Hips',(0,.359,1.102),(0,.506,1.069),.04,GOLD,METAL,7)
    for i in range(8):
        a,j,r=sk.skirt(i)
        u=sk.radial(a)
        v=V((u.y,-u.x,0))
        for b in (1,0):
            root=r+u*(.042+b*.101)-Z*(.079+b*.214)
            g.panel(j,root,u,v,.155+.026*b,.202+.038*b,.245,.116,
                    [OXBLOOD,(CLARET,LACQUER)[1-b],OXBLOOD],.024)
            if b==0:
                g.rivet(j,root+.085*u-.072*Z,.026,GILT,u)
    g.local((0,.127,0))
    g.sweep('Tabard',[(0,.292,1.025,.144,.041),(0,.478,.751,.16,.031),
                     (0,.542,.336,.182,.025),(0,.548,.281,.016,.013)],
            [CLARET,LACQUER,GOLD],SILK,X,8,.33)
    for s in (-1,1):
        g.chain('Tabard',[(s*.13,.353,1.014),(s*.156,.493,.747),
                           (s*.178,.556,.344),(0,.561,.284)],.016,GOLD)
        g.chain('Tabard',[(s*.162,.56,.489),(s*.055,.564,.502),
                          (s*.047,.572,.411),(s*.097,.573,.421)],.014,GILT)
    g.local()


def boar(g):
    # Faceted ivory cheeks, lacquer marks, protruding muzzle and curled tusks.
    g.lathe(H,[(1.704,.238,.203),(1.804,.319,.294),(2.061,.347,.339),
               (2.218,.287,.264),(2.259,.173,.168)],[BLACK,COAL,BLACK,BLACK],INK,10)
    g.lathe(H,[(1.745,.153,.138,.186),(1.847,.267,.219,.163),(1.988,.302,.229,.152),
               (2.143,.257,.184,.135),(2.174,.123,.122,.114)],
            [BONE,IVORY,IVORY,CHALK],PORCELAIN,10,shape=.73)
    for s in (-1,1):
        g.local((0,.414,1.971),turn(Z,-s*.373))
        def stamp(outline,d,deep,col,material=PORCELAIN,b=.08):
            g.relief(H,[(s*x,z) for x,z in outline],d,deep,col,material,b)
        stamp([(.014,-.006),(.161,.045),(.251,.111),(.201,-.019),(.093,-.053)],
              -.047,.066,SHADOW,INK)
        stamp([(.052,-.009),(.177,.024),(.117,-.016),(.085,-.02)],.019,.007,FIRE,LIGHT)
        stamp([(.009,.078),(.055,.189),(.162,.171),(.25,.106),(.132,.038),(.055,.013)],
              -.056,.091,IVORY,PORCELAIN,.25)
        g.chain(H,[(s*.218,.038,.136),(s*.116,.042,.056),(s*.059,.042,.084),
                   (s*.085,.042,.126),(s*.129,.042,.106),(s*.111,.042,.096)],.012,RED,PORCELAIN)
        stamp([(.246,.024),(.225,-.045),(.145,-.068),(.235,-.116),(.284,-.056)],
              -.091,.108,RED)
        g.local()
        g.sweep(H,[(s*.067,.297,1.801,.075,.069),(s*.167,.402,1.778,.06,.052),
                   (s*.25,.416,1.788,.045,.041),(s*.294,.43,1.849,.029,.029),
                   (s*.289,.448,1.931,.003,.006)],[CHALK,IVORY,IVORY,PEARL],PORCELAIN,Y,7)
        g.sweep(H,[(s*.201,.144,2.055,.119,.113),(s*.343,.151,2.129,.095,.093),
                   (s*.414,.159,2.207,.081,.078),(s*.405,.189,2.324,.044,.044),
                   (s*.354,.209,2.452,.004,.003)],
                [BRASS,GOLD,GILT,GOLD],METAL,Y,8)
        g.tube(H,(s*.255,.148,2.073),(s*.293,.149,2.1),.124,BRASS,METAL,8)
    g.sweep(H,[(0,.313,1.945,.059,.054),(0,.397,1.873,.134,.092),
               (0,.446,1.825,.126,.089)],IVORY,PORCELAIN,X,8)
    g.relief(H,[(-.122,1.806),(-.07,1.871),(0,1.902),(.07,1.871),(.122,1.806),
                (.101,1.745),(0,1.758),(-.101,1.745)],.44,.114,0xa04344,PORCELAIN,.198)
    for s in (-1,1):
        g.gem(H,(s*.047,.551,1.807),(.023,.009,.038),SHADOW,INK,7,4,rot=turn(Y,-.31*s))
    g.lathe(H,[(2.145,.349,.347),(2.181,.338,.333),(2.265,.266,.235),
               (2.282,.151,.156)], [OXBLOOD,CLARET,LACQUER],IRON,8,shape=.72)
    g.lathe(H,[(2.249,.181,.164),(2.293,.137,.121),(2.316,.068,.068),
               (2.455,.052,.052),(2.469,.098,.092),(2.529,.089,.09)],
            [BRASS,GILT,BLACK,BRASS,GOLD],METAL,8)
    for i in (0,-1,1):
        g.sweep('Fly',[(.026*i,-.009,2.492,.041,.074),(.061*i,-.067,2.645,.069,.113),
                       (.112*i,-.246,2.713-.046*abs(i),.103,.108),
                       (.116*i,-.483,2.636-.094*abs(i),.117,.092),
                       (.123*i,-.687,2.344+.066*i,.096,.071),
                       (.178*i,-.829,2.203+.117*i,.068,.017)],
                [OXBLOOD,RED,0xdf3348,RED,LACQUER] if not i else
                [WINE,CLARET,LACQUER,WINE,LACQUER],SILK,X,6)


def dress(g):
    harness(g)
    skirt(g)
    boar(g)


def halberd(g):
    j='Weapon'
    g.tube(j,(0,0,-.468),(0,0,1.267),.05,BLACK,IRON,9)
    for z in (-.487,-.384,.184,.819,1.08,1.154):
        g.tube(j,(0,0,z),(0,0,z+.059),.077 if z!=1.154 else .1,GOLD,METAL,8)
    g.tube(j,(0,0,-.468),(0,0,-.698),.096,GOLD,METAL,7,tip=.004)
    g.box(j,(0,.054,1.258),(.187,.481,.152),GOLD,METAL,.16)
    g.tube(j,(0,-.136,1.304),(0,-.139,1.609),.068,GILT,METAL,7,tip=.005)
    # Hollow crescent, bevelled edge and a small cloud scroll on the spine.
    stations=[(1.294,-.087,.192),(1.41,-.081,.282),(1.535,-.014,.382),
              (1.693,.091,.462),(1.816,.154,.428),(1.961,.175,.374),
              (2.078,.107,.22),(2.201,-.004,.004)]
    rows=[]
    for z,back,edge in stations:
        w=.048 if z<2.2 else .002
        rows.append([V((x*w,back+(edge-back)*t,z)) for x,t in
                     [(-.54,0),(-1,.14),(-1,.649),(-.062,1),(.062,1),(1,.649),(1,.14),(.54,0)]])
    g.surface(j,rows,0x5e4241,IRON)
    for a,b in [(2,5),(6,9)]:
        g.surface(j,[[row[i%8]+X*(.002 if row[i%8].x>0 else -.002) for i in range(a,b+1)]
                     for row in rows],GILT if a==2 else GOLD,METAL)
    for s in (-1,1):
        for y in (-.116,.019,.154):
            g.rivet(j,(s*.089,y,1.256),.032,BRASS,X*s)
        g.chain(j,[(s*.053,-.083,1.414),(s*.053,-.153,1.427),(s*.053,-.136,1.547),
                   (s*.053,-.028,1.527),(s*.053,-.038,1.461),(s*.053,-.091,1.473)],.024,GOLD)
