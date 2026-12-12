import sys; sys.path.insert(0,'/tmp/t2')
import math, numpy as np
from PIL import Image
import t2
from t2 import R,lerp,W,H
_orig=t2.rim
def uni():
    s=t2.farm(); s.name='Universal'
    s.out=(30,24,34); s.out_hi=(110,98,100)
    s.stone=R((54,48,58),(84,76,82),(120,110,108),(160,148,136),(204,190,168))
    s.wood=R((46,34,42),(82,58,56),(122,88,70),(164,122,90),(206,164,120))
    s.metal=R((34,36,52),(66,72,96),(112,120,144),(168,176,198))
    s.glow=R((22,28,84),(34,78,136),(62,176,200),(176,240,236),(244,255,250))
    s.void=R((16,14,36),(28,26,62),(44,48,98))
    return s
def rim_uni(im,s):
    st=s.stone
    for ty in range(16):
        for tx in range(16):
            if (tx in(0,15) and ty in(0,15)): continue
            if (tx,ty) in((1,0),(14,0),(0,1),(15,14),(0,14),(14,15)): continue   # chipped corners
            if not(tx<=1 or tx>=14 or ty<=1 or ty>=14): continue
            lit=(tx<=1 or ty<=1); edge=(tx in(0,15) or ty in(0,15))
            if edge: c=s.out_hi if (tx==0 or ty==0) else s.out
            else:
                lum=3 if lit else 2
                lum+=(1 if (tx*7+ty*3)%5==0 else 0)-(1 if (tx*5+ty*11)%6==0 else 0)
                if ty>=14 or tx>=14: lum-=1
                if (ty<=1 and tx in(4,9,13)) or (ty>=14 and tx in(3,8,12)) or (tx<=1 and ty in(4,9,13)) or (tx>=14 and ty in(3,8,12)): lum=0
                c=st[max(0,min(4,lum))]
            im.put(tx,ty,c)
    for (x,y) in((2,1),(13,1),(2,14),(13,14)): im.put(x,y,s.metal[2])
def rim(im,s):
    if s.name=='Universal': rim_uni(im,s)
    else: _orig(im,s)
t2.rim=rim
s=uni()
sh=t2.sheet(s)
sh.save('/tmp/t4/Universal_sheet.png')
S=12;pick=[0,5,9,11]
bgs=[(104,150,72),(214,190,128),(150,142,132),(96,84,92),(232,238,246),(140,110,78)]
cs=Image.new('RGBA',((W*S+4)*len(bgs),(H*S+4)*2),(0,0,0,255))
for k,b in enumerate(bgs):
    for r,i in enumerate((0,11)):
        tile=Image.new('RGBA',(W*S,H*S),(*b,255))
        tile.alpha_composite(sh.crop((i*W,0,(i+1)*W,H)).resize((W*S,H*S),Image.NEAREST))
        cs.paste(tile,(k*(W*S+4),r*(H*S+4)))
cs.save('/tmp/t4/grounds.png'); print(cs.size)
