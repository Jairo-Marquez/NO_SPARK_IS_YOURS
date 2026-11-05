"""Validación estática sin Unity. Python 3, solo biblioteca estándar."""
from collections import deque
from hashlib import sha256
from pathlib import Path
import argparse
import json
import math
import re
import struct
import zipfile

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Resources/NoSpark/H08Vivero'
TAGS = {'always', 'firstRescue', 'foundryRestored', 'clue', 'research'}
STEP = .125
RADIUS = .3375
BASE = '83ed01e48f6cc3ff3e3987777199af5f5dc2287b'
BASE_HASH = 'b335f322d3aca9a068972d1d14f8825e3639dee374e4d444cf65325d14518950'


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read(path):
    def unique(pairs):
        obj = {}
        for key, value in pairs:
            require(key not in obj, f'Clave JSON duplicada: {key}')
            obj[key] = value
        return obj
    return json.loads(path.read_text(encoding='utf-8'), object_pairs_hook=unique)


def number(n):
    return type(n) in (int, float) and math.isfinite(n)


def clear(x, y, walls):
    return all(not (a - RADIUS < x < b + RADIUS and c - RADIUS < y < d + RADIUS)
               for a, b, c, d in walls)


def visible(p, q, walls):
    # Intersección conservadora de segmento y caja. Margen del cast de visión de StagePhysics.
    for a, b, c, d in walls:
        start, end = 0., 1.
        for origin, target, low, high in ((p[0], q[0], a-.01, b+.01),
                                           (p[1], q[1], c-.01, d+.01)):
            velocity = target - origin
            if abs(velocity) < 1e-9:
                if not low <= origin <= high:
                    start, end = 1., 0.
                    break
                continue
            u, v = sorted(((low-origin)/velocity, (high-origin)/velocity))
            start, end = max(start, u), min(end, v)
            if start > end:
                break
        if start <= end:
            return False
    return True


def find_guid(p):
    match = re.search(r'^guid: ([0-9a-f]{32})$', p.read_text(encoding='utf8'), re.M)
    require(match is not None, f'GUID inválido: {p}')
    return match.group(1)


def validate(archive=None, check_manifest=True):
    layout = read(ART / 'Vivero_Layout.json')
    data = read(ROOT / 'Data/Vivero_H08.json')
    require(set(data) == {'version', 'hotspots'} and data['version'] == 1, 'Versión hotspots')
    require(set(layout) == {'version', 'items'} and layout['version'] == 1, 'Versión plano')
    names, walls, sprites, changes, markers = set(), [], set(), [], {}
    for item in layout['items']:
        require(set(item) == {'name','sprite','restored','x','y','w','h','order','rotation','solidW','solidH'},
                'Campos del plano')
        n, x, y, w, h, sw, sh, r = (item[k] for k in
            ('name','x','y','w','h','solidW','solidH','rotation'))
        require(n and n not in names, f'Pieza duplicada: {n}')
        names.add(n)
        if n.startswith('Punto '): markers[n[6:]] = (x,y)
        require(all(number(v) for v in (x,y,w,h,sw,sh)) and r in (0,90), n)
        if item['sprite']:
            ex, ey = (h,w) if r else (w,h)
            require(min(w,h)>0 and abs(x)+ex/2<=10.00001 and abs(y)+ey/2<=5.00001, n)
            sprites.add(item['sprite'])
        else:
            require(sw>0 and sh>0 and not item['restored'], n)
        if item['restored']:
            changes.append(n)
            sprites.add(item['restored'])
        require((sw==0 and sh==0) or (sw>0 and sh>0), n)
        if sw:
            require(abs(x)+sw/2<=10.00001 and abs(y)+sh/2<=5.00001, n)
            walls.append((x-sw/2,x+sw/2,y-sh/2,y+sh/2))
    require(set(changes) == {'Panel aislado'} | {f'Enlace Fundición {n}' for n in (3,5,7,9)}, 'Cambio ajeno a Fundición')
    for name in sprites:
        require(bool(re.fullmatch(r'[a-z0-9_]+', name)), name)
        p = ART / (name + '.png')
        b = p.read_bytes()
        require(b[:8] == b'\x89PNG\r\n\x1a\n' and b[25] == 6, f'PNG RGBA: {name}')
        w,h = struct.unpack('>II',b[16:24])
        require(0<w<=128 and 0<h<=128, name)
    require(all(clear(-9+i*STEP,-3,walls) for i in range(145)), 'Eje sur bloqueado')
    start = (-72,-24)
    found, queue = {start}, deque([start])
    while queue:
        x,y = queue.popleft()
        for dx,dy in ((-1,0),(1,0),(0,-1),(0,1)):
            p=(x+dx,y+dy)
            if p in found or abs(p[0])>80 or abs(p[1])>40: continue
            if clear(p[0]*STEP,p[1]*STEP,walls) and clear((x+dx/2)*STEP,(y+dy/2)*STEP,walls):
                found.add(p)
                queue.append(p)
    require((72,-24) in found, 'Salida inalcanzable')
    require(sum(s['requires']=='always' for s in data['hotspots'])>=8, 'Faltan hotspots iniciales')
    ids, seen_titles, approaches = set(), set(), {}
    for s in data['hotspots']:
        require(set(s)=={'id','x','y','title','requires','lines'}, 'Campos hotspot')
        sid, target = s['id'], (s['x'],s['y'])
        require(bool(re.fullmatch(r'h08\.vivero\.[a-z0-9_]+',sid)) and sid not in ids, sid)
        ids.add(sid)
        require(markers.get(sid) == target, f'Placa ambiental desalineada: {sid}')
        require(s['requires'] in TAGS, sid)
        require(isinstance(s['title'],str) and s['title'].strip() and s['title'] not in seen_titles, sid)
        seen_titles.add(s['title'])
        require(isinstance(s['lines'],list) and s['lines'] and
                all(isinstance(t,str) and 0<len(t.strip())<=180 for t in s['lines']), sid)
        require(all(number(v) for v in target) and abs(target[0])<=10 and abs(target[1])<=5, sid)
        candidates = sorted((math.dist(p,target), p) for x,y in found
                            if (p:=(x*STEP,y*STEP)) and .125<=math.dist(p,target)<=1.15)
        approach = next((p for _,p in candidates if visible(p,target,walls)),None)
        require(approach is not None, f'Hotspot inalcanzable: {sid}')
        approaches[sid] = approach
    require(ids == set(markers), 'Placas sin hotspot')
    seen_guids = {}
    for p in ROOT.rglob('*'):
        if p.suffix == '.meta':
            asset=Path(str(p)[:-5])
            require(asset.exists(), f'Metadato huérfano: {p}')
            g=find_guid(p)
            require(g not in seen_guids,f'GUID repetido: {g}')
            seen_guids[g]=p
        else:
            require(Path(str(p)+'.meta').is_file(),f'Falta .meta: {p}')
    shader_guid=find_guid(ROOT/'Runtime/Vivero_Unlit.shader.meta')
    require(f'guid: {shader_guid}' in (ART/'Vivero_Unlit.mat').read_text(encoding='utf8'),'Material sin shader')
    if archive:
        require(sha256(Path(archive).read_bytes()).hexdigest()==BASE_HASH, 'El ZIP base no coincide')
        with zipfile.ZipFile(archive) as z:
            require(z.comment.decode()==BASE,'Commit base incorrecto')
            for n in z.namelist():
                require('/Assets/NoSpark/H08Content' not in n,'Carpeta H08 ya existente en la base')
                if n.endswith('.meta'):
                    match=re.search(rb'^guid: ([0-9a-f]{32})\r?$',z.read(n),re.M)
                    require(not match or match[1].decode() not in seen_guids,f'Colisión con {n}')
    if check_manifest:
        manifest=ROOT/'Docs/Manifiesto_SHA256.tsv'
        expected={}
        for line in manifest.read_text(encoding='utf8').splitlines()[1:]:
            digest,path=line.split('\t')
            require(path not in expected,f'Ruta repetida en manifiesto: {path}')
            expected[path]=digest
        actual={p.relative_to(ROOT).as_posix():sha256(p.read_bytes()).hexdigest()
                for p in ROOT.rglob('*') if p.is_file() and p!=manifest}
        require(expected==actual,'Inventario o hashes distintos al manifiesto')
    print(f'VALIDACIÓN ESTÁTICA H08: {len(data["hotspots"])} hotspots, {len(layout["items"])} piezas, '
          f'{len(walls)} sólidos, {len(sprites)} sprites, {len(found)} nodos alcanzables.')
    print('Corredor sur continuo y los hotspots tienen una aproximación visible dentro de 1,15 u.')
    for key,p in approaches.items(): print(f'{key}: aproximación {p[0]:.3f}, {p[1]:.3f}')


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--base',help='ZIP original del commit 83ed01e')
    parser.add_argument('--sin-manifiesto',action='store_true',help='Solo para regenerar el manifiesto durante autoría')
    opts=parser.parse_args()
    validate(opts.base, not opts.sin_manifiesto)
