from pathlib import Path
import numpy as np
from PIL import Image
import json
p=Path(__file__).parent;N=4096;rng=np.random.default_rng(1479)
def make(name, repeats, twill, palette):
 # Tile physically spans 128 mm. Each warp/weft crossing is modeled at yarn scale.
 x=np.arange(N,dtype=np.float32)[None,:]*repeats/N
 y=np.arange(N,dtype=np.float32)[:,None]*repeats/N
 i=np.floor(x).astype(np.int16);j=np.floor(y).astype(np.int16)
 # Per-yarn slight thickness and colour deviations, smooth along length.
 wx=0.43+0.025*np.sin(x*2*np.pi/repeats*7)+0.012*np.sin(y*2*np.pi/repeats*13)
 wy=0.43+0.022*np.sin(y*2*np.pi/repeats*5)+0.013*np.sin(x*2*np.pi/repeats*17)
 u=(x%1)-.5+.027*np.sin(y*2*np.pi/repeats*9)
 v=(y%1)-.5+.025*np.sin(x*2*np.pi/repeats*11)
 warp=np.sqrt(np.maximum(0,1-(u/wx)**2))
 weft=np.sqrt(np.maximum(0,1-(v/wy)**2))
 # 2/2 twill has diagonal over-under floats; tabby alternates every crossing.
 sel=((i+j)%4<2) if twill else ((i+j)%2==0)
 h1=warp*(.50+.30*sel)
 h2=weft*(.80-.30*sel)
 upper=h1>=h2
 h=np.maximum(h1,h2)
 # Directional fibres aligned with actual visible yarn, not a generic isotropic noise.
 f1=.015*np.sin((u*9+0.25*np.sin(y*2*np.pi*.13))*2*np.pi)
 f2=.015*np.sin((v*9+0.25*np.sin(x*2*np.pi*.11))*2*np.pi)
 micro=rng.normal(0,.009,(N,N)).astype(np.float32)
 h=np.clip(h+np.where(upper,f1,f2)+micro,0,1)
 yarn1=rng.uniform(.93,1.07,repeats).astype(np.float32)[i]
 yarn2=rng.uniform(.93,1.07,repeats).astype(np.float32)[j]
 modulation=np.where(upper,yarn1,yarn2)*(.81+.20*h)+micro
 # Very subtle natural slubs generate low frequency variation without painted lighting.
 modulation*=1+.025*np.sin(2*np.pi*(x/repeats*19+y/repeats*7))
 base=np.clip(modulation[...,None]*np.asarray(palette,np.float32),0,255).astype(np.uint8)
 d=p/name;d.mkdir(exist_ok=True)
 Image.fromarray(base,'RGB').save(d/'BaseColor.png',compress_level=3)
 Image.fromarray(np.uint16(h*65535)).save(d/'Height16.png',compress_level=3)
 rough=np.clip(0.78+.11*(1-h)+micro*.5,0,1)
 Image.fromarray(np.uint8(rough*255),'L').save(d/'Roughness.png',compress_level=3)
 # Physical height relief ~0.12 mm, tile pixel size 0.03125 mm.
 gx=(np.roll(h,-1,1)-np.roll(h,1,1))*.12/(2*.128/N*1000)
 gy=(np.roll(h,-1,0)-np.roll(h,1,0))*.12/(2*.128/N*1000)
 length=np.sqrt(1+gx*gx+gy*gy)
 n=np.stack((-gx/length,gy/length,1/length),axis=-1)
 Image.fromarray(np.uint8(np.clip(n*.5+.5,0,1)*255),'RGB').save(d/'NormalGL.png',compress_level=3)
 return dict(name=name,resolution=[N,N],tile_m=.128,crossings_per_cm=repeats/12.8,structure='2/2 twill' if twill else 'plain tabby',height_relief_mm=.12,not_scan=True)
print(make('Linen_Tabby_Unbleached',128,False,(171,157,132)),flush=True)
print(make('Wool_Twill_Natural_Brown',96,True,(101,82,63)),flush=True)
