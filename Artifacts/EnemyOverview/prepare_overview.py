"""Copy overview sheets without altering pixels; expand all waves into distinct preview positions."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import sys
from collections import Counter
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent
ART = 'Assets/Game/Art/Environments/Level01_Crypt/Enemies/'
GENERATED = ROOT/'Artifacts/GeneratedEnemies/Level01_v1'
DOWNLOADS = Path('C:/Users/Admin/Downloads/quai-pixel-sprites/files_miniboss')


def main():
    plan = json.loads((ROOT/'Artifacts/Level01SpawnPlan/level01-spawn-plan.json').read_text(encoding='utf-8'))
    spec = importlib.util.spec_from_file_location('spawn_audit', ROOT/'Artifacts/Level01SpawnPlan/audit_spawn_layout.py')
    audit = importlib.util.module_from_spec(spec); spec.loader.exec_module(audit)
    geometry = audit.read_geometry()
    sheets = {
        'bone_rat':'bone_rat_four_direction_sheet_v1',
        'bat_mage':'bat_mage_four_direction_sheet_v1',
        'poison_toad':'poison_toad_four_direction_sheet_v1',
        'corpse_maggot':'corpse_maggot_four_direction_sheet_v1',
        'blood_spider':'blood_spider_idle_four_direction_sheet_v1',
        'evil_eye':'evil_eye_idle_four_direction_sheet_v1',
        'abyss_overlord':'abyss_overlord_idle_hurt_four_direction_sheet_v1',
    }
    minis = {'chain_executioner':'dao_phu_xieng_xich','night_witch':'da_nu_vu',
             'venom_serpent_priestess':'xa_nu_doc','four_armed_demon':'ma_vuong_bon_tay'}
    existing = {
        'crow_archer':ART+'Area02_AncientCorridor/Regular/CrowArcher/crow_archer_sheet.png',
        'hellhound':ART+'Area04_AncientSanctum/Regular/Hellhound/hellhound_sheet.png',
        'crypt_acolyte':ART+'Area01_Entrance/Regular/CryptAcolyte/crypt_acolyte_idle_down.png',
    }
    target_heights = {'bone_rat':.7,'bat_mage':1.05,'poison_toad':.85,'corpse_maggot':.7,
                      'blood_spider':1.5,'evil_eye':1.25,'abyss_overlord':3.1,
                      'chain_executioner':2.15,'night_witch':2.05,'venom_serpent_priestess':2.1,
                      'four_armed_demon':2.3,'crow_archer':1.15,'hellhound':1.5,'crypt_acolyte':1.05}
    visuals=[]
    for enemy, info in plan['enemies'].items():
        if enemy in sheets:
            source = GENERATED/(sheets[enemy]+'.png')
            metadata = json.loads((GENERATED/(sheets[enemy]+'.json')).read_text(encoding='utf-8'))
            clip = next(c for c in metadata['clips'] if c['state']=='idle' and c['direction']=='down')
            frames=[]
            for i in clip['frame_indices']:
                f=metadata['frames'][i]; r=f['frame']
                frames.append(dict(name=f['filename'],x=r['x'],y=r['y'],w=r['w'],h=r['h'],
                                   pivotX=f['pivot'][0],pivotY=f['pivot'][1]))
            ppu=metadata['meta']['ppu_proposed']; fps=clip['fps']; is_existing=False
        elif enemy in minis:
            source=DOWNLOADS/(minis[enemy]+'_sheet.png')
            metadata=json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
            row=next(r for r in metadata['rows'] if r['animation']=='idle' and r['direction']=='down')
            w,h=metadata['frame_size'];px,py=metadata['pivot_px']
            frames=[dict(name=f'{enemy}_idle_down_{i:02}',x=i*w,y=row['row']*h,w=w,h=h,
                         pivotX=px/w,pivotY=1-py/h) for i in range(row['frames'])]
            ppu=48;fps=row['fps'];is_existing=False
        else:
            source=ROOT/existing[enemy];is_existing=True;ppu=32;fps=6
            if enemy=='crypt_acolyte':
                with Image.open(source) as image:w,h=image.size
                frames=[dict(name=source.stem,x=0,y=0,w=w,h=h,pivotX=.5,pivotY=0)]
            else:
                frames=[dict(name=f'{enemy}_idle_down_{i:02}',x=i*64,y=0,w=64,h=64,pivotX=.5,pivotY=.08) for i in range(6)]
        with Image.open(source) as image:
            image=image.convert('RGBA');height=image.height
            visible_heights=[]
            for frame in frames:
                x,y,w,h=[frame[k] for k in ('x','y','w','h')]
                bounds=image.crop((x,y,x+w,y+h)).getchannel('A').getbbox()
                assert bounds, (enemy,frame['name'],'empty idle frame')
                visible_heights.append(bounds[3]-bounds[1])
        asset_path=existing[enemy] if is_existing else ART+f'_Overview/{enemy}/{enemy}_sheet.png'
        if not is_existing:
            destination=ROOT/asset_path;destination.parent.mkdir(parents=True,exist_ok=True)
            shutil.copy2(source,destination)
            assert hashlib.sha256(source.read_bytes()).digest()==hashlib.sha256(destination.read_bytes()).digest()
        visuals.append(dict(id=enemy,displayName=info['display_name'],role=info['role'],assetPath=asset_path,
                            sourcePath=str(source),existing=is_existing,textureHeight=height,ppu=ppu,fps=fps,
                            scale=round(target_heights[enemy]*ppu/max(visible_heights),6),frames=frames,
                            sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest()))
    markers={m['id']:m for m in plan['markers']}
    raw=[(wave,entry) for wave in plan['waves'] for entry in wave['entries']]
    # Reserve bosses first so an earlier wave cannot occupy a reused boss marker in the overview.
    raw.sort(key=lambda pair: 0 if plan['enemies'][pair[1]['enemy']]['role'] in ('miniboss','final_boss') else 1)
    placements=[]
    radii={'regular':.4,'elite':.55,'miniboss':.75,'final_boss':1.1}
    for wave,entry in raw:
        enemy=entry['enemy'];role=plan['enemies'][enemy]['role'];zone=wave['id'][:2];radius=radii[role]
        preferred=markers[entry['marker']]['cell']
        candidates=[markers[m]['cell'] for m in [entry['marker']]+entry['fallback_markers']]
        candidates+=sorted(plan['proposed_zone_floor_cells'][zone],key=lambda c:(c[0]-preferred[0])**2+(c[1]-preferred[1])**2)
        for cell in candidates:
            check=audit.check_cell(geometry,cell,radius)
            if not check['pass']:continue
            x,y=check['world']
            if any((x-p['x'])**2+(y-p['y'])**2 < (radius+p['clearanceRadius']+.35)**2 for p in placements):continue
            placements.append(dict(enemyId=enemy,zone=zone,wave=wave['id'],sourceMarker=entry['marker'],
                                   cellX=cell[0],cellY=cell[1],x=x,y=y,clearanceRadius=radius,
                                   instanceId=f'{wave["id"]}_{enemy}_{len(placements)+1:02}'))
            break
        else:raise RuntimeError(f'No overview position for {enemy} in {zone}')
    placements.sort(key=lambda p:(p['zone'],p['wave'],p['instanceId']))
    counts=Counter(p['zone'] for p in placements)
    assert len(placements)==29 and counts=={'Z1':7,'Z2':6,'Z3':6,'Z4':7,'Z5':3}
    manifest=dict(status='VISUAL_OVERVIEW_ONLY_NO_COMBAT',visuals=visuals,placements=placements)
    (OUT/'overview-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print('Prepared',len(visuals),'visual types /',len(placements),'actors; zones',dict(counts))
    for v in visuals:print(v['id'],len(v['frames']),'idle frames; scale',v['scale'])


if __name__=='__main__':
    sys.stdout.reconfigure(encoding='utf-8');main()
