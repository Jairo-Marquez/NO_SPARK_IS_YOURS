"""Editable palette and pixels for Miga's stamp on the M map."""
import struct
import sys
import zlib
from pathlib import Path

# Ink, mounting rim, cream ceramic, reflected amber, and muzzle.
PALETTE = {
    ".": (0, 0, 0, 0),
    "D": (18, 39, 36, 255),
    "T": (154, 228, 208, 255),
    "C": (255, 227, 170, 255),
    "A": (208, 148, 96, 255),
    "N": (129, 74, 64, 255),
}
STAMP = (
    "......TTTT......",
    "....TTDDDDTT....",
    "...TDDDDDDDDT...",
    "..TDDADDDDADDT..",
    ".TDDACDDDDCADDT.",
    ".TDDACCCCCCADDT.",
    "TDDCCCCCCCCCCDDT",
    "TDDCCDCCCCDCCDDT",
    "TDDCCDCCCCDCCDDT",
    "TDDCCCCNNCCCCDDT",
    ".TDDCCCCCCCCDDT.",
    ".TDDDCCCCCCDDDT.",
    "..TDDDCCCCDDDT..",
    "...TDDDDDDDDT...",
    "....TTDDDDTT....",
    "......TTTT......",
)

def chunk(name, data):
    return struct.pack(">I",len(data))+name+data+struct.pack(">I",zlib.crc32(name+data))

scale = 4
side = 16*scale
pixels = b"".join(
    (bytes([0])+b"".join(bytes(PALETTE[pixel])*scale for pixel in row))*scale
    for row in STAMP
)
header = struct.pack(">IIBBBBB",side,side,8,6,0,0,0)
Path(sys.argv[1]).write_bytes(
    b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",header)+chunk(b"IDAT",zlib.compress(pixels,9))+chunk(b"IEND",b"")
)
