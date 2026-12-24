"""River exedra with a fan mosaic and a colonnaded curved seat. Front faces -Y."""
import math
import bpy
from studio import *


def arc(angle, radius, z):
    return (radius*math.sin(angle), -.99+.79*radius*math.cos(angle), z)


def course(name, start, end, profile, mat, subdivisions=4):
    # The radial section is closed; small gaps between bays expose real joints.
    points=[arc(start+(end-start)*j/subdivisions,r,z)
            for j in range(subdivisions+1) for r,z in profile]
    n=len(profile)
    faces=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i)
           for j in range(subdivisions) for i in range(n)]
    faces.extend([tuple(reversed(range(n))),tuple(subdivisions*n+i for i in range(n))])
    return mesh(name,points,faces,mat)


def vase(x):
    y=-1.04
    cylinder("Flower vase heel",(x,y,.95),.73,.21,"bronze",20)
    profile=[(.95,.54),(1.12,.76),(1.25,.73),(1.41,.43),(1.59,.53),
             (1.77,.87),(1.96,1.05),(2.19,1.10),(2.27,1.16)]
    n=32
    vs=[(x+r*math.cos(math.tau*j/n),y+r*math.sin(math.tau*j/n),z) for z,r in profile for j in range(n)]
    fs=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(len(profile)-1) for j in range(n)]
    fs.append(tuple(range((len(profile)-1)*n,len(profile)*n)))
    mesh("Amphora",vs,fs,"ivory")
    torus("Gilded lip",(x,y,2.25),1.12,.066,"gold")
    sphere("Floral mound",(x,y,2.33),(1.25,.95,.68),"olive")
    parts={k:([],[]) for k in ("leaf","cream","rose","gold")}
    def poly(k,p):
        v,f=parts[k]
        f.append(tuple(range(len(v),len(v)+len(p))))
        v.extend(p)
    for i in range(25):
        t=i*2.399963; r=math.sqrt((i+.5)/25)
        cx,cy=x+1.17*r*math.cos(t),y+.91*r*math.sin(t)
        z=2.40+.63*math.sqrt(1-r*r)
        for j in range(5):
            a=t+j*math.tau/5
            dx,dy=math.cos(a),math.sin(a)
            poly("cream" if i%3==0 else "rose",[(cx,cy,z),(cx+.17*dx+.08*dy,cy+.17*dy-.08*dx,z+.07),
                 (cx+.19*dx,cy+.19*dy,z+.16),(cx+.17*dx-.08*dy,cy+.17*dy+.08*dx,z+.07)])
        poly("gold",[(cx+.048*math.cos(k*math.pi/3),cy+.048*math.sin(k*math.pi/3),z+.06) for k in range(6)])
        dx,dy=math.cos(t),math.sin(t)
        poly("leaf",[(cx,cy,z-.12),(cx+.2*dx+.12*dy,cy+.2*dy-.12*dx,z-.02),
                     (cx+.46*dx,cy+.46*dy,z-.06),(cx+.2*dx-.12*dy,cy+.2*dy+.12*dx,z-.02)])
    for key,(v,f) in parts.items(): mesh("Amphora blossoms "+key,v,f,key)


def build():
    # Underfloor carries the entire mosaic, including gaps between individual stones.
    course("Exedra foundation",-math.pi/2,math.pi/2,
           [(.01,-.42),(7.19,-.42),(7.19,.21),(7.12,.30),(.01,.30)],"stone",48)
    box("Straight threshold",(0,-1.08,.16),(14.37,.23,.36),"marble",.055)

    for i in range(18):
        a=-math.pi/2+i*math.pi/18
        b=a+math.pi/18
        # Front apron, seat bevels, and inward-sloping backrest follow separate radii.
        course("Bench plinth",a,b,[(4.74,.26),(6.89,.26),(6.89,.94),(4.82,.94),(4.74,.82)],"stone")
        course("Seat stone",a+.002,b-.002,[(4.55,.88),(6.67,.88),(6.74,.97),
               (6.68,1.17),(4.59,1.17),(4.50,1.10)],"ivory")
        course("Padded stone back",a+.003,b-.003,[(6.11,1.15),(6.75,1.15),
               (6.89,1.89),(6.34,1.89),(6.20,1.72)],"marble")
        course("Bronze backrest beading",a,b,[(6.28,1.75),(6.35,1.75),(6.39,1.82),(6.32,1.82)],"bronze")
        course("Curved coping",a,b,[(6.34,2.60),(6.89,2.60),(6.96,2.67),
               (6.95,2.79),(6.31,2.79),(6.26,2.70)],"ivory")
        # Pairs of tapered balusters and their central gilded collar.
        for f in (.22,.78):
            ang=a+(b-a)*f
            x,y,_=arc(ang,6.61,0)
            cylinder("Baluster foot",(x,y,1.96),.19,.18,"stone",12)
            sphere("Turned baluster",(x,y,2.23),(.145,.145,.29),"ivory")
            cylinder("Baluster collar",(x,y,2.38),.115,.045,"gold",12)
            cylinder("Baluster header",(x,y,2.51),.16,.20,"marble",12)

    # Inlaid fan: blue and ochre tesserae alternate with white stone joints.
    colors=("teal","gold","marble")
    tiles={k:([],[]) for k in colors}
    def tile(key,coords):
        v,f=tiles[key]
        p=[arc(t,r,.337) for t,r in coords]
        # Arc() advances clockwise seen from above. Reverse clockwise polygons.
        signed=sum(p[k][0]*p[(k+1)%len(p)][1]-p[(k+1)%len(p)][0]*p[k][1] for k in range(len(p)))
        if signed<0: p.reverse()
        f.append(tuple(range(len(v),len(v)+len(p))));v.extend(p)
    for i in range(30):
        a=-math.pi/2+i*math.pi/30;b=a+math.pi/30;mid=(a+b)/2
        for start,end in ((.71,.83),(3.91,4.05),(4.29,4.41)):
            tile("gold" if start!=3.91 else "teal",[(a+.002,start),(a+.002,end),(b-.002,end),(b-.002,start)])
        tile("teal" if i%2==0 else "gold",[(mid,.94),(a+.007,2.42),(mid,3.82),(b-.007,2.42)])
        tile("marble",[(a+.002,1.27),(a+.002,3.64),(mid-.008,2.42)])
    for k,(v,f) in tiles.items(): mesh("Fan mosaic "+k,v,f,k)
    course("Crescent hub",-math.pi/2,math.pi/2,[(.01,.31),(.56,.31),(.56,.36),(.01,.36)],"teal",24)
    for sign in (-1,1):
        x=sign*7.12
        box("End pedestal",(x,-1.04,.26),(2.58,2.36,.94),"stone",.11)
        box("Pedestal cap",(x,-1.04,.78),(2.79,2.56,.18),"marble",.08)
        vase(x)
    for x,y,w,d in ((-1.12,-3.22,1.48,.80),(1.61,-4.84,1.44,.92),(.26,-6.70,1.10,.68)):
        sphere("River stepping stone",(x,y,-.07),(w,d,.30),"stone")
