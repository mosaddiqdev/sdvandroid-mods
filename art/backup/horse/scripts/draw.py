exec(open('/tmp/hs/build.py').read())
# details are set in details.py
exec(open('/tmp/hs/details.py').read())
out=Image.new('RGBA',(N,N),(0,0,0,0))
# shadow
for y in range(N):
    for x in range(N):
        cx,cy,rx,ry=15.5,28.4,14.5,3.3
        if ((x+.5-cx)/rx)**2+((y+.5-cy)/ry)**2<=1: out.putpixel((x,y),PAL['z'])
for (x,y),ch in img.items():
    c=PAL[ch]; out.putpixel((x,y),(*c,255) if len(c)==3 else c)
out.save('/tmp/hs/h.png'); out.resize((512,512),Image.NEAREST).save('/tmp/hs/h16.png')
