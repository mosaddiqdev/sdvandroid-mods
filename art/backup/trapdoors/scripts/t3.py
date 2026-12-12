import math, random, numpy as np
from PIL import Image
import t2
from t2 import Img,R,lerp,halo,hole,beam,seam_ring,W,H,BAY
def forest():
    s=type('S',(),{})(); s.name='Forest'; s.kind='forest'
    s.out=(26,22,34); s.out_hi=(76,70,86)
    s.wood=R((40,34,44),(70,58,60),(108,86,72),(150,120,88),(190,160,112))
    s.moss=R((30,70,56),(52,118,76),(96,166,96),(150,208,120))
    s.cap=R((92,30,70),(170,52,110),(236,110,160),(255,190,210))
    s.glow=R((40,24,96),(104,52,170),(176,102,226),(236,176,250),(255,238,255))
    s.void=R((16,12,36),(30,22,64),(52,34,104))
    s.metal=R((38,36,50),(70,68,90),(112,110,136),(166,164,184))
    return s
def desert():
    s=type('S',(),{})(); s.name='Desert'; s.kind='desert'
    s.out=(60,36,40); s.out_hi=(176,128,92)
    s.sand=R((110,66,58),(170,108,76),(214,158,98),(240,200,134),(255,234,176))
    s.dark=R((70,40,44),(112,66,58))
    s.glow=R((130,48,40),(220,110,52),(255,184,72),(255,230,140),(255,252,214))
    s.void=R((40,20,28),(76,36,36),(122,60,40))
    s.metal=R((70,44,40),(130,88,56),(196,148,80),(244,206,120))
    return s
def volcano():
    s=type('S',(),{})(); s.name='Volcano'; s.kind='volcano'
    s.out=(14,10,20); s.out_hi=(70,52,84)
    s.rock=R((22,18,32),(40,32,54),(64,52,80),(94,78,108),(132,112,142))
    s.glow=R((90,16,24),(190,42,28),(255,106,36),(255,190,74),(255,244,180))
    s.void=R((20,8,14),(46,12,18),(88,20,20))
    s.metal=R((30,24,40),(66,54,80),(110,94,122),(160,142,170))
    return s
def rim2(im,s):
    k=s.kind
    for ty in range(16):
        for tx in range(16):
            if (tx in(0,15) and ty in(0,15)): continue
            inring=(tx<=1 or tx>=14 or ty<=1 or ty>=14)
            if not inring: continue
            lit=(tx<=1 or ty<=1); edge=(tx in(0,15) or ty in(0,15))
            if edge: c=s.out_hi if (tx==0 or ty==0) else s.out
            elif k=='forest':
                lum=3 if lit else 2
                if (tx*3+ty*5)%7==0: lum-=1
                if (tx*7+ty*2)%9==0: lum=1
                c=s.wood[max(0,min(4,lum))]
                if (tx*5+ty*3)%6==0: c=s.moss[1+((tx+ty)%2)]    # moss creeping on the logs
            elif k=='desert':
                lum=3 if lit else 2
                if ty>=14 or tx>=14: lum=1
                lum+=(1 if (tx*5+ty*7)%6==0 else 0)-(1 if (tx*3+ty*5)%7==0 else 0)
                if (ty<=1 and tx in(5,10)) or (tx<=1 and ty in(5,10)) or (ty>=14 and tx in(4,11)) or (tx>=14 and ty in(4,11)): lum=0
                c=s.sand[max(0,min(4,lum))]
            else:
                lum=3 if lit else 2
                if ty>=14 or tx>=14: lum=1
                lum+=(1 if (tx*7+ty*3)%5==0 else 0)
                c=s.rock[max(0,min(4,lum))]
            im.put(tx,ty,c)
    if k=='forest':
        for (x,y,ci,sz) in((14,13,1,1),(1,2,2,1),(13,2,0,0)):
            im.put(x,y,s.cap[ci]); im.put(x-1,y,s.cap[ci+1 if ci<3 else ci]); im.put(x,y+1,s.wood[1])
        for (x,y,c) in((0,10,1),(0,11,2),(1,12,1),(15,5,2),(15,6,1)): im.put(x,y,s.moss[c])
    if k=='desert':
        for (x,y,c) in((0,13,3),(1,14,4),(2,15,3),(15,2,3),(14,1,4),(13,15,2),(12,15,3)): im.put(x,y,s.sand[c])
        for (x,y) in((15,12),(0,3)): im.put(x,y,s.dark[1])
    if k=='volcano':
        for (x,y) in((1,1),(14,1),(1,14),(14,14)): im.put(x,y,s.metal[2])
def vein(im,s,t,vis=True):
    # lava cracks creeping through the rim of the volcano hatch
    pts=[(0,6),(1,6),(1,7),(1,8),(1,9),(14,3),(14,4),(14,5),(15,5),(5,14),(6,14),(7,15),(9,1),(10,1),(10,0)]
    for i,(x,y) in enumerate(pts):
        h=0.5+0.5*math.sin(2*math.pi*(t-i*0.07))
        im.put(x,y,s.glow[2 if h>0.55 else 1])
# ---------------- lids
def forest_lid(s,x,y,g):
    w=s.wood; lum=2+(1 if y<=1 else 0)
    if x in(3,6): lum=1
    if (x*5+y*3)%8==0: lum-=1
    c=w[max(0,min(4,lum))]
    if (x*3+y*5)%5==0 and y<4: c=s.moss[1]
    if y>=8 and (x+y)%4==0: c=s.moss[1]
    # carved leaf glyph in the middle
    leaf={(4,3),(5,3),(3,4),(4,4),(5,4),(6,4),(4,5),(5,5),(4,6),(5,6),(4,7),(5,7)}
    if (x,y) in leaf and (x,y) not in{(4,3),(5,3)} : c=s.glow[max(1,min(4,int(round(1.2+g*2.0))))]
    if (x,y) in((4,3),(5,3)): c=s.glow[max(1,min(4,int(round(1.8+g*2.0))))]
    return c
def draw_forest(im,s,p,t,g,spot,jit=0):
    if p<=0:
        rim2(im,s); seam_ring(im,s,g,spot)
        for y in range(10):
            for x in range(10): im.put(3+x,3+y-(1 if jit and y<2 else 0),forest_lid(s,x,y,g))
        # mushrooms glow
        for (x,y,ci) in((14,13,2),(1,2,2)):
            im.put(x,y,s.cap[ci+ (1 if g>0.7 else 0)])
        return
    hole(im,s,t)
    off=-int(round(p*9))
    for y in range(10):
        for x in range(10):
            tx=3+x+off
            if tx>=3: im.put(tx,3+y,forest_lid(s,x,y,0.3))
    for y in range(10):                 # thin edge of the slab so it looks thick
        tx=3+10+off
        if 3<=tx<=12 and p<1: im.put(tx,3+y,s.out)
    rim2(im,s)
    hole_rim_light(im,s)
    beam(im,s,t,1.0 if p>=0.7 else 0.0)
def hole_rim_light(im,s):
    for ty in range(16):
        for tx in range(16):
            inring=(tx<=1 or tx>=14 or ty<=1 or ty>=14) and not(tx in(0,15) or ty in(0,15))
            c=im.get(tx,ty)
            if inring and c[3]==255: im.put(tx,ty,lerp(c[:3],s.glow[2],0.10))
    for tx in range(2,14):
        for ty in(2,13): im.put(tx,ty,s.void[0])
    for ty in range(3,13):
        for tx in(2,13): im.put(tx,ty,s.void[0])
# desert
def desert_px(s,x,y,g):
    sd=s.sand; lum=2
    if x==0 or y==0: lum=3
    if x==9 or y==9: lum=1
    if (x*3+y*5)%7==0: lum-=1
    c=sd[max(0,min(4,lum))]
    cx,cy=4.5,4.5; d=math.hypot(x-cx,y-cy)
    ang=math.atan2(y-cy,x-cx)
    gc=s.glow[max(1,min(4,int(round(1.2+g*2.0))))]
    if d<=1.5: c=gc                                  # sun disc
    elif 2.3<=d<=3.2 and int(round((ang+math.pi)/(math.pi/4)))%2==0: c=gc if g>0.35 else s.metal[2]   # rays
    elif 2.3<=d<=2.9: c=s.sand[0]
    return c
def draw_desert(im,s,p,t,g,spot,jit=0):
    rim2(im,s)
    if p<=0:
        seam_ring(im,s,g,spot)
        for y in range(10):
            for x in range(10): im.put(3+x,3+y-(1 if jit and 0 else 0),desert_px(s,x,y,g))
        if jit:   # sand trickles in the cracks when you come near
            for (x,y) in((4,2),(9,2),(12,6),(3,10)): im.put(x,y,s.sand[4])
        return
    hole(im,s,t)
    hole_rim_light(im,s)
    size=max(0,int(round(10*(1-p*0.9))))
    if size>0:
        ox=3+(10-size)//2; oy=3+(10-size)//2+int(round(p*1.2))
        for y in range(size):
            for x in range(size):
                sx=min(9,int(x*10/size)); sy=min(9,int(y*10/size))
                c=desert_px(s,sx,sy,0.3); c=lerp(c,s.void[0],min(0.6,p*0.55))
                im.put(ox+x,oy+y,c)
        for x in range(size): im.put(ox+x,oy+size,s.out)
    # falling sand grains
    for (gx,ph) in((5,0.0),(9,0.3),(7,0.6)):
        v=(t+ph)%1.0; im.put(gx,4+int(v*8),s.sand[4],int(230*(1-v)))
    beam(im,s,t,1.0 if p>=0.7 else 0.0)
# volcano
def volc_px(s,x,y,g,quad):
    r=s.rock; lum=2
    if x==0 or y==0: lum=3
    if x==9 or y==9: lum=1
    if (x*5+y*3)%7==0: lum-=1
    c=r[max(0,min(4,lum))]
    return c
def draw_volcano(im,s,p,t,g,spot,jit=0):
    rim2(im,s); vein(im,s,t)
    if p<=0:
        for y in range(10):
            for x in range(10): im.put(3+x,3+y,volc_px(s,x,y,g,0))
        # X-shaped glowing fissures
        for i in range(10):
            for (x,y) in((i,i),(9-i,i),(i,i+0) ):
                pass
        for i in range(10):
            a=s.glow[max(1,min(4,int(round(1.0+g*2.2+0.6*math.sin(2*math.pi*(t-i*0.1))))))]
            im.put(3+i,3+i,a); im.put(3+9-i,3+i,a)
        seam_ring(im,s,g*0.6,spot)
        if jit:
            for (x,y) in((8,6),(9,7),(7,6)): im.put(x,y,s.glow[3])
        return
    hole(im,s,t)
    hole_rim_light(im,s); vein(im,s,t)
    cx=4.5
    for y in range(10):
        for x in range(10):
            dx=x-cx; dy=y-cx
            if abs(dx)<abs(dy): rad=abs(dy)/4.5       # top / bottom plates
            else: rad=abs(dx)/4.5
            if rad>0.12+p*0.88+ (0.0):
                # triangular plate narrows toward its outer edge
                lat=(abs(dx) if abs(dx)<abs(dy) else abs(dy))/4.5
                if lat<=rad*1.0-0.0+0.0:
                    c=volc_px(s,x,y,0.3,0)
                    if rad<0.12+p*0.88+0.16: c=s.glow[3 if rad<0.12+p*0.88+0.08 else 2]   # glowing cut edge
                    im.put(3+x,3+y,c)
    for (ex,ph) in((5,0.0),(8,0.4),(10,0.75)):
        v=(t+ph)%1.0
        if p>=0.6: im.put(ex,9-int(v*10),s.glow[3],220)
    beam(im,s,t,1.0 if p>=0.7 else 0.0)
def render(s,state,i):
    im=Img(); t=i/4.0; glowc=s.glow[2]
    fn={'forest':draw_forest,'desert':draw_desert,'volcano':draw_volcano}[s.kind]
    if state=='idle':
        g=0.45+0.35*math.sin(2*math.pi*t)
        halo(im,glowc,0.30+0.12*math.sin(2*math.pi*t)); fn(im,s,0,t,g,t%1.0,0)
    elif state=='alert':
        g=0.95; halo(im,glowc,0.55+0.15*math.sin(4*math.pi*t))
        fn(im,s,0,t,g,(t*2)%1.0,1 if i%2 else 0)
        for (wx,ph) in((5,0.0),(10,0.5)):
            v=(t+ph)%1.0; im.put(wx,2-int(v*5),s.glow[3],int(220*(1-v)))
    elif state=='open':
        p=[0.25,0.5,0.75,1.0][i]; halo(im,glowc,0.45+0.25*p); fn(im,s,p,0.0,0.3,0)
    else:
        halo(im,glowc,0.70+0.10*math.sin(2*math.pi*t)); fn(im,s,1.0,t,0.3,0)
    return im.a
STATES=['idle','alert','open','hold']
def sheet(s):
    sh=Image.new('RGBA',(W*16,H),(0,0,0,0))
    for si,st in enumerate(STATES):
        for i in range(4): sh.paste(Image.fromarray(render(s,st,i)),((si*4+i)*W,0))
    return sh
if __name__=='__main__':
    skins=[forest(),desert(),volcano()]
    S=12;pick=[0,5,9,11,12]
    cs=Image.new('RGBA',((W*S+10)*len(pick),(H*S+10)*3),(86,110,70,255))
    for r,s in enumerate(skins):
        sh=sheet(s); sh.save(f'{s.name}_sheet.png')
        for k,i in enumerate(pick): cs.alpha_composite(sh.crop((i*W,0,(i+1)*W,H)).resize((W*S,H*S),Image.NEAREST),(k*(W*S+10),r*(H*S+10)))
    cs.save('big3.png')
