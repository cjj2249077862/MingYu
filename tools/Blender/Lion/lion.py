"""The gilded shishi has real layered relief, including its divided cloud eyebrows."""
from math import sin, cos, pi
from mathutils import Matrix
from geometry import V, X, Y, Z, unit, turn
from harness import GILT, GOLD, EDGE, SUN, OXIDE, IRON, DARK, BLUED

PAD = 'Pauldron_R'
BEARD, BRONZE, LIGHT, HONEY = 0x93451c, 0xc6792c, 0xffce62, 0xf1a83b


def pauldron(m):
    m.gem(PAD, (.422,.019,1.579), (.185,.19,.19), 0x713919,GILT,12,7)
    n = unit((.65,.74,.61))
    x = n.cross(Z).normalized()
    m.local((.417,.007,1.58), Matrix((x,n,x.cross(n))).transposed())
    # Three overlapping octagonal plates support the face, jaw and ruff.
    for y,w,h,top,color in [(-.048,.222,.229,-.009,BEARD),(-.004,.228,.224,.005,EDGE),
                            (.042,.203,.203,.002,HONEY)]:
        petals = [(-.97,.34),(-.64,.84),(0,1),(.64,.84),(.97,.34),
                  (.92,-.26),(1,-.70),(.52,-1),(0,-.89),(-.52,-1),(-1,-.70),(-.92,-.26)]
        m.plaque(PAD, [(u*w,y,top+v*h) for u,v in petals], (0,.094,0),color,GILT,.113)
    # Lower silhouette has the distinctive squared, flared lip.
    m.plaque(PAD,[(u,.101,z) for u,z in [
        (-.208,-.152),(-.132,-.210),(0,-.163),(.132,-.210),(.208,-.152),
        (.174,-.089),(.09,-.10),(0,-.083),(-.09,-.1),(-.174,-.089)]],
        (0,.084,-.012),[BRONZE,GOLD],GILT,.115)
    m.gem(PAD,(0,.13,.024),(.179,.075,.171),BRONZE,GILT,12,7)
    m.gem(PAD,(0,.181,-.096),(.154,.052,.047),0x5b251a,GILT,10,5)
    for s in [-1,1]:
        for i in range(3):
            a = .46+.67*i
            m.gem(PAD,(s*.166*sin(a),.123,.168*cos(a)),(.078,.057,.065),
                  [0xffbb54,0xde9139,0xc7792a][i],GILT,7,5)
        # Eye sockets, round eyes and cheekbones. No tiny painted decals.
        m.gem(PAD,(s*.083,.191,.017),(.071,.026,.057),0x78311b,GILT,9,5)
        m.gem(PAD,(s*.084,.222,.009),(.032,.024,.031),LIGHT,GILT,9,6,smooth=True)
        m.gem(PAD,(s*.086,.244,.012),(.013,.009,.017),BEARD,GILT,7,4)
        m.gem(PAD,(s*.115,.184,-.052),(.062,.051,.052),GOLD,GILT,8,4)
        m.gem(PAD,(s*.049,.214,-.054),(.076,.043,.049),HONEY,GILT,9,6,smooth=True)
        # Short curved tusks.
        m.lathe(PAD,[(-.145,.009,.012,.201,s*.099),(-.128,.021,.024,.222,s*.106),
                     (-.092,.03,.028,.23,s*.11),(-.074,.022,.02,.224,s*.105)],
                [BRONZE,LIGHT,SUN],GILT,8,smooth=True)
        # S-shaped swirl with a thick angular outer lobe, readable at high pitch.
        contour = [(.004,.106),(.092,.153),(.168,.142),(.205,.089),(.16,.038),
                   (.109,.042),(.067,.025),(.022,.035)]
        m.plaque(PAD,[(s*u,.179,z) for u,z in contour], (0,.058,.008),
                 [BRONZE,GOLD],GILT,.22)
        m.gem(PAD,(.069*s,.233,.071),(.048,.018,.044),BEARD,GILT,10,5)
        spiral = []
        for i in range(12):
            a = i*.507
            r = .049-i*.00341
            p = (.07*s+r*s*cos(a),.254,.070+r*sin(a))
            if i:
                m.tube(PAD, spiral[-1], p, .017-i*.00065, LIGHT,GILT,6,tip=.0165-i*.00065)
            spiral.append(p)
    m.plaque(PAD,[(-.076,.196,.141),(0,.211,.173),(.092,.196,.148),
                  (.032,.207,.113),(0,.201,.082),(-.049,.202,.116)],
             (0,.035,.015), LIGHT,GILT,.20)
    m.gem(PAD,(0,.221,.009),(.046,.033,.072),HONEY,GILT,8,6)
    m.gem(PAD,(0,.254,-.032),(.061,.045,.037),LIGHT,GILT,8,4)
    for s in [-1,1]:
        m.gem(PAD,(s*.033,.288,-.044),(.013,.011,.012),0x632514,GILT,7,4)
    m.local()


def offhand(m):
    # A much lighter three-piece guard on the non-striking shoulder.
    for k in range(3):
        u = k*.053
        z = 1.64-k*.084
        shell = [(-.289-u,-.142,z+.051),(-.383-u,-.181,z+.017),(-.48-u,-.132,z-.034),
                 (-.502-u,.082,z-.053),(-.453-u,.161,z-.034),(-.345-u,.182,z+.034),
                 (-.29-u,.093,z+.055)]
        m.plaque('Pauldron_L', shell, (0,0,.041),[DARK,0x554959 if k==0 else BLUED],IRON,.105)
        m.gem('Pauldron_L',(-.412-u,.145,z+.025),(.023,.023,.021),GOLD,GILT,8,4)
