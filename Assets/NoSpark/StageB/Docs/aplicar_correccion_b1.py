"""Run from the extracted correction package, with Unity closed. Python 3, stdlib only."""
from pathlib import Path
import argparse, datetime, hashlib, json, zipfile

def digest(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def safe(root, rel):
    if not rel.startswith('Assets/') or '..' in Path(rel).parts: raise ValueError('Ruta no permitida: '+rel)
    p=root/rel
    for part in [p,*p.parents]:
        if part==root: break
        if part.is_symlink(): raise ValueError('Enlace simbólico no permitido: '+str(part))
    p.resolve().relative_to((root/'Assets').resolve())
    return p

def main():
    parser=argparse.ArgumentParser(description='Aplica migración B1 dentro de Assets, con validación y respaldo.')
    parser.add_argument('--project',required=True,type=Path)
    args=parser.parse_args(); root=args.project.resolve(); package=Path(__file__).resolve().parents[4]
    if root==package: raise ValueError('Indica el proyecto Unity, no la carpeta extraída.')
    if '6000.5.5f1' not in (root/'ProjectSettings/ProjectVersion.txt').read_text():
        raise ValueError('Versión del proyecto distinta de 6000.5.5f1. No se modificó nada.')
    manifest=json.loads((Path(__file__).parent/'MIGRACION_B1.json').read_text())
    for entry in manifest['payload']:
        p=safe(package,entry['path'])
        if digest(p)!=entry['sha256']: raise ValueError('Paquete incompleto o alterado: '+entry['path'])
    for rel,sha in manifest['expected_before'].items():
        p=safe(root,rel)
        if not p.is_file() or digest(p)!=sha: raise ValueError('Base distinta; conserva tus cambios y compara: '+rel)
    for entry in manifest['payload']:
        if entry['path'] not in manifest['expected_before'] and safe(root,entry['path']).exists():
            raise ValueError('Destino nuevo ya existe: '+entry['path'])
    marker='Assets/NoSpark/StageB/Docs/MIGRACION_B1.json'
    if safe(root,marker).exists(): raise ValueError('Ya existe un manifiesto de corrección. No se modificó nada.')
    backup=root/'Assets/NoSpark/MigrationBackups'/('B1_antes_'+datetime.datetime.now().strftime('%Y%m%d_%H%M%S_%f')+'.zip')
    backup.parent.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(backup,'x',zipfile.ZIP_DEFLATED) as z:
        for rel in manifest['expected_before']: z.write(safe(root,rel),rel)
    with zipfile.ZipFile(backup) as z:
        if z.testzip() is not None: raise ValueError('Respaldo inválido; se canceló la migración.')
    written=[]
    try:
        for entry in manifest['payload']:
            rel=entry['path']; target=safe(root,rel); target.parent.mkdir(parents=True,exist_ok=True)
            written.append(rel); target.write_bytes(safe(package,rel).read_bytes())
        for move in manifest['moves']: safe(root,move['from']).unlink()
        target=safe(root,marker); target.write_bytes((Path(__file__).parent/'MIGRACION_B1.json').read_bytes()); written.append(marker)
        for entry in manifest['payload']: assert digest(safe(root,entry['path']))==entry['sha256']
        assert all(not safe(root,m['from']).exists() for m in manifest['moves'])
    except Exception:
        for rel in written:
            if rel not in manifest['expected_before']: safe(root,rel).unlink(missing_ok=True)
        with zipfile.ZipFile(backup) as z:
            for rel in z.namelist():
                target=safe(root,rel); target.parent.mkdir(parents=True,exist_ok=True); target.write_bytes(z.read(rel))
        raise
    print('Corrección incorporada. Respaldo recuperable:',backup)
    print('Abre Unity, revisa Console y ejecuta las pruebas. No se modificó nada fuera de Assets.')

if __name__=='__main__':
    try: main()
    except Exception as error: raise SystemExit(str(error))
