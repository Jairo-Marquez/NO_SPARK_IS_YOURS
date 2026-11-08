"""Static delivery checks, not C# compilation or a Unity test."""
from pathlib import Path
import hashlib,json,re
root=Path(__file__).resolve().parents[4]
base={}
for line in (root/'H17_ENCARGO/MANIFEST_BASE_SHA256.tsv').read_text().splitlines()[1:]:
 digest,path=line.split('\t',1);base[path]=digest
allowed={'ProjectSettings/EditorBuildSettings.asset','Assets/NoSpark/H14Gameplay/Runtime/CampaignView.cs',
 'Assets/NoSpark/World/Runtime/TramaRefuge.cs','Assets/NoSpark/Operation/Runtime/OperationDirector.cs'}
modified=[]
for rel,digest in base.items():
 p=root/rel;assert p.is_file(),rel
 if hashlib.sha256(p.read_bytes()).hexdigest()!=digest:modified.append(rel)
assert set(modified)==allowed,modified
assets=root/'Assets';guids={}
for p in assets.rglob('*.meta'):
 m=re.search(r'^guid:\s*([0-9a-f]{32})\s*$',p.read_text(),re.M);assert m,p
 assert m[1] not in guids,(p,guids.get(m[1]));guids[m[1]]=p
for p in (assets/'NoSpark/H17Gameplay').rglob('*'):
 if not p.name.endswith('.meta'):assert Path(str(p)+'.meta').is_file(),p
settings=(root/'ProjectSettings/EditorBuildSettings.asset').read_text()
scenes=re.findall(r'    path: (.+)',settings)
assert scenes==['Assets/NoSpark/H17Gameplay/Scenes/NoSpark_H17_Inicio.unity','Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity']
for path,guid in re.findall(r'    path: (.+)\n    guid: (\w+)',settings):assert guids[guid]==root/(path+'.meta')
assert 'com.unity.dt.app-ui: {fileID: 11400000, guid: 1b1c20d82303e4b5781c3ef50ac1449f, type: 2}' in settings
assert 'com.unity.input.settings.actions: {fileID: -944628639613478452, guid: 2bcd2660ca9b64942af0de543d8d7100, type: 3}' in settings
scene=(root/scenes[0]).read_text()
for guid in re.findall(r'm_Script:.*guid: (\w+)',scene):assert guids[guid].name=='AlphaApplication.cs.meta'
# Lexical structure only. This cannot resolve C# names, overloads or Unity behavior.
for p in (assets/'NoSpark/H17Gameplay').rglob('*.cs'):
 text=p.read_text();text=re.sub(r'//[^\n]*|/\*.*?\*/|"(?:\\.|[^"\\])*"', '', text,flags=re.S)
 stack=[];pairs={'(':')','[':']','{':'}'}
 for c in text:
  if c in pairs:stack.append(pairs[c])
  elif c in pairs.values():assert stack and stack.pop()==c,p
 assert not stack,p
asm={json.loads(p.read_text())['name'] for p in assets.rglob('*.asmdef')}
for p in (assets/'NoSpark/H17Gameplay').rglob('*.asmdef'):
 for ref in json.loads(p.read_text()).get('references',[]):assert ref in asm or ref=='Unity.InputSystem',ref
runtime='\n'.join(p.read_text() for p in (assets/'NoSpark/H17Gameplay/Runtime').glob('*.cs'))
assert 'using UnityEditor' not in runtime
assert 'DontDestroyOnLoad' not in runtime and 'AddComponent<OperationDirector>' not in runtime
ids=re.findall(r'"([a-z_]+)"',(assets/'NoSpark/H17Gameplay/Runtime/AlphaState.cs').read_text().split('string[] Ids=')[1].split(';')[0])
assert len(ids)==len(set(ids))==17
for id in ids:assert '"'+id+'"' in runtime,id
inherited_tests=[r for r in base if '/Tests/' in r]
assert all(hashlib.sha256((root/r).read_bytes()).hexdigest()==base[r] for r in inherited_tests)
print(json.dumps({'STATIC':'PASS','base_files':len(base),'modified':sorted(modified),'inherited_test_files_preserved':len(inherited_tests),
 'new_nunit_cases':sum(len(re.findall(r'\[Test\]|\[TestCase\(',p.read_text())) for p in (assets/'NoSpark/H17Gameplay/Tests').rglob('*.cs')),
 'new_unitytest_flows':sum(p.read_text().count('[UnityTest]') for p in (assets/'NoSpark/H17Gameplay/Tests').rglob('*.cs')),
 'UNITY':'NOT_RUN','BUILD':'NOT_RUN'},indent=2))
