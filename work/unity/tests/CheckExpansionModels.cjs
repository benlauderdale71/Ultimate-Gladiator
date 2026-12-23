// Run from the project root. Decode what the Windows player actually reads.
const fs = require("node:fs"), assert = require("node:assert/strict"), crypto = require("node:crypto"), sharp = require("sharp");
const models = require("../FieldModels.json").models.filter(m=>m.asset!==null);
const entries = require("../../../Unity/Assets/Resources/Bloodlines.json").entries;
const assets = "Unity/Assets/StreamingAssets/Expansion/";
const build=process.argv[2];
function packed(section,name,expected){
    const shipped=fs.readFileSync(require('path').join(build,'Gladiators_Data','StreamingAssets',section,name));
    assert.equal(Buffer.compare(shipped,expected),0,'Source and player differ for '+name);
}
const distinct = new Set();
function unique(bytes, kind) {
    const key = kind + crypto.createHash("sha256").update(bytes).digest("hex");
    assert(!distinct.has(key), "Repeated " + kind);
    distinct.add(key);
}
async function check({number, fighter, asset, tasks}) {
    assert.equal(entries[number-1].name, fighter);
    assert.equal("Unity/"+asset, assets+number+".bytes");
    assert(tasks.length>=4 && tasks.every(t=>t.status==="SUCCEEDED"));
    const data = fs.readFileSync("Unity/"+asset);
    if(build)packed('Expansion',number+'.bytes',data);
    let offset = 0;
    function block(n) {
        assert(n>0 && offset+n<=data.length, "Truncated field");
        offset+=n;
        return data.subarray(offset-n,offset);
    }
    const u32 = ()=>block(4).readUInt32LE();
    function floats(n) {
        const b=block(n*4), a=new Float32Array(n);
        for (let i=0;i<n;i++) {
            a[i]=b.readFloatLE(4*i);
            assert(Number.isFinite(a[i]),"Non-finite vector");
        }
        return a;
    }
    assert.equal(u32(),0x31505247);
    assert.equal(u32(),number);
    const n=u32(), size=u32(), bones=u32();
    assert(n>0&&n<65536&&size%3===0&&bones>0&&bones<=255);
    const light=fs.readFileSync('Unity/Assets/Resources/FieldLight/'+number+'.bytes');
    assert.equal(light.length,n*4+12);assert.equal(light.toString('ascii',0,4),'FLD1');
    assert.equal(light.readUInt32LE(4),number);assert.equal(light.readUInt32LE(8),n);
    unique(light.subarray(12),'light');
    const joint=[], rest=[];
    for(let i=0;i<bones;i++) {
        const len=block(1)[0];
        assert(len>0&&len<=120);
        joint.push(block(len).toString("utf8"));
        rest.push(floats(3));
    }
    assert.equal(new Set(joint).size,bones);
    for(const name of ["Hips","Spine2","Neck","Head"])assert(joint.includes(name),name);
    for(const prefix of ["Right","Left"]) {
        for (const chain of [["Arm","ForeArm","Hand"],["UpLeg","Leg","Foot","ToeBase"]]) {
            const j=joint.indexOf(prefix+chain[0]);
            assert(j>=0,prefix+chain[0]);
            chain.forEach((key,d)=>{
                assert.equal(joint[j+d],prefix+key);
                if(d)assert(Math.hypot(...rest[j+d].map((x,k)=>x-rest[j+d-1][k]))>.025,"Collapsed bone");
            });
        }
    }
    const pos=floats(3*n), norm=floats(3*n), uv=floats(2*n);
    unique(pos,"mesh");
    const ji=block(4*n), w=block(4*n);
    const low=[Infinity,Infinity], high=[-Infinity,-Infinity];
    const total=new Float64Array(bones);
    for(let i=0;i<n;i++) {
        const x=pos[3*i],y=pos[3*i+1],side=x<0?0:1;
        low[side]=Math.min(low[side],y);
        high[side]=Math.max(high[side],y);
        const length=Math.hypot(norm[3*i],norm[3*i+1],norm[3*i+2]);
        assert(length>.85&&length<1.15,"Invalid normal");
        let sum=0;
        for (let j=4*i;j<4*i+4;j++) {
            assert(ji[j]<bones,"Joint index");
            assert(!w[j]||!joint[ji[j]].startsWith("Bone_"),"Unmapped helper");
            sum+=w[j];total[ji[j]]+=w[j]/255;
        }
        assert.equal(sum,255,"Influence sum");
    }
    for(const prefix of ["Right","Left"])for(const part of ["Hand","Foot"])assert(total[joint.indexOf(prefix+part)]>1,prefix+part+" weights");
    const indices=block(2*size);
    for(let i=0;i<size;i++)assert(indices.readUInt16LE(2*i)<n,"Triangle index");
    const sizes=[];
    for(const key of ["base color","normal","metal-rough"]) {
        const b=block(u32());
        unique(b,key);
        const tex=sharp(b,{failOn:"error"});
        const m=await tex.metadata();
        assert(["png","jpeg"].includes(m.format)&&m.width>=1024&&m.height>=1024&&m.channels>=3,key);
        await tex.resize(64,64).raw().toBuffer();
        sizes.push(m.width);
    }
    assert.equal(offset,data.length);
    const heel=Math.round(1000*Math.abs(low[0]-low[1]));
    const digits=joint.filter(x=>/^RightHand.+1$/.test(x)).length;
    assert(heel<=10,"Unlevel soles at rest");
    for(const prefix of ["LeftHand","RightHand"]){
        assert(joint.includes(prefix+"Middle1"));
        // Muay Thai uses a joined hand wrap and thumb. All other field
        // meshes must have independently weighted chains for all ten digits.
        const fingers=number===50?["Middle","Thumb"]:["Middle","Index","Ring","Pinky","Thumb"];
        for(const digit of fingers) {
            for(let k=1;k<=3;k++){
                const key=prefix+digit+k;
                assert(total[joint.indexOf(key)]>1,"Unweighted digit "+key);
            }
        }
    }
    console.log(fighter,n,"vertices",bones,"joints",digits,"finger chains",sizes.join("/"),"sole offset mm",heel,"base",Math.min(...low).toFixed(4));
    assert(Math.abs(Math.max(...high)-Math.min(...low)-1.78)<.001,"Scale");
    return {n,triangles:size/3,heel,digits};
}
(async()=>{
    assert.deepEqual(entries.filter(e=>e.bespoke).map(e=>e.number),models.map(m=>m.number).sort((a,b)=>a-b));
    const variants=entries.filter(e=>e.label);
    for(const attr of [e=>e.guard.join(),e=>e.cloth+e.sash])assert.equal(new Set(variants.map(attr)).size,variants.length);
    assert.deepEqual(fs.readdirSync(assets).filter(x=>x.endsWith(".bytes")).sort(),models.map(m=>m.number+".bytes").sort());
    const stats=[];
    for(const m of models) {
        try {stats.push(await check(m));} catch(e){console.error(m.fighter,e.message);process.exitCode=1;}
    }
    if(build){
        for(let i=0;i<20;i++){
            const file=(i===1?'samurai':i===3?'viking':i)+'.glb';
            packed('Fighters',file,fs.readFileSync('work/heroes9/'+file));
        }
        console.log("Verified original and expansion models against",build);
    }
    console.log(stats.length,"of",models.length,"complete,",stats.reduce((n,t)=>n+t.n,0),"vertices and",stats.reduce((n,t)=>n+t.triangles,0),"triangles");
})().catch(e=>{console.error(e);process.exitCode=1});
