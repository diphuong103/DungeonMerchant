// Reproducible procedural sprite generation. No JS is shipped in the Unity player.
import { readFileSync, writeFileSync, mkdirSync, copyFileSync } from 'node:fs';
import { resolve, join, dirname } from 'node:path';
import { pathToFileURL, fileURLToPath } from 'node:url';
import { execFileSync } from 'node:child_process';
import { remixSoulFx } from './soul-remix.mjs';
const project = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const checkout = resolve(process.argv[2] ?? join(project, '../pixelfx'));
const manifest = JSON.parse(readFileSync(join(project, 'Tools/PixelFX/manifest.json')));
if (execFileSync('git', ['-C', checkout, 'rev-parse', 'HEAD'], {encoding:'utf8'}).trim() !== manifest.commit)
  throw new Error(`PixelFX must be checked out at ${manifest.commit}`);
const { loadEffect, renderFrames, spriteSheet, contactSheet, writeVideo } = await import(pathToFileURL(join(checkout,'tools/lib/fxlib.mjs')));
const core = await import(pathToFileURL(join(checkout,'src/core/index.js')));
const output = join(project,'Assets/Game/Resources/PixelFX');
const review = join(project,'Artifacts/SkillVfx/Generated');
mkdirSync(output,{recursive:true}); mkdirSync(review,{recursive:true});
const selected = process.argv.find(arg=>arg.startsWith('--only='))?.slice(7);
for (const item of manifest.effects.filter(item=>!selected||item.name===selected)) {
  let fx = await loadEffect(item.source);
  if (item.remix?.startsWith('soul-')) fx=remixSoulFx(fx,item,core);
  if (item.part === 'front') fx.mod = {...fx.mod, drawBack:undefined};
  if (item.part === 'back') fx.mod = {...fx.mod, draw:()=>{}};
  const fps=item.fps??24;
  let r = renderFrames(fx,{fps,actor:false,bg:'none',seed:item.seed??17,options:{light:0.35,...item.options}});
  const duration = item.duration ?? fx.meta.duration;
  const loop = item.loop ?? fx.meta.loop;
  const n = Math.max(2,Math.round(duration*fps)+(loop?0:1));
  const frames = [];
  for (let i=0;i<n;i++) {
    const u = i / (loop?n:n-1);
    const sourceU = item.timeWindow ? (item.timeWindow[0]+(item.timeWindow[1]-item.timeWindow[0])*(0.5-0.5*Math.cos(u*Math.PI*2)))/fx.meta.duration
      : item.envelope ? (0.15 + u*0.25) : u*Math.min(1,(item.sourceDuration??fx.meta.duration)/fx.meta.duration);
    const f = r.frames[Math.min(r.frames.length-1, Math.floor(sourceU*(fx.meta.loop?r.frames.length:r.frames.length-1)))];
    let rgba = new Uint8ClampedArray(f.clear);
    if (item.squashY) {
      const compressed = new Uint8ClampedArray(rgba.length);
      const center=fx.meta.origin[1]+(item.pivotShift?.[1]??0);
      for(let y=0;y<r.h;y++) for(let x=0;x<r.w;x++) {
        const yy=Math.round(center+(y-center)*item.squashY),src=(y*r.w+x)*4,dst=(yy*r.w+x)*4;
        if(yy>=0&&yy<r.h&&rgba[src+3]>compressed[dst+3]) compressed.set(rgba.subarray(src,src+4),dst);
      }
      rgba=compressed;
    }
    let alpha = item.opacity??1;
    if (item.envelope==='in') alpha*=Math.min(1,u*1.4);
    if (item.envelope==='out') alpha*=Math.pow(1-u,1.4);
    if (!loop && !item.envelope) alpha*=Math.min(1,(1-u)*7);
    for(let k=3;k<rgba.length;k+=4) rgba[k]=Math.round(rgba[k]*alpha);
    frames.push({t:i/fps,color:rgba,clear:rgba});
  }
  // Tight common crop keeps all frame anchors stable and minimizes transparent overdraw.
  let minX=r.w,minY=r.h,maxX=0,maxY=0;
  for(const f of frames) for(let y=0;y<r.h;y++) for(let x=0;x<r.w;x++)
    if(f.clear[(y*r.w+x)*4+3]>3) {minX=Math.min(minX,x);minY=Math.min(minY,y);maxX=Math.max(maxX,x);maxY=Math.max(maxY,y);}
  minX=Math.max(0,minX-2);minY=Math.max(0,minY-2);maxX=Math.min(r.w-1,maxX+2);maxY=Math.min(r.h-1,maxY+2);
  const w=maxX-minX+1,h=maxY-minY+1;
  for(const f of frames) {
    const cropped=new Uint8ClampedArray(w*h*4);
    for(let y=0;y<h;y++) cropped.set(f.clear.subarray(((y+minY)*r.w+minX)*4,((y+minY)*r.w+minX+w)*4),y*w*4);
    f.clear=f.color=cropped;
  }
  const pivot=[fx.meta.origin[0]-minX+(item.pivotShift?.[0]??0),fx.meta.origin[1]-minY+(item.pivotShift?.[1]??0)];
  fx.meta={...fx.meta,origin:pivot,size:[w,h],duration,loop,fps,name:item.name};
  fx.id=item.name;
  r={w,h,fps,n,frames};
  const sheet=spriteSheet(fx,r,item.name);
  sheet.json.meta.pixelfx.source=item.source;
  if(item.remix) sheet.json.meta.pixelfx.remix=item.remix;
  sheet.json.meta.pixelfx.commit=manifest.commit;
  sheet.json.meta.pixelfx.width=item.width;
  writeFileSync(join(output,item.name+'.png'),sheet.png);
  writeFileSync(join(output,item.name+'.json'),JSON.stringify(sheet.json,null,2));
  writeFileSync(join(review,item.name+'.png'),contactSheet(fx,r,{max:8,zoom:2}));
  if (process.argv.includes('--gif')) writeVideo(join(review,item.name+'.gif'),r,3,{loops:loop?2:1});
  console.log(`${item.name}: ${n} frames, ${w}x${h}`);
}
const notices=join(project,'ThirdParty/PixelFX');mkdirSync(notices,{recursive:true});
for(const name of ['LICENSE','NOTICE.md']) copyFileSync(join(checkout,name),join(notices,name));
