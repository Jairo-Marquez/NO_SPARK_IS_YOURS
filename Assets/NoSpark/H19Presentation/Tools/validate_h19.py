"""Read-only offline validator. Python 3 standard library.
python validate_h19.py --project <Unity project>
No compilation, listening or Unity test results are implied.
"""
import argparse,json,hashlib,re,struct,zlib,wave,xml.etree.ElementTree as ET
from pathlib import Path

def check(root):
 cat=json.loads((root/'Assets/NoSpark/H19Presentation/Resources/NoSpark/H19Presentation/Catalog.json').read_text())['sprites']
 assert len(cat)==45 and len({e['id'] for e in cat})==45
 for e in cat:
  p=Path(e['path']);assert not p.is_absolute() and '..' not in p.parts
  raw=(root/p).read_bytes();assert raw[:8]==b'\x89PNG\r\n\x1a\n';offset=8;data=b''
  while offset<len(raw):
   n=struct.unpack('>I',raw[offset:offset+4])[0];tag=raw[offset+4:offset+8];block=raw[offset+8:offset+8+n];crc=struct.unpack('>I',raw[offset+8+n:offset+12+n])[0]
   assert zlib.crc32(tag+block)&0xffffffff==crc
   if tag==b'IHDR':
    w,h,depth,kind,_,_,interlace=struct.unpack('>IIBBBBB',block);assert [w,h]==e['dimensions'] and depth==8 and kind==6 and interlace==0
   if tag==b'IDAT':data+=block
   offset+=12+n
  assert len(zlib.decompress(data))==h*(w*4+1)
  tree=ET.parse(root/e['source']);assert not any(k.endswith('href') for node in tree.iter() for k in node.attrib)
  meta=Path(str(root/p)+'.meta').read_text();assert e['guid'] in meta and 'TextureImporter:' in meta
 actors=json.loads((root/'H19_ACTOR_MATRIX.json').read_text());assert len(actors)==21
 audio=json.loads((root/'H19_AUDIO_MAP.json').read_text());assert len(audio)==24
 for e in audio:
  p=root/e['path'];assert hashlib.sha256(p.read_bytes()).hexdigest()==e['sha256']
  with wave.open(str(p)) as w:assert (w.getnchannels(),w.getsampwidth(),w.getframerate(),w.getcomptype())==(1,2,44100,'NONE')
  assert 'H18AudioPresenter' in e['consumer']
 presets=list((root/'Assets/NoSpark/H19Presentation/Resources/NoSpark/H19Presentation/Presets').glob('*.asset'));assert len(presets)==12
 guids={}
 for p in (root/'Assets').rglob('*.meta'):
  m=re.search(r'^guid:\s*([0-9a-fA-F]{32})\s*$',p.read_text(errors='replace'),re.M);assert m,p
  assert m[1].lower() not in guids,p;guids[m[1].lower()]=p
 for prefix in ['H19Presentation','H19Audio']:
  top=root/'Assets/NoSpark'/prefix
  for p in [top]+list(top.rglob('*')):
   if p.suffix=='.meta':assert Path(str(p)[:-5]).exists(),p
   else:assert Path(str(p)+'.meta').is_file(),p
 allasm={json.loads(p.read_text())['name'] for p in (root/'Assets').rglob('*.asmdef')}
 for prefix in ['H19Presentation','H19Audio']:
  for p in (root/'Assets/NoSpark'/prefix).rglob('*.asmdef'):
   assert all(x in allasm for x in json.loads(p.read_text()).get('references',[])),p
 for row in (root/'H19_MODIFICADOS.tsv').read_text().splitlines()[1:]:
  rel,old,new,*_=row.split('\t');assert hashlib.sha256((root/rel).read_bytes()).hexdigest()==new
 print('STATIC_PASS sprites=45 actor_cells=21 presets=12 H18_WAV=24 GUID='+str(len(guids))+' Unity=NOT_RUN compilation=NOT_RUN listening=NOT_RUN')
if __name__=='__main__':
 a=argparse.ArgumentParser();a.add_argument('--project',type=Path,required=True);args=a.parse_args();check(args.project.resolve())
