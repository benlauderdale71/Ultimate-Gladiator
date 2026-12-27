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
