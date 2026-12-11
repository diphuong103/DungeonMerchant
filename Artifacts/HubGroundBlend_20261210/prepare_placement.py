import json, math
import numpy as np
from scipy.ndimage import gaussian_filter, distance_transform_edt, binary_dilation
from pathlib import Path

ROOT=Path(__file__).parent
maps={m['name']:{(c['x'],c['y']):c['n'] for c in m['cells']} for m in json.loads((ROOT/'before-cells.json').read_text())}
lo=-45; hi=46; size=hi-lo
terrain=np.full((size,size),-1,dtype=int)
protected=np.zeros_like(terrain,dtype=bool)
for y in range(lo,hi):
 for x in range(lo,hi):
  p=x,y; n=maps['Layer 1 - Grass'].get(p,maps['Ground'].get(p,'')); g=maps['Ground'].get(p,'')
  terrain[y-lo,x-lo]=1 if n.startswith('winter_tileset') else 2 if n.startswith('autumn_tileset') else 0 if n.startswith('RiverBank') else -1
  protected[y-lo,x-lo]=terrain[y-lo,x-lo]<0 or 'Water' in g or 'GrassDetails_And_Paths' in g or any(p in maps[k] for k in ['TM_Hub_Paths','Paths','Layer 1 - Stone Ground','Cliffs','Bridges','Collision'])
_,indices=distance_transform_edt(terrain<0,return_indices=True)
filled=terrain[tuple(indices)]
smooth=gaussian_filter((filled==0).astype(float),1.6)>.5
signed=distance_transform_edt(~smooth)-distance_transform_edt(smooth)
yy,xx=np.mgrid[lo:hi,lo:hi]
# Move the contour by low-frequency, non-repeating one-cell lobes.
signed=signed+0.8*np.sin(xx*.48+yy*.29)+0.5*np.sin(yy*.61-xx*.18)
_,near=distance_transform_edt(filled==0,return_indices=True)
biome=filled[tuple(near)]
rng=np.random.default_rng(20261210)
noise=gaussian_filter(rng.random((size,size)),.8)
noise+=.045*np.sin(xx*1.7+yy*.9)
editable=(abs(signed)<5)&(yy<15)&(yy>-26)&(xx>-33)&(xx<29)&(~protected)&(biome>0)
# Taper the northern endpoint into the unchanged terrain.
editable&=(yy<11)|((abs(signed)<(15-yy)*1.25))
band=np.where(signed < -2,0,np.where(signed<2,1,2))
angle=np.mod(np.arctan2(yy-4,xx+1),2*np.pi)
segment=np.floor(angle*22/20).astype(int)
groups={}
for j,i in zip(*np.where(editable)):
 key=int(biome[j,i]),int(band[j,i]),int(segment[j,i])
 groups.setdefault(key,[]).append((j,i))

def pixels(mask):
 a=np.ones((32,32),bool)
 n,e,s,w=[bool(mask&b) for b in (1,4,16,64)]
 for py in range(32):
  for px in range(32):
   edge=3+int((px//3*7+2)%3==0)
   edgeY=3+int((py//3*7+2)%3==0)
   keep=not ((not n and py>=32-edge) or (not s and py<edge) or (not e and px>=32-edgeY) or (not w and px<edgeY))
   for sx,sy,c1,c2,diag in [(0,0,w,s,32),(31,0,e,s,8),(0,31,w,n,128),(31,31,e,n,2)]:
    dx=abs(px-sx);dy=abs(py-sy)
    if not c1 and not c2 and dx<16 and dy<16 and (16-dx)**2+(16-dy)**2>14**2:keep=False
    if c1 and c2 and not(mask&diag) and dx*dx+dy*dy<49:keep=False
   a[py,px]=keep
 return a

def normal(mask):
 for bit,a,b in [(2,1,4),(8,4,16),(32,16,64),(128,64,1)]:
  if not(mask&a and mask&b):mask&=~bit
 return mask
masks=sorted(set(normal(i) for i in range(256)))
areas={m:float(pixels(m).mean()) for m in masks}
state=filled.copy()
# Away from editable cells keep actual terrain; inside distribute correlated clusters.
ranked={k:sorted(v,key=lambda p:noise[p]) for k,v in groups.items()}
def set_count(k,count):
 for ix,p in enumerate(ranked[k]):state[p]=k[0] if ix<count else 0
def getmask(j,i):
 b=state[j,i];m=0
 for bit,dx,dy in [(1,0,1),(2,1,1),(4,1,0),(8,1,-1),(16,0,-1),(32,-1,-1),(64,-1,0),(128,-1,1)]:
  if state[j+dy,i+dx]==b:m|=bit
 return normal(m)
def coverage(k):
 return sum(areas[getmask(j,i)] if state[j,i] else 0 for j,i in groups[k])/len(groups[k])
for k,v in groups.items():set_count(k,round(len(v)*[.28,.62,.90][k[1]]))
for _ in range(4):
 for k,v in groups.items():
  target=[.2,.5,.8][k[1]];a=0;b=len(v)
  while a<b:
   mid=(a+b)//2;set_count(k,mid)
   if coverage(k)<target:a=mid+1
   else:b=mid
  opts=[]
  for count in set([a,max(0,a-1)]):
   set_count(k,count);opts.append((abs(coverage(k)-target),count))
  set_count(k,min(opts)[1])
# Finish the edge on fixed biome neighbors too; otherwise their full square
# sprites would leave square holes alongside a correctly rounded blend tile.
fringe=binary_dilation(editable,structure=np.ones((3,3)))&(~editable)&(~protected)&(terrain>0)
cells=[]
for j,i in zip(*np.where(editable|fringe)):
 b=int(state[j,i]);cells.append(dict(x=int(i+lo),y=int(j+lo),biome=int(b if fringe[j,i] else biome[j,i]),band=0 if fringe[j,i] else int(band[j,i])+1,selected=b>0,mask=getmask(j,i) if b else 0,variant=int((i*7+j*11)%2)))
report=[dict(biome=k[0],band=k[1]+1,segment=k[2],cells=len(v),coverage=round(coverage(k),4),target=[.2,.5,.8][k[1]]) for k,v in groups.items()]
(ROOT/'placement.json').write_text(json.dumps(dict(seed=20261210,masks=masks,cells=cells,coverage=report),indent=2))
print(json.dumps(dict(cells=len(cells),masks=len(masks),coverage=report),indent=2))
