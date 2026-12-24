"""Crescent of river sedges, warm cattails and blue flag iris."""
import math
import random
from studio import mesh

def build():
    rng=random.Random(521)
    geo={}
    def part(mat,verts,faces):
        dest,idx=geo.setdefault(mat,([],[]))
        offset=len(dest)
        dest.extend(verts)
        idx.extend(tuple(offset+i for i in f) for f in faces)
    for i in range(145):
        r=math.sqrt(rng.random()); a=rng.random()*math.tau
        x=4.96*r*math.cos(a); y=2.24*r*math.sin(a)+.16*math.sin(x)
        h=(1.35+.8*(1-r))*rng.uniform(.85,1.22)
        for j in range(rng.randrange(6,10)):
            angle=j*2.4+rng.random()
            dx,dy=math.cos(angle),math.sin(angle)
            w=rng.uniform(.054,.113); reach=rng.uniform(.26,.69); z=h*rng.uniform(.65,1.17)
            verts=[]
            for t,width in [(0,.18),(.32,1),(.69,.78),(1,.03)]:
                bend=reach*t*t
                px=x+dx*bend+.23*t*t; py=y+dy*bend
                verts.extend([(px-dy*w*width,py+dx*w*width,z*t-.25),
                              (px+dx*.035*width,py+dy*.035*width,z*t+.028*width-.25),
                              (px+dy*w*width,py-dx*w*width,z*t-.25)])
            part(rng.choice(('olive','leaf','leaf','teal')),verts,[(3*k+j,3*k+j+1,3*k+j+4,3*k+j+3) for k in range(3) for j in range(2)])
        if i%4==0:
            for mat,rings in [('olive',[(0,.027),(h*1.23,.025)]),('bronze',[(h*.98,.034),(h*1.02,.073),(h*1.13,.076),(h*1.17,.038)])]:
                verts=[(x+.14*z/h+rad*math.cos(k*math.tau/8),y+rad*math.sin(k*math.tau/8),z-.2) for z,rad in rings for k in range(8)]
                part(mat,verts,[(8*n+k,8*n+(k+1)%8,8*n+8+(k+1)%8,8*n+8+k) for n in range(len(rings)-1) for k in range(8)])
        if i%12==0:
            for k in range(3):
                ang=k*math.tau/3+a; c,s=math.cos(ang),math.sin(ang)
                petal=[(x+c*t-s*w,y+s*t+c*w,h+lift) for t,w,lift in [(0,0,-.17),(.14,.09,.025),(.30,0,-.10),(.14,-.09,.025)]]
                part('glass',petal,[(0,1,2,3)])
    for mat,(v,f) in geo.items():
        mesh("Waterside foliage - "+mat,v,f,mat)

