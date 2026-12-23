// Print-size vector masters for the versus seal and bevelled battle command.
const sharp=require('sharp'),fs=require('fs');
async function render(name,w,h,shapes){
 const svg='<svg xmlns="http://www.w3.org/2000/svg" width="'+w*3+'" height="'+h*3+'" viewBox="0 0 '+w+' '+h+'">'+
 '<defs><linearGradient id="a" x2="0" y2="100%"><stop stop-color="#fff3bb"/><stop offset=".31" stop-color="#ebba72"/><stop offset=".51" stop-color="#f6d890"/><stop offset=".72" stop-color="#ac6f38"/><stop offset="1" stop-color="#e7ba70"/></linearGradient>'+
 '<radialGradient id="b"><stop stop-color="#77291d"/><stop offset=".75" stop-color="#441711"/><stop offset="1" stop-color="#170d0d"/></radialGradient></defs>'+shapes+'</svg>';
 fs.writeFileSync('Unity/Assets/Resources/'+name+'.bytes',await sharp(Buffer.from(svg)).png().toBuffer());
}
let side='<path d="M-6 57Q-63 32 -45 -29" stroke="url(#a)" fill="none" stroke-width="1.3"/>';
for(let i=0;i<11;i++){
 const a=i*9-3;
 side+='<g transform="rotate('+a+' 1 0) translate(-50 -23)" fill="url(#a)" stroke="#603919" stroke-width=".35"><path d="M2 6Q-8 1 -5 -12Q2 -6 2 6 M3 7Q1 -3 11 -7Q11 1 3 7"/></g>';
}
let seal='<g transform="translate(78 71)"><circle r="46" fill="#140f0e" stroke="url(#a)" stroke-width="1.4"/><circle r="42" fill="url(#b)" stroke="url(#a)" stroke-width="4"/><circle r="36" fill="none" stroke="#a77449" stroke-width=".9"/><circle r="32" fill="none" stroke="#af7952" stroke-dasharray="1 3" stroke-width=".8"/>';
for(let n=0;n<56;n++)seal+='<path transform="rotate('+(n*360/56)+')" d="M0 -43.8L.93 -42L0 -40.2L-.93 -42Z" fill="#674323"/>';
seal+=side+'<g transform="scale(-1 1)">'+side+'</g><path d="M0 -66L7 -55L0 -45L-7 -55ZM0 48L6 56L0 64L-6 56Z" fill="url(#a)"/><path d="M0 -61L3 -55L0 -50L-3 -55Z" fill="#7e2414"/></g>';
render('Laurels',156,142,seal);
let cmd='<path fill="#160f0b" stroke="url(#a)" stroke-width="1.5" d="M1 35L32 2H348L379 35L348 68H32Z"/><path fill="url(#a)" d="M8 35L35 6H345L372 35L345 64H35Z"/><path fill="none" stroke="#905724" d="M15 35L38 10H342L365 35L342 60H38Z"/>';
for(let i of [0,1])cmd+='<g transform="translate('+380*i+' 0) scale('+(1-2*i)+' 1)" fill="#633b19"><path d="M31 35L43 23L55 35L43 47ZM58 35L62 31L66 35L62 39Z"/><path fill="#ffdf97" d="M35 35L43 28L51 35L43 42Z"/></g>';
render('Challenge',380,70,cmd);
