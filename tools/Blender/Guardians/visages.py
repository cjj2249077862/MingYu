"""Three silhouettes share the slant eye and split vermilion seal."""
from forge import *


def eyes(g, x, y, z, size=1):
    for s in (-1,1):
        def shape(coords,delta,color,finish):
            path=[(s*(x+u*size),z+v*size,-u*.36*size) for u,v in coords]
            g.relief('Head',path,y+delta,.007,color,finish)
        shape([(-.096,.034),(.107,.126),(.059,-.012),(-.057,-.038)],
              0,WINE,SILK)
        shape([(-.085,.021),(.107,.112),(.048,.001),(-.052,-.034)],
              .007,0x150916,INK)
        shape([(-.044,.008),(.053,.054),(.027,.012),(-.022,-.002)],
              .015,0xff6422,LIGHT)


def porcelain(g,role):
    h='Head'
    blade=role=='Blade'
    r = 1.24 if blade else (.95 if role=='Caster' else 1.)
    front=.387
    def level(z,w):
        x=w*r
        y=front-.36*x
        return [V(v) for v in ((0,front,z),(x,y,z),(.98*x,y-.051,z),(.63*x,.153,z),
                                (0,.104,z),(-.63*x,.153,z),(-.98*x,y-.051,z),(-x,y,z))]
    rows=[level(-.159 if blade else -.256,.063 if blade else .011),level(-.115,.189),
          level(.018,.241),level(.136,.217),level(.243,.063)]
    g.surface(h,rows,[CHALK,IVORY,IVORY,IVORY],PORCELAIN)
    eyes(g,.116*r,front-.116*r*.36+.004,-.022,r)
    for s in (-1,1):
        def plane(coords,tint):
            path=[(s*x*r,z,-x*r*.36) for x,z in coords]
            g.relief(h,path,front+.003,.008,tint,PORCELAIN)
        plane([(.107,-.069),(.187,-.052),(.142,-.107)],WINE)
        if blade:
            g.sweep(h,[(s*.108,.314,-.093,.062,.067),(s*.088,.332,-.156,.044,.04),
                       (s*.074,.353,-.256,.005,.008)],IVORY,PORCELAIN,Y,6)
    g.jewel(h,(0,.379,.108),.041,.096,0xa3273e,SILK)
    if not blade:
        g.relief(h,[(-.031,-.018),(0,.023,.016),(.031,-.018),(0,-.255,.011)],
                 .368,.021,PEARL,PORCELAIN,.51)


def imp(g):
    g.local((0,.083,1.951),turn(X,.18))
    h='Head'
    g.lathe(h,[(-.328,.187,.205),(-.228,.342,.286),(-.012,.405,.288,-.022),
               (.192,.343,.285,-.02),(.342,.165,.163),(.398,.037,.061,-.052)],
            [BLACK,COAL,COAL,SLATE,COAL],INK,9,shape=.82)
    for s in (-1,1):
        g.sweep(h,[(.289*s,.139,-.144,.069,.093),(.329*s,.187,.061,.072,.105),
                   (.221*s,.207,.246,.066,.082),(-.016*s,.179,.348,.045,.074)],
                [BLACK,COAL,COAL],INK,Y,5,.7)
        length=1 if s==1 else .63
        p=V((.237*s,.107,.201))
        g.sweep(h,[(*p,.112,.124),(.321*s,.142,.28,.091,.094),
                   (.365*s,.163,.24+.18*length,.063,.075),
                   ((.29 if s==1 else .38)*s,.206,.213+.383*length,.009 if s==1 else .051,.008 if s==1 else .041)],
                [CHALK,IVORY,PEARL],PORCELAIN,Y,7)
        if s<0:
            g.tube(h,(-.392,.187,.434),(-.404,.197,.507),.034,IVORY,PORCELAIN,5,tip=.004)
    g.tube(h,(-.336,.155,.346),(-.342,.161,.361),.081,BONE,PORCELAIN,7,tip=.079)
    porcelain(g,'Blade')
    g.local()


def watch(g):
    g.local((0,.026,1.962),turn(X,.156))
    h='Head'
    g.lathe(h,[(-.268,.212,.21),(-.057,.275,.278),(.13,.264,.248),
               (.271,.221,.219),(.31,.137,.143)], [BLACK,COAL,COAL,SLATE], INK,10)
    porcelain(g,'Pike')
    g.lathe(h,[(.075,.332,.388),(.117,.335,.397),(.218,.283,.287),
               (.312,.177,.192),(.334,.075,.104)], [TIN,COAL,STEEL,COAL],IRON,10,shape=.85)
    for s in (-1,1):
        for j in range(3):
            a=s*(1.15+j*.775)
            u=V((sin(a),cos(a),0))
            v=V((cos(a),-sin(a),0))
            g.panel(h,u*.264+Z*.098,u,v,.114,.143,.344,.078,[TIN,COAL,TIN])
        g.tube(h,(s*.286,.186,.086),(s*.33,.23,-.237),.021,TIN,IRON,5)
    g.lathe(h,[(.082,.346,.411),(.115,.342,.413),(.15,.337,.4),(.292,.213,.222)],
            [TIN,STEEL,COAL],IRON,10,shape=.72)
    g.jewel(h,(0,.407,.103),.075,.154,TIN,IRON)
    g.jewel(h,(0,.437,.105),.048,.116,RED,SILK)
    g.tube(h,(0,0,.313),(0,0,.519),.057,STEEL,IRON,8)
    g.tube(h,(0,0,.451),(0,0,.522),.097,TIN,IRON,8)
    for s in (-1,1):
        g.sweep('Fly',[(0,0,.514,.083,.071),(.045*s,-.132,.626,.107,.086),
                 (.074*s,-.286,.565,.109,.102),(.086*s,-.392,.324,.073,.102),
                 (.18*s,-.473,.103,.051,.087),(.296*s,-.911,-.046,.008,.009)],
                [RED,RED,WINE,RED,RED],SILK,X,6)
    g.local()


def diviner(g):
    h='Head'
    g.local((0,.057,1.945),turn(X,.268))
    g.lathe(h,[(-.35,.237,.221),(-.081,.236,.235),(.11,.287,.236),
               (.184,.233,.233)], [PLUM,BLACK,COAL],INK,10)
    porcelain(g,'Caster')
    g.lathe(h,[(.069,.635,.63),(.086,.737,.72),(.126,.712,.707),(.296,.423,.416),
               (.449,.114,.107)], [BLACK,BRASS,0x361645,0x39184b],SILK,12)
    g.lathe(h,[(.19,.647,.639),(.223,.589,.579),(.239,.548,.542)],
            [0x321039,0x7c3e86],INK,12,caps=False)
    for i in range(12):
        a=(i+.5)*tau/12
        v=V((sin(a),cos(a),0))
        g.tube(h,v*.11+.451*Z,v*.718+.127*Z,.012,COAL,INK,4,tip=.023)
    g.tube(h,(0,0,.424),(0,0,.507),.133,GOLD,METAL,8,tip=.084)
    g.local()
    # Leave an open arc at the front so the mask is visible below the hat.
    for s in (-1,1):
        for j in range(3):
            a = s*(.64+.892*j)
            axis = turn(X,.268) @ turn(Z,-a)
            g.local(V((0,.057,1.945))+axis@V((0,.695,.116)), axis)
            g.box(h,(0,0,0),(.118,.105,.069),GOLD,METAL,.18)
            g.relief('Fly',[(-.074,0),(.074,0),(.077,-.374),(-.08,-.364)],-.009,.019,IVORY,PORCELAIN)
            g.hoop('Fly',(0,.014,-.087),X,Z,.034,.01,WINE,SILK,7,4)
            g.relief('Fly',[(-.05,-.148),(.046,-.132),(-.008,-.215),(.023,-.203),(-.031,-.33),(-.019,-.199)],
                     .011,.005,WINE,SILK)
            g.local()
