#!/usr/bin/env python3
"""Validador estático de solo lectura. No compila C#, ejecuta Unity ni certifica gameplay."""
import argparse,collections,hashlib,json,math,pathlib,re,struct,sys,xml.etree.ElementTree as ET
TAGS={'always','firstRescue','foundryRestored','clue','research'}
CONTRACT={'h09.fundicion.valvula':'valve','h09.fundicion.rele':'relay','h09.fundicion.compuerta':'gate'}
sha=lambda path:hashlib.sha256(path.read_bytes()).hexdigest()
def main():
 ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--project');ap.add_argument('--inventory');ap.add_argument('--output');a=ap.parse_args()
 root=pathlib.Path(a.project).resolve()/'Assets/NoSpark/H09Content' if a.project else pathlib.Path(__file__).resolve().parents[1]
 project=root.parents[2];assets=root/'Resources/NoSpark/H09Foundry';errors=[];notes=[]
 def check(ok,reason):
  if not ok:errors.append(reason)
 def load(path):
  try:return json.loads(path.read_text(encoding='utf-8-sig'))
  except (OSError,ValueError) as ex:errors.append(str(ex));return {}
 catalog=load(root/'Data/Fundicion_H09.json');layout=load(assets/'Foundry_Layout.json')
 check(catalog.get('version')==1 and layout.get('version')==1,'Versión de catálogo/plano incompatible.')
 spots=catalog.get('hotspots',[]);mechanisms=catalog.get('mechanisms',[]);items=layout.get('items',[])
 check(len(spots)>=10,'Faltan hotspots.');check(sum(h.get('requires')=='always' for h in spots)>=10,'Faltan diez observaciones iniciales.')
 check(len(mechanisms)==3 and {m.get('id'):m.get('kind') for m in mechanisms}==CONTRACT,'Contrato de tres mecanismos incorrecto.')
 ids=set()
 for target in spots+mechanisms:
  identity=target.get('id');check(isinstance(identity,str) and identity.startswith('h09.fundicion.') and identity not in ids,'ID vacío, ajeno o repetido: '+str(identity));ids.add(identity)
  for key,limit in [('x',10),('y',5)]:check(isinstance(target.get(key),(int,float)) and math.isfinite(target[key]) and abs(target[key])<=limit,'Coordenada inválida: '+str(identity))
  if target in spots:
   check(target.get('requires') in TAGS,'Condición ajena a World: '+str(identity))
   check(isinstance(target.get('title'),str) and bool(target['title'].strip()),'Falta título: '+str(identity))
   lines=target.get('lines');check(isinstance(lines,list) and bool(lines) and all(isinstance(s,str) and s.strip() for s in lines),'Texto inválido: '+str(identity))
  else:check(isinstance(target.get('label'),str) and bool(target['label'].strip()),'Etiqueta inválida: '+str(identity))
 check(layout.get('entry')=={'x':-9,'y':-3} and layout.get('exit')=={'x':9,'y':-3},'Accesos incompatibles.')
 names=set();sprite_keys={'valve','relay','relay_lit','gate','gate_lit'};walls=[]
 for item in items:
  name=item.get('name');check(name and name not in names,'Pieza sin nombre o repetida.');names.add(name)
  for k in ['x','y','w','h','solidW','solidH']:
   v=item.get(k,0);check(isinstance(v,(int,float)) and math.isfinite(v),'Valor no finito: '+str(name))
  x,y,w,h=item['x'],item['y'],item['w'],item['h'];sw,sh=item.get('solidW',0),item.get('solidH',0)
  check(sw>=0 and sh>=0 and (sw>0)==(sh>0),'Huella incompleta: '+str(name))
  check(abs(x)+sw/2<=10.0001 and abs(y)+sh/2<=5.0001,'Colisión fuera de límites: '+str(name))
  check(item.get('rotation',0) in [0,90] and item.get('state',0) in [0,1],'Rotación/estado no soportados: '+str(name))
  if sw:
   check(item.get('state',0)==0,'Colisión dependiente de restauración: '+str(name));walls.append((x-sw/2,y-sh/2,x+sw/2,y+sh/2,name))
  key=item.get('sprite')
  if key:
   check(w>0 and h>0 and abs(x)+w/2<=10.0001 and abs(y)+h/2<=5.0001,'Visual fuera de límites: '+str(name));sprite_keys.add(key)
   if item.get('restored'):sprite_keys.add(item['restored'])
  else:check(sw>0,'Pieza sin visual ni colisión: '+str(name))
 for key in sorted(sprite_keys):
  path=assets/(key+'.png');check(path.is_file(),'Falta sprite '+key)
  if path.is_file():
   data=path.read_bytes();check(data[:8]==b'\x89PNG\r\n\x1a\n','PNG inválido: '+key)
   width,height=struct.unpack('>II',data[16:24]);check(width>0 and height>0 and data[25]==6,'PNG no RGBA: '+key)
   meta=pathlib.Path(str(path)+'.meta')
   if meta.is_file():
    text=meta.read_text();check(all(s in text for s in ['spriteMode: 1','spritePixelsToUnits: 32','enableMipMap: 0','filterMode: 0']),'Importador de sprite incorrecto: '+key)
 assembly=load(root/'Runtime/NoSpark.H09Content.asmdef');check(assembly.get('name')=='NoSpark.H09Content' and assembly.get('references')==['NoSpark.Core'],'Ensamblado/depencencias incorrectos.')
 builder=(root/'Runtime/H09FoundryBuilder.cs').read_text();check(bool(re.search(r'public static GameObject Build\(Transform parent, bool foundryRestored\)',builder)),'ABI fuente incorrecta.')
 check('namespace NoSpark.H09Content' in builder,'Namespace incorrecto.')
 runtime='\n'.join(p.read_text() for p in (root/'Runtime').glob('*.cs'))
 for forbidden in ['File.Write','PlayerPrefs','SaveStore','AddComponent<Camera>','AddComponent<AudioListener>','AddComponent<Canvas>','AddComponent<PlayerActor>','AddComponent<OperationDirector>']:
  check(forbidden not in runtime,'Propiedad de servicios violada: '+forbidden)
 all_guids={};own_files=[root]+sorted(root.rglob('*'))
 for path in own_files:
  if path.suffix=='.meta' or '__pycache__' in path.parts:continue
  meta=pathlib.Path(str(path)+'.meta');check(meta.is_file(),'Falta .meta: '+str(path.relative_to(project)))
 for meta in (project/'Assets').rglob('*.meta'):
  match=re.search(r'^guid: ([0-9a-f]{32})$',meta.read_text(errors='replace'),re.M)
  if match:all_guids.setdefault(match[1],[]).append(meta.relative_to(project).as_posix())
 duplicates={g:p for g,p in all_guids.items() if len(p)>1};check(not duplicates,'Colisión de GUID en Assets.')
 for path in root.rglob('*.svg'):ET.parse(path)
 # Core's actual player radius: StageRules.U(10), with PixelsPerUnit=32. No new gameplay value.
 rules=project/'Assets/NoSpark/Core/Runtime/StageRules.cs';actor=project/'Assets/NoSpark/Core/Runtime/PlayerActor.cs'
 if rules.is_file() and actor.is_file():
  check('PixelsPerUnit = 32f' in rules.read_text() and 'Radius => StageRules.U(10)' in actor.read_text(),'Revisar radio real: Core cambió.')
 radius=10/32;step=.125
 # Conservative expanded AABB, not a substitute for the real Unity Physics2D sweep tests.
 def clear(x,y):return all(not (l-radius<x<r+radius and b-radius<y<t+radius) for l,b,r,t,_ in walls)
 route_lengths={}
 for key in ['mainRoute','branchRoute']:
  route=layout.get(key,[]);check(len(route)>=2,'Ruta ausente: '+key);length=0
  for start,end in zip(route,route[1:]):
   distance=math.hypot(end['x']-start['x'],end['y']-start['y']);length+=distance
   n=max(1,math.ceil(distance/.025))
   check(all(clear(start['x']+(end['x']-start['x'])*i/n,start['y']+(end['y']-start['y'])*i/n) for i in range(n+1)),'Tramo obstruido en '+key)
  route_lengths[key]=round(length,3)
 reached=set();queue=collections.deque();start=(-72,-24)
 if clear(-9,-3):reached.add(start);queue.append(start)
 else:errors.append('Entrada bloqueada.')
 while queue:
  x,y=queue.popleft()
  for dx,dy in [(1,0),(-1,0),(0,1),(0,-1)]:
   p=(x+dx,y+dy)
   if p in reached or not (-80<=p[0]<=80 and -40<=p[1]<=40):continue
   if clear(p[0]*step,p[1]*step) and clear((x+p[0])*step/2,(y+p[1])*step/2):reached.add(p);queue.append(p)
 check((72,-24) in reached,'Salida no alcanzable.')
 approaches={}
 def visible(x,y,tx,ty):
  count=max(1,math.ceil(math.hypot(tx-x,ty-y)/.025))
  return all(all(not(l<=x+(tx-x)*i/count<=r and b<=y+(ty-y)*i/count<=t) for l,b,r,t,_ in walls) for i in range(count+1))
 for target in spots+mechanisms:
  x,y=target['x'],target['y'];check(clear(x,y),'Punto interactivo sin espacio para el radio: '+target['id'])
  near=[(nx*step,ny*step) for nx,ny in reached if .1<=math.hypot(nx*step-x,ny*step-y)<1.1]
  approach=next((p for p in sorted(near,key=lambda p:math.dist(p,(x,y))) if visible(*p,x,y)),None)
  check(approach is not None,'Sin acercamiento visible: '+target['id']);approaches[target['id']]=approach
 if a.inventory:
  for row in load(pathlib.Path(a.inventory)).get('files',[]):
   path=project/row['path'];check(path.is_file() and sha(path)==row['sha256'],'Hash distinto: '+row['path'])
 result={'status':'STATIC_FAILED' if errors else 'STATIC_OK_UNITY_PENDING','errors':errors,'hotspots':len(spots),'always_hotspots':sum(h['requires']=='always' for h in spots),'mechanisms':len(mechanisms),'layout_items':len(items),'solid_footprints':len(walls),'referenced_sprites':len(sprite_keys),'player_radius':radius,'grid_step':step,'reachable_nodes':len(reached),'guide_polyline_world_units':route_lengths,'visible_approaches':approaches,'guid_collisions':duplicates,'unity_tests':'NOT_RUN','compilation':'NOT_RUN','notes':['Comprobación geométrica analítica conservadora; no ejecuta Physics2D.','Longitudes de polilínea de guía; no son duración ni recorrido real medido.']}
 text=json.dumps(result,indent=2,ensure_ascii=False)+'\n'
 if a.output:pathlib.Path(a.output).write_text(text)
 print(text,end='');return 2 if errors else 0
if __name__=='__main__':sys.exit(main())
