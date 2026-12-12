import numpy as np, math, random
from PIL import Image, ImageDraw
W,H=24,32
OX,OY=4,12
BAY=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]
def lerp(a,b,k): return tuple(int(round(float(a[i])+(float(b[i])-float(a[i]))*k)) for i in range(3))
class Img:
    def __init__(s): s.a=np.zeros((H,W,4),np.uint8)
    def put(s,tx,ty,c,al=255):          # tile coords
        x,y=OX+tx,OY+ty
        if 0<=x<W and 0<=y<H: s.a[y,x]=(*c,al)
    def get(s,tx,ty):
        x,y=OX+tx,OY+ty
        return tuple(s.a[y,x]) if 0<=x<W and 0<=y<H else (0,0,0,0)
    def putc(s,x,y,c,al=255):
        if 0<=x<W and 0<=y<H: s.a[y,x]=(*c,al)
def R(*c): return list(c)
def halo(im,col,k):
    cx,cy=OX+8,OY+9
    for y in range(H):
        for x in range(W):
            d=math.hypot((x+.5-cx)/10.5,(y+.5-cy)/9.0)
            if d<1.0:
                a=k*(1-d)**1.15
                b=BAY[y%4][x%4]/16.0
                if a>0.03+b*0.30*k and im.a[y,x,3]==0:
                    im.a[y,x]=(*col,int(46+50*k))
def gl(s,l): return s.glow[max(0,min(len(s.glow)-1,int(round(l))))]
# ------------------------------------------------------------------ skins
def farm():
    s=type('S',(),{})(); s.name='Farm'; s.kind='farm'
    s.out=(44,26,30); s.out_hi=(96,60,44)
    s.wood=R((62,36,36),(104,62,44),(150,92,54),(196,134,76),(234,182,112))
    s.metal=R((38,40,56),(72,76,98),(118,124,146),(176,182,200))
    s.glow=R((110,46,32),(206,104,42),(255,172,68),(255,222,132),(255,248,206))
    s.void=R((24,14,24),(50,26,30),(92,44,32))
    s.grass=R((38,92,48),(70,140,60),(116,184,84))
    return s
def town():
    s=type('S',(),{})(); s.name='Town'; s.kind='town'
    s.out=(26,22,46); s.out_hi=(84,82,116)
    s.stone=R((44,40,74),(72,68,106),(108,106,140),(150,146,170),(198,190,198))
    s.iron=R((28,32,52),(48,56,86),(78,90,126),(120,134,170))
    s.brass=R((90,62,38),(160,116,60),(222,176,96),(252,222,148))
    s.glow=R((18,44,96),(28,112,172),(64,198,224),(150,242,240),(240,255,252))
    s.void=R((14,16,40),(22,34,70),(30,60,108))
    s.moss=R((40,78,60),(70,120,76))
    return s
def ginger():
    s=type('S',(),{})(); s.name='Ginger Island'; s.kind='ginger'
    s.out=(24,36,28); s.out_hi=(70,110,64)
    s.bam=R((42,70,40),(78,122,52),(126,170,68),(184,210,98),(228,236,152))
    s.rope=R((86,60,40),(140,104,62),(196,158,96))
    s.glow=R((14,70,70),(22,148,126),(58,222,168),(172,250,192),(244,255,228))
    s.petal=R((150,44,86),(226,82,128),(255,150,170),(255,226,150))
    s.leaf=R((26,78,46),(44,128,58),(88,176,70))
    s.void=R((8,28,30),(12,52,50),(20,92,78))
    return s
# ------------------------------------------------------------------ rims
def rim(im,s):
    k=s.kind
    for ty in range(16):
        for tx in range(16):
            if (tx in(0,15) and ty in(0,15)): continue
            if (tx,ty) in((1,0),(14,0),(0,1),(15,14)) and k=='farm': continue
            inring=(tx<=1 or tx>=14 or ty<=1 or ty>=14)
            if not inring: continue
            lit=(tx<=1 or ty<=1)          # lit from the top-left
            edge=(tx in(0,15) or ty in(0,15))
            if k=='farm':
                w=s.wood
                if edge: c=s.out_hi if (tx==0 or ty==0) else s.out
                else:
                    lum=3 if lit else 2
                    if (tx*3+ty*5)%7==0: lum-=1
                    if ty<=1 and tx%6==2: lum=1                       # beam grain
                    if (ty>=14 or tx>=14): lum=1
                    c=w[max(0,min(4,lum))]
            elif k=='town':
                st=s.stone
                if edge: c=s.out_hi if (tx==0 or ty==0) else s.out
                else:
                    lum=3 if lit else 2
                    lum+=(1 if (tx*7+ty*3)%5==0 else 0)-(1 if (tx*5+ty*11)%6==0 else 0)
                    if (ty>=14 or tx>=14): lum-=1
                    if (ty<=1 and tx in(4,9,13)) or (ty>=14 and tx in(3,8,12)) or (tx<=1 and ty in(4,9,13)) or (tx>=14 and ty in(3,8,12)): lum=0
                    c=st[max(0,min(4,lum))]
            else:
                b=s.bam
                horizontal=(ty<=1 or ty>=14)
                if edge: c=s.out_hi if (tx==0 or ty==0) else s.out
                else:
                    lum=3 if (ty==1 if horizontal else tx==1) else 2
                    if (ty>=14 or tx>=14): lum=1
                    if horizontal and tx%6==3: lum=0
                    if (not horizontal) and ty%6==3: lum=0
                    c=b[lum]
            im.put(tx,ty,c)
    if k=='farm':
        for (x,y) in((2,1),(13,1),(2,14),(13,14)): im.put(x,y,s.metal[2])
        for (x,y,c) in((0,12,2),(0,13,1),(1,13,2),(0,11,1),(15,3,1),(15,2,2),(14,2,1),(14,15,1),(13,15,2)):
            im.put(x,y,s.grass[c])
        for (x,y) in((11,15),(12,15)): im.put(x,y,(150,140,150))
    if k=='town':
        for (x,y,c) in((1,14,0),(2,14,1),(1,13,1)): im.put(x,y,s.moss[c])
    if k=='ginger':
        for (x,y) in((1,1),(14,1),(1,14),(14,14)):
            im.put(x,y,s.rope[1]); im.put(x+(1 if x<8 else -1),y,s.rope[2]); im.put(x,y+(1 if y<8 else -1),s.rope[0])
        for (x,y,c) in((15,10,1),(15,9,2),(14,15,1)): im.put(x,y,s.leaf[c])
# ------------------------------------------------------------------ hole
def hole(im,s,t,bright=1.0,open_amt=1.0):
    for tx in range(2,14):
        for ty in(2,13): im.put(tx,ty,s.void[0])
    for ty in range(3,13):
        for tx in(2,13): im.put(tx,ty,s.void[0])
    for ty in range(10):
        for tx in range(10):
            d=max(0.0,(ty-2)/7.0)
            lvl=0.2+d*2.3
            lvl+=0.55*math.sin(2*math.pi*(d*1.4-t)+tx*0.55)
            lvl+=0.9*max(0,1-math.hypot((tx-4.5)/4.0,(ty-5.5)/3.6))*(0.7+0.3*math.sin(2*math.pi*t))
            lvl=max(0,min(4.3,lvl*(0.55+0.45*(1-abs(tx-4.5)/5.0))))*bright
            b=BAY[(ty+OY)%4][(tx+OX)%4]/16.0
            base=int(lvl); fr=lvl-base
            idx=base+(1 if fr>0.25+b*0.6 else 0)
            col=s.glow[min(4,idx)] if idx>=1 else s.void[2]
            if ty<=1:
                col=s.void[1] if ((tx+ty)%3==0) else s.void[0]
                if ty==1 and tx%4==1: col=s.void[2]
                if ty==1: col=lerp(col,s.glow[1],0.25+0.1*math.sin(2*math.pi*(t+tx/10)))
            if tx==0 or tx==9: col=lerp(col,s.void[0],0.35)
            im.put(3+tx,3+ty,col) if False else im.put(3+tx,3+ty,col)
    # light spills on rim
    for ty in range(16):
        for tx in range(16):
            inring=(tx<=1 or tx>=14 or ty<=1 or ty>=14) and not(tx in(0,15) or ty in(0,15))
            c=im.get(tx,ty)
            if inring and c[3]==255:
                im.put(tx,ty,lerp(c[:3],s.glow[3],(0.3 if ty<=1 else 0.18)*bright))
def beam(im,s,t,amt):
    if amt<=0: return
    for (bx,ph) in((5,0.0),(7,0.33),(9,0.66),(11,0.15)):
        for j in range(9):
            v=((j/9.0)+t+ph)%1.0
            if v<0.5:
                ty=2-j
                c=im.get(bx,ty)
                if c[3]==0: im.put(bx,ty,s.glow[3 if v<0.2 else 2],int((150 if v<0.2 else 90)*amt))
    for (mx,ph) in((6,0.0),(10,0.4),(8,0.75)):
        v=(t+ph)%1.0
        im.put(mx,9-int(v*10),s.glow[4],255 if v<0.5 else 160)
# ------------------------------------------------------------------ lids
def seam_ring(im,s,g,spot,gap=0):
    ring=[(x,2) for x in range(2,14)]+[(13,y) for y in range(3,13)]+[(x,13) for x in range(13,1,-1)]+[(2,y) for y in range(12,2,-1)]
    n=len(ring)
    for i,(tx,ty) in enumerate(ring):
        d=abs(((i/n)-spot+0.5)%1.0-0.5); h=max(0.0,1-d/0.14)
        im.put(tx,ty,s.glow[max(0,min(4,int(round(0.7+g*1.1+h*1.5))))])
# FARM ------------------------------------------------
def farm_lid_px(s,x,y,g):
    w=s.wood
    if x in(4,5):                                  # centre gap: light leaks through
        return s.glow[max(1,min(4,int(round(1.4+g*2.0))))] if x==5 else w[0]
    lum=2+(1 if y<=1 else 0)+(1 if x in(0,6) else 0)
    if x in(3,9): lum=1
    if (x*5+y*3)%9==0: lum-=1
    if (x*2+y*7)%13==0: lum+=1
    c=w[max(0,min(4,lum))]
    if y in(2,3):
        c=s.metal[2] if y==2 else s.metal[1]
        if x in(1,8) and y==2: c=s.metal[3]
        if x in(4,5): c=s.metal[1]
    if y in(7,8):
        c=s.metal[2] if y==7 else s.metal[1]
        if x in(1,8) and y==7: c=s.metal[3]
    return c
def farm_under(s,x,y):
    w=s.wood; lum=1
    if x in(4,5): lum=0
    if y in(2,7): lum=2 if x not in(4,5) else 0
    if y in(3,8): lum=0
    return w[lum]
def draw_farm(im,s,theta,t,g,spot,jit=0,sp=None):
    rim(im,s)
    if theta<=0:
        seam_ring(im,s,g,spot)
        for y in range(10):
            for x in range(10): im.put(3+x,3+y-jit,farm_lid_px(s,x,y,g))
        if jit:   # a sliver of light shows under the lifted lid
            for x in range(10): im.put(3+x,12,s.glow[3])
        for hx in(4,11): im.put(hx,3-jit,s.metal[1]); im.put(hx,4-jit,s.metal[0])
        for (rx,ry,ci) in((7,11,3),(8,11,2),(6,12,2),(9,12,1),(7,13,1),(8,13,1)): im.put(rx,ry-jit,s.metal[ci])
        if sp: im.put(sp[0],sp[1],s.glow[4])
        return
    hole(im,s,t)
    th=math.radians(theta); cs_,sn=math.cos(th),math.sin(th); hinge=3
    under=theta>90; L=10
    ys=[hinge+(d+0.5)*cs_-(d+0.5)*sn*0.82 for d in range(L+1)]
    for d in range(L):
        yy=int(round(ys[d])); yy2=int(round(ys[d+1])); lo,hi=min(yy,yy2),max(yy,yy2)
        for yv in range(lo,hi+1):
            for x in range(10):
                im.put(3+x,yv,farm_under(s,x,d) if under else farm_lid_px(s,x,d,0.3))
    if theta>=30:
        for d in range(L):
            yy=int(round(ys[d])); im.put(2,yy,s.out); im.put(13,yy,s.out)
        far=int(round(ys[L-1]))
        for x in range(10): im.put(3+x,far-1,s.out)
    for hx in(4,11): im.put(hx,hinge,s.metal[2])
    beam(im,s,t,1.0 if theta>=60 else 0.0)
# TOWN ------------------------------------------------
def town_door_px(s,x,y,g,side):
    i=s.iron
    lum=2
    if x==0: lum=3
    if y==0: lum=3
    if y==9: lum=1
    if (y==3 or y==6) and 1<=x<=3: lum=1                   # engraved lines
    if (x==3 and y in(1,8)) or (x==1 and y in(1,8)): lum=3   # rivets
    c=i[lum]
    if (x in(1,3) and y in(1,8)): c=s.brass[2]
    return c
def draw_town(im,s,open_p,t,g,spot,part=0.0,sp=None):
    rim(im,s)
    if open_p<=0:
        seam_ring(im,s,g,spot)
        gap=int(part)
        for side in(0,1):
            for y in range(10):
                for x in range(5):
                    tx=3+x if side==0 else 8+x
                    if side==0 and gap: tx=3+x-0
                    ux=x if side==0 else 4-x
                    im.put(tx-(gap if side==0 else -gap) if gap and False else tx,3+y,town_door_px(s,ux,y,g,side))
        # centre line: sigil glows
        gc=s.glow[max(1,min(4,int(round(1.3+g*2.2))))]
        for y in range(10):
            im.put(7,3+y,s.iron[0]); im.put(8,3+y,s.iron[0])
        for y in (3,4,5,6,7,8,9,10,11,12):
            pass
        for (x,y) in((7,4),(8,4),(7,7),(8,7),(7,9),(8,9)): im.put(x,y,gc if (x,y) not in((7,7),(8,7)) else s.brass[2])
        if part>=1:
            for y in range(10): im.put(7,3+y,s.glow[3]); im.put(8,3+y,s.glow[2])
        if sp: im.put(sp[0],sp[1],s.glow[4])
        return
    hole(im,s,t)
    phi=math.radians(open_p)
    wdt=max(1,int(round(5*math.cos(phi))))
    for side in(0,1):
        for xs in range(wdt):
            tx=(3+xs) if side==0 else (12-xs)
            u=int(xs/wdt*5) if wdt>0 else 0
            ux=u if side==0 else 4-u
            for y in range(10): im.put(tx,3+y,town_door_px(s,ux,y,0.2,side))
        # brass hinge edge
        ex=3 if side==0 else 12
        for y in(3,4,8,9,10,11,12): pass
        edge=(3+wdt) if side==0 else (12-wdt)
        if wdt<5:
            for y in range(10): im.put(edge if side==0 else edge,3+y,s.iron[0]) if False else None
            tex=(3+wdt) if side==0 else (12-wdt)
            for y in range(10): im.put(tex,3+y,s.out)
    beam(im,s,t,1.0 if open_p>=60 else 0.0)
# GINGER ------------------------------------------------
def ging_mat_px(s,x,y,g):
    b=s.bam
    lum=3 if y%2==0 else 1
    if x in(0,9): lum=max(0,lum-1)
    c=b[lum]
    if x in(2,7): c=s.rope[1] if y%2==0 else s.rope[0]
    if (x==5 and y==4): c=b[4]
    return c
def draw_ginger(im,s,p,t,g,spot,bulge=0,sp=None):
    rim(im,s)
    if p<=0:
        seam_ring(im,s,g,spot)
        for y in range(10):
            for x in range(10):
                yy=y-bulge if y<2 else y
                im.put(3+x,3+yy,ging_mat_px(s,x,y,g))
        if bulge:
            for x in range(10): im.put(3+x,3+2-bulge+0,s.glow[3]) if False else None
            for x in range(10): im.put(3+x,3+2,s.glow[3] if x%2==0 else s.glow[2])
        # hibiscus + leaf
        for (px,py,ci) in((12,3,1),(11,4,1),(12,4,3),(13,4,1),(12,5,1)): im.put(px,py,s.petal[ci])
        for (lx,ly,ci) in((10,5,1),(10,6,2),(9,6,1)): im.put(lx,ly,s.leaf[ci])
        if sp: im.put(sp[0],sp[1],s.glow[4])
        return
    hole(im,s,t)
    c=1+int(round(p*2))                     # rolled cylinder thickness
    m=max(0,10-int(round(p*9))-c)           # mat still hanging down
    for y in range(c+m):
        for x in range(10):
            if y<c:
                lum=[4,3,1][min(y,2)] if c>1 else 3
                col=s.bam[lum]
                if x in(2,7): col=s.rope[1]
                if y==c-1: col=s.bam[1]
                im.put(3+x,3+y,col)
            else:
                im.put(3+x,3+y,ging_mat_px(s,x,y-c+1,0.3))
    for x in range(10): im.put(3+x,3+c+m,s.out) if c+m<10 else None
    for (px,py,ci) in((12,3,1),(11,4,1),(12,4,3),(13,4,1),(12,5,1)):
        if py>=3+c+m: pass
    beam(im,s,t,1.0 if p>=0.6 else 0.0)
    # petals puff
    for (px,py,ph) in((5,0,0.1),(9,0,0.5),(11,0,0.8)):
        v=(t+ph)%1.0
        if p>=0.6: im.put(px,6-int(v*9),s.petal[2],230 if v<0.6 else 150)
# ------------------------------------------------------------------ frames
def render(s,state,i):
    im=Img(); t=i/4.0
    glowc=s.glow[2]
    if state=='idle':
        g=0.45+0.35*math.sin(2*math.pi*t); spot=(t)%1.0
        halo(im,glowc,0.30+0.12*math.sin(2*math.pi*t))
        sp=[(12,12),None,None,(3,4)][i] if False else ((12,12) if i==1 else None)
        if s.kind=='farm': draw_farm(im,s,0,t,g,spot,0,sp)
        elif s.kind=='town': draw_town(im,s,0,t,g,spot,0,sp)
        else: draw_ginger(im,s,0,t,g,spot,0,sp)
    elif state=='alert':
        g=0.95; spot=(t*2)%1.0
        halo(im,glowc,0.55+0.15*math.sin(4*math.pi*t))
        jit=[0,1,0,1][i]
        if s.kind=='farm': draw_farm(im,s,0,t,g,spot,jit,(8,1+ (i%2)) if False else None)
        elif s.kind=='town': draw_town(im,s,0,t,g,spot,1 if i%2 else 0.0)
        else: draw_ginger(im,s,0,t,g,spot,1 if i%2 else 0)
        # wisps of light rising from the seams
        for (wx,ph) in((5,0.0),(10,0.5)):
            v=(t+ph)%1.0; im.put(wx,2-int(v*5),s.glow[3],int(220*(1-v)))
    elif state=='open':
        p=[0.25,0.5,0.75,1.0][i]
        halo(im,glowc,0.45+0.25*p)
        if s.kind=='farm': draw_farm(im,s,[28,58,82,96][i],0.0,0.3,0)
        elif s.kind=='town': draw_town(im,s,[25,55,78,90][i],0.0,0.3,0)
        else: draw_ginger(im,s,p,0.0,0.3,0)
    else:
        halo(im,glowc,0.70+0.10*math.sin(2*math.pi*t))
        if s.kind=='farm': draw_farm(im,s,96,t,0.3,0)
        elif s.kind=='town': draw_town(im,s,90,t,0.3,0)
        else: draw_ginger(im,s,1.0,t,0.3,0)
    return im.a
STATES=['idle','alert','open','hold']
def sheet(s):
    sh=Image.new('RGBA',(W*16,H),(0,0,0,0))
    for si,st in enumerate(STATES):
        for i in range(4): sh.paste(Image.fromarray(render(s,st,i)),((si*4+i)*W,0))
    return sh
if __name__=='__main__':
    skins=[farm(),town(),ginger()]
    sheets={}
    for s in skins:
        sheets[s.name]=sheet(s); sheets[s.name].save(f'{s.name.replace(" ","")}_sheet.png')
    S=7
    cs=Image.new('RGBA',(W*S*16+20,(H*S+8)*3),(86,110,70,255))
    for r,s in enumerate(skins):
        for i in range(16):
            cs.alpha_composite(sheets[s.name].crop((i*W,0,(i+1)*W,H)).resize((W*S,H*S),Image.NEAREST),(i*(W*S+1),r*(H*S+8)))
    cs.save('contact.png')
