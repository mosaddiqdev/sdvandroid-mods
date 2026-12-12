from PIL import Image
import numpy as np
px=np.load('/tmp/hs/px.npy'); pid=np.load('/tmp/hs/pid.npy')
W=32
names=['far_hind','far_front','tail','body','near_hind','neck','near_front','head','ear2','ear1','mane','blanket','saddle','stirrup']
OUT=(22,20,30,255); SH=(72,49,40,136)
img=np.zeros((W,W,4),np.uint8)
# shadow
import math
for y in range(W):
    for x in range(W):
        cx,cy,rx,ry=17.5,28.6,13.2,3.2
        if ((x+.5-cx)/rx)**2+((y+.5-cy)/ry)**2<=1: img[y,x]=SH
sol=pid>=0
res=img.copy()
res[sol]=px[sol]
# outline: solid pixel with a transparent 4-neighbour -> outline colour (inside)
def nb(y,x):
    for dy,dx in((1,0),(-1,0),(0,1),(0,-1)):
        yy,xx=y+dy,x+dx
        yield (yy,xx) if 0<=yy<W and 0<=xx<W else None
final=res.copy()
for y in range(W):
    for x in range(W):
        if not sol[y,x]: continue
        edge=False; inner=False
        for n in nb(y,x):
            if n is None or not sol[n]: edge=True
            elif pid[n]!=pid[y,x] and pid[n]<pid[y,x] and names[pid[y,x]] in('near_front','near_hind','neck','head','body','mane','saddle','blanket','stirrup','ear1') :
                inner=True
        if edge: final[y,x]=OUT
        elif inner:
            c=px[y,x].astype(int); final[y,x]=(*(c[:3]*0.55).astype(int),255)
np.save('/tmp/hs/final.npy',final)
Image.fromarray(final).resize((512,512),Image.NEAREST).save('/tmp/hs/prev.png')
Image.fromarray(final).save('/tmp/hs/horse32.png')
