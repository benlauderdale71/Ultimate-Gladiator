const fs=require('fs'),THREE=require('three');
const id=Number(process.argv[2]||49);
const b=fs.readFileSync('work/Expansion/'+id+'.glb'),len=b.readUInt32LE(12),g=JSON.parse(b.subarray(20,20+len)),bin=b.subarray(28+len);
const view=i=>{let a=g.bufferViews[i];return bin.subarray(a.byteOffset||0,(a.byteOffset||0)+a.byteLength)};
const acc=i=>{let a=g.accessors[i],v=view(a.bufferView),T=({5121:Uint8Array,5123:Uint16Array,5125:Uint32Array,5126:Float32Array})[a.componentType];if(a.sparse||g.bufferViews[a.bufferView].byteStride||a.normalized||!T)throw Error('Unsupported array');return new T(v.buffer,v.byteOffset+(a.byteOffset||0),a.count*({SCALAR:1,VEC2:2,VEC3:3,VEC4:4,MAT4:16})[a.type])};
const skin=g.skins[0],mat=acc(skin.inverseBindMatrices),names=skin.joints.map(j=>g.nodes[j].name.split(':').pop()),bind=names.map((n,i)=>new THREE.Matrix4().fromArray(mat,i*16).invert().elements.slice(12,15)),p=g.meshes[0].primitives[0],m=g.materials[p.material],a=p.attributes;
const maps=[m.pbrMetallicRoughness.baseColorTexture,m.normalTexture,m.pbrMetallicRoughness.metallicRoughnessTexture].map(o=>view(g.images[g.textures[o.index].source].bufferView));
if(g.meshes.length!==1||g.meshes[0].primitives.length!==1||g.skins.length!==1||names.length>255||!Number.isInteger(id))throw Error("Unexpected character structure");
const pieces=[];
function scalar(v){const block=Buffer.alloc(4);block.writeUInt32LE(v);pieces.push(block)}
function push(a){pieces.push(Buffer.from(a.buffer,a.byteOffset,a.byteLength))}
const verts=acc(a.POSITION),joints=acc(a.JOINTS_0),weights=acc(a.WEIGHTS_0),indices=acc(p.indices);
const count=verts.length/3;
if(count>=65536||indices.some(i=>i>=count)||joints.some(i=>i>=names.length))throw Error("Out of range");
const size=g.accessors[a.POSITION].max[1]-g.accessors[a.POSITION].min[1];
const scale=1.78/size;
// Some Mixamo exports add unnamed twist, cloth and toe helpers. In a bind
// pose they inherit their closest driven ancestor. Keep every skin influence.
const parent=new Map();
g.nodes.forEach((node,i)=>(node.children||[]).forEach(k=>parent.set(k,i)));
const remap=skin.joints.map((node,i)=>{
    let n=node;
    while(g.nodes[n].name.startsWith('Bone_')) n=parent.get(n);
    let index=skin.joints.indexOf(n);
    if(index<0)throw Error('No animated parent for '+names[i]);
    return index;
});
const driven=Uint8Array.from(joints,i=>remap[i]);
// Some boots export a single ankle node. Mirror the opposite heel to
// toe vector to supply a forward reference without changing foot size.
for(const side of ['Left','Right']){
    const other=side==='Left'?'Right':'Left', j=names.indexOf(side+'Foot');
    if(j<0||names.includes(side+'ToeBase'))continue;
    const a=bind[names.indexOf(other+'Foot')],b=bind[names.indexOf(other+'ToeBase')];
    if(!a||!b)throw Error('Foot needs manual forward reference');
    const pivot=bind[j].map((v,k)=>v+(b[k]-a[k])*(k===0?-1:1));
    names.splice(j+1,0,side+'ToeBase'); bind.splice(j+1,0,pivot);
    for(let k=0;k<driven.length;k++)if(driven[k]>j)driven[k]++;
}
// The Roman export has separated digits but a single phalanx chain. Both
// hands occupy the same Z bands in bind space. Fit the knuckles in mm and
// blend across the palm, PIP and DIP joints, including the UV seam copies.
if(id===4||id===24||id===43||id===67||id===86) {
    const ksk=id===86,para=id===67,pirate=id===43,bill=id===24||pirate||para||ksk;
    if(count!==(ksk?23548:para?21407:pirate?19140:bill?22682:18919)||names.length!==28)throw Error('Re-fit hand landmarks for this mesh');
    const roman=[
        ['Middle',[[105,7,34],[147,7,36],[175,6,36]]],
        ['Index', [[106,4,55],[137,3,71],[158,0,78]]],
        ['Ring',  [[102,5,13],[142,4,11],[170,3,10]]],
        ['Pinky', [[94,1,-7],[122,0,-11],[144,-2,-12]]],
        ['Thumb', [[34,-11,45],[60,-20,68],[82,-28,85]]]
    ];
    for(const sign of [-1,1]) {
        const key=sign<0?'RightHand':'LeftHand', palm=names.indexOf(key);
        if(palm<0||names[palm+3]!==key+'Middle3')throw Error('Missing palm chain');
        // The billman's gauntlets point 31 degrees forward of the arm.
        // Landmarks in the palm plane, independently offset for each hand.
        const forward=para||ksk?1:pirate?.988686:.857493, side=para||ksk?0:pirate?.15:.514496, lane=ksk?(sign<0?21:40):para?(sign<0?4:-4):pirate?(sign<0?2:7):sign<0?-9:2;
        const knuckle=pirate?98:sign<0?103:111;
        const fingers=ksk?[
            ['Middle',[[143,3,16],[185,-4,16],[220,-13,16]]],
            ['Index', [[143,3,47],[180,-4,47],[208,-12,47]]],
            ['Ring',  [[142,1,-15],[182,-5,-15],[212,-13,-15]]],
            ['Pinky', [[136,-2,-45],[166,-6,-45],[193,-13,-45]]],
            ['Thumb', [[57,-21,49],[87,-30,66],[114,-37,76]]]
        ]:para?[
            ['Middle',[[104,0,11],[144,0,11],[171,-2,11]]],
            ['Index', [[101,0,33],[139,0,33],[166,-2,33]]],
            ['Ring',  [[101,-2,-11],[140,-3,-11],[166,-4,-11]]],
            ['Pinky', [[94,-5,-33],[122,-6,-33],[141,-7,-33]]],
            ['Thumb', [[29,-9,43],[56,-16,58],[76,-21,71]]]
        ]:pirate?[
            ['Middle',[[98,13,13],[136,10,13],[165,8,15]]],
            ['Index', [[96,12,40],[135,10,40],[166,7,41]]],
            ['Ring',  [[96,12,-13],[132,9,-13],[157,7,-13]]],
            ['Pinky', [[91,10,-38],[121,7,-38],[146,6,-38]]],
            ['Thumb', [[48,-3,41],[97,-8,60],[136,-14,69]]]
        ]:bill?[
            ['Middle',[[knuckle,6,13],[knuckle+43,6,13],[knuckle+72,3,13]]],
            ['Index', [[knuckle,5,40],[knuckle+40,5,41],[knuckle+67,1,42]]],
            ['Ring',  [[knuckle-2,5,-14],[knuckle+36,3,-14],[knuckle+63,0,-15]]],
            ['Pinky', [[knuckle-8,2,-41],[knuckle+24,0,-41],[knuckle+49,-2,-41]]],
            ['Thumb', [[43,-9,42],[71,-17,64],[100,-23,82]]]
        ]:roman;
        const origin=bind[palm];
        const extra=fingers.flatMap(([name,points])=>points.map(([x,y,z],k)=>({
            name:key+name+(k+1),xyz:bill?[
                origin[0]+sign*(forward*x-side*(z+lane))/(1000*scale),
                origin[1]+y/(1000*scale),origin[2]+(side*x+forward*(z+lane))/(1000*scale)
            ]:[origin[0]+sign*x/(1000*scale),origin[1]+y/(1000*scale),z/(1000*scale)]
        })));
        names.splice(palm+1,3,...extra.map(x=>x.name));
        bind.splice(palm+1,3,...extra.map(x=>x.xyz));
        for(let j=0;j<driven.length;j++)if(driven[j]>palm+3)driven[j]+=12;
        for(let i=0;i<count;i++){
            let x=sign*(verts[3*i]-origin[0])*scale*1000;
            if(x<(bill?-32:18))continue;
            const y=(verts[3*i+1]-origin[1])*scale*1000;
            let z=verts[3*i+2]*scale*1000;
            if(bill){
                z-=origin[2]*scale*1000;
                [x,z]=[x*forward+z*side,z*forward-x*side-lane];
                if(x<18||Math.abs(y)>75||Math.abs(z)>108)continue;
            }
            const clamp=t=>Math.max(0,Math.min(1,t)),smooth=t=>clamp(t)**2*(3-2*clamp(t));
            const thumb=ksk?smooth((z-34)/20)*smooth((-y-4)/17)*smooth((153-x)/16):para?smooth((z-39)/13)*smooth((106-x)/12):pirate?smooth((z-42-.073*x)/8)*smooth((182-x)/10):bill?smooth((z-42-.12*x)/12)*smooth((144-x)/14):smooth((z-39-.23*x)/13)*smooth((-y-4)/14)*smooth((118-x)/12);
            const digit=thumb>0?4:ksk?(z>31?1:z>0?0:z>-30?2:3):para?(z>22?1:z>0?0:z>-22?2:3):bill?(z>27?1:z>0?0:z>-27?2:3):z>49?1:z>22?0:z>-.6?2:3;
            const chain=fingers[digit][1];
            const influence=chain.map(([knot],k)=>smooth(.5+(x-knot)/(k===0?37:23)));
            const w=[1-influence[0],influence[0]-influence[1],influence[1]-influence[2],influence[2]];
            if(digit===4)for(let k=0;k<4;k++)w[k]=k===0?1-thumb+thumb*w[k]:w[k]*thumb;
            for(let k=0;k<4;k++){
                driven[i*4+k]=k===0?palm:palm+3*digit+k;
                weights[i*4+k]=w[k];
            }
        }
    }
}
// The KSK importer put the wrist pivot inside the sleeve. Shift just
// that pivot to the edge of the cuff after fitting in the original frame.
if(id===86)for(const side of ['Right','Left']){
    const w=bind[names.indexOf(side+'Hand')];
    w[0]+=(side==='Right'?-.043:.043)/scale;
    w[2]+=(side==='Right'?.012:.023)/scale;
}
const points=Float32Array.from(verts,x=>x*scale),normals=acc(a.NORMAL);
const smooth=(a,b,x)=>{let t=Math.max(0,Math.min(1,(x-a)/(b-a)));return t*t*(3-2*t)};
// Lay the eagle feather panels down along the upper back. The original
// fan spread exceeded the arm span in a thrust. Only reshape the Spine2
// feathers, preserving the head, limbs and the bands at the shoulders.
if(id===28){
    for(let j=0;j<count;j++){
        const i=3*j,[x,y,z]=points.subarray(i,i+3);
        if(y<1.13||z>.118||names[driven[4*j]]!=='Spine2')continue;
        let s=smooth(.118,-.143,z),d=Math.max(0,.118-z);
        const width=.122+.18*(1-Math.exp(-Math.max(0,Math.abs(x)-.122)/.22));
        points[i]=x+(Math.sign(x)*width-x)*s;
        points[i+1]=y-.78*d+.12*s*(1.26-y);
        points[i+2]=.118-.14*(1-Math.exp(-d/.168))+.135*s*(y-1.36);
        let n=new THREE.Vector3().fromArray(normals,i);
        n.applyAxisAngle(new THREE.Vector3(1,0,0),-1.18*s).normalize().toArray(normals,i);
    }
}
// Two boot cuffs arrived as a single continuous band on the Lakota model.
// Return the inner edges to the corresponding calves before separating them.
if(id===33){
    for(let j=0;j<count;j++){
        const i=3*j,[x,y,z]=points.subarray(i,i+3);
        if(y<.17||y>.39||Math.abs(x)>.104)continue;
        const sign=names[driven[4*j]].startsWith('Left')?1:-1;
        const gap=.051*smooth(.17,.23,y)*smooth(.39,.31,y);
        points[i]=sign*(Math.abs(x)+gap*smooth(.104,0,Math.abs(x)));
    }
}
if(id===51){
    // Refit the torso and skirt without compressing the skull or foreshortening arms.
    // Transform joint pivots by the same volume map as their surrounding skin.
    function fit(x,y,z){
        const mid=smooth(.12,.57,y)*smooth(1.47,1.0,y);
        const body=mid*smooth(.75,.37,Math.abs(x));
        return [x*(1-.27*body),y+.10*mid,z*(1-.365*body)-.035*body];
    }
    for(let j=0;j<bind.length;j++)bind[j]=fit(...bind[j].map(x=>x*scale)).map(x=>x/scale);
    for(let i=0;i<points.length;i+=3){
        const [x,y,z]=points.subarray(i,i+3),p=fit(x,y,z);
        const column=(u,v,w)=>new THREE.Vector3(...fit(x+u,y+v,z+w)).sub(new THREE.Vector3(...p)).multiplyScalar(10000);
        const jac=new THREE.Matrix4().makeBasis(column(.0001,0,0),column(0,.0001,0),column(0,0,.0001));
        new THREE.Vector3().fromArray(normals,i).applyNormalMatrix(new THREE.Matrix3().getNormalMatrix(jac)).toArray(normals,i);
        points.set(p,i);
    }
}
let faces=indices;
if(id===30){
    // An isolated vertical prop came attached both to the forearm and the
    // calf. Its own connected component spans y=.228 to 1.173 in bind space.
    const stray=j=>points[3*j]>.523&&points[3*j]<.603&&points[3*j+1]<1.19;
    const out=[];
    for(let k=0;k<indices.length;k+=3){
        const tri=indices.subarray(k,k+3);
        if(!tri.every(stray))out.push(...tri);
    }
    if(indices.length-out.length<300)throw Error("Check the Maya accessory bounds");
    faces=out;
}
if(id===56||id===33){
    // The export joined the trouser legs at the cuffs. Detach the seam and
    // close each inside leg with a dark cloth panel using its own UVs.
    const out=[],edges=[new Map(),new Map()];
    function side(j){return points[j*3]<0?0:1}
    for(let k=0;k<indices.length;k+=3){
        const tri=indices.subarray(k,k+3);
        if(tri.some(i=>side(i)!==side(tri[0]))&&tri.every(i=>points[3*i+1]<(id===33?.401:.715))){
            for(let l=0;l<3;l++){
                let j=tri[l],k2=tri[(l+1)%3];
                if(side(j)===side(k2))edges[side(j)].set(j,k2);
            }
        }else out.push(...tri);
    }
    // Span only the merged cloth edges. Do not create triangles between
    // separate shoes or across the open area above the ankle.
    for(let edge of edges){
        const ids=[...new Set([...edge.keys(),...edge.values()])];
        for(let [a,b] of edge){
            const h=(points[3*a+1]+points[3*b+1])*.5;
            if(h<.18)continue;
            let best=-1,cost=Infinity;
            for(let c of ids){
                if(c===a||c===b)continue;
                const depth=points[3*c+2]-(points[3*a+2]+points[3*b+2])*.5;
                const delta=Math.abs(points[3*c+1]-h);
                if(Math.abs(depth)<.034||delta>.048)continue;
                if(delta<cost){cost=delta;best=c}
            }
            if(best>=0)out.push(a,b,best);
        }
    }
    faces=Uint16Array.from(out);
    // Each half of the formerly joined dobok has a dedicated leg. Follow
    // the ankle, then feather over the knee and into the moving pelvis.
    for(let i=0;i<count;i++){
        const x=points[3*i], y=points[3*i+1];
        if(y>=.98)continue;
        // The red wool panel is continuous above the boots. Transfer the
        // hem progressively between the thighs instead of splitting its
        // centre line during a long step.
        if(id===33&&y>.432&&Math.abs(points[3*i+2])>.142){
            let l=smooth(-.19,.19,x),hip=.19+.81*smooth(.57,.96,y);
            const chain=['RightUpLeg','LeftUpLeg','Hips','Hips'];
            const blend=[(1-l)*(1-hip),l*(1-hip),hip,0];
            for(let k=0;k<4;k++){driven[4*i+k]=names.indexOf(chain[k]);weights[4*i+k]=blend[k]}
            continue;
        }
        const prefix=x<0?'Right':'Left';
        const foot=1-smooth(.082,.196,y),thigh=smooth(.36,.60,y);
        const belt=smooth(.715,.97,y);
        const chain=['Foot','Leg','UpLeg','Hips'];
        const blend=[foot,1-foot-thigh,thigh-belt,belt];
        for(let k=0;k<4;k++){
            driven[4*i+k]=names.indexOf((k===3?'':prefix)+chain[k]);
            weights[4*i+k]=blend[k];
        }
    }
    for(let i=0;i<count;i++){
        const s=side(i)?1:-1,h=points[i*3+1],part=id===33?.024*smooth(.41,.32,h):.039*smooth(.81,.45,h);
        points[i*3]+=s*part;
    }
    for(let j=0;j<bind.length;j++)if(/(Foot|Leg|ToeBase)$/.test(names[j])){
        bind[j][0]+=(bind[j][0]<0?-1:1)*(id===33?.024*smooth(.41,.32,bind[j][1]*scale):.039*smooth(.81,.45,bind[j][1]*scale))/scale;
    }
}
// Remove the influence of the opposite shin on the free leg. A crease
// from a remote ankle can otherwise run up the trouser leg during a kick.
if([49,50,52,53,54,55,56,57,58,59,60].includes(id)){
    for(let i=0;i<count;i++){
        let x=points[3*i], y=points[3*i+1];
        if(y>(id===56?.715:id===57?.45:.575))continue;
        let wrong=x<0?'Left':'Right',other=x<0?'Right':'Left';
        for(let j=4*i;j<4*i+4;j++){
            const name=names[driven[j]];
            if(name.startsWith(wrong)&&/(Foot|Leg|ToeBase)$/.test(name))driven[j]=names.indexOf(other+name.slice(wrong.length));
        }
    }
}
scalar(0x31505247);scalar(id);scalar(count);scalar(faces.length);scalar(names.length);
for(let i=0;i<names.length;i++){
  let name=Buffer.from(names[i]);
  if(name.length>120)throw Error("Joint name");
  pieces.push(Buffer.from([name.length]),name);
  push(Float32Array.from(bind[i],x=>x*scale))
}
push(points);push(normals);push(acc(a.TEXCOORD_0));
push(driven);
let quant=new Uint8Array(weights.length);
for(let j=0;j<weights.length;j+=4){
 let sum=0,k=j;
 for(let i=j;i<j+4;i++){sum+=weights[i];if(weights[i]>weights[k])k=i}
 if(Math.abs(sum-1)>.005)throw Error("Weights "+j+" "+sum);
 let diff=255;
 for(let i=j;i<j+4;i++){quant[i]=Math.round(weights[i]*255/sum);diff-=quant[i]}
 quant[k]+=diff
}
push(quant);push(Uint16Array.from(faces));
for(const map of maps){scalar(map.length);pieces.push(map)}
const dir='Unity/Assets/StreamingAssets/Expansion';fs.mkdirSync(dir,{recursive:true});
let asset=Buffer.concat(pieces);fs.writeFileSync(dir+'/'+id+'.bytes',asset);
console.log({id,count,triangles:faces.length/3,bones:names.length,bytes:asset.length});
