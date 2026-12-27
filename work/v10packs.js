// Optional folder edition. Keep a playable classic model available during
// loading, and if a requested pack is missing or corrupt.
const packMaps10=[],pendingFighters10=new Set()
function requestFighter10(id){
 if(!packNames10[id]||pendingFighters10.has(id)||heritage9[id])return
 pendingFighters10.add(id)
 const script=document.createElement('script')
 script.src=packNames10[id]
 script.async=true
 script.onload=script.onerror=()=>{
   script.remove()
   if(!heritage9[id]){
     const notice=document.getElementById('packNotice')
     notice.textContent='Using the classic model for '+portraitNames9[id]+'. Keep the fighters folder beside index.html.'
     notice.hidden=false
     setTimeout(()=>{notice.hidden=true},8500)
   }
 }
 document.head.appendChild(script)
}
window.installFighter10=(id,rig,maps)=>{
 if(!pendingFighters10.has(id)||!rig?.joints?.length||!Array.isArray(maps)||maps.length!==3)return
 packMaps10[id]=maps
 heritage9[id]=rig
 pendingFighters10.delete(id)
 heroMaps9(id)
 // The image cache owns decoded maps now. Do not retain the base64
 // strings or the rigs of every fighter ever visited in this session.
 packMaps10[id]=null
 for(let slot=0;slot<heritage9.length;slot++){
   if(heritage9[slot]&&!imageShelf9.has(slot))heritage9[slot]=null
 }
}
