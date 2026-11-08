#!/usr/bin/env python3
"""H19: execute real Unity suites/build without changing settings or rebuilding Library by hand."""
import argparse,hashlib,json,os,platform,re,shutil,subprocess,sys,time,xml.etree.ElementTree as ET
from pathlib import Path
VERSION='6000.5.5f1'
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def config(project):return {p.relative_to(project).as_posix():sha(p) for name in ['Packages','ProjectSettings'] for p in (project/name).rglob('*') if p.is_file()}
def unity_path():
 candidates=[Path(os.environ.get('ProgramFiles','C:/Program Files'))/'Unity/Hub/Editor'/VERSION/'Editor/Unity.exe',Path('/Applications/Unity/Hub/Editor')/VERSION/'Unity.app/Contents/MacOS/Unity',Path.home()/'Unity/Hub/Editor'/VERSION/'Editor/Unity']
 return next((p for p in candidates if p.is_file()),None)
def suite(xml,prefix,minimum):
 root=ET.parse(xml).getroot();cases=root.findall('.//test-case')
 own=[c for c in cases if c.get('fullname','').startswith(prefix)]
 bad=[c.get('fullname',c.get('name')) for c in cases if c.get('result')!='Passed']
 result={'observed':len(cases),'h19_observed':len(own),'not_passed':bad}
 if len(own)<minimum or not cases or bad:raise ValueError('Incomplete/failing suite: '+json.dumps(result))
 return result
def main():
 ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--project',type=Path,required=True);ap.add_argument('--out',type=Path,required=True);ap.add_argument('--unity',type=Path);ap.add_argument('--build-windows',action='store_true');ap.add_argument('--development',action='store_true');ap.add_argument('--timeout',type=int,default=3600);args=ap.parse_args()
 project=args.project.resolve();out=args.out.resolve()
 if out.exists() or out==project or project in out.parents:raise ValueError('--out must be a NEW folder outside the project')
 if 'm_EditorVersion: '+VERSION not in (project/'ProjectSettings/ProjectVersion.txt').read_text():raise ValueError('Wrong project version')
 inventory=json.loads((project/'H19_TEST_INVENTORY.json').read_text());before=config(project);out.mkdir(parents=True)
 result={'utc':time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime()),'editmode':'NOT_RUN','playmode':'NOT_RUN','windows':'NOT_RUN','manual_smoke':'NOT_RUN','performance':'NOT_RUN','macro_approved':False,'host':platform.platform(),'reason':None}
 unity=args.unity or unity_path()
 try:
  if not unity or not unity.is_file():result['reason']='Unity '+VERSION+' executable unavailable';return 3
  version=subprocess.run([str(unity),'-version'],capture_output=True,text=True,timeout=30)
  (out/'unity-version.txt').write_text(version.stdout+version.stderr)
  if not re.search(r'(?<![\w.])'+re.escape(VERSION)+r'(?![\w.])',version.stdout+version.stderr):raise RuntimeError('Cannot verify exact Editor version; project not opened')
  # This runner attaches to an existing project. Close its Editor first; it never deletes Library.
  for mode,key,prefix,minimum in [('EditMode','editmode','NoSpark.H19Gameplay.Tests.H19PersistenceTests',inventory['editmode']),('PlayMode','playmode','NoSpark.H19Gameplay.Tests.H19CampaignTests',inventory['playmode'])]:
   xml=out/(key+'.xml');log=out/(key+'.log')
   cmd=[str(unity),'-batchmode','-projectPath',str(project),'-runTests','-testPlatform',mode,'-testResults',str(xml),'-logFile',str(log)]
   (out/(key+'-command.json')).write_text(json.dumps(cmd,indent=2))
   result[key]='FAIL';code=subprocess.run(cmd,timeout=args.timeout).returncode
   if code or not xml.is_file():raise RuntimeError(mode+' failed or produced no XML; exit='+str(code))
   evidence=suite(xml,prefix,minimum)
   if mode=='EditMode' and evidence['observed']<645+minimum:raise RuntimeError('Global EditMode count below historical baseline plus H19; inspect omitted assemblies')
   result[key]={'status':'PASS',**evidence}
   if before!=config(project):raise RuntimeError('Protected configuration changed; inspect the project, no automatic overwrite')
  if args.build_windows:
   result['windows']='FAIL';destination=out/'WindowsBuild';env=os.environ.copy();env['NOSPARK_H19_BUILD_DIR']=str(destination);env['NOSPARK_H19_DEVELOPMENT']='1' if args.development else '0'
   cmd=[str(unity),'-batchmode','-quit','-projectPath',str(project),'-executeMethod','NoSpark.H19Gameplay.Editor.H19WindowsBuild.Run','-logFile',str(out/'windows-build.log')]
   (out/'windows-command.json').write_text(json.dumps(cmd,indent=2));code=subprocess.run(cmd,timeout=args.timeout,env=env).returncode
   receipt=destination/'H19_BUILD_RESULT.json'
   if code or not receipt.is_file():raise RuntimeError('Build failed or receipt absent')
   data=json.loads(receipt.read_text());exe=Path(data['executable'])
   if data['result']!='Succeeded' or not data['configurationUnchanged'] or not exe.is_file() or sha(exe)!=data['exeSha256']:raise RuntimeError('Build receipt/executable verification failed')
   result['windows']={'status':'PASS_BUILD_ONLY','exe_sha256':sha(exe),'launch':'NOT_RUN','manual_smoke':'NOT_RUN'}
  result['reason']='Automated stages complete; manual smoke/performance and direction acceptance remain separate';return 0
 except Exception as ex:
  result['reason']=str(ex);return 2
 finally:
  result['configuration_unchanged']=before==config(project)
  if not result['configuration_unchanged']:result['reason']='Protected configuration changed. '+str(result['reason'])
  (out/'H19_QA_RESULT.json').write_text(json.dumps(result,indent=2))
  if not result['configuration_unchanged']:return 2
if __name__=='__main__':sys.exit(main())
