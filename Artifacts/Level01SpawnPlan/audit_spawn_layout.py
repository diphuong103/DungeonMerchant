"""Read-only scene audit. Planning geometry, not Unity physics/navigation validation."""
from pathlib import Path
import hashlib
import json
import math
import re
import sys
import yaml

ROOT = Path(__file__).resolve().parents[2]
SCENE = ROOT / 'Assets/Game/Scenes/Gameplay/Level01_Crypt.unity'


def read_geometry():
    raw = SCENE.read_bytes()
    text = raw.decode('utf-8-sig')
    objects = {}
    for match in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)', text, re.M | re.S):
        body = yaml.safe_load(match[3])
        objects[int(match[2])] = (int(match[1]), next(iter(body.values())))
    gameobjects = {oid: body for oid, (kind, body) in objects.items() if kind == 1}
    transforms = {oid: body for oid, (kind, body) in objects.items() if kind == 4 and 'm_LocalPosition' in body}
    by_go = {body['m_GameObject']['fileID']: oid for oid, body in transforms.items()}

    def point(tid, x, y):
        if tid == 0:
            return x, y
        t = transforms[tid]
        q = t['m_LocalRotation']
        assert abs(q['x']) < 1e-5 and abs(q['y']) < 1e-5, 'Unexpected tilted transform'
        angle = 2 * math.atan2(q['z'], q['w'])
        x, y = x * t['m_LocalScale']['x'], y * t['m_LocalScale']['y']
        x, y = x * math.cos(angle) - y * math.sin(angle), x * math.sin(angle) + y * math.cos(angle)
        return point(t['m_Father']['fileID'], x + t['m_LocalPosition']['x'], y + t['m_LocalPosition']['y'])

    def active(tid):
        if tid == 0:
            return True
        t = transforms[tid]
        return gameobjects[t['m_GameObject']['fileID']].get('m_IsActive', 1) and active(t['m_Father']['fileID'])

    tilemaps = {}
    for kind, b in objects.values():
        if kind == 1839735485:
            name = gameobjects[b['m_GameObject']['fileID']]['m_Name']
            tilemaps[name] = [list(v['first'].values())[:2] for v in b['m_Tiles'] or []]
    ground_go = next(go for go, b in gameobjects.items() if b.get('m_Name') == 'Ground')
    # Current proposal world coordinates use the verified identity origin and 2x Grid.
    assert point(by_go[ground_go], 0, 0) == (0, 0)
    assert point(by_go[ground_go], 1, 1) == (2, 2)
    colliders = []
    for oid, (kind, b) in objects.items():
        if kind != 61 or not b.get('m_Enabled', 1) or b.get('m_IsTrigger', 0):
            continue
        go = b['m_GameObject']['fileID']
        if go not in by_go or not active(by_go[go]):
            continue
        o, size = b['m_Offset'], b['m_Size']
        corners = [point(by_go[go], o['x'] + sx * size['x']/2, o['y'] + sy * size['y']/2)
                   for sx in (-1, 1) for sy in (-1, 1)]
        colliders.append({'name': gameobjects[go]['m_Name'], 'id': oid,
                          'bounds': [min(p[0] for p in corners), min(p[1] for p in corners),
                                     max(p[0] for p in corners), max(p[1] for p in corners)]})
    landmarks = []
    for go, tid in by_go.items():
        name = gameobjects[go]['m_Name']
        if 'Stairway' in name or name.startswith(('Door_', 'Altar_', 'Boss_Throne')):
            landmarks.append({'name': name, 'world': list(point(tid, 0, 0))})
    return {'scene': str(SCENE.relative_to(ROOT)).replace('\\', '/'),
            'sha256': hashlib.sha256(raw).hexdigest(), 'tilemaps': tilemaps,
            'solid_boxes': colliders, 'landmarks': landmarks,
            'scope': 'Serialized active non-trigger BoxCollider2D AABBs plus Ground/Walls tiles. '
                     'Excludes prefab-internal colliders, runtime geometry, stair surfaces, navigation and Unity contacts.'}


def box_distance(x, y, b):
    return math.hypot(max(b[0]-x, 0, x-b[2]), max(b[1]-y, 0, y-b[3]))


def check_cell(geo, cell, radius=0.85):
    x, y = 2*cell[0]+1, 2*cell[1]+1
    ground = {tuple(c) for c in geo['tilemaps']['Ground']}
    walls = geo['tilemaps']['Walls']
    hits = [b['name'] for b in geo['solid_boxes'] if box_distance(x, y, b['bounds']) <= radius]
    wall_hits = [c for c in walls if box_distance(x, y, [2*c[0], 2*c[1], 2*c[0]+2, 2*c[1]+2]) <= radius]
    nearest = sorted((box_distance(x, y, b['bounds']), b['name']) for b in geo['solid_boxes'])[:2]
    # This verifies a proposed circular footprint; actual prefab footprints remain unknown.
    supported = all((math.floor((x+radius*math.cos(a))/2), math.floor((y+radius*math.sin(a))/2)) in ground
                    for a in [i*math.pi/16 for i in range(32)])
    return {'cell': cell, 'world': [x, y], 'test_radius_world': radius,
            'ground_center': tuple(cell) in ground, 'ground_perimeter_samples': supported,
            'solid_box_hits': hits, 'wall_hits': wall_hits,
            'nearest_boxes': [[round(d, 3), n] for d, n in nearest],
            'pass': supported and not hits and not wall_hits}


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    geo = read_geometry()
    destination = Path(__file__).with_name('scene-geometry.json')
    destination.write_text(json.dumps(geo, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    prior = json.loads((ROOT/'Artifacts/Level01IntegrationPlan/map-audit.json').read_text(encoding='utf-8'))
    print('Ground', len(geo['tilemaps']['Ground']), 'Walls', len(geo['tilemaps']['Walls']), 'solid boxes', len(geo['solid_boxes']))
    for z, cells in prior['proposed_spawn_cells'].items():
        for letter, cell in zip('ABCD', cells):
            result = check_cell(geo, cell)
            print(z+letter, json.dumps(result, ensure_ascii=False))
