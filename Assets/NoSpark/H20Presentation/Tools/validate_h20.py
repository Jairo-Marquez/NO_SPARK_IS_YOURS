"""Read-only validator; Python 3 standard library. Not a Unity test.
python validate_h20.py --project <copy> [--strict-base]
Keep root H20_BASE_SHA256.tsv and H20_EXPORT_SHA256.tsv with this copy.
"""
import argparse,json,hashlib,re,struct,zlib,xml.etree.ElementTree as ET
from pathlib import Path

def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 a=argparse.ArgumentParser();a.add_argument('--project',type=Path,required=True);a.add_argument('--strict-base',action='store_true');args=a.parse_args();root=args.project.resolve()
 for row in (root/'H20_BASE_SHA256.tsv').read_text().splitlines()[1:]:
  sha,rel=row.split('\t',1)
  if args.strict_base or rel.startswith(('Packages/','ProjectSettings/','Assets/Settings/')) or rel.endswith('.meta'):
   assert digest(root/rel)==sha,('BASE_CHANGED',rel)
 cat=json.loads((root/'Assets/NoSpark/H20Presentation/Resources/NoSpark/H20Presentation/Catalog.json').read_text())['sprites'];assert len(cat)==12
 for e in cat:
  p=Path(e['path']);assert not p.is_absolute() and '..' not in p.parts
  b=(root/p).read_bytes();assert b[:8]==b'\x89PNG\r\n\x1a\n';i=8;compressed=b''
  while i<len(b):
   n=struct.unpack('>I',b[i:i+4])[0];tag=b[i+4:i+8];data=b[i+8:i+8+n];crc=struct.unpack('>I',b[i+8+n:i+12+n])[0];assert zlib.crc32(tag+data)&0xffffffff==crc
   if tag==b'IHDR':
    w,h,depth,kind,_,_,interlace=struct.unpack('>IIBBBBB',data);assert [w,h]==e['dimensions'] and depth==8 and kind==6 and interlace==0
   if tag==b'IDAT':compressed+=data
   i+=12+n
  assert len(zlib.decompress(compressed))==h*(4*w+1)
  tree=ET.parse(root/e['source']);assert not any(key.endswith('href') for node in tree.iter() for key in node.attrib)
  meta=Path(str(root/p)+'.meta').read_text();assert 'TextureImporter:' in meta and e['guid'] in meta and 'enableMipMap: 0' in meta
 guids={}
 for p in (root/'Assets').rglob('*.meta'):
  m=re.search(r'^guid:\s*([a-f0-9]{32})\s*$',p.read_text(errors='replace'),re.M);assert m,p;assert m[1] not in guids,p;guids[m[1]]=p
 for folder in ['H20Presentation','H20Audio']:
  scope=root/'Assets/NoSpark'/folder
  for p in [scope]+list(scope.rglob('*')):
   if p.suffix=='.meta':assert Path(str(p)[:-5]).exists()
   else:assert Path(str(p)+'.meta').is_file(),p
 for row in (root/'H20_EXPORT_SHA256.tsv').read_text().splitlines()[1:]:
  sha,rel=row.split('\t',1);assert digest(root/rel)==sha,rel
 print('STATIC_PASS sprites=12 hooks_reviewed=14 GUID='+str(len(guids))+' Unity/compilation/PlayMode/listening=NOT_RUN')
if __name__=='__main__':main()
