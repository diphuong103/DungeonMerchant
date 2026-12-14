"""Read-only source audit. Run from the project root; writes only Artifacts/PlanAudit."""
import collections
import datetime
import json
import pathlib
import re
import struct

ROOT = pathlib.Path(__file__).resolve().parents[2]
OUT = ROOT / 'Artifacts/PlanAudit'


def read(path):
    return path.read_text(encoding='utf-8-sig', errors='replace')


def run():
    errors, warnings = [], []
    metas = collections.defaultdict(list)
    for path in (ROOT / 'Assets').rglob('*.meta'):
        match = re.search(r'^guid: ([a-f0-9]{32})', read(path), re.M)
        if match:
            metas[match[1]].append(path.relative_to(ROOT).as_posix()[:-5])
    for guid, paths in metas.items():
        if len(paths) > 1:
            errors.append(f'Duplicate GUID {guid}: {paths}')
    print(f'Asset GUID index: {len(metas)}', flush=True)
    # Package references are valid even though their assets live outside Assets/.
    package_guids = set()
    for path in (ROOT / 'Library/PackageCache').rglob('*.meta'):
        match = re.search(r'^guid: ([a-f0-9]{32})', read(path), re.M)
        if match:
            package_guids.add(match[1])
    files = list((ROOT / 'Assets/Game').rglob('*.prefab')) + list((ROOT / 'Assets/Game').rglob('*.unity'))
    print(f'Checking {len(files)} prefab/scene sources', flush=True)
    for path in files:
        source = read(path)
        if re.search(r'^  m_Script: \{fileID: 0\}', source, re.M):
            errors.append(f'Null script: {path.relative_to(ROOT)}')
        for guid in set(re.findall(r'guid: ([a-f0-9]{32})', source)):
            if guid not in metas and guid not in package_guids and not guid.startswith('0000000000000000'):
                errors.append(f'Unresolved GUID {guid}: {path.relative_to(ROOT)}')
    print('Prefab/scene source scan complete', flush=True)
    items = {}
    for path in (ROOT / 'Assets/Game/Data/Items').rglob('*.asset'):
        match = re.search(r'^  itemId: (\S+)', read(path), re.M)
        if match:
            item_id = match[1]
            if item_id in items:
                errors.append(f'Duplicate item ID: {item_id}')
            items[item_id] = path.relative_to(ROOT).as_posix()
    recipes = json.loads(read(ROOT / 'Assets/Game/Resources/CraftingRecipes.json'))['recipes']
    quests = json.loads(read(ROOT / 'Assets/Game/Resources/QuestDefinitions.json'))['quests']
    for recipe in recipes:
        for item_id in [recipe['outputItemId']] + [i['itemId'] for i in recipe.get('ingredients', [])]:
            if item_id not in items:
                errors.append(f'Recipe references absent item: {item_id}')
        if recipe.get('outputQuantity', 1) <= 0 or any(i['quantity'] <= 0 for i in recipe.get('ingredients', [])):
            errors.append(f'Invalid recipe quantity: {recipe["outputItemId"]}')
    quest_ids = [q['id'] for q in quests]
    if len(set(quest_ids)) != len(quest_ids):
        errors.append('Duplicate quest IDs')
    for quest in quests:
        pre = quest.get('prerequisiteQuestId')
        if pre and pre not in quest_ids:
            errors.append(f'Unknown quest prerequisite: {quest["id"]}: {pre}')
        chain, current = set(), quest
        while current:
            if current['id'] in chain:
                errors.append(f'Quest prerequisite cycle: {quest["id"]}')
                break
            chain.add(current['id'])
            current = next((q for q in quests if q['id'] == current.get('prerequisiteQuestId')), None)
        for item_id in [o.get('collectItemId') for o in quest.get('objectives', [])] + [i.get('itemId') for i in quest.get('itemRewards', [])]:
            if item_id and item_id not in items:
                errors.append(f'Quest references absent item: {quest["id"]}: {item_id}')
        if quest['id'].startswith('bounty_outdoor_') and pre == 'side_four_seasons':
            warnings.append(f'{quest["id"]} depends on all four regions (phase 2)')
    pack = ROOT / 'Assets/DungeonMerchantSeasons'
    monsters = json.loads(read(pack / 'Data/monsters.json'))['monsters']
    pack_items = json.loads(read(pack / 'Data/items.json'))['items']
    manifest = json.loads(read(pack / 'Data/manifest.json'))['sheets']
    if len(set(m['id'] for m in monsters)) != len(monsters):
        errors.append('Duplicate pack monster IDs')
    for monster in monsters:
        for drop in monster['drops']:
            if drop['id'] not in items or not 0 <= drop['chance'] <= 1 or drop['count'] <= 0:
                errors.append(f'Invalid monster drop: {monster["id"]}: {drop}')
    asset_rows = []
    for sheet in manifest:
        path = pack / sheet['file']
        if not path.exists():
            errors.append(f'Missing pack sheet: {sheet["file"]}')
            continue
        with path.open('rb') as handle:
            header = handle.read(24)
        width, height = struct.unpack('>II', header[16:24])
        for clip in sheet.get('clips', []):
            if clip['frames'] * sheet['cellW'] > width or (clip['row'] + 1) * sheet['cellH'] > height or clip['fps'] <= 0:
                errors.append(f'Invalid animation bounds: {sheet["file"]}: {clip["name"]}')
        asset_rows.append(dict(file=sheet['file'], width=width, height=height, ppu=sheet['ppu'],
                               pivot=[sheet['pivotX'], sheet['pivotY']], clips=sheet.get('clips', [])))
    # IDs already in saves must never be silently repurposed by the pack.
    overlaps = [dict(id=i['id'], proposed=i['name'], existing=items.get(i['id'])) for i in pack_items if i['id'] in items]
    warnings.append('Pack item IDs overlap existing catalog: review semantic mapping before phase 3 import')
    warnings.append('No license/provenance verification for supplied pack or BGM; approval status remains unverified')
    input_sites = []
    for path in (ROOT / 'Assets/Game/Scripts').rglob('*.cs'):
        for number, line in enumerate(read(path).splitlines(), 1):
            if re.search(r'Keyboard\.current|Mouse\.current|Input\.(GetKey|GetMouse|GetAxis|GetTouch)', line):
                input_sites.append(f'{path.relative_to(ROOT).as_posix()}:{number}: {line.strip()}')
    build_scenes = re.findall(r'^    path: (.+)$', read(ROOT / 'ProjectSettings/EditorBuildSettings.asset'), re.M)
    unresolved = []
    for error in errors:
        if error.startswith('Unresolved GUID '):
            match = re.match(r'Unresolved GUID (\w+): (.+)', error)
            guid, path = match.groups()
            unresolved.append(dict(guid=guid, path=path.replace('\\', '/'), inBuild=path.replace('\\', '/') in build_scenes))
    result = dict(timestamp=datetime.datetime.now(datetime.timezone.utc).isoformat(),
                  scope='Static source audit; does not validate loaded Unity components, local fileID references, runtime or licenses',
                  counts=dict(prefabs=sum(p.suffix == '.prefab' for p in files), scenes=sum(p.suffix == '.unity' for p in files),
                              items=len(items), recipes=len(recipes), quests=len(quests), packMonsters=len(monsters), packSheets=len(asset_rows)),
                  errors=sorted(set(errors)), warnings=warnings, unresolvedReferences=unresolved, buildScenes=build_scenes,
                  packItemOverlaps=overlaps, sheets=asset_rows, inputSites=input_sites)
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / 'source-audit.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf-8')
    rows = ['# Source audit', '', result['scope'], '', f'Counts: {result["counts"]}', '', '## Errors', '']
    rows += ['- ' + e for e in result['errors']] or ['None found in the checks above.']
    rows += ['', '## Follow-up', ''] + ['- ' + w for w in warnings]
    rows += ['', '## Asset inventory', '', '| Sheet | Pixels | PPU | Pivot | Clips |', '|---|---|---|---|---|']
    rows += [f'| {s["file"]} | {s["width"]}×{s["height"]} | {s["ppu"]} | {s["pivot"]} | {", ".join(c["name"] for c in s["clips"])} |' for s in asset_rows]
    (OUT / 'source-audit.md').write_text('\n'.join(rows) + '\n', encoding='utf-8')
    print(json.dumps(dict(counts=result['counts'], errorCount=len(result['errors']),
                          buildSceneUnresolved=[r for r in unresolved if r['inBuild']], warnings=warnings), ensure_ascii=False, indent=2))
    return len(result['errors'])


if __name__ == '__main__':
    raise SystemExit(bool(run()))
