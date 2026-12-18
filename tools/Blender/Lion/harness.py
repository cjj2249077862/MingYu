"""Cuirass, riveted bronze boss, three articulated skirt lames and scarf."""
from math import pi, sin, cos
from geometry import V, X, Y, Z, ring
from skeleton import SIDES, SKIRT_SEGMENTS, RIBBON_SEGMENTS, skirt, ribbon

GILT, IRON, SILK = 14, 11, 15
SUN, GOLD, EDGE, OXIDE = 0xffda80, 0xe9a044, 0xb0682c, 0x6e3421
LEATHER, OXBLOOD = 0x512730, 0x852a2b
DARK, BLUED, RIDGE = 0x241e2c, 0x3c3444, 0x605261
RED, RUBY, BRIGHT = 0xd41719, 0x9c1421, 0xfe3928


def cuirass(m):
    # A flexible undercoat, beneath separately weighted hard plates.
    weights = ['Hips', 'Hips', {'Hips': .45, 'Spine': .55}, 'Spine',
               {'Spine': .44, 'Chest': .56}, 'Chest', 'Chest', 'Chest']
    m.lathe(lambda i, _: weights[i],
            [(.89, .259, .208), (1.083, .274, .203), (1.145, .241, .182),
             (1.242, .26, .198), (1.369, .32, .206), (1.515, .369, .221),
             (1.635, .322, .162), (1.696, .161, .126)],
            [DARK, DARK, LEATHER, 0x402f3b, BLUED, 0x302d3a, 0x272432], IRON, shape=.85)
    m.lathe('Spine', [(1.143,.263,.213), (1.24,.281,.215), (1.314,.291,.227),
                      (1.411,.31,.213)], [0x231e2b, LEATHER, DARK], IRON, shape=.87)
    m.lathe('Chest', [(1.254,.269,.213), (1.358,.333,.241), (1.475,.377,.23),
                     (1.57,.378,.214), (1.654,.306,.183), (1.686,.206,.165)],
            [DARK, 0x433541, 0x39303b, BLUED, 0x4c414c], IRON, shape=.86)
    # Raised hexagonal plate with a convex center ridge.
    def shield(scale, depth, z, color, finish):
        shape = [(-.135, 1.254), (.135,1.254), (.254,1.393), (.146,1.545),
                 (-.146,1.545),(-.254,1.393)]
        rim = [V((x*scale, depth-.68*x*x, 1.394 + (h-1.394)*scale+z)) for x,h in shape]
        mid = [v.lerp(V((0,depth+.049,1.4)), .15) for v in rim]
        inner = [v.lerp(V((0,depth+.048,1.414)), .89) for v in rim]
        m.surface('Chest', [[p-Y*.028 for p in rim],rim,mid,inner], color, finish)
    shield(1.0, .248, .007, [OXIDE, SUN, EDGE], GILT)
    shield(.867, .261, .007, [0x431e24,0x9a3930,0x7f2b2b], IRON)
    for s,_ in SIDES:
        m.gem('Chest', (s*.116,.277,1.479), (.021,.013,.021), GOLD,GILT,8,4)
        m.plaque('Chest',[(s*x,y,z) for x,y,z in
                 [(.109,.230,1.522),(.168,.223,1.503),(.248,.127,1.664),(.19,.149,1.681)]],
                 (0,.018,.008), GOLD, GILT, .1)
        m.tube('Chest',(s*.093,-.221,1.511),(s*.26,-.143,1.644), .038, LEATHER, IRON, 6)
    # The boss is deliberately visible at high camera elevation.
    m.tube('Chest',(0,-.188,1.434),(0,-.259,1.434),.157,[OXIDE,EDGE,GOLD],GILT,20,edge=.012)
    m.tube('Chest',(0,-.245,1.434),(0,-.273,1.434),.123,OXIDE,GILT,20)
    m.gem('Chest',(0,-.265,1.434),(.112,.063,.112),0xd28a3e,GILT,16,9,smooth=True)
    m.gem('Chest',(0,-.326,1.434),(.016,.012,.016),SUN,GILT,8,5)

    m.lathe('Spine', [(1.23,.28,.222), (1.253,.305,.243), (1.281,.305,.244), (1.284,.294,.231)],
            [OXIDE,GOLD,SUN], GILT, shape=.88)
    m.lathe('Hips', [(1.043,.303,.233),(1.067,.323,.256),(1.133,.326,.258),(1.156,.303,.231)],
            [0x2d161a,LEATHER,0x54232a],IRON,shape=.78)
    m.box('Hips',(0,.257,1.108),(.167,.054,.147),GOLD,GILT,.28)
    m.box('Hips',(0,.289,1.108),(.119,.025,.099),0x884722,GILT,.27)
    m.box('Hips',(0,.302,1.108),(.09,.012,.07),EDGE,GILT,.22)
    for i in range(1,10):
        a = i*pi/5
        m.gem('Hips',(.346*sin(a),.268*cos(a),1.105),(.023,.023,.024),GOLD,GILT,8,4)


def tassets(m):
    # Each sector hangs from its own hinge. Lamellae overlap in BOTH directions.
    width = pi/SKIRT_SEGMENTS
    # Flexible fabric below the top two plates closes the hinge gaps on a lunge.
    rows = []
    for z,x,y in [(1.06,.297,.216),(.864,.345,.271),(.708,.387,.298),(.647,.384,.292)]:
        rows.append([V((x*sin(j*width/2),y*cos(j*width/2),z)) for j in range(SKIRT_SEGMENTS*4)])
    def lining(i,j):
        a = j / 4 - .5
        left = int(a // 1)
        amount = [0,.55,.81,.90][i]
        w = (a-left)*amount
        return {'Hips':1-amount,
                skirt(left%SKIRT_SEGMENTS)[1]:amount-w,skirt((left+1)%SKIRT_SEGMENTS)[1]:w}
    m.surface(lining,rows,[DARK,0x201b28,0x191520],IRON,caps=False)
    for j in range(SKIRT_SEGMENTS):
        angle, joint, _ = skirt(j)
        def at(a, z, r):
            t = (1.074-z)/.64
            return V((sin(a)*(.317+.171*t+r), cos(a)*(.243+.12*t+r), z))

        def panel(a, span, lo, hi, outside, colors, finish, steps):
            def rail(z, r):
                ts = [a+span*(i*2/steps-1) for i in range(steps+1)]
                return ([at(t,z,r) for t in ts] +
                        [at(t,z,r-.027) for t in reversed(ts)])
            m.surface(joint, [rail(lo,outside-.008), rail(lo+.012,outside),
                              rail(hi-.019,outside-.026), rail(hi,outside-.036)], colors,finish)
        for k in range(3):
            bottom = .895-.177*k
            depth = .031 if j % 2 == 0 else .022
            front = j in (0, 3, 4, 7)
            main = (0x433747 if front else 0x39313f) if k == 0 else (0x3b3442 if front else 0x322c3a)
            panel(angle,width+.034,bottom,bottom+.197,depth,[DARK,main,DARK],IRON,5)
            panel(angle,width+.036,bottom-.002,bottom+.042,depth+.024,
                  [EDGE,GOLD,0xffcf70],GILT,5)
            if front:
                a = angle+(.184 if j in (0,4) else -.184)
                panel(a,.077,bottom-.011,bottom+.184,depth+.033,[LEATHER,OXBLOOD,LEATHER],IRON,2)
                m.gem(joint,at(a,bottom+.062,depth+.034),(.024,.024,.024),GOLD,GILT,8,5)
    m.plaque('Tabard',[(-.123,-.261,.639),(.123,-.261,.639),(.118,-.367,.181),
                       (0,-.344,.323),(-.118,-.367,.181)],(0,-.028,.001),OXBLOOD,SILK,.056)


def scarf(m):
    m.lathe('Neck', [(1.559,.118,.113),(1.69,.127,.116),(1.885,.132,.119,.01)],0xb75b38,12,12)
    # Two crossing folds meet in a pointed V, with the knot clear of the gorget.
    for s in [-1,1]:
        rows = []
        for rise, r in [(0,.188),(.047,.229),(.125,.254),(.158,.242),(.164,.192)]:
            edge = []
            for i in range(20):
                a = i*pi/10
                z = 1.632+rise+.016*s+.048*sin(a)*s-.063*max(0,cos(a))**6
                edge.append(V((r*1.06*sin(a),r*cos(a)-.009,z)))
            rows.append(edge)
        m.surface('Chest', rows, [RUBY, RED if s > 0 else 0xad141b, BRIGHT, RED], SILK)
    m.gem('Chest',(0,-.255,1.701),(.145,.097,.094),0xad141a,SILK,10,6)

    for s,side in SIDES:
        rows,weights = [],[]
        total = RIBBON_SEGMENTS
        for i in range(total*3+1):
            t = i / (total*3)
            j = min(i//3, total-1)
            u = i/3-j
            weights.append({f'Silk_{side}{k}': w for k,w in
                         [(j-1,max(0,.5-u)),(j,1-abs(u-.5)),(j+1,max(0,u-.5))]
                         if k>=0 and k<total and w>0})
            if j==0 and u<.5 or j==total-1 and u>.5:
                weights[-1] = {f'Silk_{side}{j}':1}
            at = ribbon(s,j).lerp(ribbon(s,j+1),u)
            w = (.103+.056*sin(pi*t))*(1-.93*t**8)
            uvec = V((.81, .14*s, s*.58)).normalized()
            normal = uvec.cross(V((s*.2,-1,-.1))).normalized()
            rows.append([at-w*uvec,at-.4*w*uvec-.265*w*normal,at+.42*w*uvec-.268*w*normal,
                         at+w*uvec,at+.31*w*normal])
        def bind(i,k):
            return weights[i]
        m.surface(bind, rows, RED, SILK, smooth=True)
