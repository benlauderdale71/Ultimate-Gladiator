// Match values use logical canvas units and 60 Hz gameplay ticks.
// Each fighter has two distinct strings, a hand-authored attack rhythm and a movement profile.
const aqua='#8de9ef'
const styles=[]
// Each profile pairs the body values below with strike timings, defense and dash cooldown.
// Combos list a key pattern, label, pose, finisher damage, knockback and lift.
// Specials list the active beats, poses and damage, then travel, knockback, lift and recovery.
function hero(title,prop,style,tip,color,moves,body,d,combos,specialName,fin,trait,fx){
 const id=styles.length
 const [speed,dash,dashSpeed,jump,stride,stature,accel,back]=body
 const [reach,fast,windup,damage,rest,push,approach,wait,guard,endurance]=d
 const [beats,poses,points,close,knock,lift,recovery]=fin
 const ranged=[2,4,17].includes(id)
 const alt=id===4||id===15
 const normals={
  a:{pose:4,hit:fast,recovery:10+fast,range:145+Math.round(speed*1.75),damage:fast,stun:13,push:10},
  s:{pose:alt?6:5,hit:Math.ceil(windup*.56)+1,recovery:11+fast,range:157+Math.round(reach*.085),damage:Math.round(damage*.44)+3,stun:15,push:19},
  d:{pose:alt?10:6,hit:windup,recovery:rest,range:ranged?1170:reach,damage,stun:17,push}
 }
 const routes=combos.map(([keys,name,pose,hard,dist,up])=>({keys,name,pose,damage:hard,push:dist,lift:up,bonus:keys.length===4?9:5}))
 const special={beats,poses,damage:points,close,knock,lift,recovery,reach:ranged?1200:Math.max(179,reach+11)}
 const cpu={delay:Math.round(stride*.65),guard,space:ranged?(id===17?384:id===2?245:317):Math.round((reach+120)/2),
   attack:clamp(.96-speed*.016,.78,.92),rush:clamp(.24+.052*speed,.35,.63)}
 styles.push({id,title,prop,style,tip,color,moves,trait,fx,ranged,approach,speed,dash,dashSpeed,jump,stride,stature,accel,back,cooldown:wait,
 normals,combos:routes,specialName,special,cpu,endurance})
}
hero('SPARTAN','Spear','Shield pressure','Guard blocks chip damage. Your special can absorb one hit.','#ff9062',
 ['Shield','Boot','Spear'],[3.88,7,13,14.9,21,1.03,0.9,0.72],[211,6,13,11,19,33,2,38,0.32,1.1],
 [['asd','SUN BREAK',10,13,67,6],['sdd','IRON WALL',6,8,121,3]],
 'WRATH OF SPARTA',[[13,27],[4,6],[12,15],17,102,6,23],'wall','line')
hero('SAMURAI','Katana','Precision counter','A guard timed just before impact briefly stuns your rival.','#cac2ff',
 ['Check','Kick','Katana'],[4.76,7,15.4,15.6,17,0.995,1.2,0.9],[199,5,12,10,17,29,2.4,32,0.3,1],
 [['aad','RISING MOON',10,16,53,9],['dsa','FALLING PETALS',5,10,69,3]],
 'HONOR OF THE FALLEN',[[9,18,30],[4,6,10],[7,7,12],16,62,9,17],'parry','rise')
hero('NAVY SEAL','Carbine','Mobile pressure','A long dash closes space. Your special chains five rapid hits.','#70e7db',
 ['Check','Kick','Carbine'],[5.57,10,15.6,15.1,15,0.973,1.4,0.83],[170,5,14,10,22,22,0,29,0.15,0.95],
 [['saa','RIPTIDE',4,14,41,2],['ada','UNDERTOW',9,11,87,4]],
 'MIDNIGHT TIDE',[[10,16,22,29,38],[6,6,6,6,10],[3,3,4,4,10],0,73,3,21],'burst','streak')
hero('VIKING','Axe','Heavy advance','Your special resists a hit and ends with a heavy knockback.','#ffb65e',
 ['Shield','Boot','Axe'],[3.64,8,12.8,14.7,23,1.064,0.81,0.7],[201,6,13,15,19,43,2.9,44,0.21,1.12],
 [['dsd','FJORD BREAKER',6,6,124,3],['ass','IRON TIDE',10,14,65,6]],
 'NORTH SEA FURY',[[12,26,44],[4,10,6],[7,9,14],14,137,5,27],'brace','fall')
hero('MONGOL ARCHER','Recurve bow','Moving volley','Fast retreats create room for a three-part volley.','#ffc588',
 ['Check','Kick','Bow'],[5.15,8,14.3,16.1,16,0.958,1.2,1.12],[167,5,13,11,19,28,0,34,0.17,0.96],
 [['aas','STEPPE WIND',6,17,98,3],['dass','DUST TRAIL',10,8,78,4]],
 'HORIZON VOLLEY',[[13,25,38],[10,10,10],[8,8,11],0,90,4,18],'retreat','arrow')
hero('CRUSADER','Longsword','Armored sweep','Take reduced damage from the first hit as your special winds up.','#ffdcb5',
 ['Bump','Kick','Sword'],[3.39,7,12.2,14.05,24,1.046,0.73,0.67],[221,6,13,14,22,47,2.1,47,0.36,1.14],
 [['dda','STONE GATE',4,6,78,4],['asdd','CITADEL',10,6,117,6]],
 'FALLING BANNER',[[18,37],[5,10],[12,18],13,114,6,27],'brace','fall')
hero('ROMAN LEGIONARY','Gladius','Compact defense','Hold guard to stop chip damage. Short recovery favors close exchanges.','#ff938a',
 ['Bash','Knee','Gladius'],[4.16,7,13.9,14.4,20,1.002,1.09,0.74],[171,6,11,10,16,21,3,31,0.38,1.12],
 [['sas','EAGLE STANDARD',5,13,62,4],['dsaa','RED RANKS',6,8,85,2]],
 'MARCH OF ROME',[[10,19,29,41],[4,6,4,10],[5,6,6,9],18,86,5,19],'wall','line')
hero('ZULU WARRIOR','Short spear','Bounding rush','An explosive dash and a quick recovery reward forward movement.','#f1d284',
 ['Bash','Knee','Spear'],[5.71,9,15.7,16.4,15,1.031,1.61,0.77],[190,5,12,9,19,26,4.5,26,0.18,0.98],
 [['ads','BUFFALO RUN',5,11,72,6],['sada','STORM LINE',10,8,96,3]],
 'THUNDER RUN',[[10,20,31],[9,4,6],[7,8,10],22,103,4,15],'rush','line')
hero('RAJPUT','Talwar','Curved sweeps','Turn a timed guard into a counter. Your special rises on its last beat.','#ffa75a',
 ['Feint','Bash','Talwar'],[4.69,8,13.5,15.65,18,1.008,1.22,0.88],[196,5,12,10,18,35,2.8,34,0.25,1],
 [['sda','SUN COURT',4,9,51,7],['adsa','AMBER GATE',10,8,97,6]],
 'SAFFRON CROWN',[[12,22,36],[5,6,10],[7,8,11],17,82,9,19],'parry','rise')
hero('PERSIAN IMMORTAL','Spear','Long reach','Keep your distance. Your long reach and pushback open space.','#e0a9ff',
 ['Check','Kick','Spear'],[3.96,7,14.9,14.86,22,1.037,1,0.94],[235,6,10,12,20,49,1.1,40,0.28,1.04],
 [['dad','ROYAL LINE',6,11,126,3],['ssad','GOLDEN RANK',10,10,94,5]],
 'PERSIAN DAWN',[[15,32],[6,10],[13,15],15,141,4,21],'reach','line')
hero('AZTEC JAGUAR','Macuahuitl','Leaping pressure','A high jump and an arcing special carry you forward.','#88e0bf',
 ['Bump','Reach','Club'],[4.94,9,13.3,16.9,17,1.021,1.46,0.79],[185,5,11,13,17,37,3.6,37,0.16,1.05],
 [['ssd','JADE FANG',6,10,86,6],['aasd','CANOPY FALL',10,13,104,4]],
 'OBSIDIAN LEAP',[[19,31],[10,6],[14,15],14,119,6,23],'leap','fall')
hero('MĀORI WARRIOR','Taiaha','Rhythmic footwork','A springing step leads into alternating sweep attacks.','#f5bb84',
 ['Tap','Punch','Taiaha'],[5.03,8,14,16.23,16,1.029,1.28,0.99],[218,5,11,11,18,40,2,32,0.21,1.03],
 [['das','SURF BREAK',5,12,74,4],['sdsa','COASTAL GALE',10,6,86,6]],
 'ROLLING SURF',[[10,22,32,45],[4,5,6,10],[5,7,7,9],17,106,6,18],'flow','sweep')
hero('MAMLUK','Saber','Hit and retreat','Your special carries you in, then a retreat creates space.','#6de4ef',
 ['Check','Punch','Saber'],[5.26,8,15.2,15.8,17,0.998,1.34,1.03],[197,5,12,11,17,28,3.1,30,0.23,1],
 [['add','CRESCENT TURN',10,11,80,6],['ddas','SANDSTORM',5,6,115,3]],
 'DESERT CROSSING',[[10,21,33],[4,6,10],[7,8,12],20,81,4,20],'exit','sweep')
hero('HIGHLANDER','Claymore','Heavy reach','A slow windup builds to one powerful hit with long reach.','#abd8ab',
 ['Bump','Swing','Blade'],[3.56,6,13.1,14.6,25,1.073,0.76,0.69],[232,6,13,16,20,55,1.7,48,0.24,1.15],
 [['dss','GLEN ECHO',5,6,106,4],['asda','HIGH PASS',10,6,131,5]],
 'HIGHLAND FALL',[[23],[10],[31],10,152,7,30],'brace','fall')
hero('MING GUARD','Dao','Steady counter','A precisely timed guard sets up a short, fast counter.','#ffa490',
 ['Check','Reach','Dao'],[4.43,7,14.25,15.35,19,1.012,1.19,0.92],[191,5,11,12,17,32,3.1,35,0.35,1.04],
 [['ssa','PALACE GATE',4,12,58,3],['daas','VERMILION ARC',10,11,90,7]],
 'RED BANNER',[[11,21,33],[6,5,10],[9,7,11],15,84,6,17],'parry','rise')
hero('JANISSARY','Yataghan','Close pursuit','Short recovery lets you keep pressure between attacks.','#fba7a3',
 ['Tap','Kick','Blade'],[4.98,8,14.8,15.17,18,1.01,1.3,0.76],[174,5,12,9,18,24,4.2,28,0.22,0.97],
 [['asa','GOLDEN HORN',4,13,48,3],['sdad','BANNER RUSH',10,8,106,5]],
 'BOSPHORUS RUSH',[[9,16,25,37],[4,5,6,10],[5,5,7,8],21,82,5,16],'rush','sweep')
hero('MUSKETEER','Rapier','Lunge and evade','Fast retreats and a timed guard give you room to counter.','#a5caff',
 ['Feint','Step','Rapier'],[5.48,9,16.2,15.68,16,0.991,1.52,1.07],[217,5,13,9,19,29,3.4,30,0.3,0.94],
 [['sds','BLUE SASH',5,9,71,3],['adad','SILVER LINE',6,10,92,4]],
 'ROYAL FLOURISH',[[8,17,29],[6,4,10],[6,6,12],23,93,3,16],'parry','line')
hero('NUBIAN ARCHER','Longbow','Distance control','A deliberate windup sends one powerful shot across the arena.','#f4d987',
 ['Check','Punch','Bow'],[4.31,8,13.2,15.89,20,1.025,1.11,1.04],[180,5,12,12,20,44,0,42,0.22,1.02],
 [['dds','RIVER BEND',5,6,93,4],['saad','NILE CURRENT',10,14,116,4]],
 'GOLDEN HORIZON',[[22],[6],[29],0,140,5,24],'longbow','arrow')
hero('ONNA-BUGEISHA','Naginata','Sweeping arcs','Your longest sweep lifts the rival and opens the distance.','#ffacc7',
 ['Tap','Kick','Sweep'],[4.57,7,15,15.95,19,0.984,1.23,0.96],[238,5,11,14,16,43,1.6,37,0.26,1],
 [['sad','PLUM BLOSSOM',6,14,90,7],['dasd','WINTER MOON',10,6,121,6]],
 'SILVER CRESCENT',[[14,27,40],[5,6,10],[9,9,11],14,119,9,21],'reach','rise')
hero('AGOJIE','Machete','Relentless pace','The fastest footwork on the roster keeps you close through four hits.','#e7a8f0',
 ['Tap','Kick','Blade'],[5.87,9,15,16.35,14,0.973,1.72,0.86],[177,5,12,10,17,27,4.1,25,0.17,0.95],
 [['daa','DUSK RUN',4,12,51,3],['asas','SCARLET SASH',5,13,82,5]],
 'DAHOMEY SURGE',[[9,17,26,37],[4,6,5,10],[5,5,6,9],20,89,4,14],'flow','sweep')
const roster=styles.map(s=>[s.title,s.style,s.tip,s.color]),names=styles.map(s=>s.specialName),colors=styles.map(s=>s.color)

// Equipment and training are game ratings. Coverage is local to the struck
// zone. The shield's separate guard is active only while defending.
// strength, agility, armor, skill, material, head, torso, legs, main damage
const fighterRatings=[
 [84,64,84,85,'Bronze cuirass',87,96,60,'pierce'],
 [74,82,75,97,'Lacquered iron',85,89,43,'cut'],
 [70,87,77,90,'Ballistic vest',65,87,26,'shot'],
 [96,57,76,77,'Riveted mail',75,89,27,'cut'],
 [66,91,56,93,'Leather scales',64,84,52,'pierce'],
 [94,49,91,81,'Padded mail',96,97,65,'cut'],
 [81,67,89,86,'Segmented iron',84,97,38,'pierce'],
 [86,96,25,82,'Rawhide',7,22,33,'pierce'],
 [76,81,70,91,'Fine mail',58,86,45,'cut'],
 [81,69,78,88,'Bronze scales',73,93,53,'pierce'],
 [91,85,52,74,'Quilted cotton',61,93,79,'cut'],
 [89,86,39,84,'Woven flax',6,65,40,'blunt'],
 [75,88,58,89,'Quilted coat',67,86,55,'cut'],
 [99,54,33,80,'Wool and hide',4,68,27,'cut'],
 [77,73,83,94,'Iron lamellar',86,96,72,'cut'],
 [74,86,47,83,'Padded doublet',39,77,39,'cut'],
 [59,95,31,98,'Leather buff',9,88,26,'pierce'],
 [78,76,28,95,'Linen',13,66,38,'pierce'],
 [72,83,74,96,'Laced iron',9,95,58,'cut'],
 [77,99,30,88,'Woven cotton',10,80,35,'cut']
]
// A second weapon, or a committed shot for specialists. Distances and flight
// arcs use stage units, windup/recovery and the rearm interval use 60 Hz ticks.
// name, kind, hit, damage, recovery, range, speed, cooldown, trajectory drop
const rangeLoadouts=[
 ['Javelin','spear',20,13,20,905,27,202,95],
 ['Iron dart','dart',13,8,14,716,30,128,74],
 ['Aimed shot','bullet',21,11,20,1200,51,216,4],
 ['Throwing axe','axe',22,16,23,766,21,243,146],
 ['Flight arrow','arrow',15,12,14,1180,39,136,44],
 ['War javelin','spear',23,14,22,887,26,215,105],
 ['Pilum','spear',21,15,23,832,24,238,116],
 ['Isijula','spear',16,12,16,939,29,168,89],
 ['Light lance','spear',18,12,18,861,28,181,78],
 ['Cast spear','spear',18,13,19,970,29,189,85],
 ['Atlatl dart','dart',20,14,20,1050,32,201,91],
 ['River stone','stone',14,9,15,743,24,131,152],
 ['Light javelin','spear',17,11,17,893,31,162,90],
 ['Hand axe','axe',21,15,24,729,22,225,129],
 ['Flying dart','dart',15,10,16,799,33,152,66],
 ['Flint pistol','bullet',23,16,24,1002,45,295,20],
 ['Pistol shot','bullet',22,15,21,1066,48,271,16],
 ['Heavy arrow','arrow',21,17,22,1190,37,195,62],
 ['Thrown blade','knife',14,11,14,762,33,146,99],
 ['Hunting spear','spear',17,12,17,914,27,173,97]
]
const tacticalNotes=[
 'Block a strike, then tap A for a stronger shield check.',
 'Parry, then answer with D for a decisive draw cut.',
 'Stay inside 300 units to keep the carbine at full power.',
 'Hit guard with D to drain extra stamina with the axe.',
 'Back away before firing D for a stronger parting shot.',
 'Your padded mail softens one strike as F winds up.',
 'Throw E at a guarded rival. The pilum punishes shields.',
 'Dash into S for a stronger close knee strike.',
 'Answer a parry with S to land a harder shield bash.',
 'Strike with the spear tip at the far end of D range.',
 'Land D while descending to add force to the club.',
 'Vary your attacks. Each linked strike adds force.',
 'Finish F, then press E to punish pursuit with a javelin.',
 'Space D at the outer arc for a heavy claymore cut.',
 'Parry and tap A for a stronger close counter.',
 'A dash into D adds force to the short blade.',
 'Time D at the tip of the rapier, especially after a parry.',
 'Fire E from beyond 400 units for more armor penetration.',
 'Catch the rival at the outer edge of D to maximize its sweep.',
 'Keep moving forward. Combo finishers hit harder on the run.'
]
for(const s of styles){
 const [strength,agility,armor,skill,material,head,torso,legs,type]=fighterRatings[s.id]
 s.stats={strength,agility,armor,skill,material,head,torso,legs}
 s.styleTip=tacticalNotes[s.id]
 s.normals.a.type='blunt'
 s.normals.s.type=s.id===13||s.id===14?type:'blunt'
 s.normals.d.type=type
 // Both the longbow grip and naginata butt can deliver a forceful short
 // strike. These provide an option when a longer weapon is crowded.
 if(s.id===17){s.normals.s.damage+=2;s.normals.a.damage++}
 if(s.id===18)s.normals.a.damage++
 const [name,kind,hit,damage,recovery,range,speed,cooldown,arc]=rangeLoadouts[s.id]
 const distanceType=kind==='bullet'?'shot':kind==='axe'?'cut':kind==='stone'?'blunt':'pierce'
 s.distance={name,kind,hit,damage,recovery,range,speed,cooldown,arc,type:distanceType,pose:s.ranged?s.normals.d.pose:6,
   stun:13,push:kind==='axe'?52:s.id===6?49:kind==='bullet'?28:37}
}

function make(id,x,dir){
  return {id,x,dir,hp:100,y:0,v:0,stun:0,block:false,move:0,atk:null,energy:practice?100:30,
    dash:0,cd:0,queue:[],streak:0,route:0,window:0,flash:0,guarded:false,
    message:'',announce:0,hits:0,showHits:0,comboDamage:0,ghosts:[],regen:0,read:0,
    learned:'',counter:0,lead:'',entry:'',path:'',showRoute:0,guardAge:0,parryCD:0,
    vx:0,bolts:[],retreat:0,stepClock:0,guard:100,guardRest:0,guardLock:0,armor:0,
    mobility:'',buffer:0,initialX:x,armorHP:100,rangeCD:0,lastImpact:null,counterTime:0,
    answerTime:0,driveTime:0,withdrawTime:0}
}
