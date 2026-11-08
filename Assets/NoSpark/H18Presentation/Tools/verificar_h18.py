"""Read-only H18 payload checks, Python 3 standard library. Not Unity tests.
Usage: python verificar_h18.py --project <Unity project>
"""
import argparse,hashlib,json,struct,zlib,wave,re,math,array,sys
from pathlib import Path

def main():
 p=argparse.ArgumentParser();p.add_argument('--project',type=Path,required=True);a=p.parse_args();root=a.project.resolve()
 V=root/'Assets/NoSpark/H18Presentation';A=root/'Assets/NoSpark/H18Audio'
 visual=json.loads((V/'Catalogo_Visual_H18.json').read_text(encoding='utf-8'))['assets'];audio=json.loads((A/'Catalogo_Audio_H18.json').read_text(encoding='utf-8'))['clips']
 assert len(visual)>=48 and len(audio)==24
 ids=set()
 for e in visual:
  assert e['id'] not in ids;ids.add(e['id']);name=Path(e['path']);assert not name.is_absolute() and '..' not in name.parts
  b=(root/name).read_bytes();assert b[:8]==b'\x89PNG\r\n\x1a\n';i=8;compressed=b''
  while i<len(b):
   size=struct.unpack('>I',b[i:i+4])[0];tag=b[i+4:i+8];data=b[i+8:i+8+size];crc=struct.unpack('>I',b[i+8+size:i+12+size])[0]
   assert zlib.crc32(tag+data)&0xffffffff==crc
   if tag==b'IHDR':
    w,h,depth,color,_,_,interlace=struct.unpack('>IIBBBBB',data);assert [w,h]==e['dimensions'] and depth==8 and color==6 and interlace==0
   if tag==b'IDAT':compressed+=data
   i+=12+size
  assert len(zlib.decompress(compressed))==h*(w*4+1)
  meta=Path(str(root/name)+'.meta').read_text();assert 'TextureImporter:' in meta and e['guid'] in meta and 'enableMipMap: 0' in meta
 for e in audio:
  f=root/e['path'];assert hashlib.sha256(f.read_bytes()).hexdigest()==e['sha256']
  with wave.open(str(f)) as w:
   assert (w.getnchannels(),w.getsampwidth(),w.getframerate(),w.getcomptype())==(1,2,44100,'NONE')
   samples=array.array('h',w.readframes(w.getnframes()))
   if sys.byteorder!='little':samples.byteswap()
  assert samples and max(abs(x) for x in samples)<29205
  assert abs(sum(samples)/len(samples)/32768)<.0001
  assert 'AudioImporter:' in Path(str(f)+'.meta').read_text()
 guids={}
 for f in (root/'Assets').rglob('*.meta'):
  m=re.search(r'^guid:\s*([0-9a-fA-F]{32})\s*$',f.read_text(errors='replace'),re.M);assert m,f
  g=m[1].lower();assert g not in guids,(f,guids.get(g));guids[g]=f
 for scope in [V,A]:
  for f in [scope]+list(scope.rglob('*')):
   if f.name.endswith('.meta'):assert Path(str(f)[:-5]).exists()
   else:assert Path(str(f)+'.meta').is_file(),f
 print('STATIC_PASS sprites='+str(len(visual))+' WAV='+str(len(audio))+' global_GUID='+str(len(guids))+' Unity=NOT_RUN listening=NOT_RUN')
if __name__=='__main__':main()
