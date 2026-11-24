"""Comandos acotados FORJA: preflight, select-tests, unity-query, summarize, manifest, verify, build-plan."""
from pathlib import Path
import sys,argparse,json,subprocess,os,time,re,xml.etree.ElementTree as ET
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'audit'))
from forja_common import *

PHASE1=Path('D:/Unity/Codex-Optimizacion/fase1-20261111/evidence-summary.py')
TESTS={'combat':['DomainTests','SelectionRegressionTests'], 'persistence':['PersistenceTests','PersistenceValidationTests'], 'world':['WorldTests','WorldRuntimeTests'], 'presentation':['R04Tests','R04InputTests'], 'input':['R04InputTests','SelectionRegressionTests'], 'lifecycle':['RuntimeTests','WorldRuntimeTests'], 'tools':[],'documentation':[]}
KNOWN='NoSpark.Renacimiento.Tests.RuntimeTests.NewCompositionGate'
PURE_TEST='NoSpark.Renacimiento.Tests.WorldTests.GraphIsUniqueConnectedAndReciprocal'

def emit_recorded(report,detail=False):
 if detail:return emit(report)
 short={k:report[k] for k in ['tool','version','run_id','result','scope','failures','limitations']}
 short.update(full_evidence_path=report['full_evidence_path'],full_result_sha256=digest(Path(report['full_evidence_path'])/'result.json'))
 print(json.dumps(short,ensure_ascii=True));return CODES[report['result']]

def preflight(root):
 lock=json.loads(text(root/'Packages/packages-lock.json'))['dependencies'];v=text(root/'ProjectSettings/ProjectVersion.txt').strip()
 rows={name:lock.get(name,{}).get('version') for name in ['com.unity.pipeline','com.unity.2d.aseprite','com.unity.test-framework']}
 r=envelope('forja.preflight',str(root),'PASS' if '6000.5.5f1' in v and all(rows.values()) else 'FAIL',limitations=['File preflight only; no build/license/compile verdict.'])
 r.update(unity_version_file=v,packages=rows,python=sys.version.split()[0],editor_present=Path('E:/Unity/Editor/Unity.exe').is_file());return r

def select_tests(root,scopes):
 names=sorted(set(t for scope in scopes for t in TESTS[scope]));source=root/'Assets/NoSpark/Renacimiento/Tests/Editor';missing=[n for n in names if not (source/(n+'.cs')).is_file()]
 r=envelope('forja.select-tests',scopes,'FAIL' if missing else 'PASS',missing,['Selection only; no Git, no run. Filters are partial coverage; storage/Play must be reviewed before executing.'])
 r.update(filters=['NoSpark.Renacimiento.Tests.'+n for n in names],known_failure=KNOWN,known_failure_in_selection='RuntimeTests' in names,known_failure_excluded_silently=False,source_hashes={n:digest(source/(n+'.cs')) for n in names if (source/(n+'.cs')).is_file()},game_tests_needed=bool(names),tool_tests='External synthetic cases for tools scope')
 return r

def unity_query(root,query,output):
 # Deliberately no eval, arbitrary argument passthrough or mutation switches.
 commands={'status':['command','editor','status'], 'schema-test':['command','--query','test run'], 'schema-build':['command','--query','build'], 'schema-scene':['command','--query','scene list'], 'schema-console':['command','--query','console']}
 dest=output_new(output,directory=True);args=['unity']+commands[query]+['--project-path',str(root),'--format','json'];env=os.environ.copy();env['UNITY_NO_UPDATE_CHECK']='1';env['UNITY_NO_AGENT_HINTS']='1';started=time.perf_counter()
 try:
  z=subprocess.run(args,capture_output=True,timeout=35,env=env);out=z.stdout;err=z.stderr;code=z.returncode
 except subprocess.TimeoutExpired as e:out=e.stdout or b'';err=e.stderr or b'';code=None
 (dest/'stdout.txt').write_bytes(out);(dest/'stderr.txt').write_bytes(err)
 data=None
 try:data=json.loads(out.decode('utf-8-sig'))
 except (UnicodeError,ValueError):pass
 status='PASS' if code==0 and isinstance(data,dict) and data.get('success') is True else 'BLOCKED'
 r=envelope('forja.unity-query',query,status,[] if status=='PASS' else ['See original streams; no retry or repair'],['Query success is not compile/test/build success.'])
 r.update(command=args,exit_code=code,elapsed_seconds=time.perf_counter()-started,stdout_bytes=len(out),stderr_bytes=len(err),full_evidence_path=str(dest),stdout_sha256=digest(dest/'stdout.txt'),stderr_sha256=digest(dest/'stderr.txt'),notifications=data.get('notifications',[]) if data else [],errors=data.get('errors',[]) if data else [])
 write_json(dest/'result.json',r);return r

def nunit_check(source):
 try:
  raw=text(source)
  if re.search(r'<!DOCTYPE|<!ENTITY',raw,re.I):return 'NO_VERDICT',['DTD/entities not accepted'],{}
  doc=ET.fromstring(raw)
 except (ET.ParseError,OSError) as e:return 'NO_VERDICT',[str(e)],{}
 if doc.tag!='test-run':return 'NO_VERDICT',['Missing test-run'],{}
 try:counts={n:int(doc.attrib[n]) for n in ['total','passed','failed','skipped','inconclusive']}
 except (KeyError,ValueError):return 'NO_VERDICT',['Missing/invalid NUnit counters'],{}
 cases=list(doc.iter('test-case'));case_counts={n:sum(c.get('result')==label for c in cases) for n,label in [('passed','Passed'),('failed','Failed'),('skipped','Skipped'),('inconclusive','Inconclusive')]}
 failures=[c.get('fullname',c.get('name','?')) for c in cases if c.get('result')=='Failed']
 try:
  start=datetime.datetime.fromisoformat(doc.attrib['start-time'].replace('Z','+00:00'));end=datetime.datetime.fromisoformat(doc.attrib['end-time'].replace('Z','+00:00'));dates=end>=start
 except (KeyError,ValueError,TypeError):dates=False
 complete=dates and all(n>=0 for n in counts.values()) and counts['total']>0 and len(cases)==counts['total'] and sum(counts[n] for n in case_counts)==counts['total'] and all(counts[n]==case_counts[n] for n in case_counts)
 if not complete:return 'NO_VERDICT',['Incomplete/inconsistent NUnit; failures still preserved']+failures,dict(counters=counts,actual_cases=len(cases))
 if counts['failed'] or doc.get('result')=='Failed':return 'FAIL',failures,dict(counters=counts,actual_cases=len(cases))
 if counts['passed']==counts['total'] and doc.get('result')=='Passed':return 'PASS',[],dict(counters=counts,actual_cases=len(cases))
 return 'NO_VERDICT',['Skipped/inconclusive/non-passed run'],dict(counters=counts,actual_cases=len(cases))

def summarize(source,kind,output):
 source=evidence_input(source);dest=output_new(output,directory=True);started=time.perf_counter()
 args=[sys.executable,'-B',str(PHASE1),str(source),'--output',str(dest/'phase1-summary.json')]
 z=subprocess.run(args,capture_output=True,timeout=30);(dest/'adapter.stdout.txt').write_bytes(z.stdout);(dest/'adapter.stderr.txt').write_bytes(z.stderr)
 failures=[];extra={};result='NO_VERDICT'
 if kind=='nunit':result,failures,extra=nunit_check(source)
 elif kind in ['compile','console','build']:
  s=text(source)
  # Logs alone only prove observed errors; success must carry a structured terminal result.
  diagnostics=re.findall(r'^.*(?:\berror CS\d+\b|Compilation failed|Build completed with a result of .Failed.|\bException:).*$' ,s,re.M)
  if diagnostics:result='FAIL';failures=diagnostics
  else:
   try:d=json.loads(s)
   except ValueError:d={}
   if isinstance(d,dict) and d.get('schema')=='forja.evidence/1' and d.get('completed') is True and d.get('exit_code')==0 and d.get('result')=='PASS' and d.get('tool')=='forja.'+kind:result='PASS'
 elif kind in ['integrity','dependencies','audiovisual','performance']:
  try:d=json.loads(text(source))
  except ValueError as e:d={};failures=[str(e)]
  if isinstance(d,dict):
   # A source assertion alone is not verified. Integrity is rechecked, others stay observations.
   if kind=='integrity' and d.get('schema')=='forja.manifest/1':
    check=verify_manifest(source);result=check['result'];failures=check['failures'];extra['verification']=check
   elif kind=='dependencies' and all(isinstance(d.get(k),dict) for k in ['before','after']):
    extra['changed']={k:[d['before'].get(k),d['after'].get(k)] for k in sorted(set(d['before'])|set(d['after'])) if d['before'].get(k)!=d['after'].get(k)};extra['observation']='comparison only, compatibility not certified'
   else:extra['observed_keys']=list(d)[:30]
 if z.returncode not in [0,1,2] or not (dest/'phase1-summary.json').is_file():result='BLOCKED';failures.append('Phase1 adapter did not produce a valid summary')
 else:
  previous=json.loads(text(dest/'phase1-summary.json'));extra['phase1_verdict']=previous.get('verdict')
  if previous.get('verdict')=='FAIL':result='FAIL';failures.append('Original phase1 failure preserved; see complete diagnostic index')
  elif kind=='nunit' and previous.get('verdict')!='PASS' and result=='PASS':result='NO_VERDICT';failures.append('Phase1 completeness checks do not certify this NUnit report')
 r=envelope('forja.summarize',kind,result,failures,['Phase1 adapter preserved and reused. Evidence age/source is not a new game execution. Amplitude/performance observations are not human approval.'])
 r.update(source_path=str(source),source_sha256=digest(source),source_bytes=source.stat().st_size,adapter=str(PHASE1),adapter_sha256=digest(PHASE1),adapter_exit_code=z.returncode,full_evidence_path=str(dest),elapsed_seconds=time.perf_counter()-started,details=extra)
 write_json(dest/'result.json',r);return r

def make_manifest(root,paths):
 entries=[]
 for rel in paths:
  p=no_reparse(root/rel)
  if not p.is_relative_to(root) or any(excluded(x) for x in p.relative_to(root).parts):raise ValueError('Scope path outside project/forbidden')
  if not p.exists():raise ValueError('Scope path absent')
  targets=list(files(p)) if p.is_dir() else [p]
  for f in targets:entries.append(dict(relative=f.relative_to(root).as_posix(),sha256=digest(f),bytes=f.stat().st_size,mtime_ns=f.stat().st_mtime_ns))
 return dict(schema='forja.manifest/1',root=str(root),scope=paths,files=sorted({r['relative']:r for r in entries}.values(),key=lambda r:r['relative']),limits='No Git, cache, saves or cryptographic signature. Preserve manifest hash externally.')

def verify_manifest(source):
 source=evidence_input(source);d=json.loads(text(source));root=evidence_input(d['root']);errors=[]
 if d.get('schema')!='forja.manifest/1' or not isinstance(d.get('files'),list) or not d['files']:raise ValueError('Invalid/empty manifest')
 for rel in d.get('scope',[]):
  p=no_reparse(root/rel)
  if not p.is_relative_to(root) or any(excluded(x) for x in p.relative_to(root).parts):raise ValueError('Scope outside root/forbidden')
 known=set()
 for row in d['files']:
  f=no_reparse(root/row['relative'])
  if not f.is_relative_to(root) or any(excluded(x) for x in f.relative_to(root).parts):raise ValueError('Manifest path outside root/forbidden')
  if row['relative'] in known:errors.append('Duplicate manifest entry: '+row['relative'])
  known.add(row['relative'])
  if not f.is_file() or digest(f)!=row['sha256'] or f.stat().st_size!=row['bytes']:errors.append('Missing/altered: '+row['relative'])
 for rel in d.get('scope',[]):
  p=no_reparse(root/rel)
  if not p.is_relative_to(root):raise ValueError('Scope escapes manifest')
  actual=list(files(p)) if p.is_dir() else [p]
  for f in actual:
   if f.is_file() and f.relative_to(root).as_posix() not in known:errors.append('Unexpected addition: '+f.relative_to(root).as_posix())
 r=envelope('forja.verify',str(source),'FAIL' if errors else 'PASS',errors,['Manifest hashes detect drift against this record, not authenticity if both manifest and content change.'])
 r.update(manifest_sha256=digest(source),checked=len(known));return r

def build_plan(root):
 # Verify identified artifacts and source relevance; never execute a build or inspect saves.
 lab=LAB.parent/'F03.1';manifest=evidence_input(lab/'MANIFIESTO_BUILD.json');d=json.loads(text(manifest));failures=[]
 build=no_reparse(lab/'Builds/WindowsReview')
 for row in d['artifacts']:
  target=no_reparse(build/row['relative'])
  if not target.is_relative_to(build):raise ValueError('Build artifact escapes manifest')
  if not target.is_file() or digest(target)!=row['sha256']:failures.append('Artifact drift: '+row['relative'])
 src=evidence_input(d['source_manifest'])
 if digest(src)!=d['source_manifest_sha256']:failures.append('Source manifest drift')
 drift=[];runtime_drift=[]
 for row in json.loads(text(src))['files']:
  target=no_reparse(root/row['relative'])
  if not target.is_relative_to(root):raise ValueError('Source manifest escape')
  if not target.is_file() or digest(target)!=row['source_sha256']:
   drift.append(row['relative'])
   if '/Tests/' not in row['relative']:runtime_drift.append(row['relative'])
 if d['result']['result']!='Succeeded' or d['backend']!='Mono2x':failures.append('Build not identified as successful Mono')
 r=envelope('forja.build-plan',str(root),'FAIL' if failures else 'NO_VERDICT' if runtime_drift else 'PASS',failures,['Existing build integrity and identified inputs only; not a new build, gameplay verdict or binary reproducibility guarantee. Test-only drift does not enter Player.'])
 r.update(build_manifest=str(manifest),build_manifest_sha256=digest(manifest),artifacts_checked=len(d['artifacts']),backend=d['backend'],source_drift=drift,player_input_drift=runtime_drift,build_generated=False,guide=str(LAB/'GUIA_TRABAJO_CODEX.md'))
 return r

def run_pure_test(root,output,execute,authorization,source_hash):
 if not execute:return envelope('forja.run-pure-test',PURE_TEST,'NO_VERDICT',limitations=['Plan only. --execute, --authorization and inspected --source-sha256 required.'])
 if not authorization or not source_hash:raise ValueError('Explicit authorization record and inspected source hash required')
 auth=evidence_input(authorization)
 if not auth.is_file():raise ValueError('Authorization record absent')
 source=root/'Assets/NoSpark/Renacimiento/Tests/Editor/WorldTests.cs'
 if digest(source)!=source_hash:raise ValueError('Inspected test source drift')
 s=text(source);m=re.search(r'\[Test\]\s+public void GraphIsUniqueConnectedAndReciprocal\(\)\s*\{([^{}]+)\}',s)
 if re.search(r'class\s+WorldTests\s*:',s):raise ValueError('WorldTests now inherits an isolation harness; old pure/no-storage execution contract no longer applies. Use an inspected directed test procedure.')
 expected='Assert.IsTrue(WorldGraph.Validate());Assert.AreEqual(5,WorldGraph.Spaces.Length);Assert.AreEqual(12,WorldGraph.Connections.Length);'
 if not m or re.sub(r'\s+','',m[1])!=expected or re.search(r'\[(?:OneTime)?(?:SetUp|TearDown)\]',s):raise ValueError('Pure test body/setup differs; inspect before extending runner')
 dest=output_new(output,directory=True);before=unity_query(root,'status',dest/'before')
 state=json.loads(text(dest/'before/stdout.txt')).get('data',{}).get('result',{})
 if before['result']!='PASS' or state.get('status')!='ready' or state.get('domainReloadInProgress') is not False or state.get('playMode')!='stopped' or state.get('compiling') is not False:raise ValueError('Editor not ready/stopped for directed test')
 schema=unity_query(root,'schema-test',dest/'schema');d=json.loads(text(dest/'schema/stdout.txt'))
 entry=next((x for x in d.get('data',{}).get('commands',[]) if x.get('command')=='test run'),None)
 if schema['result']!='PASS' or not entry or not {'mode','filter','filter_type','timeout'}.issubset({x['name'] for x in entry['parameters']}):raise ValueError('Live test schema incompatible')
 args=['unity','command','test','run','--project-path',str(root),'--format','json','--','--mode','editor','--filter',PURE_TEST,'--filter_type','testName','--timeout','30']
 env=os.environ.copy();env['UNITY_NO_UPDATE_CHECK']='1';env['UNITY_NO_AGENT_HINTS']='1';started=time.perf_counter()
 try:z=subprocess.run(args,capture_output=True,timeout=40,env=env);out=z.stdout;err=z.stderr;code=z.returncode
 except subprocess.TimeoutExpired as e:out=e.stdout or b'';err=e.stderr or b'';code=None
 (dest/'test.stdout.txt').write_bytes(out);(dest/'test.stderr.txt').write_bytes(err)
 after=unity_query(root,'status',dest/'after');r=envelope('forja.run-pure-test',PURE_TEST,'NO_VERDICT',limitations=['Execution recorded; inspect Pipeline result and XML before verdict. One pure graph test, no fixture/repository/Play in method. Not full suite; known NewCompositionGate remains open.'])
 r.update(command=args,exit_code=code,elapsed_seconds=time.perf_counter()-started,source_sha256=source_hash,authorization_path=str(auth),authorization_sha256=digest(auth),before=before,after=after,full_evidence_path=str(dest),fixture_policy='No storage accessed by selected method; no profiles needed or reused',stdout_sha256=digest(dest/'test.stdout.txt'))
 write_json(dest/'result.json',r);return r

def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--project',default=str(PROJECT));p.add_argument('--detail',action='store_true',help='Full structured result on stdout; original evidence is always retained');sub=p.add_subparsers(dest='command',required=True)
 for name in ['preflight','select-tests','unity-query','summarize','manifest','verify','build-plan','run-pure-test']:
  q=sub.add_parser(name);q.add_argument('--output',required=True)
  if name=='select-tests':q.add_argument('--scope',nargs='+',choices=list(TESTS),required=True)
  if name=='unity-query':q.add_argument('--query',choices=['status','schema-test','schema-build','schema-scene','schema-console'],required=True)
  if name=='summarize':q.add_argument('--input',required=True);q.add_argument('--kind',choices=['nunit','compile','console','integrity','dependencies','audiovisual','performance','build'],required=True)
  if name=='verify':q.add_argument('--input',required=True)
  if name=='manifest':q.add_argument('--paths',nargs='+',required=True);q.add_argument('--execute',action='store_true',help='Explicitly create a new external manifest')
  if name=='run-pure-test':q.add_argument('--execute',action='store_true');q.add_argument('--authorization');q.add_argument('--source-sha256')
 a=p.parse_args()
 try:
  root=project_root(a.project)
  if a.command=='preflight':r=preflight(root)
  elif a.command=='select-tests':r=select_tests(root,a.scope)
  elif a.command=='build-plan':r=build_plan(root)
  elif a.command=='unity-query':return emit_recorded(unity_query(root,a.query,a.output),a.detail)
  elif a.command=='summarize':return emit_recorded(summarize(a.input,a.kind,a.output),a.detail)
  elif a.command=='verify':r=verify_manifest(a.input)
  elif a.command=='run-pure-test':return emit(run_pure_test(root,a.output,a.execute,a.authorization,a.source_sha256))
  elif a.command=='manifest':
   if not a.execute:r=envelope('forja.manifest',a.paths,'NO_VERDICT',limitations=['Dry run. Add --execute to create external manifest. No Unity mutation.'])
   else:
    data=make_manifest(root,a.paths);dest=output_new(a.output);write_json(dest,data);return emit(envelope('forja.manifest',str(dest),'PASS',limitations=['Manifest created; preserve hash '+digest(dest)]))
  return emit(r,a.output)
 except (ValueError,OSError,KeyError,TypeError,subprocess.TimeoutExpired) as e:return emit(envelope('forja.'+a.command,str(a.project),'BLOCKED',[str(e)]))
if __name__=='__main__':sys.exit(main())
