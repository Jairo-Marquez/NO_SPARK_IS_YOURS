
"""Editable source for the seamless ink-and-fibre tile used by the P-12 atlas."""
import math
import random
import struct
import sys
import zlib
from pathlib import Path

SIZE = 256
randomizer = random.Random(120826)
grain = [randomizer.random() for _ in range(SIZE * SIZE)]
fibres = {}
for _ in range(490):
    x, y = randomizer.randrange(SIZE), randomizer.randrange(SIZE)
    length = randomizer.randrange(2, 13)
    for step in range(length):
        pixel = ((x + step) % SIZE, (y + step // 5) % SIZE)
        fibres[pixel] = 10 + int(10 * math.sin(math.pi * step / length))

def chunk(name, data):
    return struct.pack(">I", len(data)) + name + data + struct.pack(">I", zlib.crc32(name + data))

pixels = bytearray()
for y in range(SIZE):
    pixels.append(0)
    for x in range(SIZE):
        n = grain[y * SIZE + x]
        weave = math.sin(2 * math.pi * (5*x + y) / SIZE) * math.cos(2 * math.pi * (x-7*y) / SIZE)
        shade = math.sin(2 * math.pi * (x+2*y) / SIZE) * math.cos(2 * math.pi * y / SIZE)
        light = n + .17 * weave + .14 * shade > .51
        color = (175, 156, 116) if light else (3, 10, 9)
        opacity = abs(n-.51)*28 + abs(weave)*6 + fibres.get((x,y),0)
        pixels.extend((*color,int(opacity)))

image = b"\x89PNG\r\n\x1a\n"
image += chunk(b"IHDR",struct.pack(">IIBBBBB",SIZE,SIZE,8,6,0,0,0))
image += chunk(b"IDAT",zlib.compress(pixels,9))
image += chunk(b"IEND",b"")
Path(sys.argv[1]).write_bytes(image)

