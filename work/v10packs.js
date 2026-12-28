// Optional folder edition. Keep a playable classic model available during
// loading, and if a requested pack is missing or corrupt.
// Request the exact original sprite sheets when a fighter first needs
// them. Keep the required selector and venue images in the index.
const pendingCels10=new Set()
function requestCel10(id){
 const img=art[id]
 if(!img?.dataset.cel||img.src||pendingCels10.has(id))return
 pendingCels10.add(id)
 const script=document.createElement('script')
 script.src=img.dataset.cel
 script.onload=script.onerror=()=>{
   script.remove()
   if(!img.src){
     const notice=document.getElementById('packNotice')
     notice.textContent='Illustrated fighter missing. Restore the fighters folder and reload.'
     notice.hidden=false
     if(available3)show3=true
   }
 }
 document.head.appendChild(script)
}
window.installCel10=(id,url)=>{
 if(!pendingCels10.has(id)||!url.startsWith('data:image/'))return
 art[id].src=url
 pendingCels10.delete(id)
}
function warmIllustrations10(){
 if(show3&&available3)return
 for(const id of [pick,rival]){
   requestCel10(id)
   requestCel10(26+Math.floor(id/3))
 }
}
// A rig becomes visible to the renderer only after all three pieces arrive.
// The loom is shared across fighters. Keep a single request in flight per ID.
const packMaps10=[],pendingFighters10=new Map(),failedFighters10=new Set()
let weaveReady10,surfaceReady10
// Shared 3D maps are never sampled by the roster or illustrated mode.
// Keep the original data URLs for file:// canvas capture and WebGL.
const surfaceIds10=['skinAtlas','reliefAtlas','material9','bronze','rough','bump']
window.installSurfaces10=maps=>{
 if(!surfaceIds10.every(id=>typeof maps?.[id]==='string'&&maps[id].startsWith('data:image/')))return
 for(const id of surfaceIds10)document.getElementById(id).src=maps[id]
}
function requestSurfaces10(){
 return surfaceReady10 ||= loadScript10(document.getElementById('material9').dataset.surfaces).then(()=>
   Promise.all(surfaceIds10.map(id=>{
     const img=document.getElementById(id)
     if(!img.src||img.complete)return
     return new Promise(resolve=>{
       img.onload=img.onerror=()=>{img.onload=img.onerror=null;resolve()}
     })
   })))
}
function loadScript10(src){
 return new Promise(resolve=>{
   const script=document.createElement('script')
   script.src=src
   script.async=true
   script.onload=script.onerror=()=>{script.remove();resolve()}
   document.head.appendChild(script)
 })
}
window.installWeave10=src=>{
 if(!loomData10&&typeof src==='string'&&src.length===2097152)loomData10=src
}
window.installKit10=(id,src)=>{
 const entry=pendingFighters10.get(id)
 if(entry&&typeof src==='string'&&src.length===kitLengths10[id])entry.suit=src
}
window.installFighter10=(id,rig,maps)=>{
 const entry=pendingFighters10.get(id)
 if(!entry||!rig?.joints?.length||!Array.isArray(maps)||maps.length!==3)return
 entry.rig=rig
 entry.maps=maps
}
async function requestFighter10(id){
 if(!packNames10[id]||pendingFighters10.has(id)||heritage9[id]||failedFighters10.has(id))return
 const entry={}
 pendingFighters10.set(id,entry)
 try{
   requestSurfaces10()
   weaveReady10 ||= loadScript10(loomName10)
   await Promise.all([weaveReady10,loadScript10(kitNames10[id]),loadScript10(packNames10[id])])
   if(!loomData10||!entry.rig||!entry.suit)throw Error('Incomplete fighter')
   suitData10[id]=entry.suit
   packMaps10[id]=entry.maps
   heritage9[id]=entry.rig
   heroMaps9(id)
   for(let slot=0;slot<heritage9.length;slot++){
     if(heritage9[slot]&&!imageShelf9.has(slot))heritage9[slot]=suitData10[slot]=null
   }
 }catch(e){
   failedFighters10.add(id)
   heritage9[id]=suitData10[id]=null
   imageShelf9.delete(id)
   const notice=document.getElementById('packNotice')
   notice.textContent='Using the classic model for '+portraitNames9[id]+'. Restore the fighters folder beside index.html and reload.'
   notice.hidden=false
   setTimeout(()=>{notice.hidden=true},8500)
 }finally{
   packMaps10[id]=null
   pendingFighters10.delete(id)
 }
}
