import math
import struct
import zlib
from pathlib import Path
import sys

root = Path(sys.argv[1])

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

def blob(u, v, seed):
    # Broken, turbulent contours. Lighter shoulders mix into the dusk at the edges.
    warp = noise(u*3+13, v*3+9, seed+15)-.5
    v0 = noise((u+warp*.4)*3+11,v*3+14,seed)*.61 + noise(u*7+7,v*8+19,seed+2)*.28 + noise(u*15+10,v*13+9,seed+8)*.11
    d = math.hypot((u+.16*v+warp*.14)*.95, v*1.05)
    a = cap((1-d)*4.2)*cap((1-d)*1.56 + 1.35*(v0-.48))
    a *= .35 + cap((v0-.18)*1.4)*.65
    light = cap((-.33*u-.32*v)+v0*.47)
    return color(132+115*light,111+116*light,135+110*light,a*.83)

def stream(u, v, j):
    phase = j*math.pi/2.0
    sweep = u+.08+.07*math.sin(v*6.1)-v*.12
    bend = math.sin(v*8.5-phase)*.018 + math.sin(v*17-phase)*.009
    bulk = cap((.37+v*.13-abs(sweep))*8.3)
    ribs = noise((sweep+bend)*20+23,v*4+18,8)
    drops = .5+.5*math.sin(v*33-phase+8*noise(sweep*12+21,v*2+17,6))
    broken = noise(sweep*37+21,v*13+24,13)
    silver = cap((ribs*.63+broken*.23+drops*.14-.12)*1.17)
    top = cap(v*12)
    foot = cap((1-v)*17)
    a = bulk*top*foot*(.20+.64*silver)
    return color(177+61*silver,151+78*silver,174+58*silver,a*.88)

def particle(x,y):
    i=x//128+(y//128)*4
    u=(x%128-63.5)/61.5; v=(y%128-63.5)/61.5
    if abs(u)>1 or abs(v)>1: return (0,0,0,0)
    d=math.hypot(u,v)
    if i<3:return blob(u,v,i+4)
    if i==3:return color(255,211,161,max(0,1-d)**4)
    if i<8:return stream(u,(v+1)*.5,i-4)
    if i==8:
        r=math.hypot(u,v*1.15)
        rings = math.exp(-((r-.61)*14)**2)*.45 + math.exp(-((r-.33)*10)**2)*.33
        torn = cap((noise((u+1)*12,(v+1)*5,8)-.12)*1.4)
        return color(246,195,195,rings*torn*cap((1-abs(u))*3))
    if i==9:
        return color(255,236,179,math.exp(-(d*4.7)**2)*.25+math.exp(-(d*11.5)**2)*.75)
    if i==10:
        return color(240,140,182,cap(1-(u*u*1.2+(v-.3*u)**2*2.8))*cap((1-d)*4)*.78)
    return (0,0,0,0)

png("FluidosAcabado.png",512,512,particle)
