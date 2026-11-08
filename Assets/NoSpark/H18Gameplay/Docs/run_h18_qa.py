#!/usr/bin/env python3
"""Prepare a fresh, audited test copy and run the installed Unity Editor. Never changes the source project."""
import argparse,csv,hashlib,io,json,os,re,shutil,stat,subprocess,sys,zipfile
from pathlib import Path,PurePosixPath
import xml.etree.ElementTree as ET

VERSION='6000.5.5f1'
def digest(data):return hashlib.sha256(data).hexdigest()
def member_path(name):
 p=PurePosixPath(name)
 if p.is_absolute() or '..' in p.parts or '\\' in name:raise ValueError('Unsafe archive path: '+name)
 parts=p.parts
 if 'Assets' not in parts:return None
 return PurePosixPath(*parts[parts.index('Assets'):]).as_posix()
def payload(path,kind):
 files={};prefix=('Assets/NoSpark/H18Presentation/','Assets/NoSpark/H18Audio/')
 with zipfile.ZipFile(path) as z:
  for info in z.infolist():
   if info.is_dir():continue
   if stat.S_ISLNK(info.external_attr>>16):raise ValueError('Symlinks are not allowed in incrementals')
   rel=member_path(info.filename)
   if not rel:continue
   if kind=='laptop' and not (rel.startswith(prefix) or rel in ['Assets/NoSpark/H18Presentation.meta','Assets/NoSpark/H18Audio.meta']):raise ValueError('LAPTOP scope violation: '+rel)
   if rel in files:raise ValueError('Duplicate ZIP path: '+rel)
   files[rel]=z.read(info)
 if not files:raise ValueError('No Assets payload: '+str(path))
 return files

def inspect_project(project):
 guids={};count=0
 for p in (project/'Assets').rglob('*'):
  if p.is_file() and p.suffix=='.meta':
   m=re.search(rb'^guid:\s*([a-fA-F0-9]{32})\s*$',p.read_bytes(),re.M)
   if not m:raise ValueError('Unreadable GUID: '+str(p))
   guid=m[1].lower()
   if guid in guids:raise ValueError('GUID collision: '+str(p)+' / '+str(guids[guid]))
   guids[guid]=p;count+=1
 for module in ['H18Gameplay','H18Signals','H18Presentation','H18Audio']:
  path=project/'Assets/NoSpark'/module
  if not path.exists():continue
  for p in path.rglob('*'):
   if p.suffix!='.meta' and not Path(str(p)+'.meta').is_file():raise ValueError('Missing .meta: '+str(p))
 return count

def settings(project):
 return {p.relative_to(project).as_posix():digest(p.read_bytes()) for folder in ['ProjectSettings','Packages'] for p in (project/folder).rglob('*') if p.is_file()}
def discover_unity():
 roots=[Path(os.environ.get('ProgramFiles','C:/Program Files'))/'Unity/Hub/Editor'/VERSION/'Editor/Unity.exe',Path('/Applications/Unity/Hub/Editor')/VERSION/'Unity.app/Contents/MacOS/Unity',Path.home()/'Unity/Hub/Editor'/VERSION/'Editor/Unity']
 return next((p for p in roots if p.is_file()),None)

def main():
 ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--base',type=Path,required=True);ap.add_argument('--cellular',type=Path,required=True);ap.add_argument('--laptop',type=Path);ap.add_argument('--unity',type=Path);ap.add_argument('--work',type=Path,required=True);ap.add_argument('--preflight-only',action='store_true');ap.add_argument('--build-windows',action='store_true');ap.add_argument('--timeout',type=int,default=3600);args=ap.parse_args()
 base=args.base.resolve();work=args.work.resolve()
 if work.exists():raise ValueError('--work must be a NEW directory; no files will be overwritten')
 if base==work or base in work.parents:raise ValueError('Test workspace must be outside the source project')
 work.mkdir(parents=True);result={'status':'BLOCKED','unity_tests':'NOT_RUN','windows_build':'NOT_RUN','manual_smoke':'NOT_RUN','h18_closed':False,'work':str(work)}
 try:
  with zipfile.ZipFile(args.cellular) as z:
   sums=[n for n in z.namelist() if n.endswith('/SHA256SUMS.txt')];assert len(sums)==1
   prefix=sums[0].rsplit('/',1)[0]+'/'
   for line in z.read(sums[0]).decode().splitlines():
    sha,rel=line.split('  ',1)
    if digest(z.read(prefix+rel))!=sha:raise ValueError('Incremental manifest mismatch: '+rel)
   manifest=z.read(prefix+'auditoria/06_MANIFEST_BASE_SHA256.tsv').decode();audit=json.loads(z.read(prefix+'auditoria/audit.json'))
  for row in csv.DictReader(io.StringIO(manifest),delimiter='\t'):
   f=base/row['PATH']
   if not f.is_file() or digest(f.read_bytes())!=row['SHA256']:raise ValueError('Base differs: '+row['PATH'])
  if 'm_EditorVersion: '+VERSION not in (base/'ProjectSettings/ProjectVersion.txt').read_text():raise ValueError('Wrong Unity project version')
  cell=payload(args.cellular,'cellular');original={r['PATH']:r['SHA256'] for r in csv.DictReader(io.StringIO(manifest),delimiter='\t')}
  allowed=set(audit['modified_inherited']);assert len(allowed)==16
  actual={rel for rel,data in cell.items() if rel in original and digest(data)!=original[rel]}
  if actual!=allowed:raise ValueError('Inherited modification scope differs from audited list')
  for rel in cell:
   if rel not in original and not rel.startswith(('Assets/NoSpark/H18Gameplay/','Assets/NoSpark/H18Signals/')) and rel not in ['Assets/NoSpark/H18Gameplay.meta','Assets/NoSpark/H18Signals.meta']:raise ValueError('CELULAR scope violation: '+rel)
  lap=payload(args.laptop,'laptop') if args.laptop else {}
  if set(cell)&set(lap):raise ValueError('Overlapping incrementals')
  for rel in lap:
   if rel in original:raise ValueError('LAPTOP attempts to overwrite inherited file: '+rel)
  project=work/'project';shutil.copytree(base,project,ignore=shutil.ignore_patterns('.git','Library','Temp','Logs','obj','UserSettings'))
  before=settings(project)
  for rel,data in {**cell,**lap}.items():
   dst=project/rel;dst.parent.mkdir(parents=True,exist_ok=True);dst.write_bytes(data)
  if settings(project)!=before:raise ValueError('Configuration changed during integration')
  result.update(preflight='PASS_STATIC',base_files_verified=len(original),inherited_modified=len(actual),unique_guids=inspect_project(project),laptop='STAGED' if lap else 'OPTIONAL_ASSETS_ABSENT_USING_FALLBACK')
  if args.preflight_only:result['blockers']=['Unity not invoked: --preflight-only'];result['audiovisual_review']='PENDING' if lap else 'NO_LAPTOP_PACKAGE_FALLBACK_ONLY';return 3
  unity=args.unity or discover_unity()
  if not unity or not unity.is_file():result['blockers']=['Unity '+VERSION+' executable unavailable'];return 3
  if VERSION not in str(unity):raise ValueError('Use the Unity '+VERSION+' executable from its versioned installation folder')
  xml=work/'editmode-results.xml';log=work/'unity-tests.log'
  command=[str(unity),'-batchmode','-projectPath',str(project),'-runTests','-testPlatform','EditMode','-testResults',str(xml),'-logFile',str(log)]
  (work/'command.json').write_text(json.dumps(command,indent=2))
  try:completed=subprocess.run(command,timeout=args.timeout,check=False)
  except subprocess.TimeoutExpired:result.update(unity_tests='INCOMPLETE',blockers=['Unity timeout; inspect log, do not automatically retry']);return 4
  if settings(project)!=before:raise ValueError('Unity modified configuration in the test copy; inspect diff before integration')
  if not xml.is_file():raise ValueError('No NUnit XML; compilation/import/license may have failed. Inspect unity-tests.log')
  tree=ET.parse(xml);cases=tree.findall('.//test-case');h18=[c for c in cases if 'NoSpark.H18Gameplay.Tests.' in c.get('fullname','')]
  failures=[c.get('fullname') for c in cases if c.get('result')!='Passed']
  result.update(unity_exit_code=completed.returncode,tests_found=len(cases),h18_cases_found=len(h18),non_passed=failures)
  if completed.returncode or not cases or len(h18)<audit['editmode_cases_authored']+audit['unitytest_cases_authored'] or failures:result['unity_tests']='FAIL_OR_INCOMPLETE';return 4
  result['unity_tests']='PASS_REPORTED_BY_UNITY'
  if args.build_windows:
   build=work/'WindowsBuild';env=os.environ.copy();env['NOSPARK_H18_BUILD_DIR']=str(build)
   command=[str(unity),'-batchmode','-quit','-projectPath',str(project),'-executeMethod','NoSpark.H18Gameplay.Editor.H18WindowsBuild.Run','-logFile',str(work/'windows-build.log')]
   (work/'build-command.json').write_text(json.dumps(command,indent=2))
   try:completed_build=subprocess.run(command,env=env,timeout=args.timeout,check=False)
   except subprocess.TimeoutExpired:result.update(unity_tests='PASS_REPORTED_BY_UNITY',windows_build='INCOMPLETE',blockers=['Windows build timeout; inspect log before retry']);return 4
   receipt=build/'H18_BUILD_RESULT.json';exe=build/'NO_SPARK_IS_YOURS.exe'
   if completed_build.returncode or not receipt.is_file() or not exe.is_file() or not exe.stat().st_size or json.loads(receipt.read_text()).get('result')!='Succeeded':result.update(unity_tests='PASS_REPORTED_BY_UNITY',windows_build='FAIL_OR_INCOMPLETE');return 4
   if settings(project)!=before:raise ValueError('Build changed configuration in the copy; inspect before integration')
   result['windows_build']='PASS_REPORTED_BY_UNITY'
  result.update(unity_tests='PASS_REPORTED_BY_UNITY',status='AUTOMATED_TESTS_PASSED_NOT_H18_ACCEPTANCE',blockers=([] if args.build_windows else ['Windows build not requested'])+['Manual smoke/audiovisual/balance review pending'])
  return 0
 except Exception as error:result.update(status='ERROR',error=str(error));return 2
 finally:
  (work/'H18_QA_RESULT.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
if __name__=='__main__':
 try:sys.exit(main())
 except Exception as error:print(str(error),file=sys.stderr);sys.exit(2)
