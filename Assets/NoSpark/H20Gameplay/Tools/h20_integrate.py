#!/usr/bin/env python3
"""H20 incremental install/dry-run and guarded rollback. Never touches Git or Library."""
import argparse,csv,hashlib,io,json,os,re,shutil,stat,zipfile
from pathlib import Path,PurePosixPath
def digest(data):return hashlib.sha256(data).hexdigest()
def safe(name):
 p=PurePosixPath(name)
 if p.is_absolute() or '..' in p.parts or '\\' in name:raise ValueError('Unsafe path: '+name)
 return p.as_posix()
def run():
 ap=argparse.ArgumentParser(description=__doc__);sub=ap.add_subparsers(dest='action',required=True)
 install=sub.add_parser('install');install.add_argument('--zip',type=Path,required=True);install.add_argument('--project',type=Path,required=True);install.add_argument('--backup',type=Path,required=True);install.add_argument('--check',action='store_true')
 rollback=sub.add_parser('rollback');rollback.add_argument('--project',type=Path,required=True);rollback.add_argument('--backup',type=Path,required=True)
 args=ap.parse_args();project=args.project.resolve();backup=args.backup.resolve()
 if project==backup or project in backup.parents:raise ValueError('Backup must be outside project')
 def target(rel):
  path=project/rel
  if path.resolve()!=path.absolute():raise ValueError('Symlink or aliased destination: '+rel)
  return path
 if args.action=='rollback':
  journal=json.loads((backup/'H20_INSTALL.json').read_text());rows=journal['files']
  if journal['project']!=str(project):raise ValueError('Backup belongs to another project')
  for row in rows:
   path=target(row['path'])
   if not path.is_file() or digest(path.read_bytes())!=row['after']:raise ValueError('Work changed after install; refusing rollback: '+row['path'])
   if row['before'] and digest((backup/'original'/row['path']).read_bytes())!=row['before']:raise ValueError('Damaged backup')
  for row in reversed(rows):
   path=target(row['path'])
   if row['before']:shutil.copy2(backup/'original'/row['path'],path)
   else:path.unlink()
  print('ROLLBACK_OK; empty added directories may remain');return
 if backup.exists():raise ValueError('Backup must be a NEW directory')
 with zipfile.ZipFile(args.zip) as z:
  payload={}
  for item in z.infolist():
   if item.is_dir():continue
   if stat.S_ISLNK(item.external_attr>>16):raise ValueError('Symlink in ZIP')
   rel=safe(item.filename)
   if rel in payload:raise ValueError('Duplicate archive member')
   payload[rel]=z.read(item)
  manifest=list(csv.DictReader(io.StringIO(payload['H20_EXPORT_SHA256.tsv'].decode()),delimiter='\t'))
  expected={row['path']:row['sha256'] for row in manifest}
  extras=set(payload)-set(expected)-{'H20_EXPORT_SHA256.tsv'}
  if extras:raise ValueError('Unmanifested files in ZIP')
  if len(expected)!=len(manifest):raise ValueError('Duplicate manifest row')
  for rel,sha in expected.items():
   if digest(payload[rel])!=sha:raise ValueError('ZIP hash mismatch: '+rel)
  base={row['path']:row['sha256'] for row in csv.DictReader(io.StringIO(payload['H20_BASE_SHA256.tsv'].decode()),delimiter='\t')}
  for rel,sha in base.items():
   path=target(rel)
   if not path.is_file() or digest(path.read_bytes())!=sha:raise ValueError('Target differs from declared H19 base: '+rel)
  if payload['H20_ROL.txt'].decode().strip()!='CELULAR':raise ValueError('Wrong role')
  prefixes=tuple('Assets/NoSpark/'+x+'/Runtime/' for x in ['Core','Operation','H14Gameplay','H17Gameplay','H18Gameplay','World','ViveroBeta'])
  rows=[];guids={}
  for meta in (project/'Assets').rglob('*.meta'):
   match=re.search(rb'^guid:\s*([0-9a-fA-F]{32})\s*$',meta.read_bytes(),re.M)
   if not match:raise ValueError('Invalid existing GUID')
   guid=match[1].lower()
   if guid in guids:raise ValueError('Existing GUID collision')
   guids[guid]=meta.relative_to(project).as_posix()
  for rel,sha in expected.items():
   path=target(rel)
   if rel in base:
    allowed={'Assets/NoSpark/Core/Runtime/EnemyActor.cs','Assets/NoSpark/Core/Runtime/ReadableUI.cs','Assets/NoSpark/H18Gameplay/Runtime/GardenEnemy.cs','Assets/NoSpark/Operation/Runtime/OperationSave.cs'}
    if rel not in allowed:raise ValueError('Protected modification: '+rel)
   elif rel.startswith('Assets/NoSpark/H20Gameplay/') or rel=='Assets/NoSpark/H20Gameplay.meta':
    if path.exists():raise ValueError('New path already exists: '+rel)
   elif '/' in rel or not rel.startswith('H20_') or not rel.endswith(('.md','.tsv','.txt','.json')):raise ValueError('New path outside scope: '+rel)
   if rel not in base and path.exists():raise ValueError('New path already exists: '+rel)
   if rel.endswith('.meta'):
    match=re.search(rb'^guid:\s*([0-9a-fA-F]{32})\s*$',payload[rel],re.M)
    if not match or match[1].lower() in guids:raise ValueError('New GUID invalid or colliding: '+rel)
    guids[match[1].lower()]=rel
   elif rel.startswith('Assets/') and rel not in base and rel+'.meta' not in payload:raise ValueError('Missing asset metadata: '+rel)
   rows.append({'path':rel,'before':base.get(rel),'after':sha})
  if args.check:print('INSTALL_CHECK_OK files='+str(len(rows)));return
  backup.mkdir(parents=True)
  for row in rows:
   if row['before']:
    dest=backup/'original'/row['path'];dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(target(row['path']),dest)
  journal={'project':str(project),'base':'8f07d15 declared snapshot','status':'PREPARED','files':rows};record=backup/'H20_INSTALL.json';record.write_text(json.dumps(journal,indent=2))
  written=[]
  try:
   for row in rows:
    path=target(row['path']);path.parent.mkdir(parents=True,exist_ok=True)
    if path.exists() and row['before'] is None:raise ValueError('Path appeared during install: '+row['path'])
    if row['before'] and digest(path.read_bytes())!=row['before']:raise ValueError('File changed during install: '+row['path'])
    temp=path.with_name(path.name+'.h20-install-tmp')
    created=False
    try:
     with temp.open('xb') as f:
      created=True;f.write(payload[row['path']]);f.flush();os.fsync(f.fileno())
     os.replace(temp,path);written.append(row)
    finally:
     if created and temp.exists():temp.unlink()
   journal['status']='INSTALLED';record.write_text(json.dumps(journal,indent=2));print('INSTALL_OK backup='+str(backup))
  except Exception:
   for row in reversed(written):
    path=target(row['path'])
    if path.exists() and digest(path.read_bytes())==row['after']:
     if row['before']:shutil.copy2(backup/'original'/row['path'],path)
     else:path.unlink()
   journal['status']='FAILED_ROLLED_BACK_WRITTEN_FILES';record.write_text(json.dumps(journal,indent=2));raise
if __name__=='__main__':run()
