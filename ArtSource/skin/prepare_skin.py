from pathlib import Path
from PIL import Image,ImageFilter
import numpy as np,json,hashlib
p=Path(__file__).resolve().parent;src=p/'human_skin_3-4K';out=p/'Skin_Detail_Unity';out.mkdir(exist_ok=True)
normal=np.asarray(Image.open(src/'4K-human_skin_3_normal.jpg').convert('RGB')).copy()
# Height correlation establishes DX orientation, R and G both oppose positive pixel gradients.
height=np.asarray(Image.open(src/'4K-human_skin_3_height.jpg').convert('L'),dtype=np.float32)
gx=(np.roll(height,-1,1)-np.roll(height,1,1))/2;gy=(np.roll(height,-1,0)-np.roll(height,1,0))/2
r=float(np.corrcoef(gx.ravel()[::4],(normal[:,:,0].astype(float)-128).ravel()[::4])[0,1]);g=float(np.corrcoef(gy.ravel()[::4],(normal[:,:,1].astype(float)-128).ravel()[::4])[0,1])
assert r<-.25 and g<-.25
Image.fromarray(normal).save(out/'SkinDetail_NormalDX.png')
normal[:,:,1]=255-normal[:,:,1];Image.fromarray(normal).save(out/'SkinDetail_NormalGL.png')
smooth=np.asarray(Image.open(src/'4K-human_skin_3_smoothness.jpg').convert('L'),dtype=np.float32)/255
# Artist calibrated dielectric roughness; original unusually high roughness/metallic values not blindly copied.
rough=np.clip(.53-(smooth-np.mean(smooth))*1.65,.40,.65)
Image.fromarray(np.rint(rough*255).astype('uint8')).save(out/'SkinDetail_Roughness.png')
pack=np.zeros((*rough.shape,4),dtype='uint8');pack[:,:,3]=np.rint((1-rough)*255).astype('uint8')
Image.fromarray(pack).save(out/'SkinDetail_MetallicSmoothness.png')
color=Image.open(src/'4K-human_skin_3_diffuseOriginal.jpg').convert('L');low=np.asarray(color.filter(ImageFilter.GaussianBlur(18)),dtype=np.float32);arr=np.asarray(color,dtype=np.float32);detail=np.clip(.5+(arr-low)/255*.6,0,1)
Image.fromarray(np.rint(detail*255).astype('uint8')).save(out/'SkinDetail_NeutralAlbedo.png')
report={'source_archive_sha256':hashlib.file_digest((p/'Human_Skin_3_CC0_Source.zip').open('rb'),'sha256').hexdigest(),'normal_height_correlation_R_x':r,'normal_height_correlation_G_image_y':g,'normal_flip':'G inverted for GL; source DX inferred by height correlation','roughness_range':[float(rough.min()),float(rough.max())],'metallic':0,'physical_tile_scale':'not documented; integration requires calibration'};(p/'Skin_Derived_Validation.json').write_text(json.dumps(report,indent=2));print(report)
