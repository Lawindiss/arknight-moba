"""A limestone chapel with a copper nave roof and an eight-petal rose."""
import bpy
from math import cos, sin, pi
from studio import *


def gable(name, half, eave, crest, front, back, mat):
    verts = [(x, y, z) for y in (front, back)
             for x, z in [(-half, eave), (half, eave), (0, crest)]]
    mesh(name, verts, [(0,1,2), (5,4,3), (3,4,1,0), (1,4,5,2), (2,5,3,0)], mat)


def roof_panel(name, corners, mat):
    verts = corners + [(x,y,z-.065) for x,y,z in corners]
    mesh(name, verts, [(0,1,2,3), (7,6,5,4), (0,4,5,1), (1,5,6,2),
                       (2,6,7,3), (3,7,4,0)], mat)


def pointed_light(origin, axis, width, height, door=False):
    x,y,z = origin
    def p(dx, dz):
        return (x+axis[0]*dx,y+axis[1]*dx,z+dz)
    w=width/2
    contour=[(-w,0),(w,0),(w,height*.59),(.78*w,.75*height),
             (0,height),(-.78*w,.75*height),(-w,.59*height)]
    verts=[p(a,b) for a,b in contour]
    mesh("Oak portal" if door else "Lancet glazing",verts,[tuple(range(7))],"bronze" if door else "glass")
    for a,b in zip(verts,verts[1:]+verts[:1]):
        rod("Carved lancet reveal",a,b,.052,"ivory")
    rod("Meeting stile" if door else "Stone mullion",p(0,.02),p(0,height-.06),.023,"gold")
    if not door:
        rod("Transom",p(-w,.56*height),p(w,.56*height),.023,"bronze")


def rose_window():
    # Each petal has two colours and its own pointed lead outline.
    y, z0 = -2.494, 3.04
    def point(a,r,depth=0):
        return (cos(a)*r,y-depth,z0+sin(a)*r)
    disk=[point(i*pi/24,.79) for i in range(48)]
    mesh("Rose window stone recess",disk,[tuple(range(48))],"shadow")
    for r,tube,mat,depth in [(.83,.085,"ivory",.035),(.74,.024,"gold",.065),(.21,.036,"stone",.072)]:
        torus("Archivolt",(0,y-depth,z0),r,tube,mat,(pi/2,0,0))
    for i in range(8):
        a=i*pi/4
        bottom=point(a,.17,.06)
        tip=point(a,.72,.06)
        right=point(a+.32,.45,.06)
        left=point(a-.32,.45,.06)
        mesh("Ruby half petal",[bottom,left,tip],[(0,1,2)],"rose" if i%2==0 else "glass")
        mesh("Sea-glass half petal",[bottom,tip,right],[(0,1,2)],"glass" if i%2==0 else "teal")
        for a1,b1 in [(bottom,left),(left,tip),(tip,right),(right,bottom)]:
            rod("Lead came",a1,b1,.022,"bronze")
        sphere("Gold foil star",point(a+pi/8,.63,.065),(.038,.018,.038),"gold")
    sphere("Gilded boss",(0,y-.086,z0),(.13,.035,.13),"gold")


def belfry():
    cy=.90
    box("Belfry drum",(0,cy,4.30),(1.28,1.20,.42),"stone")
    box("Belfry sill",(0,cy,4.53),(1.38,1.31,.10),"ivory")
    for x in (-.49,.49):
        for y in (cy-.46,cy+.46):
            cylinder("Bell post foot",(x,y,4.65),.141,.15,"ivory",8)
            cylinder("Bell post",(x,y,4.99),.093,.56,"stone",8)
            cylinder("Bell post capital",(x,y,5.30),.14,.12,"gold",8)
    # Lathed bell shell hangs free between the piers.
    lip=[(.32,4.69),(.34,4.73),(.25,4.80),(.18,5.03),(.11,5.09)]
    verts=[(r*cos(i*pi/12),cy+r*sin(i*pi/12),z) for r,z in lip for i in range(24)]
    faces=[(k*24+i,k*24+(i+1)%24,(k+1)*24+(i+1)%24,(k+1)*24+i)
           for k in range(len(lip)-1) for i in range(24)]
    mesh("Cast bronze bell",verts,faces,"bronze")
    rod("Bell hanger",(0,cy,5.07),(0,cy,5.41),.044,"bronze")
    sphere("Bell clapper",(0,cy,4.70),(.085,.085,.11),"gold")
    box("Belfry cornice",(0,cy,5.42),(1.43,1.35,.16),"ivory")
    corners=[(-.78,cy-.74,5.48),(.78,cy-.74,5.48),(.78,cy+.74,5.48),(-.78,cy+.74,5.48)]
    cap=(0,cy,6.06)
    mesh("Belfry lead cap",corners+[cap],[(i,(i+1)%4,4) for i in range(4)],"teal")
    for p in corners: rod("Hip flashing",p,cap,.026,"bronze")
    rod("Finial needle",cap,(0,cy,6.32),.024,"gold")
    sphere("Finial orb",(0,cy,6.13),(.072,.072,.072),"gold")


def build():
    box("Weathered footing",(0,0,.12),(6.16,5.50,.24),"shadow",.08)
    box("Limestone plinth",(0,0,.30),(5.98,5.32,.16),"marble",.06)
    box("Nave",(0,0,1.65),(3.60,4.85,2.56),"stone")
    gable("Carved nave tympanum",1.80,2.90,4.50,-2.465,2.465,"stone")
    for side in (-1,1):
        inner=(0,-2.57,4.57)
        outer=(side*1.94,-2.57,2.93)
        panel=[inner,outer,(outer[0],2.57,outer[2]),(0,2.57,inner[2])]
        roof_panel("Nave lead roof",panel if side==1 else panel[::-1],"teal")
        rod("Carved front rake",outer,inner,.085,"ivory")
        rod("Ridge to eave moulding",(0,2.56,4.56),(outer[0],2.56,2.93),.06,"ivory")
        for bay in range(1,11):
            y=-2.57+bay*.468
            rod("Raised lead seam",(side*.06,y,4.55),(side*1.90,y,2.98),.022,"bronze")
        box("Side aisle",(side*2.22,0,1.14),(1.04,4.63,1.53),"stone")
        box("Aisle sill",(side*2.20,0,.62),(1.21,4.84,.13),"marble")
        panel=[(side*1.71,-2.45,2.69),(side*2.93,-2.45,1.99),
               (side*2.93,2.45,1.99),(side*1.71,2.45,2.69)]
        roof_panel("Aisle lean-to",panel if side==1 else panel[::-1],"teal")
        rod("Aisle drip edge",panel[1],panel[2],.045,"gold")
        for y in (-1.48,0,1.48):
            pointed_light((side*2.753,y,.81),(0,side),.66,1.05)
            rod("Aisle lead roll",(side*1.72,y,2.70),(side*2.93,y,2.01),.026,"bronze")
            by=y-.58
            box("Buttress shoe",(side*2.71,by,.65),(.45,.32,.51),"marble")
            rod("Buttress offset",(side*2.83,by,.88),(side*2.66,by,1.98),.13,"ivory")
        pointed_light((side*2.20,-2.334,.72),(1,0),.63,1.16)
        box("Facade pier",(side*1.56,-2.44,1.70),(.36,.30,2.63),"ivory")
        cylinder("Pier neck",(side*1.56,-2.44,3.06),.24,.13,"gold",8)
        rod("Finial stem",(side*1.56,-2.44,3.10),(side*1.56,-2.44,3.53),.059,"bronze")
        sphere("Pier finial",(side*1.56,-2.44,3.40),(.13,.13,.22),"teal")
    rod("Nave ridge",(0,-2.59,4.57),(0,2.59,4.57),.062,"gold")
    box("Porch step",(0,-2.61,.23),(1.98,.56,.20),"stone")
    box("Porch landing",(0,-2.58,.37),(1.75,.43,.12),"ivory")
    pointed_light((0,-2.446,.43),(1,0),1.10,1.52,True)
    gable("West porch",.84,1.69,2.07,-2.79,-2.42,"teal")
    for x in (-.69,.69):
        cylinder("Porch colonette",(x,-2.70,1.03),.085,1.23,"ivory",12)
    rose_window()
    belfry()
