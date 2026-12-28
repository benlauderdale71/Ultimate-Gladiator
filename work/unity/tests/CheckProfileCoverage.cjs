// Build a per-fighter evidence index. A matching term prompts review and
// never constitutes historical corroboration. The HTML lives next to the game.
const fs=require('fs'),assert=require('node:assert/strict'),path=require('path');
const folder=process.argv[2]||'Unity/Builds/RosterPreview';
const list=JSON.parse(fs.readFileSync('Unity/Logs/RosterGuide.json','utf8'));
const moves=new Map(JSON.parse(fs.readFileSync('Unity/Logs/MoveGuide.json','utf8')).map(v=>[v.number,v.moves]));
assert.equal(moves.size,114);
const names=JSON.parse(fs.readFileSync('Unity/Assets/Resources/Bloodlines.json','utf8')).entries;
const records=JSON.parse(fs.readFileSync('Unity/Assets/Resources/FieldRecords.json','utf8')).entries;
const checks=path.join(folder,'Checks');
const guards=fs.readFileSync(path.join(checks,'Fit.log'),'utf8').trim().split(/\r?\n/);
const stages=fs.readFileSync('Unity/Assets/Scripts/ArenaHud.cs','utf8').split('string[] Stages = {')[1].split('};')[0].match(/"[^"]+"/g).map(s=>JSON.parse(s));
assert.equal(stages.length,18);assert.equal(new Set(stages).size,18);
assert.equal(list.length,114);assert.equal(guards.length,114);
for(let n=0;n<18;n++)assert(fs.statSync(path.join(checks,'Arena-'+n+'.jpg')).size>5000);
const seen=new Set(),review=[];
const cols=['Fighter','Period','Region','Chapters','Historical words','Training or preparation','Arms or fighting kit','Protection','Judgment and experience','Stamina','Timing and awareness','Success and reversals','Simulation','Source or first note','Remaining checks','Editorial review','Identity and context','Preparation and equipment','Historical approach','Successes and limitations','In-game weapon','Game skill','Motion review'];
// Editorial follow-up after reading the historical sections. Preserve the
// narrower keyword screen separately, including its false negatives.
const editorial={
  103:'Military societies are distinct from individual choices. Shield designs have not been attributed to a particular owner.',
  104:'Hunt organization helps explain timing. A short lance on foot is an adaptation of a mounted role.',
  105:'Coalition history is distinguished from the fictional messenger. The thrown hatchet is a game choice.',
  106:'Travel and hunting are plausible forms of preparation. The ball club is a regional reconstruction.',
  107:'The Horseshoe Bend account describes volunteer kit and uncertainty about individual dress.',
  108:'Village defenses are documented. The precise club is an artistic interpretation.',
  109:'The Lake Okeechobee account separates the historical use of long guns from the selected pistol.',
  110:'The portrayal is southern Piikani. Plain hide clothing avoids reproducing ceremonial designs.',
  111:'Horse care and observing riders describe possible preparation. Joseph Medicine Crow gives a later account.',
  112:'Scout service and mixed clothing are documented. The revolver is a game selection.',
  113:'The 1808 setting anchors the diplomacy and trade account. Club dimensions are illustrative.',
  114:'The lance is an arena adaptation. Firearms and the experience of families are important in the campaign record.',
  1:'Separates civic upbringing, phalanx drill and the individual arena duel. Check how the selected helmet and shield fit the period.',
  3:'The march, drill and sword work have separate chapters. Check that armor variants and campaign examples belong to the same date.',
  4:'Murmillo training and protection are identified. Verify the class of opponent before extending the equipment list.',
  5:'Elite infantry and their reputation are distinguished. Keep the disputed spear and royal imagery qualified.',
  11:'The mounted repertoire is covered. Distinguish the evidence for dismounted use from the game portrayal.',
  13:'Shipboard experience, shield work and edged weapons appear. Keep narrative accounts separate from archaeological evidence.',
  14:'Mounted and dismounted practice appear separately. Confirm the depicted harness against a specific campaign.',
  15:'March and rally discipline appear. Distinguish household training before admission from obligations of the order.',
  17:'Armor, swords, matchlocks and battlefield service are all present. The dual grip is an arena choice. Historical guards varied.',
  19:'Remounts, hunting and riding have dedicated passages. The foot duel omits most of the advantages described.',
  20:'The exercise ground and mounted skills are covered. Distinguish manuals from evidence of routine practice.',
  21:'The example is tied to Marwar. Check which blades are attested there before generalizing to other regions.',
  23:'Household preparation, mail and sword handling appear. Separate dated sword types and later representations.',
  25:'The account covers selection and group drill. Check the specific assignment represented by the armor.',
  26:'The account distinguishes periods of recruitment. Keep changes in weapons tied to those periods.',
  27:'Training, service and shield work appear. Check which insignia are attested for the selected status.',
  28:'Youth service and arms are covered. Document what distinguishes the eagle role from the broader army.',
  32:'The dismounted version loses the advantages of the horse. Treat the weapon pairing as a game choice.',
  33:'The northern Plains account distinguishes personal equipment from a uniform issue list.',
  34:'The account includes teaching, named weapons and terrain. Check local usage and dating of the selected forms.',
  36:'Regimental service, shield use and more than one battle outcome appear. Keep group maneuvers separate from duel assumptions.',
  38:'Recruitment, endurance and arms are covered. Reconcile external descriptions with the court setting.',
  40:'Service, drill and several arms appear. Confirm the combination against the period of royal service.',
  41:'Lance practice and secondary weapons appear. Check the circumstances in which wings were worn.',
  43:'Seamanship and boarding weapons are distinguished. Tie the chosen combination to a specific ship or account.',
  47:'Musket drill and personal equipment are covered. Tie facing colors and kit to a regiment and year.',
  48:'Veteran service and grenadier kit appear. Identify the formation before extending the description to other guards.',
  50:'Training and competition gear appear. Distinguish ceremonial equipment from gear worn in a bout.',
  51:"Updated source and historical scope.",
  52:'Falls, entries and jacket grips are described. Specify which competition rules govern the comparison.',
  53:'Forms and paired practice appear. Identify a school before attributing weapons or contact rules.',
  54:'The text distinguishes gi from no-gi practice. Identify which grips the depicted clothing permits.',
  55:'Rhythm, observation and movement are present. Verify the setting for a school-specific uniform or cord.',
  56:"Updated source and historical scope.",
  58:'Road work, sparring and hand protection appear. Tie apparel and legal holds to a dated rule code.',
  59:'Resisted practice and clothing are covered. Check which holds were legal in the chosen contest.',
  60:'Wraps, sparring and rule variation appear. Identify the promoter or period before assigning a result rule.',
  61:'Camp work and named rifles are present. Check equipment by unit and deployment year.',
  62:'The shift in protective equipment is described. Sentry duties need separate evidence for a training sequence.',
  63:'Volunteer preparation and rope work appear. Verify protective kit for the operation portrayed.',
  64:'Patrol loads and conditioning appear. Check protection separately from the field pack.',
  66:'Preparation varies by year in this account. Narrow the winter kit and service weapons to one period.',
  67:'Jump gear is described. Specify which arms could be carried during the drop in the selected period.',
  68:'Drill and personal kit appear. Check which rifle variant fits the year shown.',
  69:'The profile distinguishes couriers and armed members. Identify the network before adding specific equipment.',
  71:'Selection, team roles and differentiated weapons appear. Knife and rifle controls are game decisions.',
  72:'Selection and equipment variation appear. The broad mention of weapons provides no confirmed inventory.',
  74:'School and regiment are distinguished. Check equipment against a particular role and date.',
  79:'The profile recognizes several organizations. Identify one organization before specifying issued arms.',
  80:'Protection and specialist roles appear. A shield reference alone cannot document the complete equipment list.',
  89:'Police training and protective equipment appear. Support any specific firearm claim with a dated public record.',
  90:'Diving and deck gear appear. Separate protection from the evidence for issued weapons.',
  95:"Updated source and historical scope.",
  101:'The evidence limits for instruction are explicit. Verify which finds can be tied to the selected Kushite setting.',
  102:'Household training, dress and Aizu appear. Keep biographical evidence distinct from broader practice.',
  2:"Updated source and historical scope.",
  6:"Updated source and historical scope.",
  7:"Updated source and historical scope.",
  8:"Updated source and historical scope.",
  9:"Updated source and historical scope.",
  10:"Updated source and historical scope.",
  12:"Updated source and historical scope.",
  16:"Updated source and historical scope.",
  18:"Updated source and historical scope.",
  22:"Updated source and historical scope.",
  24:"Updated source and historical scope.",
  29:"Updated source and historical scope.",
  30:"Updated source and historical scope.",
  31:'This interpretation concerns the Chiricahua. The equipment is a dismounted game selection.',
  35:"Updated source and historical scope.",
  37:"Updated source and historical scope.",
  39:"Updated source and historical scope.",
  42:"Updated source and historical scope.",
  44:"Updated source and historical scope.",
  45:"Updated source and historical scope.",
  46:"Updated source and historical scope.",
  49:"Updated source and historical scope.",
  57:"Updated source and historical scope.",
  65:"Updated source and historical scope.",
  70:"Updated source and historical scope.",
  73:'Team specialties are listed. Separate initial qualification from later specialist education.',
  75:"Updated source and historical scope.",
  76:"Updated source and historical scope.",
  77:"Updated source and historical scope.",
  78:"Updated source and historical scope.",
  81:"Updated source and historical scope.",
  82:"Updated source and historical scope.",
  83:"Updated source and historical scope.",
  84:"Updated source and historical scope.",
  85:"Updated source and historical scope.",
  86:"Updated source and historical scope.",
  87:"Updated source and historical scope.",
  88:"Updated source and historical scope.",
  91:"Updated source and historical scope.",
  92:"Updated source and historical scope.",
  93:"Updated source and historical scope.",
  94:"Updated source and historical scope.",
  96:"Updated source and historical scope.",
  97:"Updated source and historical scope.",
  98:"Updated source and historical scope.",
  99:"Updated source and historical scope.",
  100:"Updated source and historical scope.",
};
const sourced=new Set([2,6,7,8,9,10,12,16,18,22,24,29,30,35,37,39,42,44,45,46,49,51,56,57,65,70,75,76,77,78,81,82,83,84,85,86,87,88,91,92,93,94,95,96,97,98,99,100]);
const uniqueJudgments=new Set();
for(let [index,f] of list.entries()){
  const id=index+1,story=f.story,c=story.chapters,r=records.find(t=>t.number===id);
  assert.equal(names[index].number,id);assert.equal(story.id<20,!r);assert(!seen.has(story.title));seen.add(story.title);
  const extra=(id>=103||id>=31&&id<=33)?8:0;
  assert.equal(c.length,r?10+extra:24);assert.equal(new Set(c.map(k=>k.title)).size,c.length);
  for(let k of c)assert(k.body.trim().length>=70&&k.section&&k.title&&k.notes&&!/\b(TODO|TBD|placeholder)\b/i.test(k.body),story.title);
  if(r){
    for(let [i,key] of ['origin','practice','tactics','limits'].entries())assert.equal(c[i].body,r[key]);
    // FieldAccounts appends a combat comparison to the historical judgment.
    // Verify both halves independently against their respective source data.
    const [light,heavy]=moves.get(id);
    const describe=m=>m.name+' ('+m.hit+' frames, reach '+m.range+')';
    const tip=light.range>heavy.range?'Use the lighter attack to measure distance before closing.':
      heavy.range>light.range?"Test the longer attack from just outside the shorter move's reach.":
        'With equal reach, compare the recovery time after a miss.';
    assert.equal(c[4+extra].body,r.judgment+'\n\nIn this game, compare '+describe(light)+' with '+describe(heavy)+'. '+tip);
    if(extra){
      assert.equal(new Set(c.slice(0,13).map(k=>k.body)).size,13);
      assert(c.slice(0,13).map(k=>k.body).join(' ').trim().split(/\s+/).length>=450, story.title);
      assert(c.slice(10,13).every(k=>k.section.startsWith('Interpretation')));
      assert.notEqual(story.reference,story.additional);
      assert.equal(f.group,'NATIONS');assert.equal(new URL(story.additional).protocol,'https:');
      assert.equal(new Set(r.details).size,8);for(let j=0;j<8;j++){assert.equal(c[4+j].title,r.headings[j]);assert.equal(c[4+j].body,r.details[j]);}
    }
    assert.equal(new URL(story.reference).protocol,'https:');
    assert(c[6+extra].body.includes('game steps')&&c[7+extra].body.includes('guard')&&c[8+extra].body.includes('frames')&&c[9+extra].body.includes('Armor'));
  }else{
    for(let [i,title] of ['Judgment under pressure','Experience and stamina','Awareness and timing','Success and setbacks','Simulation assumptions'].entries())assert.equal(c[i+18].title,title);
  }
  const notes=r?r.judgment:c[18].body;
  assert(!uniqueJudgments.has(notes));uniqueJudgments.add(notes);
  const text=c.slice(0,r?extra?10:4:18).map(k=>k.body).join(' ');
  const flags=[];
  const indicator=(pattern,label)=>{if(pattern.test(text))return 'Mention found';flags.push(label);return 'Review needed'};
  const practice=indicator(/train|drill|taught|\bteach(?:es|ing)?\b|learn|educat|rehears|school|practice|practis|exercise|apprentice|condition|selection|preparation|discipline|instruct|qualif|sparr|wrestl|gym|dojo|randori|stable/i,'training pathway');
  const kit=indicator(/sword|spear|lance|weapon|club|knife|dagger|bow\b|axe\b|pike|rifle|bayonet|gun|carbine|firearm|pistol|sling|shield|unarmed|bare hand|empty hand|punch|strike|wrestl|grip|kick|grappl|revolver|kukri|khukuri|sabre|saber|hilt|blade|musket|staff|polearm|stave|hold\b|hand.to.hand/i,'historical weapon or unarmed repertoire');
  const protection=indicator(/armou?r|shield|cuirass|greave|helm|mail\b|cap\b|buckler|protecti|vest|uniform|coat|glove|wrap|equipment|kit\b|clothing|tunics?|belt\b|mawashi|judogi|shorts\b|gi\b|jacket|dress\b|wear|bare foot|barefoot|padded/i,'clothing and protection');
  const words=text.trim().split(/\s+/).length;
  if(words<150)flags.push('short history');
  if(sourced.has(id)){
    assert(r&&story.reference===r.reading&&r.source&&story.additional===r.additional);
    if(r.additional)assert(new URL(r.additional).protocol==='https:'&&r.additional!==r.reading);
    editorial[id]=r.source+' / '+r.practice+(r.additional?' / '+r.additional:'');
  }
  if(id>=61&&id<=100)flags.push('individual experience unavailable');
  const line=guards.find(s=>s.startsWith(id+' '));assert(line);
  const yaw=Array.from(line.matchAll(/yaw=(-?\d+)/g),m=>Number(m[1]));assert.equal(yaw.length,2);
  assert(fs.statSync(path.join(checks,'Menu-'+id+'.jpg')).size>5000);
  const row=[story.title,story.period,f.origin,c.length,words,practice,kit,protection,c[r?4+extra:18].title,c[r?7+extra:19].title,c[r?6+extra:20].title,c[r?3:21].title,c[r?9+extra:22].title,story.reference||c[0].notes,flags.join(', ')||(sourced.has(id)?'Check the cited scope against the arena portrayal':'Further source review')];
  assert(editorial[id]);assert(story.period&&f.origin&&f.weapon&&f.skill);
  const headings=(a,b)=>c.slice(a,b).map(ch=>ch.title).join(' / ');
  row.push(editorial[id],headings(0,r?1:3),headings(r?1:3,r?2:9),headings(r?2:9,r?3:13),headings(r?3:13,r?4+extra:18),f.weapon,f.skill,
    id===51?'Inspect the reweighted waist wrap and leg opening in deep flexion.':
    id===56?'Trouser folds remain visible at the knee. Inspect the sleeve and trouser cuff in motion.':
    id===17?'Check both sword grips and forearm twist on both sides during recovery.':
    id===68||id===70||id===99?'Check knife clearance near the face during transitions.':
    'Inspect contact and clothing during transitions. Guard measurements cover only the sampled pose.');
  assert.equal(row.length,cols.length);
  review.push({id,row,yaw,notes,flags,flagged:[practice,kit,protection].includes('Review needed')});
}
for(const check of review)if(check.flagged)assert(editorial[check.id],check.row[0]);
const csv=[cols,...review.map(v=>v.row)].map(row=>row.map(s=>'"'+String(s).replace(/"/g,'""')+'"').join(',')).join('\r\n');
fs.writeFileSync(path.join(folder,'ProfileCoverage.csv'),'\ufeff'+csv+'\r\n');
console.log('Reviewed',review.length,'unique interpretations',uniqueJudgments.size,'manual follow-up',review.filter(x=>x.flagged).length);
console.log('Training, weapons, protection flags',[5,6,7].map(i=>review.filter(x=>x.row[i]==='Review needed').length));
console.log(review.filter(x=>x.flagged).map(x=>x.id).join(', '));
