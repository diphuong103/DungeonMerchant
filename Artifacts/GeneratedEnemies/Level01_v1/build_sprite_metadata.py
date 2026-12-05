"""Package ImageGen artwork into a strict Unity sprite grid and JSON metadata.

Preserve raw outputs. Only copy frame rectangles into transparent padded cells;
no resizing, redrawing, palette changes or synthesized pixels.
"""
from pathlib import Path
import collections
import hashlib
import json
import math
import shutil

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent
SPECS = json.loads((ROOT / "generation-prompts.json").read_text(encoding="utf-8"))["specs"]
RESULTS = {r["name"]: r for r in json.loads((ROOT / "generation-results.json").read_text(encoding="utf-8"))}
DIRS = ["down", "left", "right", "up"]
PPU = {"bone_rat": 64, "poison_toad": 64, "bat_mage": 64, "corpse_maggot": 64,
       "crow_archer": 160, "hellhound": 96, "blood_spider": 128, "evil_eye": 128,
       "abyss_overlord": 48}


def bands(mask, expected, nominal_height):
    used = (mask.sum(axis=1) > 4).tolist()
    runs = []
    start = None
    for y, value in enumerate(used + [False]):
        if value and start is None:
            start = y
        elif not value and start is not None:
            if y - start > 2:
                runs.append([start, y])
            start = None
    merged = []
    for first, last in runs:
        if merged and first - merged[-1][1] < max(12, nominal_height * 0.12):
            merged[-1][1] = last
        else:
            merged.append([first, last])
    if len(merged) != expected:
        raise ValueError(f"Expected {expected} visual rows, found {len(merged)}: {merged}")
    return merged


def frame_labels(spec, row, col):
    kind = spec["kind"]
    if kind == "single_state":
        return spec["state"], DIRS[row], col
    if kind == "boss_idle_hurt":
        return ("idle" if row < 4 else "hurt"), DIRS[row % 4], col
    if kind == "ordinary_full" and row >= 8:
        return "death", DIRS[row - 8], col
    actions = ["idle", "walk", "attack", "hurt"] if kind == "ordinary_full" else [
        "attack_melee", "attack_ranged", "earthquake_slash", "aoe_cast", "summon", "death"]
    direction = DIRS[(row % 2) * 2 + col // 4]
    return actions[row // 2], direction, col % 4


def fit_origin(desired, low, high, size, limit):
    # Preserve the whole measured body inside its uniform-size rect.
    origin = min(max(desired, high - size), low)
    return max(0, min(origin, limit - size))


report = {"generator": "built-in image_gen", "packaging": "crop_and_pack_no_resampling_raw_preserved",
          "review_status": "format_checked_art_and_motion_review_required", "assets": []}
viewer_items = []
for spec in SPECS:
    name = spec["name"]
    source = Path(RESULTS[name]["path"])
    target = ROOT / (name + ".png")
    raw = ROOT / "Raw" / target.name
    raw.parent.mkdir(exist_ok=True)
    if not raw.exists():
        shutil.copy2(source, raw)
    if hashlib.sha256(source.read_bytes()).digest() != hashlib.sha256(raw.read_bytes()).digest():
        raise ValueError(f"Raw PNG differs from generated output: {name}")
    im = Image.open(raw)
    if im.mode != "RGBA":
        raise ValueError(f"Not RGBA: {name}")
    w, h = im.size
    alpha = np.array(im.getchannel("A"))
    if alpha.min() != 0 or alpha.max() == 0:
        raise ValueError(f"Missing transparency or artwork: {name}")
    mask = alpha >= 32
    cols, rows = spec["grid"]
    row_bands = bands(mask, rows, h / rows)
    visible = []
    groups = collections.defaultdict(list)
    for row, (y0, y1) in enumerate(row_bands):
        for col in range(cols):
            x0, x1 = round(col * w / cols), round((col + 1) * w / cols)
            ys, xs = np.where(mask[y0:y1, x0:x1])
            if not len(xs):
                raise ValueError(f"Empty frame {name} at {col},{row}")
            box = [int(xs.min() + x0), int(ys.min() + y0), int(xs.max() + x0 + 1), int(ys.max() + y0 + 1)]
            state, direction, index = frame_labels(spec, row, col)
            item = {"box": box, "state": state, "direction": direction, "index": index,
                    "row": row, "col": col, "anchor_x": round((col + 0.5) * w / cols)}
            visible.append(item)
            groups[(state, direction)].append(item)

    minimum = 256 if spec["kind"] == "single_state" else 160 if spec["kind"] == "boss_idle_hurt" else 128
    largest = max(max(v["box"][2] - v["box"][0], v["box"][3] - v["box"][1]) for v in visible)
    size = max(minimum, math.ceil((largest + 8) / 16) * 16)
    if size > min(w, h):
        raise ValueError(f"Frame size exceeds PNG: {name}")
    ground = {key: max(v["box"][3] for v in values) for key, values in groups.items()}
    # Grow the logical cell, if needed, to keep every measured sprite padded
    # while sharing the same ground anchor. All output cells have one size.
    while True:
        placements = []
        for item in visible:
            x0, y0, x1, y1 = item["box"]
            sx, sy = max(0, x0 - 1), max(0, y0 - 1)
            ex, ey = min(w, x1 + 1), min(h, y1 + 1)
            dx = size // 2 - (item["anchor_x"] - sx)
            dy = round(size * 0.85) - (ground[(item["state"], item["direction"])] - sy)
            placements.append((sx, sy, ex, ey, dx, dy))
        if all(dx >= 2 and dy >= 2 and dx + ex - sx <= size - 2 and dy + ey - sy <= size - 2 for sx, sy, ex, ey, dx, dy in placements):
            break
        size += 16
        if size > 512:
            raise ValueError(f"Cannot fit frame anchors: {name}")
    packed = Image.new("RGBA", (cols * size, rows * size), (0, 0, 0, 0))
    frames = []
    warnings = []
    for item, placement in zip(visible, placements):
        x0, y0, x1, y1 = item["box"]
        sx, sy, ex, ey, dx, dy = placement
        rx, ry = item["col"] * size, item["row"] * size
        crop = im.crop((sx, sy, ex, ey))
        packed.paste(crop, (rx + dx, ry + dy))
        if packed.crop((rx + dx, ry + dy, rx + dx + crop.width, ry + dy + crop.height)).tobytes() != crop.tobytes():
            raise ValueError(f"Frame pixel copy failed: {name}")
        fps = spec["fps"][item["state"]]
        frames.append({"filename": f"{spec['enemy']}_{item['state']}_{item['direction']}_{item['index']:02}",
                       "frame": {"x": rx, "y": ry, "w": size, "h": size}, "rotated": False, "trimmed": False,
                       "duration": round(1000 / fps), "state": item["state"], "direction": item["direction"],
                       "index": item["index"], "pivot": [0.5, round(1 - round(size * 0.85) / size, 6)],
                       "ground_anchor_top_left_px": [size // 2, round(size * 0.85)],
                       "raw_source_rect": {"x": sx, "y": sy, "w": ex - sx, "h": ey - sy},
                       "raw_copy_offset": [dx, dy],
                       "measured_visible_bounds_raw": {"x": x0, "y": y0, "w": x1 - x0, "h": y1 - y0}})
    clips = []
    for state, direction in groups:
        indices = [i for i, f in enumerate(frames) if (f["state"], f["direction"]) == (state, direction)]
        clips.append({"name": f"{spec['enemy']}_{state}_{direction}", "state": state, "direction": direction,
                      "frame_indices": indices, "fps": spec["fps"][state], "loop": state in ("idle", "walk"),
                      "release_frame": None, "release_frame_status": "requires_animation_review" if "attack" in state or state in ["earthquake_slash", "aoe_cast", "summon"] else "not_applicable"})
    warnings.append("Art poses, facing directions and silhouette continuity require human/Unity motion review; geometry checks do not validate these.")
    warnings.append("Ground anchors are estimated from image bounds per clip/direction, not artist-authored foot sockets.")
    if spec["kind"] == "boss_actions":
        warnings.append("New actions have FOUR frames per direction; they are not drop-in replacements for existing EIGHT-frame clips. Retiming is required.")
    packed.save(target)
    data = {"frames": frames, "clips": clips,
            "meta": {"image": target.name, "format": "RGBA8888", "size": {"w": packed.width, "h": packed.height},
                     "character_id": spec["enemy"], "frame_size": [size, size], "coordinate_system": "frame rects top-left; pivots Unity normalized bottom-left",
                     "slice_mode": "grid_by_cell_size_with_json_clip_mapping", "columns": cols, "rows": rows, "ppu_proposed": PPU[spec["enemy"]],
                     "raw_image": "Raw/" + raw.name, "raw_size": [w, h], "pixel_processing": "copied_frame_rectangles_no_resampling",
                     "sha256": hashlib.sha256(target.read_bytes()).hexdigest(), "raw_source_sha256": hashlib.sha256(raw.read_bytes()).hexdigest(), "art_review": "pending", "geometry_validation": "passed",
                     "import_settings": {"texture_type": "Sprite", "sprite_mode": "Multiple", "filter": "Point", "compression": "None", "mipmap": False, "max_texture_size": 4096},
                     "ordinary_has_skills": False if spec["enemy"] != "abyss_overlord" else None,
                     "warnings": warnings}}
    (ROOT / (name + ".json")).write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    report["assets"].append({"name": name, "enemy": spec["enemy"], "png_size": [packed.width, packed.height], "raw_png_size": [w, h], "frame_size": [size, size], "frames": len(frames),
                              "clips": len(clips), "format": "RGBA PNG uniform grid + JSON", "geometry_validation": "passed", "warnings": warnings})
    viewer_items.append({"name": name, "image": target.name, "frames": frames, "clips": clips})

report["total_sheets"] = len(report["assets"])
report["total_frames"] = sum(a["frames"] for a in report["assets"])
report["total_clips"] = sum(a["clips"] for a in report["assets"])
(ROOT / "validation.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
html = r'''<!doctype html><html lang="vi"><meta charset="utf-8"><title>Level 1 — generated sprite review</title>
<style>body{background:#17202a;color:#eef;font:16px system-ui;max-width:1000px;margin:32px auto;padding:0 20px}select,button{padding:10px;margin:8px}canvas{display:block;border:1px solid #64748b;background:#293849;image-rendering:pixelated}pre{white-space:pre-wrap;color:#bfd1db}a{color:#c4b5fd}</style>
<h1>Level 1 — Sprite review</h1><p>PNG uniform grid + JSON. Geometry checked; pose/direction/timing review pending. Original assets unchanged.</p>
<select id="asset"></select><select id="clip"></select><button id="pause">Pause</button><canvas id="screen" width="600" height="440"></canvas><pre id="info"></pre>
<p><a href="validation.json">Validation report</a> · <a href="README.md">Import instructions</a> · <a href="generation-prompts.json">Generation prompts</a></p>
<script>const items=__ITEMS__;const sel=document.querySelector('#asset'),cs=document.querySelector('#clip'),cv=document.querySelector('canvas'),ctx=cv.getContext('2d');let current,clip,img,start=performance.now(),running=true,last=0;ctx.imageSmoothingEnabled=false;
for(let i=0;i<items.length;i++){let o=new Option(items[i].name,i);sel.add(o)}
function chooseClip(){clip=current.clips[+cs.value];start=performance.now();last=0}
function choose(){current=items[+sel.value];cs.innerHTML='';for(let i=0;i<current.clips.length;i++){cs.add(new Option(current.clips[i].state+' / '+current.clips[i].direction,i))}img=new Image();img.src=current.image;chooseClip()}
sel.onchange=choose;cs.onchange=chooseClip;document.querySelector('#pause').onclick=()=>{running=!running;document.querySelector('#pause').textContent=running?'Pause':'Play';start=performance.now()-last*1000/clip.fps};choose();
function tick(t){requestAnimationFrame(tick);if(!img.complete||!img.naturalWidth)return;let count=clip.frame_indices.length;if(running)last=Math.floor((t-start)*clip.fps/1000)%(count+Math.round(clip.fps*0.6));let n=Math.min(last,count-1),f=current.frames[clip.frame_indices[n]],r=f.frame,p=f.pivot,scale=Math.min(3,300/r.w);ctx.clearRect(0,0,600,440);ctx.strokeStyle='#7dd3fc';ctx.beginPath();ctx.moveTo(0,365);ctx.lineTo(600,365);ctx.stroke();ctx.drawImage(img,r.x,r.y,r.w,r.h,300-p[0]*r.w*scale,365-(1-p[1])*r.h*scale,r.w*scale,r.h*scale);document.querySelector('#info').textContent=clip.name+'\nFrame '+n+' / '+count+' — '+clip.fps+' FPS\n'+JSON.stringify(r)+'\nPivot '+JSON.stringify(p)+'\nUse JSON frame_size for Grid Slice and clips for state/direction order.'}requestAnimationFrame(tick);</script>'''
(ROOT / "index.html").write_text(html.replace("__ITEMS__", json.dumps(viewer_items, separators=(",", ":"))), encoding="utf-8")
print(json.dumps({"sheets": report["total_sheets"], "frames": report["total_frames"], "clips": report["total_clips"], "geometry": "passed"}))
