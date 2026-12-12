from PIL import Image
import numpy as np
PAL={'O':(22,20,32),'1':(34,36,50),'2':(50,54,74),'3':(70,76,98),'4':(96,104,130),'5':(134,142,168),
'm':(190,196,214),'w':(238,240,248),'s':(140,146,170),
'r':(84,46,34),'R':(120,70,46),'y':(158,98,60),'k':(44,40,54),'W':(232,236,246),'V':(196,202,220),
'e':(240,184,84),'x':(30,26,40),'n':(46,34,46),'N':(138,122,130),'c':(126,52,60),'C':(168,80,82)}
R={}
def row(y,x,s): R.setdefault(y,[]).append((x,s))
exec(open('/tmp/hs/a4rows.py').read())
a=np.zeros((32,32,4),np.uint8)
# shadow (from the game's)
o=np.array(Image.open('/mnt/user-data/attachments/b36d67ff-89e9-5c1b-bc4f-36fddbdab66a/813f25a1-image.png').convert('RGBA').crop((0,32,32,64)))
shm=(o[...,3]==136)
for y in range(32):
    xs=np.nonzero(shm[y])[0]
    if len(xs): shm[y,xs.min():xs.max()+1]=True
a[shm]=(72,49,40,136)
for y,l in R.items():
    for x,s in l:
        for i,ch in enumerate(s):
            if ch!='.': a[y,x+i]=(*PAL[ch],255)
np.save('a4.npy',a)
Image.fromarray(a).resize((512,512),Image.NEAREST).save('a4.png')
