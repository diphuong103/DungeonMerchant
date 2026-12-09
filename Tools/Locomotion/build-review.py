"""Build a file:// compatible review from actual controller samples captured in Unity."""
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Artifacts/PlayerLocomotion"
data = json.loads((OUTPUT / "playback.json").read_text(encoding="utf-8-sig"))
template = """<!doctype html>
<html lang="vi"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Dungeon Merchant · Di chuyển bốn hướng</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#141c27;color:#e5edf6;font:15px system-ui,sans-serif}
header{position:sticky;top:0;z-index:2;background:#141c27f5;padding:20px max(24px,calc((100vw - 1280px)/2));border-bottom:1px solid #334155}
h1{font-size:23px;margin:0 0 8px}p{color:#aebdd0;line-height:1.5;margin:8px 0}
.controls{display:flex;align-items:center;gap:16px;flex-wrap:wrap;margin-top:16px}
select,button{font:inherit;background:#26364a;color:#f1f5f9;border:1px solid #526985;border-radius:6px;padding:8px 12px;cursor:pointer}
input{accent-color:#7cdcc3}main{max-width:1280px;margin:24px auto;padding:0 24px;display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,530px),1fr));gap:24px}
article{background:#1b2737;border:1px solid #334155;border-radius:12px;overflow:hidden}
h2{font-size:17px;margin:0;padding:16px 20px;background:#223248}.row{display:grid;grid-template-columns:repeat(4,1fr);gap:1px;padding:0 10px 8px}
.gait{margin:0;padding:14px 20px 2px;color:#7cdcc3;font-weight:650}.cell{text-align:center;color:#aebdd0;font-size:13px}
canvas{display:block;width:100%;height:auto;image-rendering:pixelated}footer{max-width:1280px;margin:24px auto;padding:0 24px 24px;color:#aebdd0;line-height:1.6}
</style>
<header><h1>Di chuyển bốn hướng</h1>
<p>Sprite được lấy từ bộ phát animation của controller trong Unity. Hai hàng bên dưới dùng cùng một nhịp chân khi đổi hướng.</p>
<div class="controls"><select id="profile" aria-label="Bộ nhân vật"><option value="all">Tất cả nhân vật / vũ khí</option></select>
<button id="pause">Tạm dừng</button><label>Tốc độ xem <select id="speed"><option value="0.5">0.5×</option><option value="1" selected>1×</option><option value="1.5">1.5×</option></select></label>
<label><input type="checkbox" id="grid" checked> Mốc vị trí</label></div></header>
<main id="gallery"></main>
<footer>Bản xem trước chu kỳ sprite, chưa phải video gameplay. Đi lên/xuống khi chạy vẫn dùng bốn tư thế đi bộ với nhịp chạy do chưa có bộ tranh chạy đầy đủ. Hướng ngang sử dụng tám frame chạy hiện có. Không nội suy ảnh hay thêm frame tranh mới.<br>Kiểm tra tự động: <a href="validation.json" style="color:#7cdcc3">validation.json</a></footer>
<script>
const data=__DATA__;
const names={Unarmed:'Tay không',I111:'Kiếm Linh Mộc',I112:'Kiếm Huyền Thạch',I113:'Kiếm Hắc Thiết',I114:'Kiếm Hồn Tinh',I115:'Cung Linh Mộc',I116:'Cung Huyền Thạch',I117:'Cung Hắc Thiết',I118:'Cung Hồn Tinh'};
const labels={Down:'Xuống',Left:'Trái',Right:'Phải',Up:'Lên'};
const images=new Map(),cells=[],cards=[];
for(const clip of data.clips)for(const frame of clip.frames)if(!images.has(frame.texture)){const img=new Image;img.src='../../'+frame.texture;images.set(frame.texture,img)}
const profiles=[...new Set(data.clips.map(c=>c.profile))];
for(const profile of profiles){
 const option=document.createElement('option');option.value=profile;option.textContent=names[profile]||profile;document.querySelector('#profile').append(option);
 const card=document.createElement('article');cards.push([profile,card]);const title=document.createElement('h2');title.textContent=names[profile]||profile;card.append(title);
 for(const sprint of [false,true]){
  const caption=document.createElement('p');caption.className='gait';caption.textContent=sprint?'Chạy (Ctrl)':'Đi bộ';card.append(caption);
  const row=document.createElement('div');row.className='row';card.append(row);
  for(const direction of ['Down','Left','Right','Up']){
   const clip=data.clips.find(c=>c.profile===profile&&c.sprint===sprint&&c.direction===direction),cell=document.createElement('div');cell.className='cell';
   const canvas=document.createElement('canvas');canvas.width=220;canvas.height=220;const label=document.createElement('span');label.textContent=labels[direction];cell.append(canvas,label);row.append(cell);cells.push({clip,canvas,ctx:canvas.getContext('2d'),card});
  }
 }
 document.querySelector('#gallery').append(card);
}
document.querySelector('#profile').onchange=e=>{for(const [profile,card]of cards)card.hidden=e.target.value!=='all'&&e.target.value!==profile};
let paused=false,time=0,previous=performance.now();document.querySelector('#pause').onclick=e=>{paused=!paused;e.target.textContent=paused?'Tiếp tục':'Tạm dừng'};
function render(now){
 const dt=Math.min((now-previous)/1000,.1);previous=now;if(!paused)time+=dt*Number(document.querySelector('#speed').value);
 const index=Math.floor(time*data.fps)%data.fps;
 for(const {clip,canvas,ctx,card}of cells){if(card.hidden)continue;const f=clip.frames[index],img=images.get(f.texture);ctx.clearRect(0,0,220,220);ctx.fillStyle='#182331';ctx.fillRect(0,0,220,220);
  if(document.querySelector('#grid').checked){ctx.strokeStyle='#344357';ctx.lineWidth=1;ctx.beginPath();ctx.moveTo(0,196.5);ctx.lineTo(220,196.5);ctx.moveTo(110.5,8);ctx.lineTo(110.5,211);ctx.stroke()}
  if(!img.complete||!img.naturalWidth)continue;const scale=300/f.ppu;ctx.save();ctx.imageSmoothingEnabled=false;ctx.translate(110,120);if(f.flip)ctx.scale(-1,1);ctx.drawImage(img,f.x,img.naturalHeight-f.y-f.h,f.w,f.h,-f.pivotX*scale,-(f.h-f.pivotY)*scale,f.w*scale,f.h*scale);ctx.restore();
 }
 requestAnimationFrame(render);
}requestAnimationFrame(render);
</script></html>
"""
(OUTPUT / "index.html").write_text(template.replace("__DATA__", json.dumps(data, ensure_ascii=False, separators=(",", ":"))), encoding="utf-8")
print(f"Built {OUTPUT / 'index.html'} ({len(data['clips'])} playback clips)")
