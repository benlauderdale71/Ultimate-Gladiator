'use strict'
// CMU Graphics Lab, BVH conversion by Bruce Hahne. See Unity/README.md.
const fs=require('node:fs'), path=require('node:path')
function decode(file){
  const [header,data]=file.split(/MOTION\s+/)
  const joints=[],parents=[]
  for(const match of header.matchAll(/(?:ROOT|JOINT) (\w+)\s*\{\s*OFFSET\s+([\d. -]+)|End Site\s*\{[^}]*\}|\}/g)){
    if(match[0]==='}')parents.pop()
    if(!match[1])continue
    const j={name:match[1],parent:parents.at(-1),offset:match[2].trim().split(/\s+/).map(Number)}
    parents.push(joints.length)
    joints.push(j)
  }
  const lines=data.trim().split(/\r?\n/)
  if(+lines[0].split(':')[1]!==lines.length-2||Math.abs(+lines[1].split(':')[1]*120-1)>.001||/CHANNELS 3 (?!Zrotation Yrotation Xrotation)/.test(header))throw Error('Unexpected BVH')
  const dot=(m,v)=>[0,3,6].map(k=>m[k]*v[0]+m[k+1]*v[1]+m[k+2]*v[2])
  return lines.slice(2).map(line=>{
    const values=line.trim().split(/\s+/).map(Number),pose={},rotations=[]
    if(values.length!==3+3*joints.length)throw Error('Joint count')
    for(const [i,j] of joints.entries()){
      const [z,y,x]=values.slice(3+3*i,6+3*i).map(a=>Math.PI*a/180)
      const a=Math.cos(z),b=Math.sin(z),c=Math.cos(y),d=Math.sin(y),e=Math.cos(x),f=Math.sin(x)
      const local=[a*c,a*d*f-b*e,a*d*e+b*f,b*c,b*d*f+a*e,b*d*e-a*f,-d,c*f,c*e]
      if(!i){pose[j.name]=values.slice(0,3);rotations.push(local);continue}
      const parent=rotations[j.parent]
      rotations.push([0,3,6].flatMap(k=>[0,1,2].map(j=>parent[k]*local[j]+parent[k+1]*local[j+3]+parent[k+2]*local[j+6])))
      const origin=pose[joints[j.parent].name]
      pose[j.name]=dot(parent,j.offset).map((v,k)=>v+origin[k])
    }
    return pose
  })
}

// Windows are in the BVH conversion's 120 Hz timebase, including its
// reference frame. The middle sample is extension or the middle of a cut.
const windows=[
 ['02_05',274,333,384],['02_05',110,164,215],['02_05',963,1031,1080],
 ['02_07',1540,1605,1658,'LeftHand'],['02_07',1400,1460,1519,'LeftHand'],
 ['02_08',164,233,294],['02_08',471,531,590],['02_08',770,833,876],
 ['02_09',456,518,563],['02_09',197,258,302],['02_09',706,777,831],
 ['74_03',170,228,278,'RightFoot'],['74_05',134,183,232,'RightFoot']
]
function sampleMotion(read){
  const tracks=[]
  let file,frames
  for(const [id,start,beat,end,tip='RightHand'] of windows){
    if(id!==file){file=id;frames=read(id)}
    // Work in an attack-aligned metre frame. The distance from the pelvis
    // to the neck sets the scale independently for each performer.
    const minus=(a,b)=>a.map((x,i)=>x-b[i])
    const at=frames[beat]
    const scale=0.48/Math.hypot(...minus(at.Neck,at.Hips))
    const [x,,z]=minus(at[tip],at.Hips)
    const yaw=Math.atan2(x,z),s=Math.sin(yaw),c=Math.cos(yaw)
    const forward=v=>scale*(v[0]*s+v[2]*c)
    const across=v=>scale*(v[0]*c-v[2]*s)
    const values=p=>{
      const body=minus(p.Neck,p.Hips),arm=minus(p[tip],p.Neck)
      const shoulders=minus(p.RightArm,p.LeftArm)
      const pelvis=minus(p.RightUpLeg,p.LeftUpLeg)
      const feet=minus(p.RightFoot,p.LeftFoot)
      return [forward(body),scale*p.Hips[1],across(body),forward(shoulders),
              forward(arm),arm[1]*scale,across(arm),forward(pelvis),forward(feet)]
    }
    const keys=[]
    for(let k=-16;k<=16;k++){
      const center=beat+k*(k<0?beat-start:end-beat)/16
      const v=Array(9).fill(0)
      let sum=0
      for(let j=Math.floor(center)-5;j<=Math.ceil(center)+5;j++){
        const w=Math.exp(-.17*(j-center)**2)
        values(frames[j]).forEach((x,i)=>v[i]+=x*w)
        sum+=w
      }
      keys.push(v.map(x=>x/sum))
    }
    // Store only deviations from a linear return to guard. No absolute
    // mocap positions, root motion, frames or skeletons ship with the game.
    tracks.push(keys.map((v,k)=>v.map((x,i)=>Math.round(1000*(x-keys[0][i]*(1-k/32)-keys[32][i]*k/32)))))
  }
  return tracks
}

module.exports={decode}
if(require.main===module){
  const source=process.argv[2]
  if(!source)throw Error('Pass the path to cmu-mocap/data')
  const tracks=sampleMotion(id=>decode(fs.readFileSync(path.join(source,id.slice(0,2).padStart(3,'0'),id+'.bvh'),'utf8')))
  const samples=tracks.flat(2)
  const result=Buffer.alloc(samples.length*2)
  samples.forEach((n,i)=>result.writeInt16LE(n,i*2))
  const dest='Unity/Assets/Resources/Desktop/StrikeCurves.bytes'
  if(samples.length!==13*33*9||!samples.every(Number.isSafeInteger))throw Error('Invalid motion channels')
  if(process.argv.includes('--check')){
    if(!fs.readFileSync(dest).equals(result))throw Error('Strike capture differs from source')
  }else fs.writeFileSync(dest,result)
}
