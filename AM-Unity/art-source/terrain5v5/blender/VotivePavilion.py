"""An open octagonal shrine with carved arcades and a ribbed lantern roof."""
import bpy
from math import sin, cos, pi
from studio import *


def radial(angle, radius, z):
    return (radius*cos(angle), radius*sin(angle), z)


def bay_angle(i):
    # The first arch opens straight towards -Y.
    return -pi/2 + i*pi/4


def arcade(i):
    a=bay_angle(i)
    depth=1.51*cos(pi/8)
    def p(x, inset, z):
        return ((depth+inset)*cos(a)-x*sin(a),
                (depth+inset)*sin(a)+x*cos(a),z)
    # Nine tapered voussoirs form an actual hole; both reveals are modelled.
    spring=1.88
    for j in range(9):
        t0=j*pi/9+.015
        t1=(j+1)*pi/9-.015
        key=j==4
        outer=.57+(.065 if key else 0)
        def face(d):
            return [p(.435*cos(t0),d,spring+.52*sin(t0)),
                    p(outer*cos(t0),d,spring+(outer+.12)*sin(t0)),
                    p(outer*cos(t1),d,spring+(outer+.12)*sin(t1)),
                    p(.435*cos(t1),d,spring+.52*sin(t1))]
        verts=face(.09+(.035 if key else 0))+face(-.11)
        mesh("Projecting keystone" if key else "Limestone voussoir",verts,
             [(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],
             "marble" if key else "ivory")
    # The rear rail is interrupted at the entry and its opposite.
    if i not in (0,4):
        rod("Bronze rail",p(-.46,0,1.03),p(.46,0,1.03),.027,"bronze")
        for u in (-.28,0,.28):
            rod("Rail baluster",p(u,0,.58),p(u,0,1.03),.024,"bronze")


def canopy():
    # Copper sheets follow a flared skirt, then a steep upper pitch. Narrow
    # raised seams make the facets legible from a top-down battle camera.
    rings=[(1.80,2.51),(1.83,2.60),(1.31,2.78),(.82,3.17),(.59,3.36)]
    for i in range(8):
        a=bay_angle(i)-pi/8
        b=a+pi/4
        for j in range(len(rings)-1):
            r0,z0=rings[j]
            r1,z1=rings[j+1]
            panel=[radial(a,r0,z0),radial(b,r0,z0),radial(b,r1,z1),radial(a,r1,z1)]
            mesh("Canted copper roof panel",panel,[(0,1,2,3)],"teal" if j else "ivory")
            rod("Standing hip seam",panel[0],panel[3],.029,"gold" if i%2==0 else "bronze")
        eave1=radial(a,1.82,2.56)
        eave2=radial(b,1.82,2.56)
        rod("Octagonal eave band",eave1,eave2,.043,"gold")
        # An enamel lozenge is inset in the middle pitch of each facet.
        corners=[radial(a,1.31,2.78),radial(b,1.31,2.78),radial(b,.82,3.17),radial(a,.82,3.17)]
        def point(u,v):
            return tuple((1-v)*((1-u)*corners[0][n]+u*corners[1][n])
                         +v*((1-u)*corners[3][n]+u*corners[2][n])
                         +(.016 if n==2 else 0) for n in range(3))
        diamond=[point(.5,.11),point(.71,.53),point(.5,.92),point(.29,.53)]
        mesh("Inlaid enamel",diamond,[(0,1,2,3)],"rose" if i%2==0 else "glass")
        for c,d in zip(diamond,diamond[1:]+diamond[:1]):
            rod("Gilt bezel",c,d,.014,"gold")


def beacon():
    cylinder("Lantern seat",(0,0,3.39),.64,.12,"gold",8)
    cylinder("Octagonal glazing",(0,0,3.63),.45,.42,"glass",8)
    for i in range(8):
        a=bay_angle(i)-pi/8
        rod("Lantern lead",radial(a,.458,3.44),radial(a,.458,3.83),.025,"bronze")
    cylinder("Lantern fascia",(0,0,3.84),.53,.09,"ivory",8)
    corners=[radial(bay_angle(i)-pi/8,.56,3.87) for i in range(8)]
    top=(0,0,4.20)
    mesh("Octagonal lantern cap",corners+[top],[(i,(i+1)%8,8) for i in range(8)],"teal")
    rod("Orb pin",(0,0,4.13),(0,0,4.38),.024,"gold")
    torus("Votive halo",(0,0,4.32),.13,.025,"gold",(pi/2,0,0))


def build():
    for name,z,r,h,mat in [("Lower octagonal step",.09,1.93,.18,"shadow"),
                            ("Processional step",.235,1.82,.13,"stone"),
                            ("Marble dais",.38,1.70,.16,"marble"),
                            ("Inlaid pavement",.47,1.61,.04,"ivory")]:
        cylinder(name,(0,0,z),r,h,mat,8)
    torus("Floor inlay",(0,0,.50),1.12,.027,"gold")
    for i in range(8):
        a=bay_angle(i)-pi/8
        for name,z,r,h,mat in [("Pier plinth",.56,.23,.14,"stone"),
                               ("Attic base",.68,.18,.13,"ivory"),
                               ("Column shaft",1.27,.126,1.08,"marble"),
                               ("Neck ring",1.78,.15,.08,"gold"),
                               ("Arcade capital",1.88,.225,.14,"ivory")]:
            cylinder(name,radial(a,1.51,z),r,h,mat,8 if r>.2 else 16)
        # The piers take the roof loads around the sides of each opening.
        cylinder("Cornice corbel",radial(a,1.51,2.21),.15,.53,"stone",8)
        arcade(i)
    # A small votive hanging bowl can be seen through the archways.
    cylinder("Ceiling boss",(0,0,2.63),.18,.18,"bronze",12)
    for i in range(3):
        a=i*2*pi/3
        rod("Lamp chain",radial(a,.08,2.58),radial(a,.30,1.66),.018,"gold")
    sphere("Hanging bronze basin",(0,0,1.62),(.35,.35,.14),"bronze")
    torus("Votive lip",(0,0,1.67),.31,.036,"gold")
    sphere("Votive glass",(0,0,1.75),(.19,.19,.18),"rose")
    canopy()
    beacon()
