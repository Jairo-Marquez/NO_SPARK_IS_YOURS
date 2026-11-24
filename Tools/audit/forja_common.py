"""Guardas F03. Python estándar; importar no invoca Git/Unity."""
from pathlib import Path
import os,json,hashlib,datetime,uuid,stat
VERSION='1.1.0'
PROJECT=Path('D:/Unity/NO SPARK IS YOURS').resolve()
LAB=Path('D:/Unity/OperacionForja/F04').resolve()
READ_ROOTS=[PROJECT,LAB,*[LAB.parent/n for n in ['F01','F02','F03','F03.1']],Path('D:/Unity/Codex-Optimizacion/fase1-20261111'),Path('D:/Unity/Codex-Optimizacion/fase2-20261111'),Path('D:/Unity/OperacionRenacimiento/CierreOrganizativo')]
EXCLUDED={'.git','Library','Temp','Logs','UserSettings','__pycache__'}
def excluded(part):return part.casefold() in {n.casefold() for n in EXCLUDED}
CODES={'PASS':0,'FAIL':1,'BLOCKED':2,'NO_VERDICT':3}
def no_reparse(value):
 p=Path(os.path.abspath(value))
 for f in [p,*p.parents]:
  try:attributes=f.lstat().st_file_attributes
  except FileNotFoundError:continue
  if attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:raise ValueError('Ruta reparse no autorizada: '+str(f))
 return p.resolve()
def project_root(value,synthetic=False):
 p=no_reparse(value)
 if synthetic:
  if not p.is_relative_to(LAB/'synthetic') or not (p/'.forja-synthetic').is_file():raise ValueError('Synthetic requiere marcador y F04/synthetic')
 elif p!=PROJECT:raise ValueError('Proyecto no autorizado: '+str(p))
 if not (p/'ProjectSettings/ProjectVersion.txt').is_file():raise ValueError('ProjectVersion ausente')
 return p
def evidence_input(value):
 p=no_reparse(value)
 if not any(p.is_relative_to(r) for r in READ_ROOTS) or any(excluded(x) or x in {'ReviewRuns','EngineRuns'} for x in p.parts):raise ValueError('Evidencia fuera de alcance; perfiles y ejecuciones Player no son entradas genéricas')
 return p
def output_new(value,directory=False):
 p=no_reparse(value)
 if not p.is_relative_to(LAB) or p==LAB or p.exists():raise ValueError('Salida nueva dentro de F04 requerida')
 p.parent.mkdir(parents=True,exist_ok=True)
 if directory:p.mkdir()
 return p
def digest(path):
 with Path(path).open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def text(path):return Path(path).read_text(encoding='utf-8-sig')
def files(root):
 for d,dirs,names in os.walk(root):
  dirs[:]=sorted(n for n in dirs if not excluded(n) and not (Path(d)/n).is_junction() and not (Path(d)/n).is_symlink())
  for n in sorted(names):
   f=Path(d)/n
   if not f.is_symlink():yield f
def directories(root):
 for d,dirs,_ in os.walk(root):
  dirs[:]=sorted(n for n in dirs if not excluded(n) and not (Path(d)/n).is_junction() and not (Path(d)/n).is_symlink())
  for n in dirs:yield Path(d)/n
def envelope(tool,scope,result,failures=(),limitations=()):
 return dict(schema='forja.evidence/1',tool=tool,version=VERSION,scope=scope,run_id=datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%SZ')+'-'+uuid.uuid4().hex[:8],result=result,failures=list(failures),limitations=list(limitations))
def write_json(path,data):
 with Path(path).open('x',encoding='utf-8') as f:json.dump(data,f,ensure_ascii=False,indent=2)
def emit(report,output=None):
 if output:
  dest=output_new(output);write_json(dest,report);short={k:report[k] for k in ['tool','version','run_id','result','scope']};short.update(full_evidence_path=str(dest),sha256=digest(dest),failures=len(report['failures']),limitations=report['limitations']);print(json.dumps(short,ensure_ascii=True))
 else:print(json.dumps(report,ensure_ascii=True))
 return CODES[report['result']]
