from PIL import Image
PAL={
'.':None,
'O':(24,22,34),
'1':(38,40,54),'2':(58,62,80),'3':(82,88,108),'4':(112,120,142),'5':(150,158,180),
's':(118,124,146),'m':(168,174,192),'w':(222,226,238),
'r':(84,44,32),'R':(128,72,46),'y':(174,112,68),
'c':(120,48,58),'C':(170,78,80),
'k':(30,28,38),'K':(66,62,78),
'e':(236,176,72),'E':(255,246,214),'n':(46,36,46),'N':(122,106,114),
'z':(72,49,40,136),
'x':(14,12,22),
}
ART=open('/tmp/hs/art.txt').read().split('\n')
ART=[r for r in ART if r!='' and not r.startswith('#')]
assert len(ART)==32,len(ART)
bad=[(i,len(r)) for i,r in enumerate(ART) if len(r)!=32]
assert not bad,bad
im=Image.new('RGBA',(32,32),(0,0,0,0))
for y,r in enumerate(ART):
    for x,ch in enumerate(r):
        c=PAL[ch]
        if c: im.putpixel((x,y),(*c,255) if len(c)==3 else c)
im.save('/tmp/hs/h.png')
im.resize((512,512),Image.NEAREST).save('/tmp/hs/h16.png')
