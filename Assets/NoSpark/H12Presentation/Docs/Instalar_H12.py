#!/usr/bin/env python3
"""H12Presentation: comprobación sin escrituras, instalación con respaldo y retirada comprobada."""
import argparse,datetime,hashlib,json,os,pathlib,re,subprocess,uuid,zipfile
ROOT='Assets/NoSpark/H12Presentation'
BASE='6a83cb38f96ea3dcff6401139ec285ee3a7c0d6f'
def sha(data):return hashlib.sha256(data).hexdigest()
def emit(value):print(json.dumps(value,indent=2,ensure_ascii=False))
def allowed(name):
 p=pathlib.PurePosixPath(name)
 return p.as_posix()==name and not p.is_absolute() and '..' not in p.parts and '\\' not in name and (name==ROOT+'.meta' or name.startswith(ROOT+'/'))
def target(project,name):
 if not allowed(name):raise ValueError('Ruta ajena al módulo: '+name)
 p=project/name
 if any(x.is_symlink() for x in [p,*p.parents] if x!=project.parent):raise ValueError('No se admiten enlaces simbólicos: '+name)
 return p
def restore(a,project):
 backup_path=pathlib.Path(a.restore_backup).resolve()
 if project in backup_path.parents:raise ValueError('El respaldo de retirada debe estar fuera del proyecto.')
 with zipfile.ZipFile(a.restore_backup) as z:
  if z.testzip():raise ValueError('Respaldo corrupto.')
  record=json.loads(z.read('backup_manifest.json'));conflicts=[]
  for row in record['created']:
   p=target(project,row['path'])
   if not p.is_file() or sha(p.read_bytes())!=row['sha256']:conflicts.append(row['path']+' cambió después de instalar')
  for row in record['existing']:
   p=target(project,row['path'])
   if not p.is_file() or sha(p.read_bytes())!=row['sha256']:conflicts.append(row['path']+' anterior cambió; no se sobrescribe')
   if sha(z.read(row['path']))!=row['sha256']:raise ValueError('Respaldo original inválido.')
  if conflicts:emit({'status':'CONFLICT_STOP','conflicts':conflicts,'writes':0});return 2
  if not a.install:emit({'status':'RESTORE_VERIFIED_READ_ONLY','writes':0,'new_files_to_retire':len(record['created'])});return 0
  retired=pathlib.Path(a.restore_backup).resolve().parent/('H12_retirado_'+uuid.uuid4().hex+'.zip')
  with zipfile.ZipFile(retired,'x',compression=zipfile.ZIP_DEFLATED) as out:
   for row in record['created']:out.writestr(row['path'],target(project,row['path']).read_bytes())
  parents=set()
  for row in record['created']:
   p=target(project,row['path']);p.unlink();parents.add(p.parent)
  for p in sorted(parents,key=lambda x:len(x.parts),reverse=True):
   while p!=project and p.is_dir() and not any(p.iterdir()):p.rmdir();p=p.parent
  emit({'status':'RESTORED_PREINSTALL_STATE','retired_copy':str(retired),'original_files_overwritten':0});return 0
def main():
 ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--project',required=True);ap.add_argument('--package');ap.add_argument('--manifest');ap.add_argument('--backup-dir');ap.add_argument('--restore-backup')
 modes=ap.add_mutually_exclusive_group();modes.add_argument('--verify-only',action='store_true');modes.add_argument('--install',action='store_true');a=ap.parse_args();project=pathlib.Path(a.project).resolve()
 if not (project/'Assets').is_dir():raise ValueError('Indica la raíz del proyecto Unity.')
 if a.restore_backup:return restore(a,project)
 if not a.package or not a.manifest:ap.error('Se requieren --package y --manifest.')
 version=project/'ProjectSettings/ProjectVersion.txt'
 if not version.is_file() or '6000.5.5f1' not in version.read_text():raise ValueError('Base de Unity incompatible; no se modifican ajustes.')
 package=pathlib.Path(a.package).resolve();manifest=json.loads(pathlib.Path(a.manifest).read_text());rows=manifest['files'];conflicts=[];pending=[]
 if manifest['base_commit']!=BASE:raise ValueError('Manifiesto de otra base; se exige 6a83cb3.')
 if (project/'.git').exists():
  try:
   p=subprocess.run(['git','-C',str(project),'rev-parse','HEAD'],capture_output=True,text=True,check=True)
   if p.stdout.strip()!=manifest['base_commit']:conflicts.append('HEAD no coincide con 6a83cb3; no se modifica el repositorio.')
  except (OSError,subprocess.CalledProcessError):conflicts.append('No se pudo comprobar HEAD.')
 # The archive checkout has no .git. Check the complete supplied source fingerprint as well.
 for row in manifest['base_files']:
  name=row['path'];part=pathlib.PurePosixPath(name)
  if part.as_posix()!=name or part.is_absolute() or '..' in part.parts or '\\' in name:raise ValueError('Huella base con ruta inválida.')
  f=project/name
  if any(p.is_symlink() for p in [f,*f.parents] if p!=project.parent):raise ValueError('Enlace simbólico en la base: '+name)
  if not f.is_file() or sha(f.read_bytes())!=row['sha256']:conflicts.append('Base distinta o modificada: '+name)
 backup_dir=pathlib.Path(a.backup_dir).resolve() if a.backup_dir else package.parent/'Backups_H12'
 if backup_dir==project or project in backup_dir.parents:raise ValueError('El respaldo debe estar fuera del proyecto para evitar importarlo como contenido.')
 with zipfile.ZipFile(package) as z:
  names=z.namelist()
  if z.testzip() or len(set(names))!=len(names) or len({r['path'] for r in rows})!=len(rows) or set(names)!={r['path'] for r in rows}:raise ValueError('ZIP/inventario incompleto o duplicado.')
  if sha(package.read_bytes())!=manifest['incremental_sha256']:raise ValueError('SHA-256 del incremental incorrecto.')
  for row in rows:
   name=row['path'];dest=target(project,name);data=z.read(name)
   if sha(data)!=row['sha256'] or len(data)!=row['bytes']:raise ValueError('Payload manipulado: '+name)
   if dest.exists():
    if not dest.is_file() or sha(dest.read_bytes())!=row['sha256']:conflicts.append(name+' ya existe con otro contenido; se conserva')
   else:pending.append((dest,data,name))
  known={}
  for p in (project/'Assets').rglob('*.meta'):
   match=re.search(r'^guid: ([a-f0-9]{32})$',p.read_text(errors='replace'),re.M)
   if match:known.setdefault(match[1],[]).append(p.relative_to(project).as_posix())
  incoming={}
  for row in rows:
   if row['path'].endswith('.meta'):
    match=re.search(rb'^guid: ([a-f0-9]{32})$',z.read(row['path']),re.M)
    if not match or match[1].decode()!=row['guid']:raise ValueError('GUID de metadato distinto del manifiesto.')
    guid=row['guid']
    if guid in incoming:conflicts.append('GUID duplicado dentro del paquete: '+guid)
    incoming[guid]=row['path']
    for other in known.get(guid,[]):
     if other!=row['path']:conflicts.append('GUID ocupado: '+other)
  if conflicts:emit({'status':'CONFLICT_STOP','conflicts':conflicts,'writes':0});return 2
  if not a.install:emit({'status':'VERIFIED_READ_ONLY','writes':0,'files_to_create':len(pending),'base_commit':BASE,'base_fingerprint_files':len(manifest['base_files']),'git_head_checked':(project/'.git').exists()});return 0
  if not pending:emit({'status':'ALREADY_INSTALLED','writes':0});return 0
  backup_dir.mkdir(parents=True,exist_ok=True);backup=backup_dir/('H12_antes_'+uuid.uuid4().hex+'.zip')
  own=project/ROOT;prior=[]
  if own.exists():prior.extend(p for p in own.rglob('*') if p.is_file())
  root_meta=project/(ROOT+'.meta')
  if root_meta.exists():prior.append(root_meta)
  for p in prior:target(project,p.relative_to(project).as_posix())
  record={'base_commit':manifest['base_commit'],'package_sha256':sha(package.read_bytes()),'created':[{'path':n,'sha256':sha(b)} for _,b,n in pending],'existing':[{'path':p.relative_to(project).as_posix(),'sha256':sha(p.read_bytes())} for p in prior]}
  with zipfile.ZipFile(backup,'x',compression=zipfile.ZIP_DEFLATED) as out:
   out.writestr('backup_manifest.json',json.dumps(record,indent=2))
   for p in prior:out.writestr(p.relative_to(project).as_posix(),p.read_bytes())
  created=[];directories=set()
  try:
   for dest,data,name in pending:
    for p in [dest.parent,*dest.parent.parents]:
     if p==project:break
     if not p.exists():directories.add(p)
    dest.parent.mkdir(parents=True,exist_ok=True)
    with dest.open('xb') as f:created.append(dest);f.write(data);f.flush();os.fsync(f.fileno())
   for row in rows:
    if sha(target(project,row['path']).read_bytes())!=row['sha256']:raise RuntimeError('Hash posterior incorrecto.')
  except Exception:
   for p in reversed(created):p.unlink()
   for p in sorted(directories,key=lambda x:len(x.parts),reverse=True):
    if p.is_dir() and not any(p.iterdir()):p.rmdir()
   raise
  emit({'status':'INSTALLED_WITH_BACKUP','created':len(created),'backup':str(backup),'existing_files_overwritten':0,'unity_import':'NOT_RUN'});return 0
if __name__=='__main__':
 try:raise SystemExit(main())
 except (ValueError,OSError,KeyError,zipfile.BadZipFile) as ex:emit({'status':'INVALID_INPUT_STOP','error':str(ex),'unity_import':'NOT_RUN'});raise SystemExit(2)
