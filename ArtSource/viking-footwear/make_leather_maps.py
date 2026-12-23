import numpy as np
from PIL import Image
from pathlib import Path
p=Path(__file__).parent/'LeatherMaps';p.mkdir(exist_ok=True)
n=4096;rng=np.random.default_rng(2109)
def noise(s):
 a=rng.random((s,s),dtype=np.float32)
 # Extend periodic source using margin and trim, preserving smooth seam.
 pad=np.pad(a,((1,1),(1,1)),mode='wrap')
 im=Image.fromarray(pad,'F').resize((n+2*(n//s),n+2*(n//s)),Image.Resampling.BICUBIC)
 m=n//s;return np.array(im)[m:m+n,m:m+n]
macro=noise(14);mid=noise(78);micro=noise(512);fine=noise(1024)
height=.30*micro+.45*fine+.09*mid
# 0.07 mm high-frequency relief at 128 mm tile; tangent-space normals.
gradx=(np.roll(height,-1,1)-np.roll(height,1,1))*.07/(2*128/n)
grady=(np.roll(height,-1,0)-np.roll(height,1,0))*.07/(2*128/n)
length=np.sqrt(1+gradx**2+grady**2)
normal=np.stack([-gradx/length,grady/length,1/length],-1)
Image.fromarray(np.uint8(np.clip(normal*.5+.5,0,1)*255)).save(p/'Leather_NormalGL.png',compress_level=2)
rough=np.clip(.68+.15*(mid-.5)+.09*(micro-.5),.5,.86)
Image.fromarray(np.uint8(rough*255),'L').save(p/'Leather_Roughness.png',compress_level=2)
var=.84+.23*macro+.13*(mid-.5)+.10*(micro-.5)
for name,base in [('Upper',(139,77,48)),('Sole',(91,50,30)),('Thongs',(112,58,37))]:
 rgb=np.uint8(np.clip(var[...,None]*np.array(base,dtype=np.float32),0,255))
 Image.fromarray(rgb,'RGB').save(p/(name+'_BaseColor.png'),compress_level=2)
print('Five 4096x4096 maps generated, 128-mm tile; procedural not scan.',flush=True)
