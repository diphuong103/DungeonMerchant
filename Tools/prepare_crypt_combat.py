"""Copy existing combat sheets unchanged and prepare deterministic Unity sprite slicing.

Run from the project root. Source assets and the idle overview are never modified.
"""
from pathlib import Path
import hashlib
import json
import shutil
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SOURCE = Path('C:/Users/Admin/Downloads/quai-pixel-sprites')
GENERATED = ROOT / 'Artifacts/GeneratedEnemies/Level01_v1'
DEST = ROOT / 'Assets/Game/Art/Environments/Level01_Crypt/Enemies/_Combat'
TARGETS = dict(bone_rat=.7, crypt_acolyte=1.05, crow_archer=1.15, bat_mage=1.05,
               corpse_maggot=.7, poison_toad=.85, blood_spider=1.5, hellhound=1.5,
               evil_eye=1.25, chain_executioner=2.15, night_witch=2.05,
               venom_serpent_priestess=2.1, four_armed_demon=2.3, abyss_overlord=3.1)


def frame(enemy, state, direction, index, x, y, w, h, pivot=(.5, .08)):
    return dict(name=f'{enemy}_{state}_{direction}_{index:02}', state=state, direction=direction,
                index=index, x=x, y=y, w=w, h=h, pivotX=pivot[0], pivotY=pivot[1])


def main():
    sheets = []

    def add(enemy, source, frames, suffix=''):
        with Image.open(source) as image:
            width, height = image.size
            alpha = image.convert('RGBA').getchannel('A')
            samples = [f for f in frames if f['state'] in ('idle', 'walk')] or frames[:4]
            heights = []
            for f in samples:
                box = alpha.crop((f['x'], f['y'], f['x']+f['w'], f['y']+f['h'])).getbbox()
                if box: heights.append(box[3]-box[1])
        path = DEST / enemy / (enemy + suffix + '_sheet.png')
        path.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source, path)
        digest = hashlib.sha256(path.read_bytes()).hexdigest()
        assert digest == hashlib.sha256(source.read_bytes()).hexdigest()
        sheets.append(dict(enemyId=enemy, path=path.relative_to(ROOT).as_posix(), width=width, height=height,
                           ppu=max(heights)/TARGETS[enemy], frames=frames, sha256=digest))

    for enemy in ['bone_rat', 'bat_mage', 'poison_toad', 'corpse_maggot']:
        source = GENERATED / f'{enemy}_four_direction_sheet_v1.png'
        metadata = json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
        frames = [frame(enemy, f['state'], f['direction'], f['index'], **f['frame'], pivot=f['pivot'])
                  for f in metadata['frames']]
        add(enemy, source, frames)

    meta = json.loads((SOURCE / 'MonsterSprites/MonsterSprites/sprite_meta.json').read_text(encoding='utf-8'))['e1']
    w, h = meta['frame_size']
    frames = []
    for key, row in meta['rows'].items():
        state, direction = key.rsplit('_', 1)
        frames.extend(frame('crypt_acolyte', state, direction, i, i*w, row['row']*h, w, h, meta['unity_pivot'])
                      for i in range(row['frames']))
    add('crypt_acolyte', SOURCE / 'MonsterSprites/MonsterSprites/e1/e1_master_sheet.png', frames)

    for enemy, filename, cell, states in [
        ('crow_archer', 'Quathu_spritesheet.png', 64, ['idle','walk','attack','special','death']),
        ('hellhound', 'SoiDiaNguc_spritesheet.png', 96, ['idle','walk','attack','special','death']),
        ('blood_spider', 'Nhen-Chua-Mau_sheet.png', 96, ['walk','attack','hurt','death']),
        ('evil_eye', 'Nhan-Ma_sheet.png', 48, ['walk','attack','hurt','death']),
    ]:
        matches = list(SOURCE.rglob(filename))
        if not matches and enemy in ('blood_spider', 'evil_eye'):
            needle = 'Nhen' if enemy == 'blood_spider' else 'Nhan'
            matches = [p for p in SOURCE.rglob('*.png') if needle.lower() in p.name.lower() and ('sheet' in p.name.lower())]
        assert len(matches) == 1, (enemy, matches)
        frames = []
        for state_index, state in enumerate(states):
            if state == 'special': continue  # Never bind skill rows on regular/elite enemies.
            for direction_index, direction in enumerate(['down', 'left', 'right', 'up']):
                count = 3 if state == 'hurt' else 6
                for i in range(count):
                    frames.append(frame(enemy, state, direction, i, i*cell, (state_index*4+direction_index)*cell, cell, cell))
        add(enemy, matches[0], frames)

    minis = dict(chain_executioner='dao_phu_xieng_xich', night_witch='da_nu_vu',
                 venom_serpent_priestess='xa_nu_doc', four_armed_demon='ma_vuong_bon_tay')
    for enemy, name in minis.items():
        source = SOURCE / 'files_miniboss' / (name + '_sheet.png')
        metadata = json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
        w, h = metadata['frame_size']; px, py = metadata['pivot_px']; frames = []
        for row in metadata['rows']:
            state = row['animation']
            if state == 'hit': state = 'hurt'
            frames.extend(frame(enemy, state, row['direction'], i, i*w, row['row']*h, w, h, (px/w, 1-py/h))
                          for i in range(row['frames']))
        add(enemy, source, frames)

    for suffix, name in [('idle', 'abyss_overlord_idle_hurt_four_direction_sheet_v1'),
                         ('actions', 'abyss_overlord_actions_four_direction_sheet_v1')]:
        source = GENERATED / (name + '.png'); metadata = json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
        states = {'attack_melee':'attack', 'earthquake_slash':'special'}
        frames = []
        for f in metadata['frames']:
            state = states.get(f['state'], f['state'])
            if state not in ['idle','hurt','attack','special','death']: continue
            frames.append(frame('abyss_overlord', state, f['direction'], f['index'], **f['frame'], pivot=f['pivot']))
        add('abyss_overlord', source, frames, '_' + suffix)
    source = SOURCE / 'boss/walk-4dir-sheet.png'
    metadata = json.loads((SOURCE / 'boss/walk-4dir.json').read_text(encoding='utf-8'))
    frames = [frame('abyss_overlord', 'walk', ['down','left','right','up'][i//4], i%4,
                    f['x'], f['y'], f['w'], f['h'], (.5, .035)) for i,f in enumerate(metadata['frames'])]
    add('abyss_overlord', source, frames, '_walk')

    plan = json.loads((ROOT/'Artifacts/Level01SpawnPlan/level01-spawn-plan.json').read_text(encoding='utf-8'))
    payload = dict(sheets=sheets, zones=[dict(cells=[dict(x=x,y=y) for x,y in plan['proposed_zone_floor_cells'][f'Z{i}']]) for i in range(1,6)])
    destination = ROOT/'Assets/Game/Data/Levels/crypt-combat-import.json'
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding='utf-8')
    print(f'Prepared {len(sheets)} unchanged sheets / {sum(len(s["frames"]) for s in sheets)} slices.')


if __name__ == '__main__':
    main()
