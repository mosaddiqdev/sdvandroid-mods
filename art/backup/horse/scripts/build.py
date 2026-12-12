from PIL import Image
import sys
N=32
PAL={
'O':(24,22,34),'1':(30,32,44),'2':(46,50,66),'3':(66,72,94),'4':(92,100,126),'5':(128,136,162),
's':(132,138,164),'m':(188,194,214),'w':(234,238,248),'M':(100,106,132),
'r':(84,44,32),'R':(128,72,46),'y':(176,114,70),
'c':(120,48,58),'C':(172,80,82),
'k':(30,28,38),'K':(70,66,82),
'e':(240,184,84),'E':(255,248,220),'n':(40,30,40),'N':(128,112,120),'q':(98,86,98),
'z':(72,49,40,136),
}
reg={}   # name -> dict y -> list of (x0,x1)
order=[]
def R(name,rows):
    reg[name]={}
    for y,(a,b) in rows.items(): reg[name].setdefault(y,[]).append((a,b))
    order.append(name)
def cells(name):
    s=set()
    for y,l in reg[name].items():
        for a,b in l:
            for x in range(a,b+1): s.add((x,y))
    return s
# ---- regions, back to front
R('tail',{11:(3,7),12:(2,7),13:(1,6),14:(1,5),15:(0,5),16:(0,4),17:(0,4),18:(0,4),19:(0,3),20:(0,3),21:(1,3),22:(1,3),23:(1,3),24:(1,3),25:(2,3)})
R('far_hind',{19:(12,15),20:(12,15),21:(12,14),22:(12,14),23:(12,14),24:(12,14),25:(12,14),26:(12,14),27:(12,14),28:(11,14)})
R('far_front',{19:(15,18),20:(15,18),21:(16,18),22:(16,18),23:(16,18),24:(16,18),25:(16,18),26:(16,18),27:(16,18),28:(15,18)})
R('body',{12:(8,18),13:(6,22),14:(5,23),15:(4,24),16:(4,24),17:(4,24),18:(4,24),19:(4,24),20:(5,23),21:(5,23),22:(6,22),23:(8,21)})
R('near_hind',{14:(5,9),15:(4,10),16:(4,11),17:(4,11),18:(4,11),19:(4,11),20:(4,11),21:(4,11),22:(5,10),23:(5,10),24:(5,9),25:(6,9),26:(6,9),27:(6,9),28:(5,9)})
R('near_front',{19:(19,23),20:(19,23),21:(19,23),22:(19,23),23:(19,23),24:(19,23),25:(20,23),26:(20,23),27:(20,23),28:(19,23)})
R('neck',{8:(21,25),9:(20,25),10:(19,25),11:(18,25),12:(18,25),13:(18,25),14:(19,24),15:(19,24),16:(19,24)})
R('ear_far',{5:(22,22),6:(21,23),7:(22,23)})
R('head',{7:(24,27),8:(23,28),9:(23,28),10:(23,29),11:(24,29),12:(25,29),13:(26,30),14:(27,31),15:(27,31),16:(27,31),17:(28,30)})
R('ear_near',{4:(27,27),5:(26,27),6:(26,28)})
R('mane',{7:(20,22),8:(18,21),9:(17,20),10:(16,19),11:(15,18),12:(14,17),13:(14,16)})
R('blanket',{12:(10,17),13:(10,17),14:(10,17),15:(10,17),16:(11,16)})
R('saddle',{11:(12,16),12:(11,17),13:(12,16),14:(12,16)})
sol={}
for i,n in enumerate(order):
    for c in cells(n): sol[c]=i
names=order
pal_tone={}
# tone by region: (list from light to dark)
TONES={
 'body':'45433222','near_hind':'4543332','near_front':'4543332','neck':'4543332','head':'4543332',
 'far_hind':'3322111','far_front':'3322111','tail':'wmsMMs','mane':'wmmsMM',
 'ear_far':'33','ear_near':'44','blanket':'Cccc','saddle':'yRRrr',
}
img={}
for (x,y),i in sol.items():
    nm=names[i]
    ys=[yy for (xx,yy),j in sol.items() if xx==x and j==i]
    y0,y1=min(ys),max(ys)
    f=(y-y0)/max(1,(y1-y0))
    t=TONES[nm]
    ch=t[min(len(t)-1,int(f*len(t)))]
    if nm in('mane','tail'): ch='wmsm'[(x+y*2)%4] if (x+y)%5 else 'M'
    img[(x,y)]=ch
# outline: pixels of region that touch empty, or touch a region drawn behind (lower index) for front regions
def inside(p): return p in sol
for (x,y),i in list(sol.items()):
    nm=names[i]
    for dx,dy in((1,0),(-1,0),(0,1),(0,-1)):
        q=(x+dx,y+dy)
        if q not in sol: img[(x,y)]='O';break
FRONT={'near_hind','near_front','neck','head','mane','saddle','blanket','ear_near'}
for (x,y),i in list(sol.items()):
    if img[(x,y)]=='O': continue
    nm=names[i]
    if nm not in FRONT: continue
    for dx,dy in((1,0),(-1,0),(0,1),(0,-1)):
        q=(x+dx,y+dy)
        if q in sol and sol[q]<i and names[sol[q]] not in ('tail',) and names[sol[q]]!=nm:
            img[(x,y)]='1' if nm in('near_hind','near_front','neck','head') else img[(x,y)]
            break
