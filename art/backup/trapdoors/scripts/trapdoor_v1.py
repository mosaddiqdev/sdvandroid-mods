import numpy as np, math, random
from PIL import Image
W,H=16,24
T=8   # tile starts at canvas row 8 (room above for the raised lid)
def lerp(a,b,k): return tuple(int(round(a[i]+(b[i]-a[i])*k)) for i in range(3))
class Skin: pass
def ramp(*c): return list(c)
# ------------------------------------------------------------------ skins
def farm():
    s=Skin(); s.name='Farm'
    s.out=(36,20,28)
    s.wood=ramp((70,40,38),(112,66,48),(158,96,58),(200,138,78),(236,184,112))
    s.metal=ramp((40,42,58),(76,80,100),(122,128,148),(178,184,200))
    s.glow=ramp((120,52,34),(214,112,44),(255,180,72),(255,226,140),(255,250,214))
    s.void=ramp((26,14,24),(54,26,30),(98,46,34))
    s.kind='wood'; return s
def town():
    s=Skin(); s.name='Town'
    s.out=(24,20,42)
    s.stone=ramp((44,40,72),(72,68,104),(108,106,138),(150,146,168),(196,188,196))
    s.metal=ramp((46,38,34),(112,84,52),(190,148,78),(244,208,128))
    s.glow=ramp((20,40,92),(30,110,170),(66,196,222),(150,240,238),(238,255,250))
    s.void=ramp((16,16,40),(24,34,70),(32,62,110))
    s.kind='stone'; return s
def ginger():
    s=Skin(); s.name='Ginger Island'
    s.out=(22,34,26)
    s.bam=ramp((44,72,40),(78,122,52),(126,170,68),(182,208,96),(226,234,150))
    s.rope=ramp((88,62,40),(140,104,62),(196,158,96))
    s.metal=ramp((44,52,48),(80,96,86),(128,150,130),(184,204,178))
    s.glow=ramp((16,72,70),(24,150,128),(60,220,168),(170,250,190),(244,255,226))
    s.petal=ramp((150,44,86),(226,82,128),(255,150,170),(255,226,150))
    s.leaf=ramp((26,78,46),(44,128,58),(88,176,70))
    s.void=ramp((8,28,30),(12,52,50),(20,92,78))
    s.kind='bamboo'; return s
# ------------------------------------------------------------------ helpers
def newimg(): return np.zeros((H,W,4),np.uint8)
def put(img,x,y,c,a=255):
    if 0<=x<W and 0<=y<H: img[y,x]=(*c,a)
def glow_at(s,lvl): 
    i=max(0,min(len(s.glow)-1,int(round(lvl)))); return s.glow[i]
BAY=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]
# ------------------------------------------------------------------ rim
def rim(img,s,light):
    """frame of the hatch in tile coords 0..15; light 0..1 = how much the hole lights it"""
    if s.kind=='wood':
        w=s.wood
        for ty in range(16):
            for tx in range(16):
                if not(0<=tx<16 and 0<=ty<16): continue
                if (tx in(0,15) and ty in(0,15)): continue
                inring=(tx<=1 or tx>=14 or ty<=1 or ty>=14)
                if not inring: continue
                edge=(tx in(0,15) or ty in(0,15))
                if edge: c=s.out
                else:
                    # beams: horizontal on top/bottom, vertical on sides, with grain
                    if ty<=1 or ty>=14: lum=3 if ty==1 else 2
                    else: lum=3 if tx==1 else 2
                    if (tx*3+ty*5)%7==0: lum-=1
                    if (tx+ty)%11==0: lum+=1
                    c=w[max(0,min(4,lum))]
                    if ty>=14: c=w[1]
                put(img,tx,ty+T,c)
        # corner nails
        for (nx,ny) in((1,1),(14,1),(1,14),(14,14)): put(img,nx,ny+T,s.metal[2])
    elif s.kind=='stone':
        st=s.stone
        # rounded blocks
        blocks_top=[(1,0,5),(6,0,10)]
        for ty in range(16):
            for tx in range(16):
                if (tx in(0,15) and ty in(0,15)): continue
                inring=(tx<=1 or tx>=14 or ty<=1 or ty>=14)
                if not inring: continue
                edge=(tx in(0,15) or ty in(0,15))
                if edge: c=s.out
                else:
                    seg=(tx//4+ty//4)
                    lum=2+((tx*7+ty*3)%3==0)-((tx*5+ty*11)%5==0)
                    if ty==1 or tx==1: lum+=1
                    if (ty>=14) : lum-=1
                    # joints between blocks
                    if (ty<=1 and tx in(5,10)) or (ty>=14 and tx in(4,9,12)) or (tx<=1 and ty in(5,10)) or (tx>=14 and ty in(6,11)): lum=0
                    c=st[max(0,min(4,lum))]
                put(img,tx,ty+T,c)
    else:
        b=s.bam
        for ty in range(16):
            for tx in range(16):
                if (tx in(0,15) and ty in(0,15)): continue
                inring=(tx<=1 or tx>=14 or ty<=1 or ty>=14)
                if not inring: continue
                edge=(tx in(0,15) or ty in(0,15))
                if edge: c=s.out
                else:
                    horizontal=(ty<=1 or ty>=14)
                    lum=3 if (ty==1 if horizontal else tx==1) else 2
                    if horizontal and tx%5==3: lum=0           # nodes
                    if (not horizontal) and ty%5==3: lum=0
                    if ty>=14: lum=max(0,lum-1)
                    c=b[lum]
                put(img,tx,ty+T,c)
        for (nx,ny) in((1,1),(14,1),(1,14),(14,14)): put(img,nx,ny+T,s.rope[1])
# ------------------------------------------------------------------ lid faces
def lid_top(s,x,y):
    """x,y in 0..9 over the 10x10 lid; returns colour"""
    if s.kind=='wood':
        w=s.wood
        plank=0 if x<5 else 1
        lum=2+(1 if y<=1 else 0)+(1 if (x==0 or x==5) else 0)
        if x==4 or x==9: lum=0
        if (x*5+y*3)%9==0: lum-=1
        if (x*2+y*7)%13==0: lum+=1
        c=w[max(0,min(4,lum))]
        # iron bands
        if y in(2,3) and True:
            c=s.metal[2] if y==2 else s.metal[1]
            if x in(1,8) and y==2: c=s.metal[3]
        if y in(7,8):
            c=s.metal[2] if y==7 else s.metal[1]
            if x in(1,8) and y==7: c=s.metal[3]
        return c
    if s.kind=='stone':
        st=s.stone
        lum=2
        if x==0 or y==0: lum=3
        if x==9 or y==9: lum=1
        if x in(1,8) or y in(1,8):
            if 1<=x<=8 and 1<=y<=8: lum=1 if (x in(1,) or y in(1,)) else 3   # chiselled inner border
        if (x*3+y*5)%7==0: lum-=1
        return st[max(0,min(4,lum))]
    b=s.bam
    # horizontal poles, 2 px each + lash
    pole=y//2
    lum=3 if y%2==0 else 2
    if y%2==1: lum=1
    if x in(3,4) : lum=0 if y%2==1 else 2
    c=b[max(0,min(4,lum))]
    if x in(2,7): c=s.rope[1] if y%2==0 else s.rope[0]
    return c
def lid_under(s,x,y):
    if s.kind=='wood':
        w=s.wood; lum=1
        if x==4 or x==9: lum=0
        if y in(2,7): lum=2 if x in(3,4,5,6) else 0   # battens
        if y in(3,8): lum=0
        return w[max(0,min(4,lum))] if y not in(2,7) else w[1]
    if s.kind=='stone':
        st=s.stone; lum=1
        if (x*5+y*3)%7==0: lum=0
        if (x+y)%9==0: lum=2
        return st[lum]
    b=s.bam; lum=1 if y%2==0 else 0
    if x in(2,7): return s.rope[0]
    return b[lum]
# ------------------------------------------------------------------ closed / open composition
def seam_glow(img,s,g,spot):
    """glow in the 1px gap around the lid; g = 0..1 base strength, spot = traveling highlight 0..1 around the ring"""
    ring=[]
    for tx in range(2,14): ring.append((tx,2))
    for ty in range(3,13): ring.append((13,ty))
    for tx in range(13,1,-1): ring.append((tx,13))
    for ty in range(12,2,-1): ring.append((2,ty))
    n=len(ring)
    for i,(tx,ty) in enumerate(ring):
        d=abs(((i/n)-spot+0.5)%1.0-0.5)
        h=max(0.0,1-d/0.14)
        lvl=0.7+g*1.1+h*1.5
        put(img,tx,ty+T,glow_at(s,lvl))
def closed(s,g,spot,sparkle=None):
    img=newimg()
    rim(img,s,0)
    seam_glow(img,s,g,spot)
    for y in range(10):
        for x in range(10):
            put(img,3+x,T+3+y,lid_top(s,x,y))
    # hinges (top, back)
    for hx in(4,11):
        put(img,hx,T+3,s.metal[1] if s.kind!='stone' else s.metal[2]); put(img,hx,T+4,s.metal[0] if s.kind!='stone' else s.metal[1])
    # handle ring (front)
    m=s.metal
    for (rx,ry,ci) in((7,11,3),(8,11,2),(6,12,2),(9,12,1),(7,13,1),(8,13,1)):
        put(img,rx,T+ry,m[ci])
    if s.kind=='stone':
        # carved glowing glyph on the slab
        a=glow_at(s,1+g*1.8)
        for (gx,gy) in((7,6),(8,6),(6,7),(9,7),(6,8),(9,8),(7,9),(8,9)):
            put(img,gx,T+gy-0,a)
        put(img,7,T+7,glow_at(s,2+g*2)) ; put(img,8,T+7,glow_at(s,2+g*2))
    if s.kind=='bamboo':
        # hibiscus + leaf tucked at the corner
        p=s.petal
        for (px,py,ci) in((12,3,1),(11,4,1),(12,4,2),(13,4,1),(12,5,1),(12,4,3)):
            put(img,px,T+py,p[ci] if (px,py)!=(12,4) else p[3])
        for (lx,ly,ci) in((10,5,1),(10,6,2),(9,6,1)):
            put(img,lx,T+ly,s.leaf[ci])
    if sparkle:
        sx,sy=sparkle; put(img,sx,T+sy,s.glow[4])
    return img
def open_frame(s,theta,t,settled=False):
    """theta in degrees: 0 closed .. 95 fully open. t: 0..1 shimmer phase"""
    img=newimg()
    rim(img,s,1)
    # the hole: tile area x3..12,y3..12 (10x10)
    th=math.radians(theta)
    for tx in range(2,14):
        for ty in(2,13): put(img,tx,T+ty,s.void[0])
    for ty in range(3,13):
        for tx in(2,13): put(img,tx,T+ty,s.void[0])
    for ty in range(10):
        for tx in range(10):
            d=max(0.0,(ty-2)/7.0)     # 0 far .. 1 near (first two rows = far wall)
            lvl=0.2+d*2.3
            # swirl-ish lights moving up
            lvl+=0.55*math.sin(2*math.pi*(d*1.4-t)+tx*0.55)
            lvl+=0.9*max(0,1-math.hypot((tx-4.5)/4.0,(ty-5.5)/3.6))*(0.7+0.3*math.sin(2*math.pi*t))
            lvl=max(0,min(4.3,lvl*(0.55+0.45*(1-abs(tx-4.5)/5.0)+0.0)))
            b=BAY[(ty+T)%4][tx%4]/16.0
            base=int(lvl); fr=lvl-base
            idx=base+(1 if fr>0.25+b*0.6 else 0)
            col=s.glow[min(4,idx)] if idx>=1 else s.void[2]
            if ty<=1:
                col=s.void[1] if ((tx+ty)%3==0) else s.void[0]
                if ty==1 and tx%4==1: col=s.void[2]
                if ty==1: col=lerp(col,s.glow[1],0.25+0.1*math.sin(2*math.pi*(t+tx/10)))
            if tx==0 or tx==9: col=lerp(col,s.void[0],0.35)
            put(img,3+tx,T+3+ty,col)
    # light spilling onto the rim
    for ty in range(16):
        for tx in range(16):
            inring=(tx<=1 or tx>=14 or ty<=1 or ty>=14) and not(tx in(0,15) or ty in(0,15))
            if inring and img[T+ty,tx,3]==255:
                k=0.28 if ty<=1 else 0.18
                c=lerp(tuple(img[T+ty,tx][:3]),s.glow[3],k)
                img[T+ty,tx]=(*c,255)
    # the rising beam (soft columns)
    if theta>=60:
        for i,(bx,ph) in enumerate(((5,0.0),(7,0.33),(9,0.66),(11,0.15))):
            for j in range(9):
                yy=T+2-j
                v=((j/9.0)+t+ph)%1.0
                if v<0.5 and 0<=yy<H and img[yy,bx,3]==0:
                    put(img,bx,yy,s.glow[3 if v<0.2 else 2],150 if v<0.2 else 90)
    # the lid, hinged on the far edge (canvas row T+3); y(d)=hinge + d*cos - d*sin*0.8
    hinge=T+3
    cs,sn=math.cos(th),math.sin(th)
    L=10
    ys={}
    under=theta>90
    for d in range(L):
        yy=hinge+(d+0.5)*cs-(d+0.5)*sn*0.82
        ys[d]=yy
    # perspective: far part of the lid is narrower when raised
    for d in range(L):
        yy=int(round(ys[d]))
        # draw every row between this and next to avoid gaps
        yy2=int(round(ys[d+1] if d+1 in ys else ys[d]-(sn*0.82-cs)))
        lo,hi=min(yy,yy2),max(yy,yy2)
        taper=min(1.0,theta/90.0)
        shrink=int(round(taper*1.0*(1-d/9.0)))   # far end is smaller
        for yv in range(lo,hi+1):
            for x in range(10):
                if shrink and (x<shrink*0 or False): pass
                px=3+x
                if shrink==1 and (x==0 and d<3 and False): continue
                src=lid_under(s,x,min(9,d)) if under else lid_top(s,x,d)
                c=src
                # lid thickness / edge line along the lifted edge
                if d==L-1 and theta>8: c=s.out if yv==hi and False else c
                put(img,px,yv,c)
    # dark outline on the lid sides while raised
    if theta>=30:
        for d in range(L):
            yy=int(round(ys[d])); put(img,2,yy,s.out); put(img,13,yy,s.out)
        far=int(round(ys[L-1])); 
        for x in range(10): put(img,3+x,far-1,s.out)
    # hinges
    for hx in(4,11):
        put(img,hx,hinge,s.metal[2]); 
    # mote sparkles
    if theta>=60:
        for (mx,my,ph) in((6,0,0.0),(10,0,0.4),(8,0,0.75)):
            v=(t+ph)%1.0
            yy=T+9-int(v*10)
            if 0<=yy<H and 3<=mx<=12:
                put(img,mx,yy,s.glow[4],255 if v<0.5 else 160)
    return img
def frames(s):
    f=[]
    f.append(closed(s,0.35,0.00))
    f.append(closed(s,0.65,0.33,(12,12)))
    f.append(closed(s,0.95,0.66))
    f.append(open_frame(s,32,0.00))
    f.append(open_frame(s,64,0.25))
    f.append(open_frame(s,96,0.50))
    f.append(open_frame(s,96,0.00))
    f.append(open_frame(s,96,0.50))
    return f
if __name__=='__main__':
    skins=[farm(),town(),ginger()]
    S=12
    rows=[]
    cs=Image.new('RGBA',(W*S*8+70,(H*S+10)*3),(86,110,70,255))
    for r,s in enumerate(skins):
        fr=frames(s)
        sh=Image.new('RGBA',(W*8,H),(0,0,0,0))
        for i,a in enumerate(fr):
            sh.paste(Image.fromarray(a),(i*W,0))
            cs.alpha_composite(Image.fromarray(a).resize((W*S,H*S),Image.NEAREST),(i*(W*S+10),r*(H*S+10)))
        sh.save(f'{s.name.replace(" ","")}_sheet.png')
    cs.save('contact.png')
