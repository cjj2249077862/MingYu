"""Faceted castings, layered cloth and shallow relief for the ghost market cast."""
from math import cos, sin, pi, tau, radians
from geometry import Builder, V, X, Y, Z, ZERO, turn, ring

IRON, PORCELAIN, INK, METAL, SILK, LIGHT = 11, 12, 13, 14, 15, 16
SHADOW, BLACK, COAL, SLATE = 0x160f21, 0x231b2c, 0x342b43, 0x52435b
IVORY, BONE, PEARL, CHALK = 0xffebca, 0xc18c6e, 0xfff6e3, 0xe1bd99
BRASS, GOLD, GILT, GLOW = 0xa75d28, 0xe99637, 0xffc86a, 0xffe3a2
STEEL, EDGE, TIN = 0x797892, 0xe4e3ee, 0xa4acc8
WINE, RED, FIRE = 0x6b182d, 0xb82c40, 0xf24434
PLUM, GRAPE, JADE = 0x5d3164, 0x8e479f, 0x3fcaa9
SIDES = ((-1,'L'),(1,'R'))


class Cast(Builder):
    def relief(self, joint, path, y, thickness, tint, finish=IRON, bevel=0):
        # The die lies in the XZ plane. A point may supply a relief depth.
        self.plaque(joint, [(p[0], y+(p[2] if len(p)>2 else 0), p[1]) for p in path],
                    Y*thickness, tint, finish, bevel)

    def rivet(self, joint, center, r=.027, color=GILT, normal=Y):
        c = V(center)
        self.tube(joint, c-normal*r*.25, c+normal*r*.65, r, color, METAL, 6, tip=.64*r)

    def jewel(self, joint, center, x, z, tint, finish=METAL):
        self.relief(joint, [(x+center[0],center[2]), (center[0],z+center[2]),
                            (-x+center[0],center[2]), (center[0],center[2]-z)],
                    center[1], min(x,z)*.58, tint, finish, .72)

    def bead(self, joint, center, r, tint, finish=METAL, n=6):
        self.gem(joint, center, (r,r,r), tint, finish, n, 3)

    def sweep(self, joint, path, tint, finish, width=X, n=6, shape=1):
        # Each station describes a local ellipse (x,y,z,width,depth).
        points = [V(row[:3]) for row in path]
        rows = []
        tangent = None
        for i, (p,station) in enumerate(zip(points,path)):
            forward = (points[min(i+1,len(path)-1)]-points[max(i-1,0)]).normalized()
            if not i:
                t = width if abs(forward.dot(width)) < .98 else (Y if abs(forward.y)<.9 else Z)
            else:
                t = tangent
            normal = forward.cross(t).normalized()
            tangent = normal.cross(forward)
            rows.append(ring(p, tangent*station[3], normal*station[4], n, pi/n,shape))
        self.surface(joint, rows, tint, finish)

    def hoop(self, joint, center, u, v, radius, thick, tint, finish=METAL, count=12, facets=5):
        axis = u.cross(v)
        rows = []
        for j in range(count+1):
            a = tau*j/count
            ray = u*cos(a)+v*sin(a)
            rows.append(ring(V(center) + radius*ray, ray*thick, axis*thick, facets))
        self.surface(joint, rows, tint, finish, caps=False)

    def band(self, joint, z, width, depth, h, color, finish=METAL, n=10):
        self.lathe(joint, [(z-h/2,width,depth),(z+h/2,width,depth)], color, finish,n,shape=.84)

    def chain(self, joint, points, r, color, finish=METAL, n=5):
        for u,v in zip(points,points[1:]):
            self.tube(joint,u,v,r,color,finish,n)

    def panel(self, joint, center, u, v, a, b, c, tilt, palette, tip=0):
        # Flared shingle, with two narrow metal edges that follow its rake.
        # u points out of the garment. v follows its circumference.
        rows = []
        for f in (0,.1,.91,1):
            p = V(center)+tilt*f*u-c*f*Z
            w = a+(b-a)*f
            rows.append([p-w*v,p+w*v,p+w*v+.029*u,p+u*.041+v*.83*w,
                         p+u*.047-Z*tip*f,p+u*.041-v*.83*w,p-w*v+.029*u])
        self.surface(joint,rows,palette,IRON)

    def boot(self, side, hue, metal, size=1.):
        name = 'Boot_'+side
        self.lathe(name,[(0,.127*size,.194,.081),(.034,.146*size,.226,.086),
                         (.076,.149*size,.228,.086),(.141,.138*size,.212,.074),
                         (.189,.127*size,.169,.037),(.234,.102*size,.109)],
                   [BLACK,metal,hue,hue,COAL],IRON,8,shape=.60,phase=pi/8)
        self.lathe(name,[(.057,.156*size,.236,.088),(.073,.158*size,.237,.088)],
                   metal,METAL,8,shape=.61,phase=pi/8)
