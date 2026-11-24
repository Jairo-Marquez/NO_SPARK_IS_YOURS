"""Auditor estático Renacimiento. No modifica Assets. Ver GUIA_AUTOMATIZACION.md."""
from pathlib import Path
import argparse,collections,json,re,sys,time
from forja_common import project_root,files,directories,digest,text,envelope,emit,evidence_input
PREFIX='NoSpark.Renacimiento.'
EXPECTED={'Domain':[],'Persistence':[PREFIX+'Domain'],'Runtime':[PREFIX+'Domain',PREFIX+'Persistence','Unity.InputSystem'],'Editor':[PREFIX+'Domain',PREFIX+'Runtime'],'Tests':[PREFIX+'Domain',PREFIX+'Persistence',PREFIX+'Runtime','Unity.InputSystem']}
GUID=re.compile(r'\bguid:\s*([a-fA-F0-9]{32})\b')
HIST=re.compile(r'NoSpark\.(?:H(?:0[89]|1\d|2\d)|Core|CinematicMenu)\b|Assets/NoSpark/(?:H(?:0[89]|1\d|2\d)|Core|CinematicMenu)(?:/|\b)|\bStageASession\b')
SERIAL={'.unity','.prefab','.asset','.mat','.controller','.anim','.meta','.rendertexture','.spriteatlas','.inputactions'}
def strip_comments(s):
 return re.sub(r'"(?:\\.|[^"\\])*"|//[^\n]*|/\*.*?\*/',lambda m:'' if m[0].startswith('/') else m[0],s,flags=re.S)
def audit(root,reference_evidence=None):
 started=time.perf_counter();errors=[];pending=[]
 def fail(code,path,detail):errors.append(dict(code=code,path=str(path),detail=detail))
 if not re.search(r'm_EditorVersion: 6000\.5\.5f1\b',text(root/'ProjectSettings/ProjectVersion.txt')):fail('UNITY_VERSION','ProjectVersion.txt','Expected6000.5.5f1')
 assetfiles=list(files(root/'Assets'));guids=collections.defaultdict(list);inventory=[];texts={}
 for f in assetfiles:
  rel=f.relative_to(root).as_posix()
  if f.suffix=='.meta':
   target=Path(str(f)[:-5]);m=re.search(r'^guid:\s*([0-9a-fA-F]{32})\s*$',text(f),re.M)
   if not target.exists():fail('ORPHAN_META',rel,'Target absent')
   if not m:fail('INVALID_META_GUID',rel,'Root GUID missing/invalid')
   else:guids[m[1].lower()].append(target.relative_to(root).as_posix())
  else:
   if not Path(str(f)+'.meta').is_file():fail('MISSING_META',rel,'Asset without meta')
   inventory.append(dict(path=rel,bytes=f.stat().st_size,sha256=digest(f),category='resource' if '/Resources/' in rel else 'test' if '/Tests/' in rel else 'editor' if '/Editor/' in rel else 'other'))
  if f.suffix in SERIAL|{'.asmdef','.asmref','.cs'}:
   try:texts[rel]=text(f)
   except UnicodeError:pending.append(dict(code='BINARY_NOT_PARSED',path=rel))
 for d in directories(root/'Assets'):
  if not Path(str(d)+'.meta').is_file():fail('MISSING_DIRECTORY_META',d.relative_to(root),'Folder without meta')
 for g,paths in guids.items():
  if len(paths)>1:fail('DUPLICATE_GUID',g,paths)
 assemblies={};asm_guids={}
 for rel,s in texts.items():
  if not rel.endswith('.asmdef'):continue
  try:
   data=json.loads(s);name=data['name']
   if name in assemblies:fail('DUPLICATE_ASSEMBLY',rel,name)
   assemblies[name]=dict(path=rel,**data)
   for g,paths in guids.items():
    if rel in paths:asm_guids[g]=name
  except (ValueError,KeyError,TypeError) as e:fail('INVALID_ASMDEF',rel,str(e))
 if set(assemblies)!={PREFIX+n for n in EXPECTED}:fail('ASSEMBLY_SET','Assets',sorted(assemblies))
 for short,refs in EXPECTED.items():
  a=assemblies.get(PREFIX+short)
  if not a:continue
  actual=[asm_guids.get(r[5:].lower(),r) if r.startswith('GUID:') else r for r in a.get('references',[])]
  if set(actual)!=set(refs):fail('INVALID_DEPENDENCY',a['path'],dict(expected=refs,actual=actual))
  if a.get('autoReferenced') is not False:fail('AUTO_REFERENCED',a['path'],'Expected false')
  if short in ['Domain','Persistence'] and a.get('noEngineReferences') is not True:fail('ENGINE_BOUNDARY',a['path'],'Engine forbidden')
  if short in ['Editor','Tests'] and a.get('includePlatforms')!=['Editor']:fail('EDITOR_BOUNDARY',a['path'],'Editor only')
  if short=='Tests' and 'TestAssemblies' not in a.get('optionalUnityReferences',[]):fail('TEST_ASSEMBLY',a['path'],'TestAssemblies required')
 lexical=[];runtime_editor=[]
 for rel,s in texts.items():
  if not rel.endswith('.cs'):continue
  clean=strip_comments(s);code=re.sub(r'"(?:\\.|[^"\\])*"','""',clean)
  lexical += [dict(path=rel,term=m[0],kind='lexical; not resolved dependency') for m in HIST.finditer(clean)]
  if any('/'+n+'/' in rel for n in ['Domain','Persistence']) and re.search(r'\bUnity(?:Engine|Editor)\b',code):fail('ENGINE_USAGE',rel,'Engine namespace in non-engine layer')
  if '/Runtime/' in rel:
   player=re.sub(r'#if UNITY_EDITOR\s*\n.*?#else\s*\n(.*?)#endif',lambda m:m[1],code,flags=re.S)
   player=re.sub(r'#if UNITY_EDITOR\s*\n.*?#endif','',player,flags=re.S)
   if re.search(r'\bUnityEditor\b',player):fail('RUNTIME_EDITOR_USAGE',rel,'UnityEditor outside recognized guard')
   if 'UnityEditor' in code:runtime_editor.append(dict(path=rel,guarded='UnityEditor' not in player))
  if re.search(r'\busing\s+NoSpark\.(?:H(?:0[89]|1\d|2\d)|Core|CinematicMenu)\b',code):fail('HISTORICAL_DEPENDENCY',rel,'Archived namespace import')
 documentation_mentions=[]
 for f in files(root/'Documentation'):
  if f.suffix.lower() in ['.md','.txt']:
   hits=HIST.findall(text(f))
   if hits:documentation_mentions.append(dict(path=f.relative_to(root).as_posix(),count=len(hits),classification='historical_documentation_not_error'))
 serialized=[]
 for f in files(root/'ProjectSettings'):
  if f.suffix=='.asset':texts[f.relative_to(root).as_posix()]=text(f)
 for rel,s in texts.items():
  if Path(rel).suffix not in SERIAL:continue
  for g in sorted(set(GUID.findall(s))):
   g=g.lower()
   if g in guids:state='resolved_local_guid'
   elif g.startswith('0000000000000000'):state='builtin_candidate'
   else:state='unresolved_external_or_missing';pending.append(dict(code='SERIALIZED_UNRESOLVED',path=rel,guid=g))
   serialized.append(dict(path=rel,guid=g,state=state))
 resources=collections.defaultdict(list)
 for row in inventory:
  if '/Resources/' in row['path']:
   key=str(Path(row['path'].split('/Resources/',1)[1]).with_suffix('')).replace('\\','/');resources[key].append(row['path'])
 for key,paths in resources.items():
  if len(paths)>1:fail('AMBIGUOUS_RESOURCE',key,paths)
 keys=[];dynamic=[]
 for rel,s in texts.items():
  if '/Runtime/' not in rel or not rel.endswith('.cs'):continue
  s=strip_comments(s)
  for m in re.finditer(r'"(NoSpark/Renacimiento/[^"\n]+)"',s):
   key=m[1]
   if key.endswith('/'):
    tail=s[m.end():].split(';',1)[0];suffixes=re.findall(r'"([^"/]+)"',tail) if tail.lstrip().startswith('+') else []
    dynamic.append(dict(path=rel,prefix=key,suffixes=suffixes,kind='bounded_literal_ternary' if suffixes else 'unresolved'))
    if not suffixes:pending.append(dict(code='DYNAMIC_UNRESOLVED',path=rel,key=key))
    for suffix in suffixes:
     full=key+suffix;keys.append(dict(path=rel,key=full,kind='dynamic_literal_branch',exists=full in resources))
     if full not in resources:fail('MISSING_RESOURCE_KEY',rel,full)
   else:
    keys.append(dict(path=rel,key=key,kind='literal_candidate',exists=key in resources))
    if key not in resources:fail('MISSING_RESOURCE_KEY',rel,key)
  for key in re.findall(r'Resources\.Load(?:<[^>]+>)?\s*\(\s*"([^"\n]+)"\s*\)',s):
   if key not in resources:fail('MISSING_RESOURCE_KEY',rel,key)
 scene_rows=re.findall(r'- enabled: (\d)\s+path: ([^\r\n]+)\s+guid: ([0-9a-f]{32})',text(root/'ProjectSettings/EditorBuildSettings.asset'))
 enabled=[path for en,path,g in scene_rows if en=='1'];expected=['Assets/NoSpark/Renacimiento/Scenes/R04_Menu.unity','Assets/NoSpark/Renacimiento/Scenes/R01_NuevoNucleo.unity']
 if enabled!=expected:fail('ENTRY_SCENES','EditorBuildSettings',enabled)
 for en,path,g in scene_rows:
  if not (root/path).is_file() or path not in guids.get(g,[]):fail('SCENE_REFERENCE',path,g)
 constants={}
 for rel,s in texts.items():
  if '/Domain/' not in rel or not rel.endswith('.cs'):continue
  for block in re.findall(r'const string\s+([^;]+);',s):
   for key,value in re.findall(r'(\w+)\s*=\s*"([^"]+)"',block):constants[key]=value
 graph=texts.get('Assets/NoSpark/Renacimiento/Domain/WorldGraph.cs','')
 def resolve(s):return s[1:-1] if s.startswith('"') else constants.get(s.split('.')[-1])
 spaces=[resolve(x) for x in re.findall(r'new SpaceDefinition\(([^,]+),',graph)]
 edges=[dict(id=a,source=resolve(b),target=resolve(c)) for a,b,c in re.findall(r'new Connection\("([^"]+)",([^,]+),([^,]+),',graph)]
 if not spaces or len(edges)!=len(re.findall(r'new Connection\(',graph)) or None in spaces:pending.append(dict(code='GRAPH_GRAMMAR_UNRESOLVED'))
 else:
  if len(spaces)!=len(set(spaces)) or len(edges)!=len({e['id'] for e in edges}):fail('CONTENT_DUPLICATE_ID','WorldGraph','IDs duplicate')
  for e in edges:
   if e['source'] not in spaces or e['target'] not in spaces:fail('CONTENT_TARGET','WorldGraph',e)
   if not any(b['source']==e['target'] and b['target']==e['source'] for b in edges):fail('CONTENT_RETURN','WorldGraph',e)
  reached={spaces[0]}
  for _ in spaces:
   for e in edges:
    if e['source'] in reached:reached.add(e['target'])
  if reached!=set(spaces):fail('CONTENT_DISCONNECTED','WorldGraph',sorted(reached))
 contrast=None
 if reference_evidence:
  evidence=evidence_input(reference_evidence);snapshot=json.loads(text(evidence))
  if snapshot.get('schema')!='forja.references/1' or snapshot.get('project')!=str(root):raise ValueError('Reference evidence schema/project mismatch')
  required={r['path'] for r in serialized if r['state']=='unresolved_external_or_missing'}|{'Packages/manifest.json','Packages/packages-lock.json','ProjectSettings/ProjectVersion.txt'}
  hashes=snapshot.get('input_hashes',{})
  if set(hashes)!=required:raise ValueError('Reference evidence scope mismatch')
  for rel,value in hashes.items():
   if digest(root/rel)!=value:raise ValueError('Stale reference evidence: '+rel)
  mappings=snapshot.get('mappings',{});unknown={r['guid'] for r in serialized if r['state']=='unresolved_external_or_missing'}
  if set(mappings)!=unknown:raise ValueError('Reference evidence GUID set mismatch')
  for row in serialized:
   if row['state']=='unresolved_external_or_missing':
    mapped=mappings[row['guid']]
    if not isinstance(mapped,dict) or mapped.get('classification') not in {'package_or_engine','obsolete_demonstrated','unresolved','really_missing','external_identified','valid_local'}:raise ValueError('Invalid reference classification')
    row['contrast']=mapped
  # Preserve unresolved/static findings. An external classification is not permission to repair or an automatic PASS.
  contrast=dict(path=str(evidence),sha256=digest(evidence),classifications=dict(collections.Counter(x['classification'] for x in mappings.values())),source='Explicit AssetDatabase/GetDependencies snapshot; static pending retained')
 report=envelope('audit-assets',str(root),'FAIL' if errors else 'NO_VERDICT' if pending else 'PASS',errors,['Static subset; no import/compile/runtime proof. Unresolved GUID can be package-owned. Never infer deletion safety.','C# lexical subset; unlock conditions/dynamic calls need validation. Renderer2D diagnosis is separate; static pending retained.'])
 report.update(inventory=inventory,assemblies=assemblies,serialized_references=serialized,pending=pending,resource_keys=keys,resources=dict(resources),dynamic_expressions=dynamic,archived_lexical=lexical,historical_documentation=documentation_mentions,runtime_editor_guards=runtime_editor,scenes=enabled,content=dict(spaces=spaces,edges=edges),counts=dict(assets=len(inventory),assemblies=len(assemblies),resources=len(resources),errors=len(errors),pending=len(pending)),elapsed_seconds=time.perf_counter()-started)
 report['reference_contrast']=contrast
 return report
def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--project',required=True);p.add_argument('--synthetic',action='store_true');p.add_argument('--output',required=True);p.add_argument('--reference-evidence');a=p.parse_args()
 try:return emit(audit(project_root(a.project,a.synthetic),a.reference_evidence),a.output)
 except (ValueError,OSError,KeyError,TypeError) as e:print(json.dumps(envelope('audit-assets',str(a.project),'BLOCKED',[str(e)])));return 2
if __name__=='__main__':sys.exit(main())
