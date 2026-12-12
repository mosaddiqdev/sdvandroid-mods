from PIL import Image, ImageDraw
import numpy as np
S=8;N=32
def mk(pts=None,ell=None):
    im=Image.new('L',(N*S,N*S),0);d=ImageDraw.Draw(im)
    if pts: d.polygon([(x*S,y*S) for x,y in pts],fill=255)
    if ell:
        cx,cy,rx,ry=ell; d.ellipse([(cx-rx)*S,(cy-ry)*S,(cx+rx)*S,(cy+ry)*S],fill=255)
    a=np.array(im)
    # sample pixel centres (crisp)
    return a[S//2::S,S//2::S]>127
def U(*ms):
    r=ms[0].copy()
    for m in ms[1:]: r|=m
    return r
parts={}
parts['far_hind']=mk([(13.4,17),(16.6,17.6),(16.2,21.8),(15.8,23.6),(16.0,28.4),(13.4,28.4),(13.6,24.2),(13.2,21.8)])
parts['far_front']=mk([(15.2,18),(19.0,18),(18.6,22),(18.4,23.6),(18.6,28.4),(15.2,28.4),(15.4,23.6),(15.0,21.8)])
parts['tail']=mk([(6.8,12),(4.4,12.4),(2.4,15.4),(1.2,20),(1.6,24.6),(3.2,26.6),(3.6,22.6),(4.4,19),(6,16),(7.4,14.4)])
parts['body']=mk([(6.5,12.6),(10,11.8),(17,11.8),(19.5,12.8),(23.5,14),(24.8,17),(23.8,21.4),(20.5,23.8),(11,24.2),(7,22.6),(4.8,18.4),(4.8,14.8)])
parts['neck']=mk([(17,13.5),(18,11),(20.5,8.2),(23.2,6),(26.4,6.4),(26.6,9.4),(25.4,12.4),(24.8,16),(22,19.6),(17,19.6)])
parts['near_hind']=mk([(5.6,14.6),(11.8,15),(12.4,19.6),(11.6,22.6),(11.6,25.6),(11.8,28.4),(7.8,28.4),(8.0,25.6),(7.4,23.4),(6.0,20.8),(4.8,17.6)])
parts['near_front']=mk([(19.6,17.4),(24,17.4),(23.6,21.6),(23.4,23.2),(23.6,28.4),(19.6,28.4),(19.8,23.2),(19.4,21.6)])
parts['head']=mk([(24,5.9),(27.4,5.5),(29.4,7.7),(31,11.7),(31.1,13.9),(29.6,14.9),(27.8,13.9),(26,11.9),(24.4,9.9),(23.6,7.7)])
parts['ear_far']=mk([(23.6,6.8),(23.4,2.6),(26.4,6.0)])
parts['ear_near']=mk([(26.0,6.4),(27.6,2.0),(29.8,6.0)])
parts['mane']=mk([(24.2,5.4),(22,5.6),(19.6,7.4),(17.4,10.8),(15.4,14),(16,16),(18.2,13.6),(20.4,10.8),(22.4,8.6),(24.6,7.6)])
parts['forelock']=mk([(26.4,5.8),(28.2,6.6),(27.8,9),(26.4,8)])
parts['blanket']=mk([(11.6,11.9),(17.4,11.9),(17.8,16.6),(11.8,16.6)])
parts['saddle']=U(mk(ell=(14.6,11.5,3.0,1.4)),mk([(12.2,12.4),(17,12.4),(17,15.4),(12.4,15.4)]))
parts['stirrup']=mk([(14.4,15.4),(15.6,15.4),(15.8,19),(14.2,19)])
order=['far_hind','far_front','tail','body','near_hind','neck','near_front','head','ear_far','ear_near','mane','forelock','blanket','saddle','stirrup']
BODY=dict(sh2=(34,36,50),sh1=(50,54,74),base=(70,76,98),hi1=(96,104,130),hi2=(134,142,168))
FAR=dict(sh2=(26,28,40),sh1=(38,40,56),base=(52,56,76),hi1=(66,72,94),hi2=(80,86,110))
MANE=dict(sh2=(120,126,150),sh1=(150,156,178),base=(190,196,214),hi1=(222,226,238),hi2=(244,246,252))
SAD=dict(sh2=(58,30,24),sh1=(84,46,34),base=(120,70,46),hi1=(158,98,60),hi2=(190,126,78))
BLK=dict(sh2=(70,28,40),sh1=(104,42,54),base=(136,58,66),hi1=(168,82,82),hi2=(190,104,98))
PAL={'far_hind':FAR,'far_front':FAR,'tail':MANE,'mane':MANE,'forelock':MANE,'saddle':SAD,'stirrup':SAD,'blanket':BLK,'ear_far':FAR}
OUT=(22,20,32)
img=np.zeros((N,N,4),np.uint8); pid=np.full((N,N),-1)
def sh(m,dx,dy):
    # True where the pixel shifted by (dx,dy) is outside the part
    o=np.zeros_like(m)
    ys,xs=np.nonzero(m)
    for y,x in zip(ys,xs):
        yy,xx=y+dy,x+dx
        o[y,x]=not(0<=yy<N and 0<=xx<N and m[yy,xx])
    return o
for i,nm in enumerate(order):
    m=parts[nm]; pal=PAL.get(nm,BODY)
    top=sh(m,-1,-1)|sh(m,0,-1); top2=sh(m,-2,-2)|sh(m,0,-2)
    bot=sh(m,1,1)|sh(m,0,1); bot2=sh(m,1,2)|sh(m,2,2)
    ys,xs=np.nonzero(m)
    for y,x in zip(ys,xs):
        if nm in('mane','tail','forelock'):
            k=(x*2+y)%5
            c=pal['base'] if k in(0,1) else pal['hi1'] if k==2 else pal['sh1'] if k==3 else pal['hi2']
            if bot[y,x]: c=pal['sh1']
        else:
            c=pal['base']
            if top2[y,x] and not bot[y,x]: c=pal['hi1']
            if top[y,x] and not bot[y,x]: c=pal['hi2'] if nm not in('far_hind','far_front','ear_far') else pal['hi1']
            if bot[y,x]: c=pal['sh1']
            if bot[y,x] and bot2[y,x]: c=pal['sh2']
        img[y,x]=(*c,255); pid[y,x]=i
sol=pid>=0
fin=img.copy()
for y in range(N):
    for x in range(N):
        if not sol[y,x]: continue
        nb=[(x+1,y),(x-1,y),(x,y+1),(x,y-1)]
        if any(not(0<=a<N and 0<=b<N and sol[b,a]) for a,b in nb): fin[y,x]=(*OUT,255)
        else:
            nm=order[pid[y,x]]
            if nm in('near_front','near_hind','neck','head','near_front','ear_near','mane','saddle','blanket','forelock'):
                if any(0<=b<N and 0<=a<N and sol[b,a] and pid[b,a]<pid[y,x] and order[pid[b,a]] not in('tail',) and order[pid[b,a]]!=nm for a,b in nb):
                    if nm in('near_front','near_hind','neck','head'): fin[y,x]=(30,32,46,255)
np.save('v3.npy',fin)
# shadow from the original frame
o=np.array(Image.open('/mnt/user-data/attachments/b36d67ff-89e9-5c1b-bc4f-36fddbdab66a/813f25a1-image.png').convert('RGBA').crop((0,32,32,64)))
res=np.zeros((N,N,4),np.uint8)
shm=(o[...,3]==136)
for y in range(N):
    xs=np.nonzero(shm[y])[0]
    if len(xs): shm[y,xs.min():xs.max()+1]=True
res[shm]=(72,49,40,136)
res[sol]=fin[sol]

def P(x,y,c):
    if sol[y,x]: res[y,x]=(*c,255)
def PP(l,c):
    for x,y in l: P(x,y,c)
exec(open('/tmp/hs/det3.py').read())
np.save('v3_full.npy',res)
Image.fromarray(res).resize((512,512),Image.NEAREST).save('v3.png')
