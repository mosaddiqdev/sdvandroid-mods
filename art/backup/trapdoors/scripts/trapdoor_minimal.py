import math, numpy as np
from PIL import Image
W,H=20,28
OX,OY=2,10
R=7.5; RP=R-1.7           # outer radius, plate radius
BAY=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]
OUTL=(20,22,34)
PL=[(36,40,58),(54,60,82),(74,82,106),(102,112,140),(140,152,176)]   # slate, dark -> light
AC=[(18,58,86),(34,128,152),(92,214,214),(188,250,238),(250,255,250)]  # accent
HOLE=[(8,14,30),(14,40,72),(30,100,132),(84,204,212),(204,250,242),(255,255,250)]
def put(a,x,y,c,al=255):
    X,Y=OX+x,OY+y
    if 0<=X<W and 0<=Y<H: a[Y,X]=(*c,al)
def lerp(a,b,k): return tuple(int(round(a[i]+(b[i]-a[i])*k)) for i in range(3))
def plate_px(sx,sy,g):
    """colour of the plate at SOURCE tile pixel (sx,sy); None if not part of the plate disc"""
    px,py=sx+.5,sy+.5
    d=math.hypot(px-8,py-8)
    if d>RP: return None
    base=PL[2]
    # soft lighting: lighter toward the top-left, darker toward the bottom-right
    k=((8-px)+(8-py))/(2*RP)
    if k>0.45: base=PL[3]
    elif k<-0.5: base=PL[1]
    # inner step: a thin raised lip just inside the rim
    if d>RP-1.0: base=PL[3] if k>0 else PL[1]
    # inlay ring
    lvl=max(0,min(4,int(round(0.6+g*2.4))))
    if 4.6<=d<5.5: base=AC[lvl] if abs(px-8)>0.6 else PL[1]
    # centre star glyph
    core={(7,7),(8,7),(7,8),(8,8)}
    tips={(7,5),(8,5),(7,10),(8,10),(5,7),(5,8),(10,7),(10,8)}
    if (sx,sy) in core: base=AC[max(2,min(4,int(round(2+g*2))))]
    elif (sx,sy) in tips: base=AC[max(1,min(3,int(round(1+g*2))))]
    # the seam where the two halves meet
    if sx in(7,8) and not (sx,sy) in core: base=lerp(base,AC[max(0,min(3,int(round(g*2.4))))],0.75)
    return base
def hole_px(x,y,t,bright):
    px,py=x+.5,y+.5
    d=math.hypot(px-8,py-8); r=min(1.0,d/RP)
    I=1.0-0.78*r**1.25+0.10*math.sin(2*math.pi*(2.4*r-t))
    if (px-8)+(py-8)<0 and r>0.72: I-=0.28          # depth: the rim shades the near wall
    I=max(0.0,min(1.0,I*bright))
    pos=I*(len(HOLE)-1); lo=int(pos); fr=pos-lo
    b=BAY[y%4][x%4]/16.0
    return HOLE[min(len(HOLE)-1,lo+(1 if fr>0.2+b*0.6 else 0))]
def render(state,i):
    a=np.zeros((H,W,4),np.uint8); t=i/4.0
    g=0.35+0.3*math.sin(2*math.pi*t); o=0; bright=1.0; ripple=None; halo=0.0; beam=0.0
    if state=='idle': pass
    elif state=='alert':
        g=0.95; o=[0,1,0,1][i]; ripple=i; halo=0.5
    elif state=='open':
        o=[2,4,6,7][i]; g=0.9; halo=0.6
        beam=[0,0,0.6,1.0][i]
    else:
        o=7; g=0.9; halo=0.6+0.15*math.sin(2*math.pi*t); beam=1.0
    # outer glow ring + ripple (outside the disc)
    for y in range(-2,18):
        for x in range(-2,18):
            d=math.hypot(x+.5-8,y+.5-8)
            if R<d<=R+1.3 and halo>0:
                put(a,x,y,AC[2],int(70*halo)) 
            if ripple is not None and abs(d-(R+1.2+ripple*0.9))<0.55:
                put(a,x,y,AC[3],int(150*(1-ripple/4.0)))
    # the disc
    for y in range(16):
        for x in range(16):
            px,py=x+.5,y+.5; d=math.hypot(px-8,py-8)
            if d>R: continue
            if d>RP:                                   # fixed rim: outline + bevel
                k=((8-px)+(8-py))/(2*R)
                if d>R-0.75: c=OUTL
                else: c=PL[3] if k>0 else PL[0]
                put(a,x,y,c); continue
            c=None
            if o==0: c=plate_px(x,y,g)
            else:
                if x<8:
                    sx=x+o
                    if sx<=7: c=plate_px(sx,y,g)
                else:
                    sx=x-o
                    if sx>=8: c=plate_px(sx,y,g)
                if c is None: c=hole_px(x,y,t,bright)
            if c is None: c=hole_px(x,y,t,bright)
            put(a,x,y,c)
            # a hairline shadow where a plate edge meets the hole
    if o>0:
        for y in range(16):
            for x in range(1,15):
                pass
    # rising light
    if beam>0:
        for j in range(1,11):
            fall=1-j/11.0
            if (j+int(t*8))%3!=0 or j<2:
                for x in(7,8): put(a,x,-j+2,AC[3 if j<4 else 2],int(190*fall*beam))
        for (mx,ph) in((6,0.0),(9,0.45),(7,0.7)):
            v=(t+ph)%1.0; put(a,mx,3-int(v*11),AC[4],int(255*(1-v)))
    return a
STATES=['idle','alert','open','hold']
def sheet():
    sh=Image.new('RGBA',(W*16,H),(0,0,0,0))
    for si,st in enumerate(STATES):
        for i in range(4): sh.paste(Image.fromarray(render(st,i)),((si*4+i)*W,0))
    return sh
if __name__=='__main__':
    sh=sheet(); sh.save('/tmp/t5/Minimal_sheet.png')
    S=14;pick=[0,2,5,8,9,10,11,13]
    bgs=[(104,150,72),(214,190,128),(96,84,92),(232,238,246)]
    cs=Image.new('RGBA',((W*S+4)*len(pick),(H*S+4)*len(bgs)),(0,0,0,255))
    for r,b in enumerate(bgs):
        for k,i in enumerate(pick):
            tile=Image.new('RGBA',(W*S,H*S),(*b,255))
            tile.alpha_composite(sh.crop((i*W,0,(i+1)*W,H)).resize((W*S,H*S),Image.NEAREST))
            cs.paste(tile,(k*(W*S+4),r*(H*S+4)))
    cs.save('/tmp/t5/preview.png'); print(cs.size)
