import {readFileSync,writeFileSync} from 'node:fs';
import {inflateSync} from 'node:zlib';
const manifest=JSON.parse(readFileSync('Tools/PixelFX/manifest.json'));
const rows=[];
for(const item of manifest.effects) {
  const base='Assets/Game/Resources/PixelFX/'+item.name;
  const meta=JSON.parse(readFileSync(base+'.json'));
  const png=readFileSync(base+'.png'); let offset=8,width=0,height=0; const chunks=[];
  while(offset<png.length) {
    const size=png.readUInt32BE(offset),type=png.toString('ascii',offset+4,offset+8),body=png.subarray(offset+8,offset+8+size);
    if(type==='IHDR'){width=body.readUInt32BE(0);height=body.readUInt32BE(4);}
    if(type==='IDAT')chunks.push(body);
    offset+=size+12;
  }
  const raw=inflateSync(Buffer.concat(chunks)),pixels=new Uint8Array(width*height*4),stride=width*4;
  for(let y=0;y<height;y++) {
    if(raw[y*(stride+1)]!==1)throw new Error('Unexpected PNG filter');
    for(let x=0;x<stride;x++) pixels[y*stride+x]=(raw[y*(stride+1)+1+x]+(x>=4?pixels[y*stride+x-4]:0))&255;
  }
  const alpha=[];
  for(const f of meta.frames) {
    let total=0;const r=f.frame;
    if(r.x<0||r.y<0||r.x+r.w>width||r.y+r.h>height)throw new Error(item.name+': out of bounds');
    for(let y=0;y<r.h;y++)for(let x=0;x<r.w;x++)total+=pixels[((r.y+y)*width+r.x+x)*4+3];
    alpha.push(total);
  }
  if(!alpha.some(a=>a>0))throw new Error(item.name+': empty effect');
  if(!meta.meta.pixelfx.loop&&item.envelope!=='in'&&alpha.at(-1)!==0)throw new Error(item.name+': one shot does not end empty');
  if(meta.meta.pixelfx.commit!==manifest.commit)throw new Error('Unexpected source revision');
  rows.push('PASS '+item.name+': '+meta.frames.length+' frames; bounds, visibility, ending, source revision');
}
const result='PASS: '+rows.length+' generated sheet checks\n'+rows.join('\n');
writeFileSync('Artifacts/SkillVfx/generated-validation.txt',result+'\n');console.log(result.split('\n')[0]);
