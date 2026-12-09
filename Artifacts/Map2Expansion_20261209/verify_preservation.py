import hashlib
import json
import math
import re
from pathlib import Path
import yaml

ROOT = Path(__file__).resolve().parents[2]
AUDIT = Path(__file__).parent

def read(name):
    return json.loads((AUDIT / name).read_text(encoding='utf-8-sig'))

def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest().upper()

before = read('hub-transforms-before.json')
after = {r['id']: r for r in read('hub-transforms-after.json')}
changes = []
transient = 0
for row in before:
    if row['id'].endswith('-0-0'):
        transient += 1
        continue
    other = after.get(row['id'])
    if not other:
        changes.append({'name': row['name'], 'reason': 'missing'})
        continue
    if row['active'] != other['active'] or any(
        abs(a-b) > .0001 for key in ('position', 'scale', 'rotation')
        for a, b in zip(row[key], other[key])
    ):
        changes.append({'name': row['name'], 'reason': 'transform or activation changed'})

def old_maps(scene):
    result = {}
    text = Path(scene).read_text(encoding='utf-8-sig')
    for part in re.split(r'^--- !u!\d+ &[^\n]+\n', text, flags=re.M):
        if not part.startswith('Tilemap:\n'):
            continue
        doc = yaml.load(part, Loader=yaml.CSafeLoader)['Tilemap']
        result[str(doc['m_GameObject']['fileID'])] = doc
    return result

original = old_maps(ROOT / 'Assets/Game/Scenes/Gameplay/Gameplay_PreMap2_20261209.unity')
current = old_maps(ROOT / 'Assets/Game/Scenes/Gameplay/Gameplay.unity')
tile_changes = []
for key, doc in original.items():
    now = current[key]
    for field in ('m_Tiles', 'm_TileAssetArray', 'm_TileSpriteArray', 'm_TileMatrixArray', 'm_TileColorArray'):
        if doc.get(field) != now.get(field):
            tile_changes.append({'object': key, 'field': field})

script_changes = [r['Path'] for r in read('scripts-before.json') if digest(r['Path']) != r['Hash']]
protected_changes = [r['Path'] for r in read('protected-before.json') if not r['Path'].endswith('Gameplay.unity') and digest(r['Path']) != r['Hash']]
settings_unchanged = all(
    digest(ROOT / source) == digest(AUDIT / saved)
    for source, saved in (
        ('ProjectSettings/TagManager.asset', 'TagManager.before.asset'),
        ('Assets/Settings/MapAmbience/MapRenderer2D.asset', 'MapRenderer2D.before.asset'),
    )
)
report = dict(
    checkedHubTransforms=len(before)-transient,
    transientObjectsExcluded=transient,
    hubChanges=changes,
    originalTilemapCount=len(original),
    originalTilemapChanges=tile_changes,
    existingScriptsChecked=len(read('scripts-before.json')),
    changedExistingScripts=script_changes,
    changedProtectedFiles=protected_changes,
    settingsUnchanged=settings_unchanged,
    temporaryScriptsRemoved=not any((ROOT / 'Assets/Editor').glob('Map2*')),
)
report['passed'] = not any((changes, tile_changes, script_changes, protected_changes)) and settings_unchanged and report['temporaryScriptsRemoved']
(AUDIT / 'preservation-final.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps(report, ensure_ascii=False, indent=2))
assert report['passed'], 'Preservation check failed'
