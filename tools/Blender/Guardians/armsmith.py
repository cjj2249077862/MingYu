"""Weapons in bind space: grip at origin, tip on +Z, edge towards +Y."""
from forge import *

W='Weapon'
SHAFT=0x662938
LENGTH={'Blade':1.076, 'Pike':2.465, 'Caster':1.256, 'Elite':2.201, 'Weaver':1.15, 'King':2.16}


def dao(g):
    g.tube(W,(0,0,-.209),(0,0,.185),.048,BLACK,IRON,7)
    g.hoop(W,(0,0,-.273),Y,Z,.081,.023,GOLD,METAL,10)
    g.box(W,(0,0,.152),(.173,.328,.058),GOLD,METAL,.24)
    g.box(W,(0,0,.191),(.113,.212,.053),BRASS,METAL,.16)
    rows=[]
    for z,y,wide in ((.196,0,.12),(.371,.014,.151),(.762,.013,.179),(.999,-.043,.181),(1.076,-.093,.185)):
        rows.append([V((x,y+v*wide,z+dz)) for x,v,dz in
                     ((-.03,-.92,0),(-.039,.54,0),(0,1,.004),(.039,.54,0),(.03,-.92,0))])
    g.surface(W,rows,[0x8b7680,0xb2a6a4,0xb2a6a4,0x877684],IRON)
    g.surface(W,[[row[1]+X*-.002,row[2]-.003*X,row[2]+.003*X,row[3]+X*.002] for row in rows],
              PEARL,IRON)
    for s in (-1,1):
        for z in (.25,.349):
            g.rivet(W,(s*.036,-.04,z),.019,BRASS,X*s)


def shaft(g,lo,hi,weight=1):
    g.tube(W,(0,0,lo),(0,0,hi),.044*weight,SHAFT,IRON,8,tip=.039*weight)
    for z in (lo,lo+.079,hi-.132,hi-.079):
        g.tube(W,(0,0,z),(0,0,z+.048),.061*weight,GOLD,METAL,8)
    g.tube(W,(0,0,lo-.071),(0,0,lo),.031*weight,GILT,METAL,8,tip=.067*weight)


def spear(g):
    shaft(g,-.591,1.997)
    g.tube(W,(0,0,1.88),(0,0,2.077),.046,GOLD,METAL,8,tip=.079)
    g.bead(W,(0,0,1.814),.084,RED,SILK,7)
    for i in (-1,0,1):
        g.sweep(W,[(0,.022,1.818,.036,.027),(i*.073,-.068,1.661,.057,.029),
                   (i*.096,-.117,1.407+.071*i,.029,.019)], [RED,WINE],SILK,X,5,.67)
    g.lathe(W,[(2.015,.061,.044),(2.144,.129,.076),(2.465,.003,.004)],
            [TIN,EDGE],IRON,4)
    for s in (-1,1):
        g.relief(W,[(0,2.035),(.095,2.156),(0,2.421),(-.095,2.156)],s*.023,s*.047,
                 0xbbc5d3,IRON,.78)


def staff(g):
    shaft(g,-.94,.934,.79)
    g.tube(W,(0,0,-1.183),(0,0,-1.018),.067,RED,SILK,8,tip=.021)
    g.bead(W,(0,0,-1.021),.055,GOLD)
    g.tube(W,(0,0,.898),(0,0,.975),.119,GOLD,METAL,8,tip=.071)
    for s in (-1,1):
        g.sweep(W,[(0,0,.962,.068,.074),(.128*s,0,.994,.067,.064),
                   (.23*s,0,1.127,.052,.047),(.242*s,0,1.255,.034,.035),
                   (.181*s,0,1.378+.102*s,.005,.006)], [BRASS,GOLD,GOLD,GILT],METAL,Y,6)
    g.lathe(W,[(1.054,.009,.009),(1.254,.129,.124),(1.413,.005,.005)],
            [0x9733d2,0xeb93ff],LIGHT,6)


def outfit(g,role,anchor):
    g.local(anchor)
    if role=='Blade':
        dao(g)
    elif role=='Pike':
        spear(g)
    elif role=='Caster':
        staff(g)
    elif role=='Elite':
        from captain import halberd
        halberd(g)
    elif role=='Weaver':
        from opera import fan
        fan(g)
    elif role=='King':
        from regalia import greatsword
        greatsword(g)
    else:
        raise KeyError(role)
    g.local()
