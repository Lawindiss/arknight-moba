"""Original summoner FX art. python tools/art/summoner_atlas.py [output]
Requires numpy and opencv-python-headless. No source images or game data required.
All pen paths are in a 256-unit tile, origin at top left. Store premultiplied
coverage so bilinear filtering preserves hot cores on thin painted strokes.
"""
import math
from pathlib import Path
import re
import sys

import cv2 as cv
import numpy as np

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[2] / 'unity/Assets/Resources/SkillFX/Summoner'
OUT.mkdir(exist_ok=True, parents=True)
cv.setNumThreads(1)
rng = np.random.default_rng(3802)
SIZE = 256
atlas = np.zeros((SIZE * 8, SIZE * 8, 4), np.uint8)
y, x = np.mgrid[:SIZE, :SIZE].astype('f') + .5
u, v = x-128, y-128
angle = np.arctan2(v, u)
r = np.hypot(u, v)
tau = math.tau


def sat(z):
    return np.clip(z, 0, 1)


def sm(a, b, q):
    q = sat((q-a)/(b-a))
    return q*q*(3-2*q)


def band(q, lo, hi, edge=1):
    return sm(lo-edge, lo+edge, q) * sm(hi+edge, hi-edge, q)


def gauss(q, width):
    return np.exp(-np.square(q / width))


def spot(cx, cy, rx, ry, tilt=0):
    return np.exp(-((x-cx+tilt*(y-cy))/rx)**2 - ((y-cy)/ry)**2)


def col(c):
    if isinstance(c, str):
        return np.array(list(bytes.fromhex(c)), 'f')/255
    return c


def mix(a, b, alpha):
    return col(a) + (col(b)-col(a))*sat(alpha)[..., None]


def periodic(size, scale):
    g = rng.random((scale, scale), dtype=np.float32)
    yy, xx = np.mgrid[0:size, 0:size].astype('f') * scale/size
    return cv.remap(g, xx, yy, cv.INTER_CUBIC, borderMode=cv.BORDER_WRAP)


def cloud():
    return sat(.5*periodic(256, 5)+.26*periodic(256, 11)+.16*periodic(256, 23)+.08*periodic(256, 47))


def write(filename, rgba):
    buf = cv.imencode('.png', rgba[:, :, [2, 1, 0, 3]], [cv.IMWRITE_PNG_COMPRESSION, 9])[1]
    (OUT / filename).write_bytes(buf)


a, b, c = cloud(), cloud(), cloud()
slip = sat(.5 + .77*(a-.5)+.15*np.sin(x*.35 + 19*b) + .11*np.cos(x*.56 + 8*a))
write('Flow.png', np.rint(np.stack([a, b, c, slip], -1)*255).astype(np.uint8))
grain = rng.random(x.shape, dtype=np.float32)-.5
noise = cloud()-.5
edge = .6*noise + .27*(a-.5) + .13*grain
tiny = np.zeros_like(x)
rgb = np.zeros((*x.shape, 3), 'f')
alpha = tiny.copy()


def ink(color, mask, opacity=1):
    m = sat(mask*opacity)
    rgb[:] += (col(color)-rgb)*m[..., None]
    alpha[:] += (1-alpha)*m


def glow(color, mask, strength=1):
    m = sat(mask*strength)
    rgb[:] += col(color)*m[..., None]
    alpha[:] += (1-alpha)*m*.46


def finish(index, side=False):
    # 4px guard for bilinear reads. Ribbon U is continuous along the path.
    edge_fade = sm(4, 8, y)*sm(252, 248, y)
    if not side:
        edge_fade *= sm(4, 8, x)*sm(252, 248, x)
    j, i = index//8*256, index%8*256
    tile = np.concatenate((sat(rgb), alpha[..., None]), -1)
    atlas[j:j+256, i:i+256] = np.rint(tile*edge_fade[..., None]*255).astype(np.uint8)
    rgb.fill(0)
    alpha.fill(0)


def path(d, width=0):
    # Cubic pen, linear edges and several sub-contours in one plate.
    out = np.zeros((512, 512), np.uint8)
    parts = []
    for branch in d.strip().split('M'):
        if not branch.strip():
            continue
        tokens = re.findall(r'[CLQ]|-?[\d.]+', branch)
        points = [tuple(map(float, tokens[:2]))]
        i = 2
        while i < len(tokens):
            cmd = tokens[i]
            if cmd in ('C', 'Q', 'L'):
                i += 1
            p = [points[-1]]
            for k in range(3 if cmd == 'C' else 2 if cmd == 'Q' else 1):
                p.append(tuple(map(float, tokens[i:i+2])))
                i += 2
            if len(p) == 2:
                points.append(p[1])
            else:
                q = np.linspace(0, 1, 25)[1:, None]
                pts = sum(math.comb(len(p)-1, n)*q**n*(1-q)**(len(p)-1-n)*p[n] for n in range(len(p)))
                points.extend(pts)
        parts.append(np.rint(np.array(points)*2).astype('i'))
    if width:
        cv.polylines(out, parts, False, 255, max(1, int(width*2)), lineType=cv.LINE_AA)
    else:
        cv.fillPoly(out, parts, 255, lineType=cv.LINE_AA)
    return cv.resize(out, (256, 256), interpolation=cv.INTER_AREA).astype('f')/255


def line(d, color, width=1.5, opacity=1):
    ink(color, path(d, width), opacity)


def blurred(m, width):
    return cv.GaussianBlur(m, (0, 0), width)


def grow(m, k):
    return cv.dilate(m, np.ones((k*2+1, k*2+1), 'B'))


def bevel(m, dark, body, bright, width=3, power=.85):
    ink(dark, grow(m, 2), .78)
    ink(body, m, power)
    top = np.roll(np.roll(m, width, axis=0), width, axis=1)
    bottom = np.roll(np.roll(m, -width, axis=0), -width, axis=1)
    ink(dark, (m-bottom)*.7)
    ink(bright, (m-top)*(.83+noise))


def burst(cx, cy, beam, hot, slant=0, n=1):
    dx, dy = x-cx+slant*(y-cy), y-cy
    glow(beam, spot(cx, cy, 56, 39, slant), .47*n)
    glow(hot, np.exp(-np.abs(dx)*.014 - np.abs(dy)*.23), n)
    glow(hot, np.exp(-np.abs(dy)*.04 - np.abs(dx)*.29), .81*n)
    glow('fffce5', spot(cx, cy, 16, 14, slant), .95*n)


# 00–07 • Flash. Anamorphic refraction, split flares and irregular glass.
# The vanishing point of the light trails is the right edge of this strip.
t = x/256
s = v+10*np.sin(t*3.2)+4*np.sin(t*8)
w = (.3+3*(t-.58)**2)
glow('ffab21', gauss(s, 44*w+9)*band(t, .02, .98, .19), .45)
for offset, h, seed in [(-60, 6, 4), (-38, 13, 3), (42, 11, 1), (58, 5, 2)]:
    z = s - offset*w + 5*np.cos(t*8+seed) + edge*4
    ink('f09124', gauss(z, h*w+1)*sm(.12, .67, np.sin(t*9+seed)+noise), .83)
    ink('fff1a1', gauss(z-2, 1.3+2.2*w)*sm(.25, .82, np.sin(t*9+seed)+noise))
ink('8e4715', sm(28, 14, abs(s/w)+edge*10), .55)
ink('ffb924', sm(18, 6, abs(s)/(w+.12)+edge*10))
ink('ffffd4', sm(9, 4, abs(s)/(w+.18)))
glow('ffcb44', gauss(s-3, 8*w+5), .64)
finish(0, True)

spike = path('128 8 L136 99 147 112 212 79 157 121 246 133 147 139 190 201 136 153 118 244 116 151 47 191 104 137 8 126 103 119 80 72 120 111')
glow('fd9020', blurred(spike, 10), 1.1)
ink('ffc74d', grow(spike, 2)*(.85+edge))
ink(mix('ffe685', 'fffff4', sm(118, 28, r)), spike)
glow('fffce1', gauss(r, 21))
line('70 217 L115 154 M178 98 L230 56 M15 134 L88 130 M130 230 L137 175', 'ffe086', 1.3)
finish(1)

d = r+4*np.sin(angle*4)+edge*8
sw = sm(-.34, .67, np.cos(angle*3-.4)+np.sin(angle*11)*.4)
glow('ff9b2f', gauss(d-89, 15)*sw, .69)
ink('cf671f', band(d, 79, 94, 2)*sw, .55)
ink('ffce43', band(d, 81, 90)*sw)
ink('fff7ac', gauss(d-89, 1.9)*sw)
ink('fff6c2', gauss(d-101, 1.15)*sm(.42, .85, np.cos(angle*7)))
finish(2)

for q, light in [('M9 126 L95 96 109 111 134 122 93 139 M85 99 L168 57 145 99 124 113 M167 116 L242 104 178 135 158 131 M64 177 L117 145 138 141 133 153','ffad16'),
                 ('M20 124 L97 110 122 123 78 126 M101 99 L160 65 135 99 M166 123 L217 110 173 129 M81 168 L117 147 129 149','fffbd5')]:
    ink(light, path(q))
glow('ffa42c', spot(116, 126, 88, 23), .48)
finish(3)
m = path('38 163 L180 23 214 124 99 225 20 240')
bevel(m, 'aa5019', 'ffc537', 'ffffd3', 7)
ink('fffac0', path('180 23 L111 182 214 124'))
ink('fb7b14', path('38 163 L111 182 20 240'))
line('48 163 L110 181 99 225 M111 183 L180 23', 'fffef2', 4)
finish(4)

# A broken slit at the departing location.
m = path('108 243 C142 180 139 118 117 78 L142 107 137 16 C201 129 148 194 108 243 M89 208 C124 176 119 125 92 92 Q103 141 89 157 L67 143 Q104 167 89 208')
glow('ffa81b', blurred(m, 14), 1)
ink('9a3e11', grow(m, 2), .8)
ink(mix('ffe04e','b96512',sm(120,32,x)),m)
line('116 234 Q180 136 138 16 M92 202 Q142 137 87 86', 'fffed1', 4)
finish(5)
burst(128,128,'ff8c13','ffeeb0',-.4)
finish(6)
for k in range(14):
    theta=rng.uniform(0,tau)
    dx,dy=u*np.cos(theta)+v*np.sin(theta),v*np.cos(theta)-u*np.sin(theta)
    z=rng.uniform(52,106)
    ink('ffdd6d',gauss(dx-z, rng.uniform(3,12))*gauss(dy, rng.uniform(.9,2.3)))
finish(7)

# 08–15 • Heal. Interlocking medical tabs, twisted veils, printed dosage scale.
cross = path('102 19 L145 19 158 31 158 94 225 94 235 107 235 150 222 161 158 161 158 224 145 237 103 237 91 225 91 161 30 161 18 149 18 106 30 94 91 94 91 31')
glow('00dd89', blurred(cross, 22), 1.2)
bevel(cross, '005e51', mix('4de3a2', 'd2ffed', sm(211,34,y)),'ecfff7',7,1)
ink('efffff', path('114 38 L137 38 137 113 214 113 214 138 137 138 137 215 114 215 114 138 40 138 40 113 114 113'))
line('20 143 L92 143 111 162 111 227 M151 39 L151 102 224 102', 'e1fffd',3)
ink('1e8268',path('26 109 L32 102 57 102 50 109 M162 149 L173 140 211 140 205 149'),.75)
glow('8affd6', gauss(r,46),.75)
finish(8)

m=path('28 229 C7 169 25 142 82 115 C119 97 144 105 173 83 C202 62 211 38 193 15 C246 53 233 117 178 142 C118 169 36 147 28 229')
ink('006551',grow(m,1),.66)
ink(mix('19c287','b7ffdb',sm(172,65,y+17*noise)),m,.83)
ink('caffee',path('31 200 C68 119 204 168 225 74 C213 193 67 143 31 200'),.91)
line('28 221 Q9 156 85 118 C139 89 166 121 204 48', '90ffd7', 2.4)
line('52 209 C79 179 133 195 196 148 M43 120 L65 108 M185 162 L193 158','69eec7',2.5)
glow('28ffab',blurred(m,11),.4)
finish(9)
section=(angle/tau*8+.5)%1-.5
grad=sm(.43,.31,abs(section))
d=r-101+1.3*noise
glow('03bb87',gauss(d,13)*grad,.52)
ink('19b581',band(d,-14,3,1.5)*grad,.55)
ink('acffe4',band(d,0,3.5,.85)*grad,.96)
ink('3efbba',band(d,8,10,.9)*sm(.16,.1,abs(section)))
ink('d2fff2',band(d,-11,-4)*sm(.18,.07,abs((section*10+.5)%1-.5))*grad,.8)
ink('5cf6a4',band(d,-7,-6)*grad)
ink('4cf6ab',gauss(d+19,1.2)*sm(.28,.18,abs(section)))
finish(10)
d=v+8*np.sin(x/51)
e=d+3*noise+1.4*np.sin(.096*x+.13*d)
ink('027455',sm(56,43,abs(e)),.65)
ink(mix('0bbc83','5affe3',sm(46,-41,e)),sm(47,40,abs(e)),.91)
ink('d5fff2',band(e,-43,-34,2.3))
ink('a2fdda',band(e,41,46,1.5)*sm(.18,.80,c))
ink('ccfff0',gauss(e-7,5)*sm(.43,.72,a))
ink('50fac1',band(e,64,69,2)*sm(.25,.7,c),.95)
glow('26f992',gauss(d,62),.28)
finish(11, True)
glow('18e697', spot(128,153,63,87),.7)
glow('76ffd1', spot(128,170,35,52),.47)
finish(12)
bevel(path('52 36 L180 36 220 77 220 220 64 220 36 192 36 53'), '11785c', '50ffc5', 'e8ffff',10)
ink('ecfff7',path('78 63 L176 63 192 83 192 184 75 184'))
finish(13)
d=r+edge*8
ink('1bd694',band(d,53,96,6)*sm(-.15,.28,np.sin(angle*3+r/15)),.47)
ink('b0ffe6',gauss(d-86,3.5)*sm(-.27,.5,np.cos(angle*3+r/15)))
ink('e0ffeb',gauss(d-97,1.5)*sm(.2,.8,np.sin(angle*3+r/15)))
glow('34ff91',gauss(d-64,34),.48)
finish(14)
m=path('17 8 L68 8 49 29 29 29 29 59 17 71 M238 248 L188 248 207 227 227 227 227 197 238 185')
ink('caffdf',m,.95)
line('191 17 L217 17 238 38 238 70 M17 199 L17 221 36 237 62 237','61fcbe',4)
finish(15)

# 16–31 • Ignite: sixteen painted contour samples of a single rising flash.
# Several flame lobes follow their own cubic wind lines. Open holes carve
# through the flanks as the core lifts; the final cinders never loop.
for frame in range(16):
    f=frame/15
    field=np.full_like(x,-40)
    p=sm(0,.29,f)
    phase=f*7
    vary=7*edge+2*np.sin(y/12+x*.23+phase)
    for j,(start,dx,length,wave,h,delay) in enumerate([
            (80,-19,119,-27,31,.01),(128,60,203,26,53,0),
            (154,45,119,-24,33,.08),(88,16,170,18,22,.13),
            (136,96,133,13,19,.09),(105,-74,94,14,16,.16)]):
        t=sat((f-delay)/(1-delay))
        life=sm(.0,.22,t)*.56+.49-.94*sm(.52,1,t)
        foot=222-105*t**2.6-j*2.2
        height=(length*(.43+.57*sm(0,.2,t)))*(1-.51*sm(.56,1,t))
        at=(foot-y)/height
        cur=sat(at)
        center=(start + dx*cur**1.45 + wave*cur*np.sin(cur*6.5+phase+j*2.34)
                + 5*np.cos(y/15+phase*1.5+j*.93)*cur)
        width=h*np.maximum(0,1-cur**1.2)**1.28*sm(-.115,.13,at)*life
        width*=1+.32*np.sin(at*12+phase+j*4)
        shape=np.minimum(width-np.abs(x-center)+vary, np.minimum(at+.1,1-at)*height)
        if j%2==0:
            shape=np.minimum(shape,np.hypot((x-center+9*np.sin(y/21+phase))*1.6,(y-(foot-height*(.12+.7*t)))*.55)-9)
        field=np.maximum(field,shape)
    energy=sm(0,.24,f)*.24+.82-.69*sm(.58,1,f)
    run=noise*4+edge*5
    burn=field+run*.64-13*sm(.55,.98,f)*(1+a)
    body=sm(-1,1,burn)
    glow('ea2c06',blurred(body,11),energy*.75)
    ink('600c1b',sm(-6,-3,burn)*sm(1,.82,f),.88)
    ink('ab1020',sm(-3,-1,burn),.92)
    ink(mix('ff2909','ff8607',sm(.5,8,burn+run)),body)
    ink('ffab23',sm(8,12,burn+run))
    ink('fff2a3',sm(16,23,burn+run*1.4+5*np.sin(.1*y+phase)))
    glow('ff870d',gauss(burn-4,5)*body,.24)
    glow('ffd351',spot(121,197-102*f**2,38,34),.44*sm(.87,.28,f))
    for j in range(11):
        t=(f*1.24+j*.291)%1
        cx=124+(38+46*t)*np.sin(j*1.82)+12*math.sin(9*t+j)
        cy=223-194*t
        spark=spot(cx,cy,1.7+j%3,4+j%6,math.cos(j+phase)*.73)
        ink('ff8b13',spark*sm(.99,.5,f)*np.sin(t*math.pi),1.3)
    finish(frame+16)

# 32–39 • Exhaust: a folding pressure caliper. The notches, secondary rail,
# lock teeth, countersunk fasteners and current are painted separately.
jaw=path('211 21 L117 24 53 78 53 116 31 137 31 192 68 230 113 230 74 176 101 121 105 94 166 55 204 51 231 33')
jaw2=path('217 24 L128 37 72 85 68 119 47 141 47 184 76 209 57 175 96 96 164 50 202 48')
glow('7831c9',blurred(jaw,14),.7)
bevel(jaw,'170d36',mix('483174','8042d5',sm(137,30,y+30*noise)),'b5adff',4,1)
ink('20173c',jaw2,.93)
ink('a257fb',path('211 20 L118 25 96 43 136 32 M31 150 L51 180 73 227 30 192'))
line('53 115 L59 79 119 29 202 25 M41 151 L41 186 75 219 101 226','eadeff',2.9)
line('63 157 L87 95 93 95 110 78 M132 58 L169 41 192 42', '8548f4',6)
line('78 180 L110 116 137 99 M118 102 L133 88','cfb8ff',3)
for z in range(3):
    line(f'{152-13*z} 29 L{146-13*z} 37','23123c',3.5)
ink('c98cff',path('57 92 L86 98 63 133 65 109'))
ink('6333be',path('37 108 L28 124 26 86 39 69'))
# A dark toothed insert cuts through bright ground and stays readable in a crowd.
ink('20102c',path('62 84 L100 69 82 130 91 146 76 178 31 153'))
bevel(path('35 115 L49 101 66 97 52 147 82 173 52 169 29 152'),'241334','654db8','b8bbff',3)
for j in range(3):
    ink('953cff',path(f'{67+j*11} {81-j*9} L{88+j*11} {62-j*9} {92+j*11} {64-j*9} {70+j*11} {90-j*9}'))
    line(f'41 {123+10*j} L54 {111+10*j}','dcbcff',3)
line('95 205 L77 180 90 163 M23 166 L39 194 M118 36 L182 27','dbbafa',3)
finish(32)
m=path('198 20 L118 31 69 87 82 86 44 160 49 190 71 217 57 170 89 112 103 97 106 75')
ink('7835ea',grow(m,7),.78)
ink('da8bff',m)
glow('8f36ff',blurred(m,12),1.3)
line('195 22 L119 36 75 92 M83 96 L51 167 56 194','fce7ff',5)
finish(33)
belt=(angle/tau*4+.5)%1-.5
d=r-97-7*np.sin(angle*2)
s=sm(.338,.276,abs(belt))*sm(.33,.69,np.abs(np.sin(angle)))
ink('271644',band(d,-14,8)*s,.9)
ink('7331ba',band(d,-9,5)*s)
ink('ddc0ff',gauss(d+9,1.42)*s)
ink('c290ff',band(d,-3,2)*s*sm(.4,.16,abs((belt*4+.5)%1-.5)))
ink('9863f6',gauss(d-8,1.4)*s)
glow('902fe7',gauss(d+2,12)*s,.48)
finish(34)
# Cascading stroke, no arrowhead.
for i in range(6):
    x0=36+i*32;z=100+65*np.sin(i*3.87)
    at=x-x0-8*np.sin(y/85+i)
    h=band(y,z-72,z+54,16)
    glow('8321d5',gauss(at,17)*h,.32)
    ink('993bff',gauss(at,7)*h,.83)
    ink('f2c6ff',gauss(at-2,2)*band(y,z+28,z+52))
ink('8145d7',path('42 49 L78 64 83 152 65 130 M101 16 L133 23 130 137 100 176 M179 66 L206 44 206 180 176 203'))
line('62 57 L71 139 M113 29 L113 145 103 167 M196 53 L196 174 174 196','f3d4ff',6)
glow('c664fc',spot(127,170,54,32),.58)
finish(35)
m=path('79 14 L113 71 117 167 166 210 224 209 188 242 148 242 75 189 61 121 32 99')
bevel(m,'230d48','6333aa','c4a6ff',5)
line('61 70 L76 118 87 178 151 225 198 225','cb8cff',5)
line('80 90 L86 124 96 166 147 207','f1e7ff',3)
finish(36)
ink('51239a',path('34 92 L115 65 145 121 77 177 94 124 M154 41 L202 24 183 81 M156 149 L217 132 180 216'))
line('37 91 L115 66 143 120 M162 48 L189 35 M162 156 L214 135','d8c2ff',5)
finish(37)
glow('791acc',spot(128,125,39,90),.58)
glow('993bfa',spot(128,136,25,51),.58)
finish(38)
ink('231635',spot(128,128,61,46),.85)
glow('9a2cc1',gauss(r-66+noise*19,22),.26)
finish(39)

# 40–47 • Smite. The pillar is deliberately offset about its split negative space.
m=path('32 10 L81 45 98 91 100 30 117 49 176 12 162 87 209 49 194 116 168 125 134 229 124 245 83 163 78 137 57 129')
outer=path('34 20 L67 39 87 111 101 142 124 232 60 134 M198 83 L224 54 208 123 177 159 M135 233 L168 191 206 97')
ink('632615',grow(m,4)*sm(-8,76,y))
ink('c45b10',outer,.85)
ink(mix('ee6112','ffd541',sm(18,164,y)),m*sm(3,62,y))
ink('fc8714',path('45 43 L91 105 117 191 79 125 M202 66 L131 225 160 112'))
ink('fff4a3',path('101 38 L128 60 161 23 133 152 165 115 126 238 98 117 121 125'))
ink('ffffe8',path('114 67 L131 91 149 59 123 200 119 121 110 105'))
glow('ffbe31',blurred(m,12)*sm(0,131,y),.45)
line('37 69 L62 139 93 179 M170 144 L143 205 M190 102 L224 22','ffbd54',3)
line('84 48 L92 116 122 208 M167 54 L155 106 M203 93 L187 139','fff8c0',2)
ink('763812',path('42 59 L97 133 109 184 72 129 M213 47 L181 123 149 188 171 111'))
ink('ff9e1f',path('85 87 L100 130 101 162 92 137 M200 51 L176 132 156 158 163 127'))
line('92 69 L113 166 106 104 M196 67 L167 152 M46 44 L57 88 76 104','fff196',3)
line('62 87 L78 104 78 121 M79 160 L126 236 M147 165 L167 124 164 93','c2630e',3, .77)
ink('fff4cb',path('112 23 L124 99 143 48 123 159'))
glow('fe911c',spot(116,183,21,66),.33)
finish(40)
d = '''M132 121 L105 95 109 74 76 39 60 37 28 15
 M105 95 L90 88 64 89 48 66 30 62
 M85 87 L73 102 33 108 14 123
 M127 131 L85 141 74 162 56 167 31 196 12 201
 M79 152 L33 145 17 149 M53 169 L60 204 41 220
 M130 121 L127 176 153 196 148 223 171 241
 M129 169 L106 187 109 215 83 243 M134 123 L174 151 178 169 207 181 228 213
 M157 140 L203 134 218 151 246 147 M179 163 L213 164 227 183
 M134 121 L172 85 171 74 194 56 199 32 225 19 M163 89 L191 84 205 98 236 91
 M136 121 L136 79 125 50 131 14'''
m=path(d,3.6)
damp=sm(124,48,r)
ink('27171a',grow(m,2)*(.54+damp),.83)
ink('763413',m,.94)
glow('ff6717',blurred(m,4)*damp,1.4)
ink('ffae25',path(d,2.4)*sm(136,42,r))
ink('fff5aa',path(d,1.1)*damp)
finish(41)
d=r-80+noise*28+9*np.sin(angle*5.5+r/32)
ink('533823',gauss(d+11,23)*sat(1-a*2),.76)
ink(mix('9d632e','ecbb63',b),band(d,-25,8,12)*sm(.36,.58,a),.74)
ink('ffe08a',gauss(d,3.4)*sm(.42,.6,a),.66)
finish(42)
m=path('16 56 L80 42 109 13 186 23 227 82 199 191 123 245 23 155')
bevel(m,'422621','694027','cc9a55',6,1)
ink('2b2021',path('14 59 L113 123 212 134 199 191 123 245 23 155'))
ink('bf702d',path('22 54 L109 15 179 35 110 110'))
line('84 41 L110 15 182 26 221 81 M21 61 L109 118 136 116','ffe395',6)
finish(43)
# Thin luminous filaments falling along a scored, hammered core.
for j in range(12):
    dx=u-82*np.sin(j*73)*(1-.72*y/256)
    m=band(y,j*41%180-87,j*41%180+65,17)
    glow('fd9c13',gauss(dx,6)*m,.56)
    ink('ffe996',gauss(dx,1+j%4)*m,.76)
finish(44)
m=path('18 184 L43 152 72 154 34 92 111 151 122 125 90 30 147 110 180 81 161 149 235 109 180 179 244 195 130 185')
glow('ff5a12',blurred(m,14),1)
ink('f49423',m)
ink('fff39a',path('38 174 L69 166 58 136 102 168 99 118 144 159 154 136 151 161 218 136 180 172 214 180'))
burst(133,174,'ff8310','ffffb3',.37)
finish(45)
m=path('18 121 C32 43 80 43 94 37 C34 87 26 115 67 181 L95 211 C57 209 17 147 18 121 M232 101 Q226 173 148 202 L185 200 Q240 189 232 101')
ink('b05119',grow(m,1))
ink('ffca4d',m)
glow('ff7d1d',blurred(m,7),.66)
finish(46)
ink('391f1a',gauss(r,60)*(.77+edge*1.2))
glow('f65415',gauss(r-52+noise*27,18)*sat((.56-b)*4),.68)
finish(47)

# 48–55 • Ghost. Extension jets, broad brush wake, shoe vortices and a stalling fin.
m=path('21 12 Q58 70 173 94 L221 179 241 227 Q156 219 79 174 L153 183 79 129 142 140 Q41 109 21 12')
glow('13bffc',blurred(m,13),.88)
ink('074775',grow(m,3),.83)
ink(mix('1c79d2','5be8ff',sm(28,209,y+13*noise)),m)
ink('0173b6',path('29 33 L143 114 185 115 219 193 178 154 137 137 M92 168 L165 197 205 194 138 184'))
ink('a9faff',path('26 23 Q67 75 164 109 L215 177 150 127 Q61 102 26 23 M79 130 Q142 169 184 161 L210 189 155 177 M98 189 L216 211 236 222 158 213'))
line('32 41 Q83 103 134 108 L189 161 M140 190 L199 198 230 218 M94 160 L143 177','eaffff',3)
line('40 88 L88 125 M129 75 L182 88 216 146','46d2fa',2)
glow('3cffff',spot(198,194,24,41,-.57),.96)
ink('14589d',path('36 48 L118 103 160 117 115 94 M105 145 L151 152 172 175 125 164 M151 184 L192 204 149 197'))
line('55 63 Q100 95 153 106 L182 139 M126 147 L165 164 M111 180 L154 202 172 203','a4f2ff',3)
glow('2197fd',spot(157,157,45,66),.4)
finish(48)

t=x/256
# Narrow the painted fiber, not the whole quad. Interpolating a narrow
# bright core across a succession of tapered triangles creates a sawtooth.
fiber=.42+.58*sm(.0,.74,t)+.05*np.sin(t*10)
d=v/fiber+6*np.sin(x/56)+1.23*np.cos(x/21)
glow('13c9fb',gauss(d,48)*(.3+.65*t),.48)
for off,start,end,sz in [(-49,.11,.74,6),(-28,.35,1,11),(30,.14,.73,5),(49,.4,.88,6),(67,.69,1,3)]:
    z=gauss(d-off*(.95-t*.41)+4*np.cos(x/27+off)+noise*5,sz)
    ink('27b2f6',z*band(t,start,end,.09),.92)
l=abs(d)+edge*9
ink('0056a7',sm(24+22*t,12+10*t,l),.85)
ink('21bdfe',sm(13+22*t,8*t,l))
ink('e1ffff',sm(6+8*t,4*t,l+noise*3),.95)
ink('c6ffff',gauss(d-(33-11*t),2.5)*band(t,.29,.91,.05))
ink('9feeff',gauss(d+37+4*np.sin(t*5.7),4.2)*sm(.45,.65,a)*band(t,.1,.8,.05))
ink('9afcff',gauss(d-42-9*np.cos(t*5),2.8)*band(t,.22,.93,.055))
finish(49,True)
m=path('6 75 C46 133 194 127 235 181 L209 172 242 195 Q75 166 6 75 M59 149 Q90 181 175 191 94 188 59 149')
glow('23cbff',blurred(m,13),.83)
ink('27d5ed',m)
line('15 90 C73 161 131 130 227 179 M90 166 L142 182','ebfffd',3)
finish(50)
m=path('38 36 C7 91 121 200 222 118 C186 180 107 195 47 144 Q-19 90 38 36 M37 153 Q90 209 158 180 C139 200 78 220 37 153')
glow('0cbefe',blurred(m,13),.87)
ink('55e5f6',m,.92)
line('28 49 Q-3 125 97 158 154 173 214 126 M57 174 L88 186','eaffff',3)
finish(51)
m=path('27 92 L159 103 221 128 126 142 202 164 34 150 154 123')
glow('29bdff',blurred(m,13),.84)
ink('44e3ff',m)
line('29 93 L169 115 196 124 M174 136 L123 138','efffff',4)
finish(52)
glow('11abfe',spot(154,137,62,43,-.52),.57)
glow('49f1ff',spot(171,152,36,20),.43)
finish(53)
d=v/fiber+10*np.sin(x/52+.23)+edge*3
g=sm(-.08,.38,t)
glow('008acf',gauss(d,54)*g,.67)
ink('025cbd',sm(37,25,abs(d))*g,.92)
ink('39d8ff',sm(24,7,abs(d))*g)
ink('0196f9',gauss(d-23,8)*band(t,.44,.96,.1)*sm(.16,.6,c),.84)
ink('91e6ff',gauss(d+42+x/18,3.4)*band(t,.18,.61,.06),.91)
ink('deffff',gauss(d+8,6)*g)
ink('9aeaff',gauss(d-36,3.6)*g*sm(.21,.73,c))
finish(54,True)
# Slanted hot cut, with a scorched secondary lick.
m=path('19 211 L53 164 98 125 77 130 112 96 183 66 226 15 182 93 137 113 166 108 89 171 58 178')
ink('8c1512',grow(m,7),.75)
ink('ff5708',m)
ink('ffe648',path('40 192 L107 130 151 101 135 100 193 62 165 104 131 117'))
glow('f74a0c',blurred(m,14),.61)
line('54 180 L142 109 M92 99 L146 67 M159 131 L187 100','ffdfa2',3)
finish(55)

# 56–63 • Barrier. One UV panel around the radial shell per segment.
def hexgrid(scale):
    h=scale*math.sqrt(3)
    s=x+1
    px=abs((s+scale*1.5)%(3*scale)-scale*1.5)
    py=abs((y+h*.5)%h-h*.5)
    distance=lambda dx,dy: np.maximum(dx*.866025+dy*.5,dy)
    return np.minimum(distance(px,py),distance(1.5*scale-px,.5*h-py))-.5*h


h=abs(hexgrid(24.5))
m=path('33 8 L204 8 247 47 247 198 207 248 42 248 9 219 9 43')
ribs=sm(.14,.93,np.cos(x/45)+np.sin(y/57)*.47)
ink('183e99',m*(.14+.14*ribs+gauss(v-81,38)*.35))
ink('a3ceff',m*gauss(h,1.9)*(.31+.39*ribs))
ink('4178d8', (1-np.roll(m,9,axis=1))*m,.92)
line('12 49 L36 11 202 11 245 49 M10 212 L42 245 206 245 243 196','82d7ff',5,.91)
line('10 84 L10 216 M246 52 L246 142','b0eaff',3.5,.96)
line('24 58 L47 25 147 25 M92 228 L198 228 230 193','709bff',2.8)
ink('8bdbff',path('12 43 L33 10 93 10 85 22 41 22 12 79 M130 230 L206 228 244 191 207 245 114 245'),.85)
ink('f2ffff',path('26 23 L36 10 81 10 75 15 39 15 M147 240 L205 237 215 232 208 244 142 244'))
for j in range(3):
    line(f'{38+j*10} 212 L{45+j*10} 220','70a6ff',3)
glow('3c66ff',m*(gauss(y-238,13)+gauss(y-12,12)),.68)
ink('1d3088',path('20 78 L40 147 28 190 14 176 15 99 M230 196 L194 218 176 218 236 138'),.61)
line('20 75 L25 66 26 126 M194 219 L221 189 229 139 M93 16 L137 16','a9e5ff',3.3,.88)
ink('b4cbff',gauss(h,2)*sm(.52,.9,b),.62)
finish(56)
ink('4376ec',gauss(h,2.7)*gauss(r,84),.93)
ink('d3ffff',gauss(h,1.35)*gauss(r-50,36))
glow('1f8fff',gauss(r-59,31),.74)
burst(115,123,'4288fc','8cdfff',-.66,.76)
finish(57)
# Broken corner of the armor strip. Single chipped edge, recessed channel
# and a cutout that continues the panel seam beyond the fracture.
m=path('20 138 L63 44 181 13 227 77 186 119 207 137 140 227 129 155 104 198 46 169')
glow('0a75fe',blurred(m,14),.42)
ink(mix('2339b9','74cfff',sm(218,17,y+.72*v-u)),m,.61)
ink('91e3ff',m*gauss(h,2),.61)
ink('b1f8ff',path('24 137 L65 46 180 14 217 65 165 27 76 54 31 139 M138 225 L197 137 161 154'),.91)
ink('fdffff',path('64 45 L133 25 77 55 57 67 M178 14 L216 70 172 28'))
line('65 88 L82 65 137 52 M33 145 L58 160 108 176 M195 56 L128 158','afeaff',6)
line('82 124 L143 99 107 162','4a5adc',7)
glow('347bff',gauss(x*.35+y-72,17)*m,.66)
finish(58)
m=path('218 23 L126 38 59 103 59 175 105 223 155 238 85 176 86 95 135 47 160 52')
glow('235bff', blurred(m,11),1)
ink('769dff',m)
line('153 33 L122 40 58 103 58 174 114 226','dfffff',4)
finish(59)
glow('4259d4',gauss(r-65,31),.62)
ink('71c6ff',gauss(h,1.76)*gauss(r-82,18),.91)
finish(60)
m=path('23 82 L105 28 226 51 164 101 136 131 183 107 209 159 87 231 111 134 51 126')
glow('3b4dfd',blurred(m,13),.36)
ink(mix('3142ad','73bdff',sm(190,12,u*.56+y)),m,.72)
ink('3169ec',path('23 82 L107 29 213 54 109 131 48 121 M117 154 L191 125 85 229'),.74)
ink('7cbfff',m*gauss(h,1.9),.71)
ink('d9ffff',path('23 82 L103 27 213 50 105 40 80 60 M111 133 L197 60 137 130 88 230 M169 180 L207 154 192 176'))
line('29 81 L52 123 104 133 M83 213 L115 124 217 49 M158 136 L172 128','a2efff',5)
glow('1e9cff',gauss(x+.79*y-221,23)*m,.52)
finish(61)
d=r+noise*6
s=sm(.1,.6,np.cos(6*angle+.4))
ink('6682ff',band(d,87,103)*s,.79)
ink('d0fbff',gauss(d-102,2.2)*s)
ink('82bbff',band(d,70,74)*s)
glow('476eff',gauss(d-100,10)*s,.56)
finish(62)
m=path('33 185 L96 125 128 22 173 121 212 157 172 151 131 214 57 228 81 167')
ink('7098ff',m*gauss(h,2),.87)
line('37 184 L95 125 129 25 M165 147 L107 180 59 229','f8ffff',3)
finish(63)

write('Summoner.png',atlas)
print('Summoner 8 x 8 atlas and seamless flow field written to',OUT)
