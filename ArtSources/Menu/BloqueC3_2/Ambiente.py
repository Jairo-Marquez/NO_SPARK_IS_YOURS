import math
import struct
import zlib
from pathlib import Path

root = Path("Assets/NoSpark/Renacimiento/Resources/NoSpark/Renacimiento/MenuAtardecer")

def png(name, w, h, sample):
    def chunk(name, body):
        return struct.pack(">I",len(body))+name+body+struct.pack(">I",zlib.crc32(name+body))
    raw=bytearray()
    for y in range(h):
        raw.append(0)
        for x in range(w): raw.extend(sample(x,y))
    head=struct.pack(">IIBBBBB",w,h,8,6,0,0,0)
    (root/name).write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",head)+chunk(b"IDAT",zlib.compress(raw,8))+chunk(b"IEND",b""))

def cap(v): return max(0,min(1,v))
def mix(a,b,f): return a+(b-a)*f
def color(r,g,b,a): return tuple(max(0,min(255,round(c))) for c in (r,g,b,a*255))

def hash2(x,y,seed):
    z=(x*374761393+y*668265263+seed*2246822519)&0xffffffff
    z=((z^(z>>13))*1274126177)&0xffffffff
    return (z^(z>>16))/0xffffffff

def noise(x,y,seed):
    a,b=math.floor(x),math.floor(y)
    u,v=x-a,y-b
    u=u*u*(3-2*u);v=v*v*(3-2*v)
    return mix(mix(hash2(a,b,seed),hash2(a+1,b,seed),u),mix(hash2(a,b+1,seed),hash2(a+1,b+1,seed),u),v)

def blob(u,v,seed):
    v0=noise(u*4+11,v*4+14,seed)*.55+noise(u*9+7,v*9+19,seed+2)*.28+noise(u*17+10,v*17+9,seed+8)*.17
    d=math.hypot(u*.96,v*1.07)
    a=cap((1-d)*3.3)*cap((1-d)*2+1.2*(v0-.52))
    return color(128+142*v0,119+133*v0,139+108*v0,a*cap((v0-.28)*2.9)*.77)

def stream(u,v,j):
    phase=j*math.pi/2
    ribs=noise(u*20+17+math.sin(phase+v*9)*.5,v*5+11+math.cos(phase+v*9)*.8,8)
    fibers=noise(u*31+18+math.cos(phase+v*15)*.5,v*17+12+math.sin(phase+v*15),12)
    body=cap((.30+.19*v+.22*v*v-abs(u+.15-.23*v))*10)
    foam=cap((ribs*.70+fibers*.30-.24)*1.52)
    white=cap((foam-.31)*1.56)
    return color(147+97*white,128+95*white,164+78*white,body*cap(v*10)*cap((1-v)*11)*(.22+.73*foam))

def particle(x,y):
    i=x//128+(y//128)*4
    u=(x%128-63.5)/61.5; v=(y%128-63.5)/61.5
    if abs(u)>1 or abs(v)>1: return (0,0,0,0)
    d=math.hypot(u,v)
    if i<3:return blob(u,v,i+4)
    if i==3:return color(255,211,161,max(0,1-d)**4)
    if i<8:return stream(u,(v+1)*.5,i-4)
    if i==8:
        r=math.hypot(u,v*1.05)
        a=(math.exp(-((r-.61)*18)**2)*.62+math.exp(-((r-.39)*14)**2)*.37)*cap((1-abs(u))*3)
        return color(255,220,213,a*(.38+.55*noise((u+1)*8,(v+1)*3,8)))
    if i==9:
        return color(255,236,179,math.exp(-(d*4.7)**2)*.25+math.exp(-(d*11.5)**2)*.75)
    if i==10:
        return color(240,140,182,cap(1-(u*u*1.2+(v-.3*u)**2*2.8))*cap((1-d)*4)*.78)
    return (0,0,0,0)

edges=[(717,1084,1160),(746,955,1185),(773,840,1370),(799,738,1550),
       (824,610,1638),(858,482,1845),(883,422,1920),(980,444,1920),(1080,525,1920)]
def shore(y):
    for (a,l,r),(b,l1,r1) in zip(edges,edges[1:]):
        if y<=b:
            t=cap((y-a)/(b-a))
            return mix(l,l1,t),mix(r,r1,t)
    return edges[-1][1:]

def surface(x,y):
    j=x//512+(y//128)*2
    u=(x%512)/511; v=(y%128)/127
    X,Y=305+u*1615,717+v*363
    l,r=shore(Y)
    mask=cap((X-l)/45)*cap((r-X)/22)*cap((Y-717)/40)
    if not mask:return (0,0,0,0)
    phase=j*math.pi/2
    offset=math.sin(phase+v*8)*.037
    w=noise(u*(34-v*16)+offset*32+3,v*76+.67*math.sin(phase+u*4)+8,5)
    n=noise(u*62+offset*21+16,v*154+.7*math.sin(phase+u*3)+10,9)
    skyline=math.exp(-((X-1133)/mix(58,240,v))**2)
    fire=math.exp(-((X-(1690+80*v))/mix(70,160,v))**2)+.7*math.exp(-((X-767)/mix(43,122,v))**2)
    crest=cap((w*.77+n*.23-.54)*2.9)
    return color(215+35*fire,93+64*fire+28*skyline,145+30*skyline,mask*crest*(.23+.53*skyline+.35*fire)*.53)

def halo(x,y):
    d=math.hypot((x-63.5)/73,(y-63.5)/63.5)
    return color(197,99,255,(math.exp(-d*d*12)*.36+math.exp(-d*d*38)*.36)*cap((1-d)*6))

png("Ambiente.png",512,512,particle)
png("Reflejos.png",1024,256,surface)
png("HaloSello.png",128,128,halo)
