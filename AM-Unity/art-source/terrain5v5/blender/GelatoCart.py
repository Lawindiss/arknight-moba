"""Pistachio-and-cream hand-pushed gelateria. Front service counter faces -Y."""
from studio import *
from math import cos, sin, pi, tau


def wheel(x, y):
    hub = (x, y, .56)
    torus("Rubber tyre", hub, .48, .066, "shadow", rotation=(pi/2, 0, 0))
    torus("Gilt wheel felloe", hub, .424, .039, "gold", rotation=(pi/2, 0, 0))
    for i in range(8):
        a = pi*i/8
        dx, dz = .417*cos(a), .417*sin(a)
        rod("Painted spoke", (x-dx, y, .56-dz), (x+dx, y, .56+dz), .020, "ivory")
    sphere("Brass hubcap", hub, (.102, .085, .102), "gold")


def canopy():
    # A real canvas roll-top: the crown is offset to the rear so that the
    # six pan colours remain legible even when the camera is above the stall.
    section = [(-.55,2.89),(-.43,2.94),(-.08,3.065),(.25,3.16),
               (.50,3.198),(.71,3.19),(1.04,3.12),(1.31,2.99)]
    for i in range(9):
        x = -2.205 + .49*i
        cloth = "teal" if i % 2 == 0 else "cream"
        verts = [(xx,y,z) for xx in (x,x+.49) for y,z in section]
        n = len(section)
        mesh("Canvas gore", verts, [(j,j+n,j+n+1,j+1) for j in range(n-1)], cloth)
        # Hem with scalloped lower edge, cut in the same fabric as each gore.
        verts = []
        for j in range(13):
            u = j/12
            verts.extend([(x+.49*u,-.55,2.903),
                          (x+.49*u,-.565,2.81-.13*sin(pi*u))])
        mesh("Scalloped valance", verts,
             [(2*j,2*j+1,2*j+3,2*j+2) for j in range(12)], cloth)
    for x in (-2.205,2.205):
        for a,b in zip(section,section[1:]):
            rod("Rolled awning welt",(x,*a),(x,*b),.022,"ivory")
    rod("Rear roll",(-2.23,1.31,2.99),(2.23,1.31,2.99),.038,"gold")


def waffle_sign():
    x,y=-.78,.49
    r0,r1=.064,.285
    n=24
    verts=[(x+cos(tau*j/n)*r, y+sin(tau*j/n)*r,z)
           for r,z in [(r0,3.13),(r1,3.57)] for j in range(n)]
    mesh("Waffle cornet",verts,[(j,(j+1)%n,n+(j+1)%n,n+j) for j in range(n)],"bronze")
    for winding in (-1,1):
        for j in range(8):
            seam=[]
            for k in range(5):
                u=k/4
                a=tau*j/8+winding*.94*u
                r=r0+(r1-r0)*u+.003
                seam.append((x+r*cos(a),y+r*sin(a),3.13+.44*u))
            for a,b in zip(seam,seam[1:]):
                rod("Waffle lattice",a,b,.012,"gold")
    torus("Cone lip",(x,y,3.565),.281,.022,"gold")
    sphere("Raspberry scoop",(x-.087,y,3.64),(.293,.284,.225),"rose")
    sphere("Vanilla scoop",(x+.15,y+.013,3.73),(.214,.2,.175),"cream")


def build():
    for x in (-1.43,1.43):
        rod("Axle",(x,-1.01,.56),(x,1.015,.56),.065,"bronze")
        for y in (-1.01,1.015):
            wheel(x,y)
    box("Undercarriage",(0,.035,.85),(3.82,1.88,.31),"shadow",.09)
    box("Lacquered insulated chest",(0,.035,1.23),(3.93,1.91,.65),"teal",.085)
    for x in (-1.35,-.45,.45,1.35):
        box("Raised enamel frame",(x,-.932,1.25),(.82,.043,.43),"gold",.037)
        box("Ivory recessed panel",(x,-.962,1.25),(.75,.03,.36),"ivory",.035)
        sphere("Enamel lozenge",(x,-.982,1.25),(.095,.023,.094),"teal")
    box("Marble service slab",(0,-.105,1.595),(4.19,2.55,.14),"marble",.069)
    box("Customer counter lip",(0,-1.37,1.587),(4.14,.055,.078),"gold",.023)
    for y in (-.66,.68):
        rod("Handle arm",(1.93,y,1.11),(2.53,y,1.40),.050,"gold")
    rod("Bentwood handle",(2.53,-.70,1.40),(2.53,.72,1.40),.078,"bronze")
    for i,flavour in enumerate(("rose","cream","bronze","leaf","ivory","rose")):
        x=(i-2.5)*.588
        box("Chilled pan rim",(x,-.84,1.69),(.55,.81,.067),"bronze",.049)
        box("Inset pan",(x,-.84,1.729),(.495,.74,.047),"glass",.04)
        sphere("Folded gelato",(x,-.85,1.771),(.205,.318,.132),flavour)
        sphere("Gelato crest",(x-.033,-.73,1.82),(.156,.15,.096),flavour)
        rod("Flavour marker stem",(x,-.51,1.76),(x,-.49,1.97),.012,"bronze")
        box("Flavour marker",(x,-.49,1.974),(.18,.035,.105),"ivory",.014)
    for x in (-1.79,1.79):
        rod("Canopy standard",(x,.54,1.62),(x,.54,3.21),.057,"gold")
        rod("Awning stay",(x,.54,2.53),(x,-.53,2.88),.034,"teal")
        torus("Standard collar",(x,.54,1.76),.069,.027,"bronze")
    for x in (-1.92,1.92):
        rod("Guard end",(x,-1.24,1.67),(x,-1.17,2.025),.029,"bronze")
    rod("Guard rail",(-1.92,-1.17,2.025),(1.92,-1.17,2.025),.026,"gold")
    canopy()
    waffle_sign()
