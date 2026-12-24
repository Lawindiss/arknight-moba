"""French garden pâtisserie with a copper mansard, glazed counter and roof gâteau."""
from studio import *
from math import pi, tau, cos, sin


def rim(rx, ry, chamfer, z):
    # Cut corners catch four narrow highlights alongside the main folded roof planes.
    c=chamfer
    outline=[(-rx+c,-ry),(rx-c,-ry),(rx,-ry+c),(rx,ry-c),
             (rx-c,ry),(-rx+c,ry),(-rx,ry-c),(-rx,-ry+c)]
    return [(x,y+.54,z) for x,y in outline]


def copper_roof():
    rings=[rim(2.48,1.22,.19,2.57),rim(2.51,1.25,.21,2.65),
           rim(2.34,1.14,.23,2.76),rim(2.08,.93,.23,2.87),
           rim(1.89,.76,.22,3.075),rim(1.86,.73,.21,3.13)]
    for i,(a,b) in enumerate(zip(rings,rings[1:])):
        faces=[(j,(j+1)%8,8+(j+1)%8,8+j) for j in range(8)]
        mesh("Folded copper cornice" if i<2 else "Mansard copper panels",
             a+b,faces,"gold" if i in (0,4) else "bronze")
    mesh("Flat crown",rings[-1],[tuple(range(8))],"bronze")
    for j in range(8):
        for i in (1,2,3):
            rod("Standing corner seam",rings[i][j],rings[i+1][j],.024,"gold")
    for j in (0,4):
        for fraction in (.17,.335,.5,.665,.83):
            seam=[]
            for row in rings[1:-1]:
                a,b=row[j],row[(j+1)%8]
                seam.append(tuple(x+(y-x)*fraction for x,y in zip(a,b)))
            for a,b in zip(seam,seam[1:]):
                rod("Narrow standing seam",a,b,.017,"gold")


def gateau(x,y,z,r):
    # A naked layered strawberry sponge with piped cream and a fruit crown.
    for i,(height,mat) in enumerate(((.18,"gold"),(.09,"rose"),(.12,"cream"),
                                     (.14,"gold"),(.12,"ivory"))):
        h=height*r
        cylinder("Gâteau layer",(x,y,z+h*.5),r*(1 if i<4 else 1.02),h,mat,32)
        z+=h
    for j in range(12):
        a=tau*j/12
        sphere("Cream rosette",(x+r*.86*cos(a),y+r*.86*sin(a),z+.047*r),
               (.128*r,.128*r,.098*r),"cream")
    for j,angle in enumerate((.4,2.7,4.6)):
        bx=x+.40*r*cos(angle); by=y+.36*r*sin(angle)
        sphere("Strawberry",(bx,by,z+.14*r),(.177*r,.156*r,.195*r),"rose")
        sphere("Calyx",(bx+.018*r,by,z+.31*r),(.109*r,.089*r,.046*r),"leaf")


def display():
    box("Cold case base",(0,-.974,1.46),(4.28,1.24,.12),"gold",.035)
    box("Pastry shelf",(0,-.975,1.54),(4.12,1.14,.06),"ivory",.026)
    # Keep the front optically open in engines which import the glass as opaque.
    for x in (-2.10,0,2.10):
        rod("Glazing mullion",(x,-1.55,1.50),(x,-1.37,2.22),.03,"bronze")
        rod("Glazing upper stile",(x,-1.37,2.22),(x,-.47,2.27),.024,"glass")
    rod("Brass nosing",(-2.1,-1.37,2.22),(2.1,-1.37,2.22),.025,"gold")
    for i in (-1,0,1):
        box("Porcelain serving plate",(1.35*i,-.971,1.601),(1.16,.81,.055),"marble",.041)
    gateau(-1.35,-.97,1.633,.338)
    # Chocolate éclairs with an ivory icing stripe, and a neat stack of macarons.
    for j in range(3):
        x=(j-1)*.33
        sphere("Choux pastry",(x,-.965,1.714),(.128,.284,.094),"gold")
        sphere("Ganache glaze",(x,-.965,1.77),(.113,.253,.067),"bronze")
        sphere("Icing ribbon",(x-.019,-.965,1.824),(.028,.195,.018),"cream")
    for x,y,col in [(1.14,-1.085,"rose"),(1.57,-1.085,"olive"),(1.35,-.76,"rose")]:
        sphere("Macaron lower shell",(x,y,1.676),(.166,.166,.072),col)
        cylinder("Buttercream",(x,y,1.731),.152,.046,"cream",20)
        sphere("Macaron top shell",(x,y,1.78),(.163,.163,.074),col)


def build():
    box("Dark footing",(0,0,.12),(5.01,3.59,.24),"shadow",.065)
    box("Painted counter",(0,.04,.77),(4.73,3.28,1.09),"rose",.084)
    for i in (-1,0,1):
        x=i*1.49
        box("Raised gilt frame",(x,-1.619,.77),(1.38,.079,.73),"gold",.044)
        box("Ivory panel moulding",(x,-1.664,.77),(1.30,.058,.65),"ivory",.048)
        box("Rose panel",(x,-1.702,.77),(1.16,.041,.50),"rose",.055)
        sphere("Panel escutcheon",(x,-1.73,.77),(.134,.032,.11),"gold")
    for x in (-2.37,2.37):
        box("Side panel surround",(x,.04,.77),(.065,2.81,.68),"ivory",.027)
        box("Inset side panel",(x*1.012,.04,.77),(.052,2.68,.54),"rose",.026)
    box("Marble fascia",(0,.02,1.337),(4.98,3.52,.17),"marble",.06)
    box("Back wall",(0,1.45,2.035),(4.49,.22,1.27),"ivory",.038)
    box("Painted inner panel",(0,1.328,2.041),(4.02,.028,1.04),"teal",.012)
    for x in (-2.18,2.18):
        for y in (-.36,1.46):
            box("Counter pilaster",(x,y,2.007),(.16,.16,1.24),"bronze",.022)
            box("Pilaster capital",(x,y,2.52),(.26,.26,.10),"gold",.018)
        # Filigree brackets frame the open front without concealing the pastries.
        rod("Eave bracket",(x,-.36,2.16),(x,-.66,2.55),.046,"gold")
    display()
    copper_roof()
    # The broad copper roof and a low, circular bakery emblem distinguish the kiosk
    # from the striped, spoked gelato cart at tactical zoom.
    cylinder("Crown medallion",(0,.54,3.163),.83,.072,"gold",40)
    gateau(0,.54,3.20,.69)
