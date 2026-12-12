import numpy as np, math
from PIL import Image
W,H=32,48
CX,CY,RX,RY=16.0,24.5,8.6,14.4        # opening
OUT=(18,16,30)
ST=[(40,42,62),(60,64,90),(84,90,118),(112,120,148),(150,158,184)]   # stone dark->light
EN=[(20,14,70),(52,36,142),(56,98,220),(90,200,236),(206,248,255)]
GOLD=[(120,84,44),(206,160,76),(248,214,128),(255,244,200)]
def frame_mask():
    m=np.zeros((H,W),bool)
    for y in range(H):
        for x in range(W):
            px,py=x+.5,y+.5
            top=((px-16)/15.0)**2+((py-17)/15.0)**2<=1 and py<=17
            body=(1.0<=px<=31.0) and 17<=py<=42
            base=(0.0<=px<=32.0) and 42<py<=47
            m[y,x]=top or body or base
    return m
FM=frame_mask()
def in_open(x,y):
    return ((x+.5-CX)/RX)**2+((y+.5-CY)/RY)**2<=1.0
OP=np.array([[in_open(x,y) for x in range(W)] for y in range(H)])
RING=np.zeros((H,W),bool)   # 1px dark ring just outside opening
for y in range(H):
    for x in range(W):
        if not OP[y,x] and FM[y,x]:
            for dx,dy in((1,0),(-1,0),(0,1),(0,-1)):
                xx,yy=x+dx,y+dy
                if 0<=xx<W and 0<=yy<H and OP[yy,xx]: RING[y,x]=True
GLY=[["010","111","010","101","010"],["111","001","010","100","111"],["101","111","010","111","101"],["010","101","111","101","010"],["110","011","110","011","110"],["111","101","101","101","111"]]
RUNES=[]  # (x0,y0,glyph)
for i,y0 in enumerate((12,19,26,33)):
    RUNES.append((3,y0,i%6)); RUNES.append((26,y0,(i+3)%6))
def stone(x,y,t):
    # base brick/voussoir pattern -> returns tone index 0..4
    px,py=x+.5,y+.5
    if py<17:  # arch: radial joints
        ang=math.atan2(py-17,px-16)          # -pi..0 over the top
        k=int((ang+math.pi)/(math.pi/9))
        a0=(ang+math.pi)/(math.pi/9)-k
        rr=math.hypot(px-16,py-17)
        ring=int((rr-8.0)/3.5)
        joint= (a0<0.12) or (abs(((rr-8.0)/3.5)-ring)<0.1 and False)
        lum=2
        if a0<0.12: lum=0
        elif a0<0.4: lum=3
        elif a0>0.8: lum=1
        # lit from upper left
        if px<16 and py<9: lum=min(4,lum+1)
        return lum
    course=int((py-17)//5)
    off=(course%2)*3
    jx=((px+off)%8)
    lum=2
    if (py-17)%5<0.9: lum=0
    elif jx<0.9: lum=0
    elif (py-17)%5<1.9: lum=3
    elif jx<2.0: lum=3
    elif (py-17)%5>4: lum=1
    if px<8: lum=min(4,lum+0) 
    return lum
def render(f,n=8):
    t=f/n
    img=np.zeros((H,W,4),np.uint8)
    # ground glow
    g=0.55+0.45*math.sin(2*math.pi*t)
    for y in range(40,48):
        for x in range(W):
            d=((x+.5-16)/15.5)**2+((y+.5-45)/3.2)**2
            if d<=1:
                a=int(70*g*(1-d)**0.8)
                if a>4: img[y,x]=(80,200,235,a)
    # stone frame
    for y in range(H):
        for x in range(W):
            if not FM[y,x] or OP[y,x]: continue
            lum=stone(x,y,t)
            col=list(ST[lum])
            # edge outline
            edge=False
            for dx,dy in((1,0),(-1,0),(0,1),(0,-1)):
                xx,yy=x+dx,y+dy
                if not(0<=xx<W and 0<=yy<H) or not (FM[yy,xx]): edge=True
            if edge: col=list(OUT)
            elif RING[y,x]: col=list((30,28,52))
            else:
                # portal light on the inner stones
                dist=math.hypot((x+.5-CX)/RX,(y+.5-CY)/RY)
                if dist<1.55:
                    k=(1.55-dist)/0.55*(0.5+0.5*math.sin(2*math.pi*(t+dist*0.4)))*0.55
                    col=[int(c+(tc-c)*k) for c,tc in zip(col,(90,210,240))]
            img[y,x]=(*col,255)
    # base steps: darker band with plinth lines
    for x in range(1,31):
        if FM[43,x] and not tuple(img[43,x][:3])==OUT: img[43,x]=(*ST[1],255)
    # keystone
    for y in range(2,10):
        for x in range(13,19):
            if FM[y,x] and not OP[y,x]:
                edge=(y==2 or x in(13,18))
                img[y,x]=(*(OUT if edge else ST[3 if x<16 else 2]),255)
    # gem
    gp=0.5+0.5*math.sin(2*math.pi*t)
    for (dx,dy) in((0,0),(-1,0),(1,0),(0,-1),(0,1)):
        c=EN[4] if (dx,dy)==(0,0) else (EN[3] if gp>0.45 else EN[2])
        img[6+dy,16+dx]=(*c,255)
    # runes
    for i,(x0,y0,gi) in enumerate(RUNES):
        phase=(t*len(RUNES)*1.0 - i*0.0)%len(RUNES)
        lit=1.0-min(abs(((phase-i+len(RUNES)/2)%len(RUNES))-len(RUNES)/2)/2.2,1.0)  # wave around
        lvl=0 if lit<0.2 else 1 if lit<0.5 else 2 if lit<0.85 else 3
        for gy,rowp in enumerate(GLY[gi]):
            for gx,ch in enumerate(rowp):
                if ch=='1' and FM[y0+gy,x0+gx] and not OP[y0+gy,x0+gx]:
                    img[y0+gy,x0+gx]=(*GOLD[lvl],255)
    # energy swirl
    for y in range(H):
        for x in range(W):
            if not OP[y,x]: continue
            nx=(x+.5-CX)/RX; ny=(y+.5-CY)/RY
            r=math.hypot(nx,ny); th=math.atan2(ny,nx)
            v=3*th/(2*math.pi)+2.4*r**0.8-t
            fr=v-math.floor(v)
            tri=1-abs(fr*2-1)
            I=tri*(0.55+0.45*(1-r))+ (0.35*(1-r)**2)
            if r>0.82: I*=0.55+0.45*(1-(r-0.82)/0.18)
            # counter-rotating faint ring for depth
            v2=2*th/(2*math.pi)-1.6*r+t
            fr2=v2-math.floor(v2)
            I+=0.18*(1-abs(fr2*2-1))*(1-r)
            core=max(0.0,1-r/0.2)*(0.7+0.3*math.sin(2*math.pi*t))
            I=min(1.0,I+core)
            lvl=0 if I<0.22 else 1 if I<0.45 else 2 if I<0.68 else 3 if I<0.9 else 4
            img[y,x]=(*EN[lvl],255)
    # rim light (inner edge)
    for y in range(H):
        for x in range(W):
            if OP[y,x]:
                for dx,dy in((1,0),(-1,0),(0,1),(0,-1)):
                    xx,yy=x+dx,y+dy
                    if 0<=xx<W and 0<=yy<H and not OP[yy,xx]:
                        img[y,x]=(*EN[1],255)
    # crystals on the plinth + a little moss
    CR=[(0,(0,0,1,0,0)),]
    def crystal(cx,h,flip):
        pal=[EN[1],EN[2],EN[3],EN[4]]
        for i in range(h):
            y=43-i
            w=1 if i>=h-2 else 2
            for dx in range(w):
                x=cx+dx
                tone=EN[4] if (i==h-1) else (EN[3] if dx==0 else EN[2])
                if i==0: tone=EN[1]
                img[y,x]=(*tone,255)
        # outline
        for i in range(h):
            y=43-i
            w=1 if i>=h-2 else 2
            img[y,cx-1]=(*OUT,255); img[y,cx+w]=(*OUT,255)
        img[43-h,cx]=(*OUT,255)
    glow=0.5+0.5*math.sin(2*math.pi*(t+0.25))
    crystal(3,5,False); crystal(27,6,True); crystal(6,3,False)
    for (mx,my) in [(2,41),(3,41),(2,40),(29,42),(28,42),(10,43),(21,43),(22,43)]:
        if FM[my,mx]: img[my,mx]=((70,110,70,255) if (mx+my)%2 else (96,138,78,255))
    # sparkles inside + motes outside
    rngs=[(10,14,0),(21,19,3),(12,31,5),(20,34,2),(16,10,6),(23,27,1)]
    for (sx,sy,ph) in rngs:
        if OP[sy,sx] and int((t*8+ph))%8 in(0,1): img[sy,sx]=(*EN[4],255)
    motes=[(4,40,0),(27,38,3),(2,30,5),(29,22,2),(5,10,6),(26,8,1)]
    for (mx,my,ph) in motes:
        yy=int(my-((t*8+ph)%8)*1.2)
        if 0<=yy<H and (yy>=0) and not FM[yy,mx]:
            c=EN[3] if (ph%2==0) else GOLD[2]
            img[yy,mx]=(*c,255)
    return img
frames=[render(f) for f in range(8)]
sheet=Image.new('RGBA',(W*8,H),(0,0,0,0))
for i,fr in enumerate(frames): sheet.paste(Image.fromarray(fr),(i*W,0))
sheet.save('portal_sheet.png')
# contact
S=8
cs=Image.new('RGBA',(W*S*4+30,H*S*2+10),(34,30,46,255))
for i,fr in enumerate(frames):
    im=Image.fromarray(fr).resize((W*S,H*S),Image.NEAREST)
    cs.alpha_composite(im,((i%4)*(W*S+10),(i//4)*(H*S+10)))
cs.save('contact.png')
