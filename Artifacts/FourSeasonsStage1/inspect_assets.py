from pathlib import Path
from PIL import Image, ImageDraw
import json

root = Path('Assets/Game/Art/Environments/FourSeasons')
excluded = ('Anim_Frames','Advanced_WaterFX','Frostpine_Water_Anim','WindAnimations','Weather_And_Particles')
files = [p for p in root.rglob('*.png') if not any(x in p.parts for x in excluded)]
manifest = [{'path':p.as_posix(), 'size':list(Image.open(p).size)} for p in sorted(files)]
Path('Artifacts/FourSeasonsStage1/image-dimensions.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
names = ['RiverBank_Spring_f0.png','RiverBank_Summer_f0.png','autumn_tileset.png','winter_tileset.png','Bridges_Sheet.png','frostpine_base_terrain.png','frostpine_trans_snow_ice.png','frostpine_walls_stone.png','TopDownForest_Tileset.png','Autumn_Forest_Objects.png','ResurrectedRPG_GrassDetails_And_Paths.png','Autumn_Forest_Tiles.png']
for n in names:
    p=next(p for p in files if p.name==n)
    im=Image.open(p).convert('RGBA')
    cell=32 if n.startswith(('RiverBank','Autumn_Forest','ResurrectedRPG')) else 16
    scale = 3 if im.width<=300 else 2
    canvas=Image.new('RGB',(im.width*scale,im.height*scale+28),(58,65,75))
    canvas.paste(im.resize((im.width*scale,im.height*scale),Image.Resampling.NEAREST),(0,28),im.resize((im.width*scale,im.height*scale),Image.Resampling.NEAREST))
    d=ImageDraw.Draw(canvas);d.text((4,4),n,fill='white')
    for y in range(im.height//cell):
        for x in range(im.width//cell):
            d.rectangle((x*cell*scale,28+y*cell*scale,(x+1)*cell*scale-1,28+(y+1)*cell*scale-1),outline=(80,80,80))
            d.text((x*cell*scale+1,28+y*cell*scale+1),f'{y*(im.width//cell)+x}',fill='white',stroke_width=1,stroke_fill='black')
    canvas.save(Path('Artifacts/FourSeasonsStage1')/('inspect-'+n))
print('Inspected',len(files),'static PNGs; wrote 12 labeled sheets.')
