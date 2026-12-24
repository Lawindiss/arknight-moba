"""Gilded armillary on a low stepped limestone terrace. Front faces -Y."""
import math
import bpy
from studio import *


def turned(name, x, y, profile, mat, sides=32):
    vertices = [(x + r * math.cos(t * math.tau / sides),
                 y + r * math.sin(t * math.tau / sides), h)
                for h, r in profile for t in range(sides)]
    faces = [(r*sides+i, r*sides+(i+1)%sides,
              (r+1)*sides+(i+1)%sides, (r+1)*sides+i)
             for r in range(len(profile)-1) for i in range(sides)]
    last = (len(profile)-1)*sides
    faces.extend([tuple(reversed(range(sides))), tuple(range(last,last+sides))])
    return mesh(name, vertices, faces, mat)


def urn(x):
    y = -.72
    turned("Fluted garden bowl", x,y, [(.06,.9),(.20,1.04),(.32,.8),(.47,.57),
           (.68,.60),(.83,.83),(1.04,1.22),(1.21,1.28),(1.32,1.26)], "marble", 24)
    torus("Bronze rim", (x,y,1.23),1.25,.065,"bronze")
    sphere("Evergreen cushion", (x,y,1.39),(1.34,1.13,.59),"olive")
    petals = {key: ([],[]) for key in ("rose","cream","gold","leaf")}
    def polygon(key, points):
        verts, faces = petals[key]
        faces.append(tuple(range(len(verts),len(verts)+len(points))))
        verts.extend(points)
    for i in range(29):
        a = i*2.399963 + x
        r = math.sqrt((i+.45)/29)
        cx,cy = x+1.25*r*math.cos(a), y+1.03*r*math.sin(a)
        h = 1.47 + .54*math.sqrt(1-r*r)
        for j in range(5):
            t = a + j*math.tau/5
            ox,oy = math.cos(t),math.sin(t)
            polygon("rose" if i%4 else "cream", [(cx,cy,h),(cx+.16*ox+.09*oy,cy+.16*oy-.09*ox,h+.06),
                    (cx+.23*ox,cy+.23*oy,h+.10),(cx+.16*ox-.09*oy,cy+.16*oy+.09*ox,h+.06)])
        polygon("gold",[(cx+.056*math.cos(k*math.tau/6),cy+.056*math.sin(k*math.tau/6),h+.055) for k in range(6)])
        t=a+.5
        vx,vy=math.cos(t),math.sin(t)
        polygon("leaf",[(cx,cy,h-.09),(cx+.24*vx+.075*vy,cy+.24*vy-.075*vx,h),
                (cx+.42*vx,cy+.42*vy,h-.02),(cx+.24*vx-.075*vy,cy+.24*vy+.075*vx,h)])
    for mat,(verts,faces) in petals.items():
        mesh("Rose bed "+mat,verts,faces,mat)


def build():
    box("Buried terrace foundation",(0,.42,-.20),(12.7,4.9,1.18),"shadow",.15)
    box("Pale terrace curb",(0,.42,.47),(12.88,5.00,.23),"marble",.09)
    box("Alternating terrace fascia",(0,.42,.69),(12.49,4.70,.26),"stone",.08)
    box("Promenade coping",(0,.42,.90),(12.68,4.86,.17),"ivory",.085)
    for i in range(3):
        y=-4.64+i*.86
        box("Stair riser",(0,y+.48,.04+i*.29),(7.9,.98,.32),"stone",.07)
        box("Stair tread",(0,y+.49,.235+i*.29),(8.04,1.06,.105),"ivory",.04)
    for sign in (-1,1):
        x=sign*4.70
        box("Wing pedestal",(x,1.11,1.20),(1.96,2.39,.47),"stone",.10)
        box("Wing cap",(x,1.11,1.48),(2.14,2.57,.18),"marble",.08)
        urn(sign*6.05)

    # Stepped low drum, incised compass and the bifurcating bronze cradle.
    y=.47
    turned("Altar drum",0,y,[(.97,2.07),(1.08,2.19),(1.24,2.17),
           (1.36,1.86),(1.49,1.86),(1.55,1.98)],"marble")
    torus("Compass inset",(0,y,1.56),1.73,.053,"gold")
    for i in range(12):
        a=i*math.tau/12
        x,y2=math.cos(a),math.sin(a)
        rod("Compass index",(1.56*x,y+1.56*y2,1.57),(1.76*x,y+1.76*y2,1.57),.027,"bronze")
    turned("Instrument foot",0,y,[(1.55,1.0),(1.68,.99),(1.8,.65),(2.08,.47)],"bronze")
    for sign in (-1,1):
        rod("Cradle diagonal",(sign*.39,y,1.85),(sign*1.58,y,2.89),.12,"gold")
        sphere("Pivot boss",(sign*1.55,y,2.91),(.22,.19,.22),"bronze")
    center=(0,y,3.18)
    torus("Equatorial band",center,1.38,.085,"gold",(math.radians(21),math.radians(-16),0))
    torus("Meridian standing band",center,1.56,.094,"bronze",(math.radians(79),0,math.radians(-16)))
    torus("Zodiac inclined band",center,1.24,.115,"gold",(math.radians(43),math.radians(-30),math.radians(53)))
    torus("Polar orbit",center,1.01,.048,"gold",(math.radians(66),math.radians(21),math.radians(90)))
    rod("Celestial axis",(-.40,y-.20,1.93),(.44,y+.22,4.56),.065,"bronze")
    sphere("Sun boss",center,(.48,.48,.48),"gold")
    # Sixteen chased sun rays are cut as facets in one mesh, leaving air between them.
    vertices,faces=[],[]
    for i in range(16):
        a=math.tau*i/16
        dx,dz=math.cos(a),math.sin(a)
        r=.82 if i%2==0 else .67
        k=len(vertices)
        vertices.extend([(.43*dx-.11*dz,y,3.18+.43*dz+.11*dx),
                         (r*dx-.055*dz,y-.03,3.18+r*dz+.055*dx),
                         (.43*dx+.11*dz,y,3.18+.43*dz-.11*dx),
                         (.44*dx,y-.16,3.18+.44*dz),(.44*dx,y+.12,3.18+.44*dz)])
        faces.extend([tuple(k+j for j in face) for face in [(0,1,3),(3,1,2),(2,1,4),(4,1,0)]])
    mesh("Cut rays of the sun",vertices,faces,"gold")
    for i in range(2):
        sphere("Garden stepping stone",((-.83,.40)[i],-6.65+1.34*i,-.03),(1.06,.65,.26),"stone")
