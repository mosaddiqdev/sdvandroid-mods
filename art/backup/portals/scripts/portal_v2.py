import numpy as np, math, random
from PIL import Image
W,H=32,48
CX,CY,RX,RY=16.0,24.5,8.6,14.4
OUT=(16,14,28)
def lerp(a,b,k): return tuple(int(a[i]+(b[i]-a[i])*k) for i in range(3))
def frame_mask():
    m=np.zeros((H,W),bool)
    for y in range(H):
        for x in range(W):
            px,py=x+.5,y+.5
            top=((px-16)/15.0)**2+((py-17)/15.0)**2<=1 and py<=17
            body=(1.0<=px<=31.0) and 17<=py<=42
            cap=(0.0<=px<=32.0) and 16.2<=py<=19.0     # cornice where the arch starts
            base=(0.0<=px<=32.0) and 42<py<=47
            m[y,x]=top or body or base or cap
    return m
FM=frame_mask()
OP=np.array([[((x+.5-CX)/RX)**2+((y+.5-CY)/RY)**2<=1.0 for x in range(W)] for y in range(H)])
def nbrs(x,y):
    for dx,dy in((1,0),(-1,0),(0,1),(0,-1)):
        xx,yy=x+dx,y+dy
        yield xx,yy,(0<=xx<W and 0<=yy<H)
RING=np.zeros((H,W),bool); BEVEL=np.zeros((H,W),bool)
for y in range(H):
    for x in range(W):
        if FM[y,x] and not OP[y,x]:
            for xx,yy,ok in nbrs(x,y):
                if ok and OP[yy,xx]: RING[y,x]=True
for y in range(H):
    for x in range(W):
        if FM[y,x] and not OP[y,x] and not RING[y,x]:
            for xx,yy,ok in nbrs(x,y):
                if ok and RING[yy,xx]: BEVEL[y,x]=True
def swirl(x,y,t,EN,arms=3,tw=2.4):
    nx=(x+.5-CX)/RX; ny=(y+.5-CY)/RY
    r=math.hypot(nx,ny); th=math.atan2(ny,nx)
    v=arms*th/(2*math.pi)+tw*r**0.8-t
    fr=v-math.floor(v); tri=1-abs(fr*2-1)
    I=tri*(0.55+0.45*(1-r))+0.35*(1-r)**2
    if r>0.82: I*=0.55+0.45*(1-(r-0.82)/0.18)
    v2=2*th/(2*math.pi)-1.6*r+t; fr2=v2-math.floor(v2)
    I+=0.18*(1-abs(fr2*2-1))*(1-r)
    I+=max(0.0,1-r/0.2)*(0.7+0.3*math.sin(2*math.pi*t))
    I=min(1.0,I)
    n=len(EN)
    # ordered dither between levels for smoother gradients
    bay=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]][y%4][x%4]/16.0
    pos=I*(n-1)
    lo=int(pos); frac=pos-lo
    lvl=lo+(1 if frac>bay*0.9+0.05 and frac>0.35 else 0)
    return EN[min(n-1,lvl)]
GLY=[["010","111","010","101","010"],["111","001","010","100","111"],["101","111","010","111","101"],["010","101","111","101","010"],["110","011","110","011","110"],["111","101","101","101","111"]]
RUNES=[]
for i,y0 in enumerate((22,29,36)):
    RUNES.append((3,y0,i%6)); RUNES.append((26,y0,(i+3)%6))
# ---------------------------------------------------------------- stone / jungle arch
def stone_tone(x,y):
    px,py=x+.5,y+.5
    if py<17:
        ang=math.atan2(py-17,px-16)
        k=int((ang+math.pi)/(math.pi/9)); a0=(ang+math.pi)/(math.pi/9)-k
        lum=2
        if a0<0.12: lum=0
        elif a0<0.4: lum=3
        elif a0>0.8: lum=1
        if px<16 and py<9: lum=min(4,lum+1)
        return lum
    if py<19: return 4 if py<17.8 else 3          # cornice
    course=int((py-19)//5); off=(course%2)*3; jx=((px+off)%8)
    lum=2
    if (py-19)%5<0.9: lum=0
    elif jx<0.9: lum=0
    elif (py-19)%5<1.9: lum=3
    elif jx<2.0: lum=3
    elif (py-19)%5>4: lum=1
    return lum
def arch(f,ST,EN,GOLD,glow,jungle=False,n=8):
    t=f/n; img=np.zeros((H,W,4),np.uint8)
    g=0.55+0.45*math.sin(2*math.pi*t)
    for y in range(40,48):
        for x in range(W):
            d=((x+.5-16)/15.5)**2+((y+.5-45)/3.2)**2
            if d<=1:
                a=int(80*g*(1-d)**0.8)
                if a>4: img[y,x]=(*glow,a)
    rnd=random.Random(7)
    crack=set()
    for sx,sy,L in((6,30,6),(25,22,5),(9,38,4)):
        x,y=sx,sy
        for i in range(L):
            crack.add((x,y)); x+=rnd.choice((0,1,1)); y+=1
    for y in range(H):
        for x in range(W):
            if not FM[y,x] or OP[y,x]: continue
            lum=stone_tone(x,y); col=ST[lum]
            edge=any((not ok) or (not FM[yy,xx]) for xx,yy,ok in nbrs(x,y))
            if edge: col=OUT
            elif RING[y,x]: col=lerp(ST[0],OUT,0.5)
            else:
                if BEVEL[y,x]: col=ST[min(4,lum+1)] if (x<16) else ST[max(0,lum-0)]
                if (x,y) in crack: col=ST[0]
                dist=math.hypot((x+.5-CX)/RX,(y+.5-CY)/RY)
                if dist<1.6:
                    k=(1.6-dist)/0.6*(0.5+0.5*math.sin(2*math.pi*(t+dist*0.4)))*0.6
                    col=lerp(col,glow,k)
            img[y,x]=(*col,255)
    for x in range(1,31):
        if FM[43,x] and tuple(img[43,x][:3])!=OUT: img[43,x]=(*ST[1],255)
    for x in range(2,30):                      # plinth step highlight
        if FM[44,x] and tuple(img[44,x][:3])!=OUT: img[44,x]=(*ST[3],255)
    # keystone + gem
    for y in range(2,11):
        for x in range(12,20):
            if FM[y,x] and not OP[y,x]:
                edge=(y==2 or x in(12,19))
                img[y,x]=(*(OUT if edge else ST[3 if x<16 else 2]),255)
    for y in range(3,10):
        img[y,15]=(*ST[4],255) if y>3 else img[y,15]
    gp=0.5+0.5*math.sin(2*math.pi*t)
    for (dx,dy) in((0,0),(-1,0),(1,0),(0,-1),(0,1),(0,2)):
        c=EN[-1] if (dx,dy)==(0,0) else (EN[-2] if gp>0.45 else EN[-3])
        img[7+dy,16+dx]=(*c,255)
    # runes on the pillars
    for i,(x0,y0,gi) in enumerate(RUNES):
        phase=(t*len(RUNES))%len(RUNES)
        lit=1.0-min(abs(((phase-i+len(RUNES)/2)%len(RUNES))-len(RUNES)/2)/1.8,1.0)
        lvl=0 if lit<0.2 else 1 if lit<0.5 else 2 if lit<0.85 else 3
        for gy,rowp in enumerate(GLY[gi]):
            for gx,ch in enumerate(rowp):
                if ch=='1' and FM[y0+gy,x0+gx] and not OP[y0+gy,x0+gx]:
                    img[y0+gy,x0+gx]=(*GOLD[lvl],255)
    # arch runes (3 small dots that chase)
    for i,(rx_,ry_) in enumerate(((9,10),(16,13)[0:0] or (12,6),(20,6))):
        pass
    for y in range(H):
        for x in range(W):
            if OP[y,x]:
                img[y,x]=(*swirl(x,y,t,EN),255)
                if RING[y,x] is False: pass
    for y in range(H):
        for x in range(W):
            if OP[y,x] and any(ok and not OP[yy,xx] for xx,yy,ok in nbrs(x,y)):
                img[y,x]=(*EN[1],255)
    return img
# ---------------------------------------------------------------- jungle extras
def jungle_overlay(img,f,n=8):
    t=f/n
    LEAF=[(24,70,38),(40,112,52),(70,158,64),(120,200,84)]
    FL=[(150,40,84),(226,84,122),(250,150,170)]
    def put(x,y,c):
        if 0<=x<W and 0<=y<H: img[y,x]=(*c,255)
    # moss patches on top of stones
    rnd=random.Random(3)
    for _ in range(24):
        x=rnd.randint(1,30); y=rnd.randint(3,44)
        if FM[y,x] and not OP[y,x] and tuple(img[y,x][:3])!=OUT and (y<14 or y>38 or x<4):
            put(x,y,LEAF[rnd.choice((0,1,1,2))])
    # hanging vines (sway), both sides of arch
    for vx,length,ph in((3,22,0.0),(6,15,0.35),(26,18,0.6),(29,26,0.15),(21,10,0.8),(11,9,0.5)):
        for i in range(length):
            y=3+i if vx not in (3,29) else 6+i
            sway=math.sin(2*math.pi*(t+ph)+i*0.35)*(0.4+i*0.05)
            x=int(round(vx+sway))
            if 0<=y<H and not OP[min(y,H-1),min(max(x,0),W-1)]:
                c=LEAF[1] if i%3 else LEAF[2]
                put(x,y,c)
                if i%4==2: put(x+1,y,LEAF[3]); put(x-1,y+1,LEAF[2])
        # tip leaf
    # flowers
    for fx,fy,ph in((4,26,0),(27,32,1),(11,3,2)):
        sw=math.sin(2*math.pi*(t+ph*0.3))
        x=int(round(fx+sw*0.6))
        for dx,dy in((0,0),(-1,0),(1,0),(0,-1),(0,1)): put(x+dx,fy+dy,FL[1])
        put(x,fy,FL[2])
    # leaves at the base
    for bx,dirn,ph in((1,1,0),(30,-1,3),(8,1,5),(23,-1,2)):
        sw=int(round(math.sin(2*math.pi*(t+ph*0.12))*1.2))
        for i,(dx,dy,c) in enumerate(((0,0,1),(1,-1,2),(2,-2,1),(3,-2,3),(1,0,0),(2,-1,2),(0,-1,0))):
            put(bx+dirn*dx+(sw if dy<-1 else 0),44+dy,LEAF[c])
    # fireflies
    for i,(fx,fy,ph) in enumerate(((4,12,0),(27,16,3),(2,36,5),(29,40,1),(14,2,6))):
        yy=int(fy-((t*8+ph)%8)*0.8); 
        if 0<=yy<H and not FM[yy,fx]:
            put(fx,yy,(255,236,130) if (int(t*8)+ph)%3 else (190,255,160))
    return img
# ---------------------------------------------------------------- floating portal
def floating(f,n=8):
    t=f/n; img=np.zeros((H,W,4),np.uint8)
    EN=[(18,10,58),(56,26,128),(124,52,190),(222,108,214),(120,226,250),(250,252,255)]
    bob=int(round(2.0*math.sin(2*math.pi*t)))
    cx,cy,rx,ry=16.0,22.5+bob,8.2,13.2
    # ground shadow + glow
    for y in range(40,48):
        for x in range(W):
            d=((x+.5-16)/(10-bob*0.6))**2+((y+.5-44.5)/2.4)**2
            if d<=1: img[y,x]=(10,6,30,int(90*(1-d)))
    for y in range(38,48):
        for x in range(W):
            d=((x+.5-16)/13.0)**2+((y+.5-44.5)/3.6)**2
            if d<=1 and img[y,x,3]<40:
                a=int(46*(0.6+0.4*math.sin(2*math.pi*t))*(1-d)); img[y,x]=(150,90,230,max(a,img[y,x,3]))
    def inside(x,y,k=1.0): return ((x+.5-cx)/(rx*k))**2+((y+.5-cy)/(ry*k))**2<=1.0
    shards=[]
    for i in range(7):
        a=2*math.pi*(t+i/7.0)
        sx=cx+math.cos(a)*(rx+4.5); sy=cy+math.sin(a)*(ry+2.5)*0.92
        shards.append((math.sin(a),sx,sy,i))
    def draw_shard(sx,sy,i,front):
        pal=[(34,24,84),(88,52,168),(160,96,230),(236,200,255)] if i%2==0 else [(20,60,96),(40,130,190),(100,210,240),(220,250,255)]
        shape=[(0,-3),(0,-2),(1,-2),(0,-1),(1,-1),(0,0),(1,0),(0,1),(1,1),(0,2)]
        for dx,dy in shape:
            x=int(round(sx))+dx; y=int(round(sy))+dy
            if 0<=x<W and 0<=y<H:
                c=pal[3] if (dx,dy)==(0,-2) else pal[2] if dx==0 else pal[1]
                if dy==2 or (dx==1 and dy==1): c=pal[0]
                img[y,x]=(*c,255 if front else 210)
    for s in sorted(shards):
        if s[0]<0: draw_shard(s[1],s[2],s[3],False)
    # outer halo
    for y in range(H):
        for x in range(W):
            if not inside(x,y,1.0) and inside(x,y,1.38):
                d=math.hypot((x+.5-cx)/rx,(y+.5-cy)/ry)
                a=(1.38-d)/0.38
                bay=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]][y%4][x%4]/16
                if a*0.8>bay: 
                    c=EN[2] if a<0.55 else EN[3]
                    if img[y,x,3]<200: img[y,x]=(*c,150)
    # the swirl disc
    for y in range(H):
        for x in range(W):
            if inside(x,y):
                nx=(x+.5-cx)/rx; ny=(y+.5-cy)/ry; r=math.hypot(nx,ny); th=math.atan2(ny,nx)
                v=3*th/(2*math.pi)+2.2*r**0.8-t; fr=v-math.floor(v); tri=1-abs(fr*2-1)
                I=tri*(0.5+0.5*(1-r))+0.4*(1-r)**2+max(0,1-r/0.22)*(0.7+0.3*math.sin(2*math.pi*t))
                v2=2*th/(2*math.pi)-1.5*r+t; fr2=v2-math.floor(v2); I+=0.2*(1-abs(fr2*2-1))*(1-r)
                I=min(1,I); pos=I*(len(EN)-1); lo=int(pos); fr_=pos-lo
                bay=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]][y%4][x%4]/16
                lvl=lo+(1 if fr_>0.15+bay*0.7 else 0)
                img[y,x]=(*EN[min(len(EN)-1,lvl)],255)
    # bright ring (thick, rotating highlight)
    for y in range(H):
        for x in range(W):
            if inside(x,y) and not inside(x,y,0.80):
                th=math.atan2((y+.5-cy)/ry,(x+.5-cx)/rx)
                h=0.5+0.5*math.cos(th-2*math.pi*t)
                r=math.hypot((x+.5-cx)/rx,(y+.5-cy)/ry)
                if r>0.9: c=EN[5] if h>0.8 else EN[4] if h>0.45 else EN[3]
                else: c=EN[3] if h>0.6 else EN[2]
                img[y,x]=(*c,255)
    # outline pixel of darkness just outside the ring (gives it weight)
    for y in range(H):
        for x in range(W):
            if not inside(x,y) and inside(x,y,1.12) and img[y,x,3]<255:
                d=((x+.5-cx)/(rx*1.12))**2+((y+.5-cy)/(ry*1.12))**2
                img[y,x]=(30,14,80,255) if d>0.0 else img[y,x]
    for s in sorted(shards):
        if s[0]>=0: draw_shard(s[1],s[2],s[3],True)
    # sparkles
    for (sx,sy,ph) in((5,8,0),(27,14,3),(3,26,5),(29,33,2),(10,38,6),(22,4,1)):
        k=(int(t*8)+ph)%8
        if k in(0,1):
            for dx,dy in((0,0),(1,0),(-1,0),(0,1),(0,-1)) if k==0 else ((0,0),):
                x,y=sx+dx,sy+dy+bob
                if 0<=x<W and 0<=y<H and img[y,x,3]<255: img[y,x]=(*EN[5],255)
    return img
# ---------------------------------------------------------------- build
STONE=[(40,42,62),(60,64,90),(84,90,118),(112,120,148),(150,158,184)]
EN1=[(18,12,66),(46,30,130),(52,96,214),(88,196,236),(210,250,255)]
GOLD=[(120,84,44),(206,160,76),(248,214,128),(255,244,200)]
JST=[(30,44,38),(52,72,56),(80,102,72),(116,140,92),(158,178,118)]
JEN=[(8,34,40),(14,96,88),(36,180,128),(150,232,120),(252,252,190)]
JGOLD=[(60,110,86),(90,200,150),(160,240,170),(230,255,210)]
stone=[arch(f,STONE,EN1,GOLD,(80,200,235)) for f in range(8)]
jungle=[jungle_overlay(arch(f,JST,JEN,JGOLD,(90,230,150),True),f) for f in range(8)]
float_=[floating(f) for f in range(8)]
for name,fr in(('stone',stone),('floating',float_),('jungle',jungle)):
    sh=Image.new('RGBA',(W*8,H),(0,0,0,0))
    for i,a in enumerate(fr): sh.paste(Image.fromarray(a),(i*W,0))
    sh.save(f'{name}_sheet.png')
S=8
rows=[stone,float_,jungle]
cs=Image.new('RGBA',(W*S*4+30,(H*S+10)*3),(52,64,48,255))
for r,fr in enumerate(rows):
    for k,i in enumerate((0,2,4,6)):
        cs.alpha_composite(Image.fromarray(fr[i]).resize((W*S,H*S),Image.NEAREST),(k*(W*S+10),r*(H*S+10)))
cs.save('contact3.png')
