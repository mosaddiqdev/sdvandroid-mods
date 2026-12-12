from PIL import Image, ImageDraw
import numpy as np, sys
S=8
W=32
def poly(pts):
    return [(x*S,y*S) for x,y in pts]
def mask_of(shape):
    im=Image.new('L',(W*S,W*S),0); d=ImageDraw.Draw(im)
    kind,data=shape
    if kind=='poly': d.polygon(poly(data),fill=255)
    elif kind=='ell':
        cx,cy,rx,ry=data; d.ellipse([(cx-rx)*S,(cy-ry)*S,(cx+rx)*S,(cy+ry)*S],fill=255)
    return np.array(im)>127
def union(*shapes):
    m=None
    for s in shapes:
        mm=mask_of(s); m=mm if m is None else (m|mm)
    return m

# palettes: list dark->light
BODY=[(34,34,46),(54,56,70),(78,82,98),(108,114,132),(146,154,174)]
MANE=[(104,110,130),(150,156,176),(196,200,214),(232,234,242)]
LEG_FAR=[(26,26,36),(40,42,54),(58,60,76),(80,84,102)]
SADDLE=[(70,36,28),(108,58,40),(150,86,54),(190,122,76)]
BLANKET=[(96,40,48),(140,60,64),(186,92,86)]
HOOF=[(24,22,30),(48,44,56),(76,72,84)]
MUZZ=[(70,62,74),(104,92,100),(140,124,128)]
OUT=(22,20,30)
SH=(72,49,40,136)

parts=[]  # (name, mask, palette, shade-mode)
def add(name,mask,pal,vec=(0.25,1.0)): parts.append((name,mask,pal,vec))

# far legs (behind the body), a touch darker
far_front=union(('poly',[(15.8,18.5),(19.2,18.5),(18.9,24),(19.3,28.5),(16.6,28.5),(16.9,24)]))
far_hind=union(('poly',[(10.6,17),(15.2,17.5),(14.6,21.5),(13.4,24),(13.8,28.5),(11.2,28.5),(11.5,24.2),(10.4,21.5)]))
tail=union(('poly',[(7.4,11.6),(5.2,11.4),(3.2,14),(2,18.5),(1.8,23),(3.2,26),(4.2,23),(4.6,19),(6.2,15.8),(8,14)]))
body=union(('ell',(13.6,16.2,8.6,5.0)),('ell',(19.2,15.8,4.2,5.0)),('ell',(8.6,15.6,4.2,4.8)))
neck=union(('poly',[(16.4,16),(17.2,11),(20.4,6),(23.6,3.8),(26.2,6.4),(25.2,11),(23,15.6),(21,19.4),(17.2,19.4)]))
head=union(('poly',[(23,3.8),(25.6,3.3),(27.4,5.2),(29.6,10),(30.7,12.2),(30.3,14.2),(28.2,14.6),(26,12.6),(24.2,9.8),(23.2,7)]))
ear1=union(('poly',[(23.2,4.4),(23.5,1.2),(25.4,3.8)]))
ear2=union(('poly',[(21.8,5.4),(21.2,2.4),(23.5,4.4)]))
mane=union(('poly',[(22.6,3.6),(20.2,4.8),(18.2,7.6),(16.6,11.4),(15.8,15.2),(17.8,13.8),(19.2,10.8),(21,8.4),(23.2,6.2)]),
           ('poly',[(25,3.2),(26.9,4.6),(27.3,7),(26,6.4),(24.8,5.4)]))
near_front=union(('poly',[(19.4,18),(22.9,18),(22.3,24),(22.7,28.5),(20,28.5),(20.2,24)]))
near_hind=union(('poly',[(6.2,13.6),(12,15),(12.4,19.6),(11.6,23),(11.9,28.5),(9.1,28.5),(9.5,24),(8.2,21.5),(6.2,18)]))
saddle=union(('ell',(14.4,11.4,2.9,1.5)),('poly',[(12.2,12.2),(16.8,12.2),(16.8,15.2),(12.4,15.2)]))
blanket=union(('poly',[(11.4,11.6),(17.4,11.6),(17.6,16.6),(11.6,16.6)]))
stirrup=union(('poly',[(14.1,15.2),(15.5,15.2),(15.7,18.6),(14,18.6)]))

from scipy import ndimage as ndi
def shade(mask,pal,dirx=0.0,diry=0.0,bias=0.0):
    d=ndi.distance_transform_edt(mask)
    d=np.minimum(d,5.0*S/2)            # round the form only near the edges
    h=ndi.gaussian_filter(d,S*0.9)
    gy,gx=np.gradient(h)
    nz=1.0
    L=np.array([-0.45,-0.75,0.55])    # light from upper left, in front
    gx*=3.0; gy*=3.0
    nrm=np.sqrt(gx**2+gy**2+nz**2)
    lam=(-gx*L[0]*-1*-1)  # placeholder
    dot=(gx*L[0]*-1+gy*L[1]*-1+nz*L[2])/nrm
    # gradient points to the inside (up the hill); the surface faces away from it
    dot=((-gx)*(-L[0])*-1)  # replaced below
    dot=((-gx)*L[0]+(-gy)*L[1]+nz*L[2])/nrm
    n=len(pal)
    t=np.clip((dot-0.25)/0.7,0,1)
    idx=np.clip((t*n).astype(int),0,n-1)
    return idx

layers=[('far_hind',far_hind,LEG_FAR,0.0),('far_front',far_front,LEG_FAR,0.0),('tail',tail,MANE,0.0),
        ('body',body,BODY,0.0),('near_hind',near_hind,BODY,0.0),('neck',neck,BODY,0.0),('near_front',near_front,BODY,0.0),
        ('head',head,BODY,0.0),('ear2',ear2,LEG_FAR,0.0),('ear1',ear1,BODY,0.0),('mane',mane,MANE,0.0),
        ('blanket',blanket,BLANKET,0.0),('saddle',saddle,SADDLE,0.0),('stirrup',stirrup,SADDLE,0.0)]

hi_col=np.zeros((W*S,W*S,4),np.uint8); hi_id=np.full((W*S,W*S),-1,int)
for i,(nm,m,pal,b) in enumerate(layers):
    idx=shade(m,pal,bias=b)
    for k,c in enumerate(pal):
        sel=m&(idx==k)
        hi_col[sel]=(*c,255); hi_id[sel]=i
# downsample by mode of id then colour
def mode_down():
    out=np.zeros((W,W,4),np.uint8); oid=np.full((W,W),-1,int)
    for y in range(W):
        for x in range(W):
            blk=hi_col[y*S:(y+1)*S,x*S:(x+1)*S].reshape(-1,4)
            ids=hi_id[y*S:(y+1)*S,x*S:(x+1)*S].reshape(-1)
            if (ids>=0).sum()<S*S*0.5: continue
            # topmost layer present with enough cover
            vals,counts=np.unique(ids[ids>=0],return_counts=True)
            best=None
            for v,c in sorted(zip(vals,counts),key=lambda t:-t[0]):
                if c>=S*S*0.34: best=v;break
            if best is None: best=vals[counts.argmax()]
            sel=ids==best
            cols,cc=np.unique(blk[sel],axis=0,return_counts=True)
            out[y,x]=cols[cc.argmax()]; oid[y,x]=best
    return out,oid
px,pid=mode_down()
np.save('/tmp/hs/px.npy',px); np.save('/tmp/hs/pid.npy',pid)
