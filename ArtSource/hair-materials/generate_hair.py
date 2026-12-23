from PIL import Image, ImageDraw
import numpy as np, math, random, json, os
from pathlib import Path
p=Path(__file__).resolve().parent
random.seed(44019)
N=4096; W=1024
rgba=Image.new('RGBA',(N,N),(45,28,17,0))
d=ImageDraw.Draw(rgba)
direction=Image.new('RGB',(N,N),(128,255,128)); t=ImageDraw.Draw(direction)
rough=Image.new('L',(N,N),136); r=ImageDraw.Draw(rough)
seed=[]
# Four separate cards: broad dense body, narrower accent, sweeping wisps, flyaways.
for card,(count,width,bend,base,tiplo) in enumerate([(410,360,55,0,0.69),(270,285,-80,0,0.63),(135,190,135,0,0.51),(62,146,-165,0.02,0.39)]):
  center=card*W+W/2
  for i in range(count):
    rootx=center+random.uniform(-width,width)
    start=random.uniform(base,.13)
    end=random.uniform(tiplo,.985)
    root_dis=(rootx-center)/width
    sweep=bend*(.65+random.random()*.6)
    tipx=center+(rootx-center)*random.uniform(.35,.78)+sweep+random.gauss(0,26)
    wav=random.uniform(6,42); phi=random.uniform(0,6.28)
    thickness=random.uniform(1.2,5.0) if card>1 else random.uniform(2.1,7.3)
    tone=random.uniform(.67,1.58)
    tint=random.uniform(-3,3)
    color=(int(62*tone+5),int(39*tone+tint+4),int(23*tone+3))
    opacity=random.randint(152,255)
    points=[]
    for s in range(69):
      f=s/68
      x=(1-f)*rootx+f*tipx+wav*math.sin(f*math.pi*2+phi)*math.sin(f*math.pi)
      y=N*(1-(start+(end-start)*f))
      points.append((x,y))
    for j in range(68):
      a,b=points[j],points[j+1]; f=j/68
      taper=1 if f<.78 else max(.13,(1-f)/.22)
      size=max(1,round(thickness*taper))
      alpha=int(opacity*(1 if f<.84 else max(.35,(1-f)/.16)))
      d.line([a,b],fill=(*color,alpha),width=size)
      vx=(b[0]-a[0]); vy=-(b[1]-a[1]); l=max(1,math.hypot(vx,vy))
      t.line([a,b],fill=(round(127.5*(1+vx/l)),round(127.5*(1+vy/l)),128),width=size)
      r.line([a,b],fill=int(105+random.uniform(-4,4)+24*(1-tone/1.58)),width=size)
  seed.append({'card':card,'strands':count,'range_u':[card/4,(card+1)/4]})
rgba.save(p/'Hair_Atlas_DarkBrown_RGBA.png')
direction.save(p/'Hair_Atlas_Tangent_RGB.png')
rough.save(p/'Hair_Atlas_Roughness.png')
a=np.asarray(rgba)[:,:,3]
assert a.shape==(4096,4096) and a.max()==255 and a.min()==0
assert all(np.count_nonzero(a[:,i*W:(i+1)*W])>10000 for i in range(4))
json.dump({'dimensions':[N,N],'cards':seed,'opacity_pixel_fraction':[float(np.count_nonzero(a[:,i*W:(i+1)*W])/a[:,i*W:(i+1)*W].size) for i in range(4)],'source':'Original procedural raster strands; no third-party assets.'},open(p/'Validation.json','w'),indent=2)
# composited preview only, no claim of in-game appearance.
bg=Image.new('RGBA',(N,N),(112,117,122,255)); bg.alpha_composite(rgba)
bg.resize((1200,1200),Image.Resampling.LANCZOS).convert('RGB').save(p/'Hair_Atlas_Preview.jpg',quality=94)
