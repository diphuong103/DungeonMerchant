"""Generate the proposed spawn data/map; does not write into Assets or change a scene."""
from collections import Counter, deque
from pathlib import Path
import json
import math
from PIL import Image, ImageDraw, ImageFont
from audit_spawn_layout import ROOT, read_geometry, check_cell, box_distance

OUT = Path(__file__).resolve().parent
ENEMIES = {
    'bone_rat': ('Chuột Xương', 'regular'),
    'crypt_acolyte': ('Tín Đồ Hầm Mộ', 'regular'),
    'crow_archer': ('Quạ Xạ Thủ', 'regular'),
    'bat_mage': ('Dơi Pháp Sư', 'regular'),
    'corpse_maggot': ('Giòi Nuốt Xác', 'regular'),
    'poison_toad': ('Cóc Độc', 'regular'),
    'blood_spider': ('Nhện Chúa Máu', 'elite'),
    'hellhound': ('Sói Địa Ngục', 'elite'),
    'evil_eye': ('Nhãn Ma', 'regular'),
    'chain_executioner': ('Đao Phủ Xiềng Xích', 'miniboss'),
    'night_witch': ('Dạ Nữ Vu', 'miniboss'),
    'venom_serpent_priestess': ('Xà Nữ Độc', 'miniboss'),
    'four_armed_demon': ('Ma Vương Bốn Tay', 'miniboss'),
    'abyss_overlord': ('Lãnh Chúa Vực Thẳm', 'final_boss'),
}
CELLS = {
    'Z1': [(6,-14),(8,-14),(5,-17),(9,-19),(7,-18),(6,-20)],
    'Z2': [(16,-10),(17,-13),(19,-17),(20,-18),(18,-10),(19,-18)],
    'Z3': [(18,-23),(24,-23),(27,-24),(21,-20),(22,-24),(22,-22)],
    'Z4': [(28,-9),(32,-6),(36,-8),(31,-10),(33,-9),(34,-7)],
    'Z5': [(45,-10),(48,-12),(46,-15),(49,-7),(46,-12),(47,-14)],
}
NAMES = ['Lối vào', 'Hành lang cổ', 'Phòng nguyền rủa', 'Điện thờ cổ', 'Phòng Boss']
TRIGGERS = [
    {'id':'T1','cell':[6,-12],'size_world':[10.2,1.2],'event':'player_enter','requires':[], 'starts':'Z1-W1'},
    {'id':'T2a','cell':[17,-12],'size_world':[10.2,2.2],'event':'player_enter','requires':['Z1_CLEARED'], 'starts':'Z2-W1'},
    {'id':'T2b','cell':[17,-15],'size_world':[10.2,2.2],'event':'player_enter','requires':['Z2_ENCOUNTER_STARTED'], 'latch_until_W1_clear':True, 'starts':'Z2-W2 after W1 clear'},
    {'id':'T3','cell':[20,-21],'size_world':[6,1.2],'event':'player_enter','requires':['Z2_CLEARED'], 'starts':'Z3-W1'},
    {'id':'T4','cell':[31,-10],'size_world':[2,2],'event':'player_interact','requires':['Z3_CLEARED'], 'starts':'Z4-W1 / Z4-W2'},
    {'id':'T5','cell':[44,-12],'size_world':[2,2],'event':'player_interact','requires':['Z1_CLEARED','Z2_CLEARED','Z3_CLEARED','Z4_CLEARED','FOUR_UNIQUE_SEALS'], 'starts':'Z5-P1'},
]
GATES = [
    {'id':'G12','world':[26,-27],'size_world':[0.4,6.2],'opens_when':['Z1_CLEARED'], 'purpose':'Main west-to-corridor passage'},
    {'id':'G13','world':[26,-41],'size_world':[0.4,6.2],'opens_when':['Z2_CLEARED'], 'purpose':'Block lower west-to-cursed-room shortcut until Z2 clear'},
    {'id':'G23','world':[40,-38],'size_world':[8.2,0.4],'opens_when':['Z2_CLEARED'], 'purpose':'South corridor exit below the Night Witch arena; never between T2b and W2'},
    {'id':'G23b','world':[44,-35],'size_world':[0.4,6.2],'opens_when':['Z2_CLEARED'], 'purpose':'Eastern side opening of the Night Witch arena; closes the bypass around G23'},
    {'id':'G34','world':[64,-30],'size_world':[4.2,0.4],'opens_when':['Z3_CLEARED'], 'purpose':'Two-cell neck below Sanctum Stairway'},
    {'id':'G45','world':[86,-21],'size_world':[0.4,6.2],'opens_when':['Z1_CLEARED','Z2_CLEARED','Z3_CLEARED','Z4_CLEARED','FOUR_UNIQUE_SEALS'], 'purpose':'Eastern bridge; closes during final ritual after player is inside'},
]


def entry(enemy, marker, *fallbacks):
    return {'enemy':enemy, 'marker':marker, 'fallback_markers':list(fallbacks), 'count':1}


def wave(wid, condition, entries, delay=1.5, telegraph=0.6, stagger=0.25):
    return {'id':wid, 'start_condition':condition, 'intermission_seconds':delay,
            'telegraph_seconds':telegraph, 'spawn_stagger_seconds':stagger,
            'entries':entries, 'alive_cap':3,
            'complete_condition':'All registered enemies dead AND pending spawns == 0; death events are deduplicated.'}


WAVES = [
    wave('Z1-W1','T1 first entry', [entry('bone_rat','1A','1C','1F'),entry('bone_rat','1B','1E','1F')],0),
    wave('Z1-W2','Z1-W1 clear', [entry('bone_rat','1B','1E','1F'),entry('crypt_acolyte','1C','1E','1F')]),
    wave('Z1-W3','Z1-W2 clear', [entry('chain_executioner','1D','1F'),entry('bone_rat','1C','1E','1F'),entry('crypt_acolyte','1E','1F','1B')],2,1,0.4),
    wave('Z2-W1','T2a first entry after Z1 clear', [entry('crow_archer','2A','2E'),entry('crow_archer','2E','2A'),entry('bat_mage','2B','2F')],0),
    wave('Z2-W2','Z2-W1 clear AND player crosses T2b; latch the crossing if it occurred during W1', [entry('crow_archer','2C','2F'),entry('bat_mage','2D','2F')]),
    wave('Z2-W3','Z2-W2 clear', [entry('night_witch','2C','2F','2D')],2,1),
    wave('Z3-W1','T3 first entry after Z2 clear', [entry('corpse_maggot','3A','3D'),entry('corpse_maggot','3F','3E'),entry('poison_toad','3B','3C')],0,0.8),
    wave('Z3-W2','Z3-W1 clear', [entry('poison_toad','3B','3F'),entry('blood_spider','3C','3E')],1.5,0.8),
    wave('Z3-W3','Z3-W2 clear', [entry('venom_serpent_priestess','3E','3B','3D')],2,1),
    wave('Z4-W1','Interact T4 after Z3 clear', [entry('evil_eye','4A','4C','4F'),entry('crypt_acolyte','4D','4E'),entry('crypt_acolyte','4E','4F')],0),
    wave('Z4-W2','Z4-W1 clear AND new interaction at T4; interaction cannot be buffered from W1', [entry('hellhound','4A','4E'),entry('evil_eye','4E','4F','4C')],1.5),
    wave('Z4-W3','Z4-W2 clear', [entry('four_armed_demon','4B','4E'),entry('evil_eye','4F','4C','4A')],2,1,0.4),
    wave('Z5-P1','Interact T5 with four cleared zones and four unique seals; close G45 safely; ritual 1.5s', [entry('abyss_overlord','5B','5E')],0,1),
    wave('Z5-P2','Boss alive crosses HP <= 50% once; cancel pending adds when boss dies', [entry('crypt_acolyte','5A','5E','5D'),entry('crypt_acolyte','5C','5F','5D')],0,1,0.4),
]


def save_json(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')


def partition_floor(geometry):
    floor = {tuple(c) for c in geometry['tilemaps']['Ground']} - {tuple(c) for c in geometry['tilemaps']['Walls']}

    def gate_between(a,b):
        ax,ay=2*a[0]+1,2*a[1]+1; bx,by=2*b[0]+1,2*b[1]+1
        for gate in GATES:
            gx,gy=gate['world'];w,h=gate['size_world']
            if w<h and min(ax,bx)<gx<max(ax,bx) and abs(ay-gy)<=h/2:return True
            if h<w and min(ay,by)<gy<max(ay,by) and abs(ax-gx)<=w/2:return True
        return False

    zones={}
    for z,cells in CELLS.items():
        seed=tuple(cells[0]);seen={seed};queue=deque([seed])
        while queue:
            a=queue.popleft();x,y=a
            for b in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
                if b in floor and b not in seen and not gate_between(a,b):seen.add(b);queue.append(b)
        assert all(tuple(c) in seen for c in cells), (z,'marker outside proposed gate partition')
        assert all(not seen.intersection(previous) for previous in zones.values()), (z,'gate bypass remains')
        zones[z]=seen
    assert set.union(*zones.values()) == floor, 'Unassigned floor cells'
    return {z:sorted([list(c) for c in cells]) for z,cells in zones.items()}


def main():
    geometry = read_geometry()
    save_json(OUT/'scene-geometry.json', geometry)
    zone_cells = partition_floor(geometry)
    markers = []
    for z, cells in CELLS.items():
        for letter, cell in zip('ABCDEF', cells):
            mid = z[1]+letter
            result = check_cell(geometry, list(cell), 1.1 if mid == '5B' else 0.85)
            assert result['pass'], (mid, result)
            markers.append({'id':mid, 'zone':z, 'cell':list(cell), 'world':result['world'],
                            'use':'primary_or_fallback', 'geometry_audit':result})
    marker_ids = {m['id'] for m in markers}
    totals = Counter()
    roles = Counter()
    for w in WAVES:
        for e in w['entries']:
            assert e['marker'] in marker_ids and all(m in marker_ids for m in e['fallback_markers'])
            assert all(m[0] == w['id'][1] for m in [e['marker']]+e['fallback_markers'])
            totals[e['enemy']] += e['count']
            roles[ENEMIES[e['enemy']][1]] += e['count']
    assert sum(totals.values()) == 29
    assert roles == {'regular':22, 'elite':2, 'miniboss':4, 'final_boss':1}
    for t in TRIGGERS:
        t['world'] = [2*t['cell'][0]+1,2*t['cell'][1]+1]
        assert check_cell(geometry,t['cell'],0.45)['pass'], t
    plan = {
        'status':'PROPOSAL_NOT_IMPLEMENTED', 'schema':'planning-only; not a Unity runtime importer schema',
        'scene':geometry['scene'], 'scene_sha256':geometry['sha256'],
        'coordinate_system':{'cell':'Ground Tilemap cell (x,y)', 'world':'(2*x+1,2*y+1) for current Grid only',
                             'implementation':'Ground.GetCellCenterWorld; actor root outside scaled Grid'},
        'policy':{'regular_and_elite_basic_only':True, 'special_roles':['miniboss','final_boss'],
                  'final_boss':'abyss_overlord','max_alive_global':3,'max_concurrent_encounters':1,
                  'min_spawn_player_distance_world':3,'min_actor_edge_gap_world':0.6,
                  'spawn_requires_current_camera_visibility':True,
                  'first_attack_grace_seconds':0.8,'regular_min_telegraph_seconds':0.6,
                  'blocked_marker_retry_seconds':0.25,'blocked_marker_relocate_prompt_after_seconds':2,
                  'no_spawn_overlap_or_forced_spawn':True,
                  'retreat':'Suspend active encounter outside its authored leash polygon; preserve IDs, HP, wave and dead count; return survivors home without respawning copies.',
                  'one_time_only_per_run':True,'normal_wave_waits_for_all_dead_and_no_pending':True},
        'counts':{'base_without_boss_adds':27,'conditional_boss_adds':2,'maximum_per_run':29,
                  'by_enemy':dict(totals),'by_role_including_boss_adds':dict(roles)},
        'enemies':{k:{'display_name':n,'role':r,'special_allowed':r in ('miniboss','final_boss')} for k,(n,r) in ENEMIES.items()},
        'zones':[{'id':f'Z{i+1}','name':n,'waves':[w['id'] for w in WAVES if w['id'].startswith(f'Z{i+1}-')],
                  'total_spawn_count':sum(e['count'] for w in WAVES if w['id'].startswith(f'Z{i+1}-') for e in w['entries']),
                  'target_seconds':[55,50,50,50,65][i]} for i,n in enumerate(NAMES)],
        'markers':markers,'triggers':TRIGGERS,'proposed_gates':GATES,'waves':WAVES,
        'proposed_zone_floor_cells':zone_cells,
        'known_limits':['Serialized geometry only; prefab/runtime colliders and actual actor footprints unverified.',
                        'Trigger/gate full bounds and leash polygons require Unity authoring and playtest.',
                        '4-5 minute pacing is a target; DPS/loadout not fixed.']}
    save_json(OUT/'level01-spawn-plan.json',plan)
    validation = {'scene_sha256':geometry['sha256'], 'ground_cells':len(geometry['tilemaps']['Ground']),
                  'wall_cells':len(geometry['tilemaps']['Walls']), 'active_scene_solid_boxes':len(geometry['solid_boxes']),
                  'markers_passed':len(markers),'markers_total':len(markers),
                  'gate_partition_floor_graph':{'independent_zones_with_all_gates_closed':len(zone_cells),
                                                'cells_by_zone':{z:len(cells) for z,cells in zone_cells.items()},
                                                'all_markers_in_assigned_zone':True,
                                                'scope':'4-neighbor Ground cell graph only; does not simulate actor movement/physics.'},
                  'marker_references_valid':True,'counts':plan['counts'],
                  'excluded_skill_roles':True,'unity_playtest':'NOT_RUN', 'scope':geometry['scope']}
    save_json(OUT/'validation.json',validation)
    draw_map(geometry,plan)
    print(json.dumps({'counts':plan['counts'],'markers_checked':len(markers),'output':str(OUT)},ensure_ascii=False))


def draw_map(g,p):
    im=Image.new('RGB',(1700,1190),'#131923'); d=ImageDraw.Draw(im)
    regular='C:/Windows/Fonts/arial.ttf'; bold='C:/Windows/Fonts/arialbd.ttf'
    f=lambda n,b=False:ImageFont.truetype(bold if b else regular,n)
    d.text((30,18),'MÀN 1 — VỊ TRÍ SPAWN ĐỀ XUẤT',font=f(30,True),fill='white')
    d.text((30,58),'27 quái tuyến chính + 2 quái Boss gọi một lần = tối đa 29 | tối đa 3 địch sống đồng thời',font=f(21),fill='#cbd4e2')
    ox,oy,s=46,115,28
    pt=lambda x,y:(ox+x*s,oy+(-y)*s)
    colors=['#6ee2b1','#75bdff','#ffbc79','#c49bff','#ff89b3']
    for name,color in [('Walls','#877687'),('Ground','#45536a')]:
        for x,y in g['tilemaps'][name]:
            a,b=pt(x,y+1);d.rectangle((a,b,a+s,b+s),fill=color)
    # Serialized solid decoration footprints, transformed to world then plotted in cell coordinates.
    for box in g['solid_boxes']:
        x0,y0,x1,y1=box['bounds'];a,b=pt(x0/2,y1/2);c,e=pt(x1/2,y0/2)
        d.rectangle((a,b,c,e),fill='#a46e48',outline='#daa775')
    for gate in p['proposed_gates']:
        x,y=gate['world'];w,h=gate['size_world'];a,b=pt((x-w/2)/2,(y+h/2)/2);c,e=pt((x+w/2)/2,(y-h/2)/2)
        d.rectangle((a,b,c,e),fill='#ef6464');d.text((a+5,b-22),gate['id'],font=f(16,True),fill='#ffb2b2',stroke_width=2,stroke_fill='#131923')
    for m in p['markers']:
        x,y=pt(m['cell'][0]+.5,m['cell'][1]+.5);col=colors[int(m['zone'][1])-1]
        miniboss=m['id'] in ['1D','2C','3E','4B','5B']
        if miniboss:d.rectangle((x-8,y-8,x+8,y+8),fill=col,outline='white',width=2)
        else:d.ellipse((x-6,y-6,x+6,y+6),fill=col,outline='#131923',width=1)
        # Labels remain legible with dense groups around the altar.
        dx,dy=(8,-20) if m['id'] in ['3F','4F','4C','5E'] else (8,2)
        if m['id']=='2F':dx,dy=-28,8
        d.text((x+dx,y+dy),m['id'],font=f(17,True),fill=col,stroke_width=2,stroke_fill='#131923')
    for t in p['triggers']:
        x,y=pt(t['world'][0]/2,t['world'][1]/2)
        d.polygon([(x,y-9),(x+9,y),(x,y+9),(x-9,y)],outline='#ffe88a',width=2)
        d.text((x-35,y-27),t['id'],font=f(16,True),fill='#ffe88a',stroke_width=2,stroke_fill='#131923')
    for lm in g['landmarks']:
        if lm['name'] in ['Entry Stairway','Sanctum Stairway','Boss_Throne']:
            x,y=pt(lm['world'][0]/2,lm['world'][1]/2)
            d.text((x-38,y-32),{'Entry Stairway':'LỐI VÀO','Sanctum Stairway':'CẦU THANG','Boss_Throne':'NGAI'}[lm['name']],font=f(15),fill='#e7e7ed',stroke_width=2,stroke_fill='#131923')
    for y in range(-5,-31,-5):
        d.text((7,pt(0,y)[1]-9),str(y),font=f(14),fill='#a8b5ca')
    for x in range(5,55,5):d.text((pt(x,0)[0]-5,92),str(x),font=f(14),fill='#a8b5ca')
    # Legend to the right of the map.
    lx=1580
    for i,col in enumerate(colors):
        yy=180+i*110
        d.text((lx,yy),f'Z{i+1}',font=f(25,True),fill=col)
        d.text((lx,yy+35),f'{[7,6,6,7,3][i]} quái',font=f(19),fill='white')
    d.text((30,990),'● Điểm thường / dự phòng   ■ Miniboss / Boss   ◇ Trigger / tương tác   Đỏ: rào tiến độ đề xuất   Nâu: collider vật cản',font=f(20),fill='#e2e7ef')
    d.text((30,1027),'Tuyến: Z1 phía tây → Z2 hành lang → Z3 sảnh phía nam → Z4 điện thờ phía bắc → Z5 phòng phía đông.',font=f(21),fill='white')
    d.text((30,1064),'T2b chỉ mở lượt quái phía nam sau khi dọn nhóm phía bắc. G13 chặn lối tắt từ Z1 xuống Z3.',font=f(20),fill='#cbd4e2')
    d.text((30,1101),'Tọa độ trên hình là ô Tilemap; world center hiện tại = (2x+1, 2y+1). Hình mô tả dữ liệu, không phải ảnh game.',font=f(18),fill='#bdc7d7')
    d.text((30,1134),'30/30 marker qua kiểm tra sàn/tường và BoxCollider2D tuần tự hóa; footprint thật, cầu thang và đường đi cần kiểm tra trong Unity.',font=f(18),fill='#ffdc92')
    im.save(OUT/'level01-spawn-layout.png')


if __name__=='__main__':
    import sys
    sys.stdout.reconfigure(encoding='utf-8')
    main()
