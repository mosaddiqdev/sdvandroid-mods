import numpy as np, math, random
from PIL import Image
W,H=32,48
CX,CY,RX,RY=16.0,24.5,8.6,14.4
BAY=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]
def lerp(a,b,k): return tuple(int(a[i]+(b[i]-a[i])*k) for i in range(3))
def inop(x,y): return ((x+.5-CX)/RX)**2+((y+.5-CY)/RY)**2<=1.0
OP=np.array([[inop(x,y) for x in range(W)] for y in range(H)])
def nb(x,y):
    for dx,dy in((1,0),(-1,0),(0,1),(0,-1)):
        xx,yy=x+dx,y+dy
        yield xx,yy,(0<=xx<W and 0<=yy<H)
def veil(x,y,t,PAL,sheen=True):
    nx=(x+.5-CX)/RX; ny=(y+.5-CY)/RY
    r=math.hypot(nx,ny)
    th=math.atan2(ny,nx)
    g=0.26+0.42*(ny*0.5+0.5)
    band=math.sin(2*math.pi*(1.1*ny-t))
    v=2*th/(2*math.pi)+1.7*r**0.85-t; fr=v-math.floor(v); tri=1-abs(fr*2-1)
    I=g+0.07*band+0.20*tri*(1-0.55*r)
    I+=0.42*max(0.0,1-r/0.34)*(0.75+0.25*math.sin(2*math.pi*t))       # glowing heart
    if sheen:
        s=nx*0.8+ny*0.6-(-1.9+3.8*t)
        I+=0.30*math.exp(-(s*s)/0.025)
    I-=0.42*max(0.0,r-0.72)/0.28                                      # soft dark edge
    I=min(1.0,max(0.0,I))
    pos=I*(len(PAL)-1); lo=int(pos); fr=pos-lo
    b=BAY[y%4][x%4]/16.0
    return PAL[min(len(PAL)-1,lo+(1 if fr>0.2+b*0.65 else 0))]
def bubbles(img,t,PAL,seeds):
    for (bx,by,ph) in seeds:
        yy=int(by-((t*8+ph)%8)*3.0)
        yy=by-int(((t*8+ph)%8)*3.0)
        x=bx; y=yy
        while y<2: y+=24
        if 0<=y<H and OP[y,x]: img[y,x]=(*PAL[4],255)
# ---------------------------------------------------------------- STONE GATE
SK=[(34,28,58),(58,52,92),(94,90,124),(138,132,150),(192,180,176)]   # purple shadow -> warm light
OUTS=(18,14,34)
def smask():
    m=np.zeros((H,W),bool)
    for y in range(H):
        for x in range(W):
            px,py=x+.5,y+.5
            top=((px-16)/15.0)**2+((py-17)/15.0)**2<=1 and py<=17
            body=(1.0<=px<=31.0) and 17<=py<=42
            cap=(0.0<=px<=32.0) and 16.4<=py<=19.0
            base=(0.0<=px<=32.0) and 42<py<=47
            m[y,x]=top or body or base or cap
    return m
SM=smask()
def stone_gate(f,VP,GLOW,RUNE,n=8):
    t=f/n; img=np.zeros((H,W,4),np.uint8)
    g=0.55+0.45*math.sin(2*math.pi*t)
    for y in range(39,48):
        for x in range(W):
            d=((x+.5-16)/15.8)**2+((y+.5-45)/3.6)**2
            if d<=1:
                a=int(78*g*(1-d)**0.8)
                if a>4: img[y,x]=(*GLOW,a)
    for y in range(H):
        for x in range(W):
            if not SM[y,x] or OP[y,x]: continue
            px,py=x+.5,y+.5
            lum=2
            if py<17:
                ang=math.atan2(py-17,px-16)
                k=int((ang+math.pi)/(math.pi/9)); a0=(ang+math.pi)/(math.pi/9)-k
                lum=3 if k%2==0 else 2
                if a0<0.14: lum=0
                elif a0<0.38: lum=min(4,lum+1)
                elif a0>0.82: lum=max(0,lum-1)
                rr=math.hypot(px-16,py-17)
                if rr<9.8: lum=max(0,lum-1)         # inner shade near the opening
                if rr>13.2: lum=min(4,lum+1)         # lit outer rim
            elif py<19.2:
                lum=4 if py<17.9 else 2              # cornice
            else:
                c=(x-1) if x<16 else (30-x)         # distance from outer edge of the pillar
                lum=[3,4,3,3,2,1,1][min(c,6)] if x<16 else [3,4,3,3,2,1,1][min(c,6)]
                if x>=16: lum=max(0,lum-1)
                course=int((py-19)//7); jy=(py-19)%7
                if jy<0.9: lum=max(0,lum-2)
                elif jy<1.9: lum=min(4,lum+1)
            col=SK[lum]
            edge=any((not ok) or (not SM[yy,xx]) for xx,yy,ok in nb(x,y))
            if edge: col=OUTS
            else:
                dist=math.hypot((x+.5-CX)/RX,(y+.5-CY)/RY)
                if dist<1.55:
                    k=(1.55-dist)/0.55*(0.55+0.45*math.sin(2*math.pi*(t+dist*0.35)))*0.62
                    col=lerp(col,GLOW,k)
            img[y,x]=(*col,255)
    # opening ring (dark) + veil
    for y in range(H):
        for x in range(W):
            if OP[y,x]:
                img[y,x]=(*veil(x,y,t,VP),255)
    for y in range(H):
        for x in range(W):
            if OP[y,x] and any(ok and not OP[yy,xx] for xx,yy,ok in nb(x,y)):
                k=0.5+0.5*math.sin(2*math.pi*(t+(y/H)))
                img[y,x]=(*lerp(VP[2],VP[4],k),255)
            elif (not OP[y,x]) and SM[y,x] and any(ok and OP[yy,xx] for xx,yy,ok in nb(x,y)):
                img[y,x]=(*OUTS,255)
    # plinth
    for x in range(1,31):
        if tuple(img[43,x][:3])!=OUTS and SM[43,x]: img[43,x]=(*SK[1],255)
    for x in range(2,30):
        if SM[44,x] and tuple(img[44,x][:3])!=OUTS: img[44,x]=(*SK[3],255)
    # keystone with gem
    for y in range(2,11):
        for x in range(12,20):
            if SM[y,x] and not OP[y,x]:
                edge=(y==2 or x in(12,19))
                img[y,x]=(*(OUTS if edge else SK[4 if x<16 else 3]),255)
    gp=0.5+0.5*math.sin(2*math.pi*t)
    for (dx,dy,lv) in((0,-2,3),(-1,-1,3),(0,-1,5),(1,-1,3),(-1,0,4),(0,0,5),(1,0,4),(0,1,4)):
        c=VP[min(lv,len(VP)-1)] if gp>0.3 else VP[min(lv-1,len(VP)-1)]
        img[7+dy,16+dx]=(*c,255)
    # runes
    GL=[["010","111","010","101","010"],["111","001","010","100","111"],["101","111","010","111","101"],["010","101","111","101","010"]]
    pos=[(3,22),(3,29),(3,36),(26,22),(26,29),(26,36)]
    for i,(x0,y0) in enumerate(pos):
        phase=(t*6)%6
        lit=1-min(abs(((phase-i+3)%6)-3)/1.7,1)
        lvl=0 if lit<0.2 else 1 if lit<0.5 else 2 if lit<0.85 else 3
        for gy,rowp in enumerate(GL[i%4]):
            for gx,ch in enumerate(rowp):
                if ch=='1' and SM[y0+gy,x0+gx] and not OP[y0+gy,x0+gx]:
                    img[y0+gy,x0+gx]=(*RUNE[lvl],255)
        if lit>0.5:  # halo
            for gy in range(-1,6):
                for gx in range(-1,4):
                    X,Y=x0+gx,y0+gy
                    if 0<=X<W and 0<=Y<H and SM[Y,X] and not OP[Y,X] and tuple(img[Y,X][:3]) in [tuple(c) for c in SK]:
                        img[Y,X]=(*lerp(img[Y,X][:3],RUNE[1],0.28*lit),255)
    # corner lamp crystals
    for (cx,flip) in ((3,1),(28,-1)):
        h=7
        for i in range(h):
            y=43-i
            w=3 if 1<=i<=h-3 else 2 if i in(0,h-2) else 1
            for dx in range(-(w//2)-(w%2==0)*0,w-(w//2)):
                X=cx+dx
                lv=4 if (dx<=0 and i>1) else 3
                if i==h-1: lv=5
                if i==0: lv=1
                c=VP[min(lv,len(VP)-1)]
                if 0<=X<W: img[y,X]=(*c,255)
        for i in range(h):
            y=43-i; w=3 if 1<=i<=h-3 else 2 if i in(0,h-2) else 1
            img[y,cx-(w//2)-1]=(*OUTS,255); img[y,cx+w-(w//2)]=(*OUTS,255)
        img[43-h,cx]=(*OUTS,255)
        pulse=0.5+0.5*math.sin(2*math.pi*(t+0.3))
        for dy in range(-9,3):
            for dx in range(-5,6):
                X,Y=cx+dx,41+dy
                if 0<=X<W and 0<=Y<H and img[Y,X,3]==255 and tuple(img[Y,X][:3]) in [tuple(c) for c in SK]:
                    d=math.hypot(dx,dy*0.8)
                    if d<5: img[Y,X]=(*lerp(img[Y,X][:3],VP[3],0.3*(1-d/5)*pulse),255)
    bubbles(img,t,VP,[(13,34,0),(19,38,3),(16,30,5),(11,26,6),(21,22,2)])
    # motes outside
    for (mx,my,ph,c) in((4,40,0,VP[4]),(27,36,3,RUNE[2]),(2,30,5,VP[3]),(29,24,2,RUNE[2]),(5,12,6,VP[4]),(26,9,1,VP[3])):
        yy=int(my-((t*8+ph)%8)*1.3)
        if 0<=yy<H and not SM[yy,mx]: img[yy,mx]=(*c,255)
    return img
# ---------------------------------------------------------------- ROOT GATE (jungle)
BK=[(34,22,34),(62,40,48),(98,64,56),(142,98,66),(188,140,84)]
OUTJ=(20,12,24)
def jmask():
    m=np.zeros((H,W),bool)
    for y in range(H):
        for x in range(W):
            px,py=x+.5,y+.5
            th=math.atan2(py-17,px-16)
            ro=15+1.3*math.sin(5*th+0.7)+0.8*math.sin(9*th+2.0)
            top=math.hypot((px-16)/1.0,(py-17)/1.0)<=ro and py<=17
            wob=0.9*math.sin(py*0.55)+0.5*math.sin(py*1.3+1)
            body=(1.0+wob<=px<=31.0+wob*0.6) and 17<=py<=39
            flare=min(1.0,max(0.0,(py-37)/6.0))
            base=(1.0-flare*2.2+0.7*math.sin(px*1.1)*flare<=px<=31.0+flare*2.2-0.7*math.sin(px*0.9)*flare) and 37<py<=45
            roots=(py<=47 and ((px<4 and py>44-px*0.5) or (px>28 and py>44-(32-px)*0.5)))
            m[y,x]=top or body or base or roots
    return m
JM=jmask()
def root_gate(f,VP,SAP,n=8):
    t=f/n; img=np.zeros((H,W,4),np.uint8)
    g=0.55+0.45*math.sin(2*math.pi*t)
    for y in range(40,48):
        for x in range(W):
            d=((x+.5-16)/15.8)**2+((y+.5-45)/3.4)**2
            if d<=1:
                a=int(70*g*(1-d)**0.8)
                if a>4: img[y,x]=(*VP[3],a)
    for y in range(H):
        for x in range(W):
            if not JM[y,x] or OP[y,x]: continue
            px,py=x+.5,y+.5
            # bark grain: vertical streaks that bend with the arch
            th=math.atan2(py-17,px-16)
            if py<17:
                rr=math.hypot(px-16,py-17)
                s=rr*0.9+0.6*math.sin(th*7)
            else:
                s=px*0.8+0.7*math.sin(py*0.35+px*0.2)
            band=math.sin(s*2.1)+0.5*math.sin(s*4.7+1)
            lum=2 if band>-0.35 else 1
            if band>0.9: lum=3
            if band<-1.1: lum=0
            if (px<16 and py<12) or (px<9 and py>=12): lum=min(4,lum+1)
            if px>23 and py>17: lum=max(0,lum-1)
            col=BK[lum]
            edge=any((not ok) or (not JM[yy,xx]) for xx,yy,ok in nb(x,y))
            if edge: col=OUTJ
            else:
                dist=math.hypot((x+.5-CX)/RX,(y+.5-CY)/RY)
                if dist<1.5:
                    k=(1.5-dist)/0.5*(0.55+0.45*math.sin(2*math.pi*(t+dist*0.35)))*0.55
                    col=lerp(col,VP[3],k)
            img[y,x]=(*col,255)
    # glowing sap veins that pulse upward
    rnd=random.Random(11)
    for vx0 in(3,5,26,28):
        x=vx0
        for y in range(42,19,-1):
            x+=rnd.choice((0,0,0,1,-1)) if 0<=x<W else 0
            x=min(max(x,2),29)
            if JM[y,x] and not OP[y,x] and tuple(img[y,x][:3])!=OUTJ:
                ph=((y/23.0)+ -t)%1.0
                if ph<0.35:
                    img[y,x]=(*SAP[2 if ph<0.15 else 1],255)
    # arch veins
    for k in range(9):
        a=math.pi*(0.08+0.84*k/8)
        px=16-math.cos(a)*12.2; py=17-math.sin(a)*12.2
        X,Y=int(px),int(py)
        ph=((k/9.0)-t)%1.0
        if JM[Y,X] and not OP[Y,X] and ph<0.3 and tuple(img[Y,X][:3])!=OUTJ: img[Y,X]=(*SAP[2 if ph<0.12 else 1],255)
    for y in range(H):
        for x in range(W):
            if OP[y,x]: img[y,x]=(*veil(x,y,t,VP),255)
    for y in range(H):
        for x in range(W):
            if OP[y,x] and any(ok and not OP[yy,xx] for xx,yy,ok in nb(x,y)):
                k=0.5+0.5*math.sin(2*math.pi*(t+(y/H)))
                img[y,x]=(*lerp(VP[2],VP[4],k),255)
            elif (not OP[y,x]) and JM[y,x] and any(ok and OP[yy,xx] for xx,yy,ok in nb(x,y)):
                img[y,x]=(*OUTJ,255)
    LEAF=[(22,62,40),(38,112,56),(78,162,70),(140,208,92)]
    FL=[(150,40,84),(230,90,128),(255,170,190),(255,230,120)]
    def put(x,y,c):
        if 0<=x<W and 0<=y<H: img[y,x]=(*c,255)
    rnd=random.Random(5)
    for _ in range(26):          # moss on top of the bark
        x=rnd.randint(1,30); y=rnd.randint(3,44)
        if JM[y,x] and not OP[y,x] and tuple(img[y,x][:3])!=OUTJ and (y<12 or y>38 or x<5):
            put(x,y,LEAF[rnd.choice((0,1,1,2))])
    for vx,length,ph,y0 in((4,20,0.0,8),(7,12,0.4,13),(25,16,0.7,10),(28,22,0.2,8),(21,9,0.9,4),(12,8,0.55,4)):
        for i in range(length):
            y=y0+i; sway=math.sin(2*math.pi*(t+ph)+i*0.3)*(0.3+i*0.05); x=int(round(vx+sway))
            if 0<=y<H and 0<=x<W and not OP[y,x]:
                put(x,y,LEAF[1] if i%3 else LEAF[2])
                if i%4==2: put(x+1,y,LEAF[3]); put(x-1,y+1,LEAF[2])
    for fx,fy,ph in((5,24,0),(26,30,1),(12,5,2),(23,6,3)):
        sw=math.sin(2*math.pi*(t+ph*0.3)); x=int(round(fx+sw*0.6))
        for dx,dy in((0,0),(-1,0),(1,0),(0,-1),(0,1)): put(x+dx,fy+dy,FL[1])
        put(x,fy,FL[3] if ph%2 else FL[2])
    for bx,dirn,ph in((1,1,0),(30,-1,3),(9,1,5),(22,-1,2)):
        sw=int(round(math.sin(2*math.pi*(t+ph*0.12))*1.2))
        for (dx,dy,c) in((0,0,1),(1,-1,2),(2,-2,1),(3,-2,3),(1,0,0),(2,-1,2),(0,-1,0)):
            put(bx+dirn*dx+(sw if dy<-1 else 0),44+dy,LEAF[c])
    # falling petals inside + fireflies
    for (bx,by,ph) in((12,10,0),(19,8,3),(15,12,5),(21,14,6),(11,18,2)):
        yy=by+int(((t*8+ph)%8)*3.0)
        xx=bx+int(round(math.sin(2*math.pi*(t+ph/8))*1.6))
        yy=(yy-6)%34+6
        if 0<=yy<H and 0<=xx<W and OP[yy,xx]: img[yy,xx]=(*FL[2],255)
    for i,(fx,fy,ph) in enumerate(((3,14,0),(28,18,3),(2,36,5),(30,40,1),(15,2,6))):
        yy=int(fy-((t*8+ph)%8)*0.8)
        if 0<=yy<H and not JM[yy,fx]: img[yy,fx]=(255,236,130,255) if (int(t*8)+ph)%3 else (190,255,160,255)
    return img
# ---------------------------------------------------------------- FLOATING RIFT
def rift(f,VP,GOLD,n=8):
    JG=GOLD
    t=f/n; img=np.zeros((H,W,4),np.uint8)
    bob=int(round(1.6*math.sin(2*math.pi*t)))
    cx,cy=16.0,21.0+bob
    def inside(x,y,k=1.0):
        # lens (vesica) shape: two arcs
        px=(x+.5-cx)/(7.6*k); py=(y+.5-cy)/(15.0*k)
        return abs(px)<= (1-abs(py)**1.7)*1.0 and abs(py)<=1
    for y in range(41,48):
        for x in range(W):
            d=((x+.5-16)/(10-bob*0.5))**2+((y+.5-44.4)/2.3)**2
            if d<=1: img[y,x]=(12,6,30,int(95*(1-d)))
    # rune ring (tilted, back half first)
    ringc=(16.0,cy+9.0); rrx,rry=14.5,4.2
    glyph=[]
    for i in range(10):
        a=2*math.pi*(t*0.5+i/10.0)    # half-turn per loop = 5 glyph steps (looks seamless since 10 are identical shapes)
        glyph.append((math.sin(a),ringc[0]+math.cos(a)*rrx,ringc[1]+math.sin(a)*rry,i))
    def draw_glyph(g,front):
        s,x,y,i=g
        X,Y=int(round(x)),int(round(y))
        lvl=3 if front and s>0.6 else 2 if s>0 else 1
        c=GOLD[lvl] if front else lerp(GOLD[0],GOLD[1],0.4)
        for dx,dy in(((0,0),(0,-1),(0,1)) if i%2==0 else ((0,0),(-1,0),(1,0))):
            if 0<=X+dx<W and 0<=Y+dy<H: img[Y+dy,X+dx]=(*c,255)
        if front and s>0.6 and 0<=X<W and 0<=Y<H: img[Y,X]=(*GOLD[3],255)
    for g in sorted(glyph):
        if g[0]<0: draw_glyph(g,False)
    # ring stroke (thin line) behind
    for k in range(60):
        a=2*math.pi*k/60
        s=math.sin(a)
        X=int(round(ringc[0]+math.cos(a)*rrx)); Y=int(round(ringc[1]+math.sin(a)*rry))
        if s<0 and 0<=X<W and 0<=Y<H and img[Y,X,3]==0: img[Y,X]=(*lerp(GOLD[0],(30,14,60),0.4),255)
    # halo + lens
    for y in range(H):
        for x in range(W):
            if not inside(x,y) and inside(x,y,1.30):
                d=(abs((x+.5-cx)/(7.6))+abs((y+.5-cy)/15.0)*0.5)
                a=1.0-((1.30-1.0)>0)*0
                bay=BAY[y%4][x%4]/16
                kk=(1.0-min(1.0,(math.hypot((x+.5-cx)/7.6,(y+.5-cy)/15.0)-0.8)/0.9))
                if kk*0.85>bay and img[y,x,3]<255: img[y,x]=(*VP[2],140)
    for y in range(H):
        for x in range(W):
            if inside(x,y):
                nx=(x+.5-cx)/7.6; ny=(y+.5-cy)/15.0
                r=math.hypot(nx,ny*0.55)
                g=0.22+0.30*(1-abs(nx))
                th_=math.atan2(ny*0.5,nx); r_=math.hypot(nx,ny*0.5)
                v=2*th_/(2*math.pi)+1.8*r_-t; fr=v-math.floor(v); tri=1-abs(fr*2-1)
                I=g+0.06*math.sin(2*math.pi*(1.1*ny-t))+0.22*tri*(1-0.5*r_)+0.30*max(0,1-math.hypot(nx*1.2,ny*0.45)/0.7)*(0.8+0.2*math.sin(2*math.pi*t))
                s=nx*0.7+ny*0.7-(-1.8+3.6*t); I+=0.2*math.exp(-s*s/0.03)
                I-=0.35*max(0,abs(nx)-0.55)/0.45
                I=min(1,max(0,I)); pos=I*(len(VP)-1); lo=int(pos); fr=pos-lo
                b=BAY[y%4][x%4]/16
                img[y,x]=(*VP[min(len(VP)-1,lo+(1 if fr>0.2+b*0.65 else 0))],255)
    for y in range(H):
        for x in range(W):
            if inside(x,y) and not inside(x,y,0.86):
                th=math.atan2((y+.5-cy)/15.0,(x+.5-cx)/7.6)
                h=0.5+0.5*math.cos(th-2*math.pi*t)
                img[y,x]=(*(VP[5] if h>0.8 else VP[4] if h>0.45 else VP[3]),255)
    for y in range(H):
        for x in range(W):
            if not inside(x,y) and inside(x,y,1.09) and img[y,x,3]<255: img[y,x]=(34,16,70,255)
    for k in range(64):
        a=2*math.pi*k/64
        if math.sin(a)>=0:
            X=int(round(ringc[0]+math.cos(a)*rrx)); Y=int(round(ringc[1]+math.sin(a)*rry))
            if 0<=X<W and 0<=Y<H: img[Y,X]=(*lerp(JG[1],JG[2],0.5),255)
    for g in sorted(glyph):
        if g[0]>=0: draw_glyph(g,True)
    # orbiting rock fragments
    for i in range(5):
        a=2*math.pi*(t+i/5.0)
        x=int(round(cx+math.cos(a)*(10.5+1.5*math.sin(i*2))))
        y=int(round(cy-6+math.sin(a)*3.0+i*3.5-6))
        front=math.sin(a)>=0
        if 0<=x<W-1 and 1<=y<H-1:
            pal=[(40,34,66),(84,78,120),(150,142,168)]
            for dx,dy,c in((0,0,1),(1,0,2),(0,1,0),(1,1,0),(-1,0,0)):
                if not front and img[y+dy,x+dx,3]==255: continue
                img[y+dy,x+dx]=(*pal[c],255)
    for (sx,sy,ph) in((4,8,0),(27,14,3),(3,28,5),(29,34,2),(8,40,6),(24,4,1)):
        k=(int(t*8)+ph)%8
        if k in(0,1):
            for dx,dy in(((0,0),(1,0),(-1,0),(0,1),(0,-1)) if k==0 else ((0,0),)):
                x,y=sx+dx,sy+dy+bob
                if 0<=x<W and 0<=y<H and img[y,x,3]<255: img[y,x]=(*VP[5],255)
    return img
# ---------------------------------------------------------------- build
VS=[(10,14,50),(22,40,104),(34,94,170),(60,176,210),(150,232,228),(248,255,240)]
VF=[(24,10,60),(70,24,120),(140,44,170),(230,92,200),(255,170,220),(255,246,250)]
VJ=[(6,26,30),(10,68,62),(24,128,90),(90,200,110),(210,236,120),(255,250,200)]
RUNE=[(110,78,60),(206,150,80),(250,206,120),(255,240,190)]
JGOLD=[(110,78,60),(206,150,80),(250,206,120),(255,240,190)]
SAP=[(0,0,0),(120,210,120),(230,250,150)]
sets={'Stone':[stone_gate(f,VS,(90,210,235),RUNE) for f in range(8)],
      'Floating':[rift(f,VF,JGOLD) for f in range(8)],
      'Jungle':[root_gate(f,VJ,SAP) for f in range(8)]}
for k,fr in sets.items():
    sh=Image.new('RGBA',(W*8,H),(0,0,0,0))
    for i,a in enumerate(fr): sh.paste(Image.fromarray(a),(i*W,0))
    sh.save(f'{k}_sheet.png')
S=8
cs=Image.new('RGBA',(W*S*4+30,(H*S+10)*3),(66,92,56,255))
for r,k in enumerate(sets):
    for j,i in enumerate((0,2,4,6)):
        cs.alpha_composite(Image.fromarray(sets[k][i]).resize((W*S,H*S),Image.NEAREST),(j*(W*S+10),r*(H*S+10)))
cs.save('contact.png')
