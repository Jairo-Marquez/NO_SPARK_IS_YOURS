#!/usr/bin/env python3
"""Real H21–H24 QA on the existing Windows project only. No installation or copy."""
import argparse,hashlib,json,os,re,subprocess,sys,xml.etree.ElementTree as ET
from pathlib import Path
VERSION='6000.5.5f1';BASE='47003d784f210a01f575e9aaa24481c3c0d93908'
DEST=Path(r'D:\Unity\NO SPARK IS YOURS')
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def config(project):return {str(f.relative_to(project)):sha(f) for folder in ['Packages','ProjectSettings','Assets/Settings'] for f in (project/folder).rglob('*') if f.is_file()}
def run():
 ap=argparse.ArgumentParser(description=__doc__)
 ap.add_argument('--project',type=Path,default=DEST,help='Existing Windows project on the H20 base')
 ap.add_argument('--out',type=Path,required=True)
 ap.add_argument('--unity',type=Path)
 ap.add_argument('--build-windows',action='store_true')
 ap.add_argument('--timeout',type=int,default=3600)
 a=ap.parse_args()
 out=a.out.resolve();project=a.project.resolve()
 if out.exists() or out==project or project in out.parents:raise ValueError('Use a new external output directory')
 out.mkdir(parents=True);result={'base_declared':BASE,'git_head':None,'editmode':'NOT_RUN','playmode':'NOT_RUN','windows':'NOT_RUN','visual':'NOT_RUN','manual_smoke':'NOT_RUN','macro_closed':False};before=None;code=3
 try:
  if os.name!='nt':
   result['reason']='This environment is not Windows. Unity project QA was not run.'
   return 3
  if not (project/'ProjectSettings/ProjectVersion.txt').is_file():
   result['reason']=f'Existing Unity project unavailable: {project}'
   return 3
  before=config(project)
  head=subprocess.run(['git','-C',str(project),'rev-parse','HEAD'],capture_output=True,text=True,timeout=15,check=True).stdout.strip();result['git_head']=head
  if head!=BASE:raise ValueError('Wrong base commit; do not switch or reset user work automatically')
  if 'm_EditorVersion: '+VERSION not in (project/'ProjectSettings/ProjectVersion.txt').read_text():raise ValueError('Wrong Unity project version')
  editor=a.unity or Path(os.environ.get('ProgramFiles','C:/Program Files'))/'Unity/Hub/Editor'/VERSION/'Editor/Unity.exe'
  if not editor.is_file():result['reason']='Unity Editor executable unavailable';return 3
  version=subprocess.run([str(editor),'-version'],capture_output=True,text=True,timeout=30);text=version.stdout+version.stderr;(out/'unity-version.txt').write_text(text)
  if not re.search(r'(?<![\w.])'+re.escape(VERSION)+r'(?![\w.])',text):raise ValueError('Cannot verify exact Editor binary; project not opened')
  inv=json.loads((project/'H21_H24_TEST_INVENTORY.json').read_text())
  for mode,cls in [('EditMode','H21ContractTests'),('PlayMode','H21ActivityTests')]:
   key=mode.lower();xml=out/(key+'.xml');log=out/(key+'.log');result[key]='FAIL'
   cmd=[str(editor),'-batchmode','-projectPath',str(project),'-runTests','-testPlatform',mode,'-testResults',str(xml),'-logFile',str(log)]
   (out/(key+'-command.json')).write_text(json.dumps(cmd,indent=2));proc=subprocess.run(cmd,timeout=a.timeout)
   if proc.returncode or not xml.exists():raise RuntimeError(mode+' failed or produced no XML')
   cases=ET.parse(xml).getroot().findall('.//test-case');own=[c for c in cases if c.get('fullname','').startswith('NoSpark.H21Gameplay.Tests.'+cls)]
   if len(own)<inv[key] or any(c.get('result')!='Passed' for c in cases):raise RuntimeError(mode+' failed or omitted required cases')
   result[key]={'status':'PASS','total':len(cases),'h21':len(own)}
   if config(project)!=before:raise RuntimeError('Protected configuration changed; inspect before continuing')
  if a.build_windows:
   result['windows']='FAIL';dest=out/'WindowsBuild';env=os.environ.copy();env['NOSPARK_H20_BUILD_DIR']=str(dest);env['NOSPARK_H19_DEVELOPMENT']='0'
   cmd=[str(editor),'-batchmode','-quit','-projectPath',str(project),'-executeMethod','NoSpark.H20Gameplay.Editor.H20WindowsBuild.Run','-logFile',str(out/'build.log')]
   (out/'build-command.json').write_text(json.dumps(cmd,indent=2));proc=subprocess.run(cmd,env=env,timeout=a.timeout)
   receipt=dest/'H20_BUILD_RESULT.json'
   if proc.returncode or not receipt.is_file():raise RuntimeError('Build failed or no receipt')
   record=json.loads(receipt.read_text());exe=Path(record['executable'])
   if record['result']!='Succeeded' or not exe.is_file() or sha(exe)!=record['sha256']:raise RuntimeError('Executable hash or builder result invalid')
   result['windows']={'status':'PASS_BUILD_ONLY','base_head':head,'sha256':sha(exe),'launch':'NOT_RUN'}
  result['reason']='Manual/visual gates and blocked activity IDs are separate; no macro approval';code=0
 except Exception as e:result['reason']=str(e);code=2
 finally:
  result['configuration_unchanged']=None if before is None else config(project)==before
  (out/'H21_H24_QA_RESULT.json').write_text(json.dumps(result,indent=2))
  if result['configuration_unchanged'] is False:return 2
 return code
if __name__=='__main__':sys.exit(run())
