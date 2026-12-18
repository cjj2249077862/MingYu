"""Gilded lotus, unpainted cracked mask and twelve individual sections of the halo."""
from forge import *

H='Head'
WHEEL=V((0,-.518,1.994))
SECTORS=12
RADIUS=.717
COAL_BLUE=0x211c33
CINDER=0x801831
LACQUER=0xab2637
HALO=17


def radial(a):
    return V((sin(a),0,cos(a)))


def mask(g):
    # The veil sits behind a shallow shield. Its front central ridge and
    # negative planes above the cheeks imply eyes without painting pupils.
    g.lathe(H,[(1.697,.181,.168,-.015),(1.779,.222,.196,-.026),
               (1.922,.254,.209,-.039),(2.14,.242,.211,-.028),
               (2.228,.168,.147,-.033)],COAL_BLUE,INK,12,shape=.79)
    for s,side in SIDES:
        g.sweep('Fly',[(s*.157,-.035,2.126,.088,.116),(s*.213,-.078,1.913,.072,.149),
                       (s*.248,-.135,1.718,.096,.125),(s*.263,-.349,1.491,.096,.095),
                       (s*.402,-.513,1.259,.107,.041),(s*.484,-.566,1.112,.008,.008)],
                [COAL_BLUE,0x391b32,WINE,CINDER,CINDER],SILK,X,7,.58)
    planes=[(1.728,.068,.239,.112),(1.773,.116,.265,.083),(1.868,.159,.294,.087),
            (1.96,.183,.322,.096),(2.005,.192,.321,.101),(2.119,.181,.292,.076),
            (2.167,.124,.238,.073),(2.198,.062,.191,.085)]
    rows=[]
    for i,(z,w,y,back) in enumerate(planes):
        rim=V((w,(y+back)*.5,z))
        middle=V((w*.71,y-.046,z+(.027 if i==3 else 0)))
        inside=V((w*.417,y-(.032 if i==3 else .018),z))
        row=[V((0,y,z)),inside,middle,rim,V((w*.817,back,z))]
        rows.append(row+[V((0,back-.032,z))]+[V((-a.x,a.y,a.z)) for a in row[:0:-1]])
    g.surface(H,rows,[CHALK,IVORY,IVORY,0xffe7c5,IVORY,IVORY,CHALK],PORCELAIN)
    # Drape a narrow branching fault over the exact triangles of the face.
    def skin(x,z):
        for i in range(len(rows)-1):
            for j in range(-4,4):
                a,b=rows[i][j],rows[i][j+1]
                c,d=rows[i+1][j],rows[i+1][j+1]
                for v,u,w in ((a,b,d),(a,c,d)):
                    area=(u.x-v.x)*(w.z-v.z)-(u.z-v.z)*(w.x-v.x)
                    if abs(area)<1e-7:continue
                    pu=((x-v.x)*(w.z-v.z)-(z-v.z)*(w.x-v.x))/area
                    pw=((u.x-v.x)*(z-v.z)-(u.z-v.z)*(x-v.x))/area
                    if min(pu,pw,1-pu-pw)>=-.0001:
                        return v.y+pu*(u.y-v.y)+pw*(w.y-v.y)
        return .154
    def crack(profile):
        path=[]
        for i,((x,z),(u,v)) in enumerate(zip(profile,profile[1:])):
            for k in range(4 if i<len(profile)-2 else 5):
                t=k*.25
                a,b=x+(u-x)*t,z+(v-z)*t
                w=.0035+.0035*sin(pi*(i+t)/(len(profile)-1))
                path.append((a,skin(a,b)+.004,b,w,w*.59))
        g.sweep(H,path,0xe38a28,METAL,Y,5)
    crack([(.048,1.733),(.007,1.809),(-.04,1.852),(-.031,1.906),
           (-.082,1.955),(-.107,2.028),(-.061,2.066),(-.086,2.134)])
    crack([(-.086,1.953),(-.124,1.967),(-.169,1.965)])
    crack([(-.103,2.021),(-.146,2.073)])
    g.sweep(H,[(0,-.151,2.183,.148,.163),(0,-.214,1.931,.188,.115),
               (0,-.239,1.781,.246,.128),(0,-.233,1.624,.277,.134)],
            [COAL_BLUE,CINDER,WINE],SILK,X,9)


def diadem(g):
    def bloom(dy,scale,angle):
        # Three nested contours sit in front of the brow band.
        g.local((0,dy,2.128),turn(Y,angle))
        leaf=[(-.095,.04),(-.124,.158),(-.101,.245),(-.034,.329),
              (0,.377),(.034,.329),(.101,.245),(.124,.158),(.095,.04),(0,-.041)]
        g.relief(H,[(x*scale,z*scale) for x,z in leaf],-.081,.126,GOLD,METAL,.18)
        g.relief(H,[(x*scale*.717,(z*.779+.022)*scale) for x,z in leaf],.041,.049,
                 LACQUER if angle==0 else CINDER,IRON,.778)
        g.jewel(H,(0,.087,.089*scale),.036*scale,.086*scale,GILT)
        g.local()
    for s in (-1,1):
        bloom(.034,.937,1.083*s)
        bloom(.143,1.059,.664*s)
        g.tube(H,(s*.161,-.036,2.159),(s*.279,-.126,2.351),.085,
               GOLD,METAL,6,tip=.016)
    bloom(.213,1.118,0)
    g.lathe(H,[(2.073,.246,.256,.019),(2.099,.261,.291,.019),
               (2.155,.261,.302,.019),(2.182,.25,.283,.019)],
            [BRASS,GOLD,GILT],METAL,14)
    g.jewel(H,(0,.331,2.148),.058,.084,GOLD)
    g.jewel(H,(0,.37,2.148),.03,.038,0xffdf82,LIGHT)


def flame(g,j):
    # A forked flame with a paler core visible from either side.
    g.sweep(j,[(0,0,.8,.012,.012),(0,0,.839,.059,.044),
               (.008,0,.895,.066,.052),(.032,0,.939,.041,.037),
               (.021,0,.987,.022,.023),(-.018,0,1.026,.002,.003)],
            [GOLD,0xffb13c,0xff952b,0xffb237,GILT],HALO,X,7)
    g.sweep(j,[(-.019,0,.836,.027,.03),(-.058,0,.892,.024,.021),
               (-.057,0,.946,.003,.003)],GILT,HALO,X,5)
    g.sweep(j,[(0,0,.835,.011,.048),(.001,0,.87,.032,.062),(.011,0,.92,.013,.054),
               (.007,0,.954,.001,.021)],0xffde71,LIGHT,X,6)


def mandorla(g):
    for i in range(SECTORS):
        j='Ray%02d'%i
        g.local(WHEEL,turn(Y,i*tau/SECTORS))
        edges=[]
        for k in range(5):
            u=radial((k-2)*tau/(SECTORS*4))
            edges.append([u*(RADIUS+r)+Y*y for r,y in [
                (-.046,-.023),(-.036,-.042),(.037,-.042),(.047,-.022),
                (.047,.022),(.037,.041),(-.036,.041),(-.046,.024)]])
        g.surface(j,edges,GOLD,METAL)
        g.tube(j,(0,0,.372),(0,0,.701),.016,GOLD,METAL,5,tip=.058)
        g.tube(j,(0,0,.662),(0,0,.756),.063,BRASS,METAL,6,tip=.079)
        g.tube(j,(0,0,.73),(0,0,.807),.082,GOLD,METAL,6,tip=.024)
        for s in (-1,1):
            g.rivet(j,(0,s*.059,.729),.028,GILT,Y*s)
        flame(g,j)
        g.local()
