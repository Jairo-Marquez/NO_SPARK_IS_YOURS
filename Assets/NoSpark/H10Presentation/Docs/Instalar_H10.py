#!/usr/bin/env python3
"""Instala solo archivos nuevos H10Presentation. Por defecto verifica sin escribir; no permite forzar conflictos."""
import argparse,hashlib,json,os,pathlib,re,subprocess,zipfile
def sha(data):return hashlib.sha256(data).hexdigest()
def scope(name):
 p=pathlib.PurePosixPath(name)
 return not p.is_absolute() and '..' not in p.parts and '\\' not in name and (name=='Assets/NoSpark/H10Presentation.meta' or name.startswith('Assets/NoSpark/H10Presentation/'))
def main():
 ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--project',required=True);ap.add_argument('--package',required=True);ap.add_argument('--inventory',required=True);ap.add_argument('--install',action='store_true');a=ap.parse_args()
 project=pathlib.Path(a.project).resolve();inventory=json.loads(pathlib.Path(a.inventory).read_text());errors=[];pending=[]
 version=project/'ProjectSettings/ProjectVersion.txt'
 if not version.is_file() or '6000.5.5f1' not in version.read_text():raise SystemExit('Se requiere la raíz del proyecto Unity 6000.5.5f1.')
 with zipfile.ZipFile(a.package) as z:
  if z.testzip():raise SystemExit('ZIP corrupto.')
  rows=inventory['files'];names=z.namelist()
  if len(set(names))!=len(names) or set(names)!={r['path'] for r in rows}:raise SystemExit('Inventario y payload no coinciden.')
  for row in rows:
   name=row['path']
   if not scope(name):raise SystemExit('Ruta ajena a H10Presentation: '+name)
   data=z.read(name)
   if sha(data)!=row['sha256'] or len(data)!=row['bytes']:raise SystemExit('Hash o tamaño incorrecto: '+name)
   dest=project/name
   if any(p.is_symlink() for p in [dest,*dest.parents] if p!=project.parent):raise SystemExit('No se admiten enlaces simbólicos: '+name)
   if dest.exists():
    if not dest.is_file() or sha(dest.read_bytes())!=row['sha256']:errors.append(name+' ya existe con otro contenido; se conserva')
   else:pending.append((dest,data))
  for context in inventory['base_context']:
   path=project/context['path']
   if not path.is_file() or sha(path.read_bytes())!=context['sha256']:errors.append('Base incompatible: '+context['path'])
  if (project/'.git').exists():
   try:
    git=subprocess.run(['git','-C',str(project),'rev-parse','HEAD'],text=True,capture_output=True,check=True)
    if git.stdout.strip()!=inventory['base_commit']:errors.append('HEAD difiere del commit base 40a2245.')
   except (OSError,subprocess.CalledProcessError):errors.append('No se pudo comprobar HEAD con Git.')
  guids={}
  for meta in (project/'Assets').rglob('*.meta'):
   match=re.search(r'^guid: ([0-9a-f]{32})$',meta.read_text(errors='replace'),re.M)
   if match:guids.setdefault(match[1],[]).append(meta.relative_to(project).as_posix())
  for row in rows:
   if row['path'].endswith('.meta'):
    for path in guids.get(row['guid'],[]):
     if path!=row['path']:errors.append('GUID duplicado: '+row['path']+' / '+path)
  if errors:print(json.dumps({'status':'CONFLICT_STOP','errors':errors,'writes':0},indent=2,ensure_ascii=False));return 2
  if not a.install:print(json.dumps({'status':'VERIFIED_READ_ONLY','pending_files':len(pending),'writes':0}));return 0
  if not pending:print(json.dumps({'status':'ALREADY_INSTALLED','writes':0}));return 0
  created=[];directories=set()
  try:
   for dest,data in pending:
    for directory in [dest.parent,*dest.parent.parents]:
     if directory==project:break
     if not directory.exists():directories.add(directory)
    dest.parent.mkdir(parents=True,exist_ok=True)
    # Exclusive creation cannot overwrite a file that appeared after preflight.
    with dest.open('xb') as f:created.append(dest);f.write(data);f.flush();os.fsync(f.fileno())
   for row in rows:
    if sha((project/row['path']).read_bytes())!=row['sha256']:raise RuntimeError('Hash posterior distinto: '+row['path'])
  except Exception:
   for path in reversed(created):path.unlink()
   for path in sorted(directories,key=lambda p:len(p.parts),reverse=True):
    if path.is_dir() and not any(path.iterdir()):path.rmdir()
   raise
  print(json.dumps({'status':'INSTALLED_NEW_FILES_VERIFIED','files_created':len(created),'existing_files_overwritten':0,'unity_tests':'NOT_RUN'}));return 0
if __name__=='__main__':raise SystemExit(main())
