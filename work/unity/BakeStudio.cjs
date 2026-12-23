const fs=require('fs'),sharp=require('sharp');
const dst='Unity/Assets/Resources/Studio/';
fs.mkdirSync(dst,{recursive:true});
function glb(path){
 const b=fs.readFileSync('ArtSource/'+path+'.glb'),len=b.readUInt32LE(12),g=JSON.parse(b.subarray(20,20+len));
 function read(id){const a=g.accessors[id],v=g.bufferViews[a.bufferView],t={5123:Uint16Array,5125:Uint32Array,5126:Float32Array,5121:Uint8Array}[a.componentType];
 if(v.byteStride||a.sparse)throw Error('Unexpected layout');
 return new t(b.buffer,b.byteOffset+28+len+(v.byteOffset||0)+(a.byteOffset||0),a.count*({SCALAR:1,VEC3:3,VEC2:2}[a.type]))}
 return g.nodes.flatMap(n=>g.meshes[n.mesh].primitives.map(p=>({name:n.name,p:read(p.attributes.POSITION),uv:p.attributes.TEXCOORD_0==null?null:read(p.attributes.TEXCOORD_0),ix:read(p.indices),m:p.material})))
}
const out=(name,b)=>{
 if(name!=='Pores')return fs.writeFileSync(dst+name+'.bytes',b);
 const step=Math.ceil(b.length/6);
 for(let i=0;i<6;i++)fs.writeFileSync(dst+name+(i||'')+'.bytes',b.subarray(i*step,(i+1)*step));
};
const bytes=a=>Buffer.from(a.buffer,a.byteOffset,a.byteLength);
function bake(name,parts){
 const verts=[],indices=[];
 for(const part of parts){
 const base=verts.length/7;
 for(let i=0;i<part.p.length/3;i++)verts.push(...part.p.slice(i*3,i*3+3),part.uv[i*2],1-part.uv[i*2+1],part.m,part.p[i*3]<0?0:1);
 for(let j of part.ix)indices.push(j+base)
 }
 console.log(name,verts.length/7,indices.length);
 out(name,Buffer.concat([bytes(new Int32Array([verts.length/7,indices.length])),bytes(new Float32Array(verts)),bytes(new Int32Array(indices))]))
}
const boots=glb('viking-footwear/Hedeby_Type6_Footwear');bake('Hedeby',boots);
const gallery=glb('roman-gallery/Roman_Arena_Gallery_Addon');bake('Vault',gallery.filter(p=>p.name===gallery[0].name));
const hand=glb('hands/Anatomical_Hand_Candidate_48k')[0].p;
const profile=[];
for(let j=0;j<28;j++){
 let x=[],z=[];
 for(let i=0;i<hand.length;i+=3)if(Math.abs(hand[i+1]+.135-j*.01)<.005){x.push(hand[i]);z.push(hand[i+2])}
 const span=a=>{a.sort((a,b)=>a-b);return Math.round(1000*(a[Math.floor(a.length*.96)]-a[Math.floor(a.length*.04)]))};
 profile.push([span(x),span(z)])
}
console.log(profile);
(async()=>{
const src='ArtSource/';
const map=async(file,name,size=1024)=>out(name,await sharp(src+file+'.png').resize(size,size).png().toBuffer());
await map('skin/Skin_Detail_Unity/SkinDetail_NormalGL','Pores',4096);
await map('hair-materials/Hair_Atlas_DarkBrown_RGBA','Strands',2048);
await map('hair-materials/Hair_Atlas_Roughness','Gloss');
await map('viking-footwear/LeatherMaps/Upper_BaseColor','Hide');
await map('viking-footwear/LeatherMaps/Leather_NormalGL','HideGrain');
for(const [type,file] of [['Twill','Wool_Twill_Natural_Brown'],['Linen','Linen_Tabby_Unbleached']]){
 await map('viking-materials/'+file+'/BaseColor',type);
 await map('viking-materials/'+file+'/NormalGL',type+'N');
}
const {RGBELoader}=await import('three/examples/jsm/loaders/RGBELoader.js');
const {FloatType}=await import('three');
const file=fs.readFileSync(src+'roman-lighting/qwantani_noon_puresky_4k.hdr');
const sky=new RGBELoader().setDataType(FloatType).parse(file.buffer.slice(file.byteOffset,file.byteOffset+file.length));
const rgb=Buffer.alloc(sky.width*sky.height*3);
for(let i=0;i<rgb.length;i++){let v=sky.data[4*Math.floor(i/3)+i%3];rgb[i]=255*Math.pow(v/(1+v),.4545)}
out('Noon',await sharp(rgb,{raw:{width:sky.width,height:sky.height,channels:3}}).resize(2048).jpeg({quality:96}).toBuffer());
console.log('finished')
})()

const sections=profile.slice(8,20).reverse();
out('HandSections',bytes(new Float32Array(sections.flat().map(x=>x*.001))));
