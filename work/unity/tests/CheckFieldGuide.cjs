const fs=require('fs'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const file=process.argv[2]||'Unity/Builds/RosterPreview/FieldGuide.html';
const src=fs.readFileSync(file,'utf8').split('<script>')[1].split('</script>')[0];
// Use a minimal DOM for deterministic navigation and dialog state assertions.
class Element {
    value='';children=[];options=[];style={};dataset={};
    set textContent(value){this.label=value;this.children=[];}
    get textContent(){return this.label;}
    setAttribute(k,v){this[k]=v;}
    appendChild(child){this.children.push(child);}
    showModal(){this.open=true;}
    close(){this.open=false;}
    focus(){this.focused=true;}
}
const nodes=new Map();
const document={
    createElement:()=>new Element(),
    getElementById:id=>{
        if(!nodes.has(id))nodes.set(id,new Element());
        return nodes.get(id);
    }
};
document.getElementById('group').value='-1';
const {roster,trials,el,see}=new Function('document',src+'\nreturn {roster,trials,el,see};')(document);
assert.equal(roster.length,114);assert.equal(trials.length,6441);
const images=new Set(),titles=new Set();let poses=0,chapters=0;
const castImages={FaceProof:new Set(),CastProof:new Set()};
for(let [i,f] of roster.entries()){
    see(i);
    assert.ok(new Set(f.evidence.docs.map(d=>d.url.split('#')[0])).size>=2 && !el('evidence').hidden, 'Missing second source '+f.title);
    for(const doc of f.evidence.docs)assert.ok(doc.name && /^https?:$/.test(new URL(doc.url).protocol) && el('evidence-body').innerHTML.includes(new URL(doc.url).hostname), 'Source link '+f.title);
    assert(el('banner').innerHTML.includes('class="still"'));
    assert(el('banner').innerHTML.includes(f.cover));
    assert.equal(el('chapters').value,0);
    if(process.argv.includes('--practice'))assert.ok(f.commands,'Missing practice lesson '+i);
    if(f.commands){
        const set=el('type'),field=el('bindings'),picker=el('technique');
        const keys='ZYX123';
        field.value=keys;
        for(const kind of ['single','chain']){
            set.value=kind;set.onchange();
            const items=kind==='chain'?f.commands.chains:f.commands.moves;
            assert.equal(items.length,kind==='chain'?48:56);
            for(let j=0;j<items.length;j++){
                picker.value=String(j);picker.onchange();
                const html=el('lesson').innerHTML;
                const printed=[...html.matchAll(/<kbd>(.)<\/kbd>/g)].map(a=>a[1]).join('');
                const actual=kind==='single'?items[j].code:items[j].input.replace(/[^ASDF]/g,'');
                assert.equal(printed,actual.replace(/[ASDF]/g,k=>keys['ASDF'.indexOf(k)]));
                assert.equal(html.includes('0.45'),kind==='single');
                if(kind==='chain')assert.equal((html.match(/<li>/g)||[]).length,3);
            }
        }
        field.value='AAAAAA';field.oninput();
        assert.match(el('lesson').textContent,/six different/);
        field.value='';field.oninput();set.value='single';set.onchange();
    }
    for(let c of f.story.chapters){
        assert(el('reading').innerHTML.length>=c.body.length);
        if(f.commands){
            const original=el('reading').innerHTML;
            const keys=el('bindings');
            keys.value='ZYX123';keys.oninput();
            const changed=el('reading').innerHTML;
            if(['Moves and timing','From history to the arena'].includes(c.title)){
                assert.match(changed,/Game mechanics/);
                for(const key of keys.value)assert.ok(changed.includes(key+'   '),f.story.title+' missing '+key);
                assert.ok(!changed.includes(' +  S     '));
                if(c.title==='Moves and timing')assert.ok(!changed.includes('Q uses a full meter'));
            }
            if(c.title==='Fighting style'){
                assert.match(changed,/Use Z and Y for upper-body attacks. Use X and 1 for lower-body attacks/);
                if(c.body.includes('reach of S'))assert.match(changed,/reach of Y and concede/);
            }
            if(c.title==='Decisions under pressure')assert.ok(!changed.includes(' on S reaches '));
            if(!original.includes('Game mechanics'))assert.equal(changed,original);
            keys.value='';keys.oninput();assert.equal(el('reading').innerHTML,original);
        }
        el('next').onclick();chapters++;
    }
    assert.equal(el('chapters').value,0);
    el('all-pages').onclick();
    assert(el('page-nav').hidden);
    assert.equal((el('reading').innerHTML.match(/<section>/g)||[]).length,f.story.chapters.length);
    if(f.group==='NATIONS'){
        assert.equal(f.story.chapters.length,18);
        assert(el('reading').innerHTML.includes(f.story.additional.replaceAll('&','&amp;')));
        assert.notEqual(f.story.reference,f.story.additional);
    }
    el('all-pages').onclick();
    assert(!el('page-nav').hidden);
    el('inspect').onclick();
    assert.equal(el('inspection').open,true);
    assert(el('shot').src.endsWith(f.cover)&&f.cover.length>1000);
    images.add(crypto.createHash('sha256').update(f.cover).digest('hex'));
    titles.add(f.story.title);
    assert.equal(el('shot-choices').children.length,f.frames.length?f.frames.length+1:0);
    for(let [k,image] of f.frames.entries()){
        const b=el('shot-choices').children[k+1];b.onclick();
        assert.equal(b['aria-pressed'],'true');
        assert(el('shot').src.endsWith(image.src)&&image.src.length>1000);
        if(image.view){
            assert(castImages[image.view]);
            castImages[image.view].add(crypto.createHash('sha256').update(image.src).digest('hex'));
        }else poses++;
    }
    el('close-shot').onclick();assert.equal(el('inspection').open,false);
}
assert.equal(images.size,114);assert.equal(titles.size,114);
if(roster.some(f=>f.frames.some(img=>img.view))){
    for(const f of roster)assert.deepEqual(f.frames.filter(img=>img.view).map(img=>img.view),['FaceProof','CastProof']);
    for(const group of Object.values(castImages))assert.equal(group.size,114);
    console.log('Verified face and full stance for all 114 fighters');
}
assert.equal(poses,176);assert.equal(chapters,1540);
el('nation-list').onclick();
assert.equal(el('total').textContent,'15 / 114');
assert(el('banner').innerHTML.includes('APACHE WARRIOR'));
for(const query of ['Nimiipuu','Sioux','Blackfoot Confederacy','Apsaalooke','Apsáalooke','Kanienkehaka','Wahzhazhe']){
    el('search').value=query;el('search').oninput();
    assert.equal(el('total').textContent,'1 / 114',query);
}
el('group').value='-1';el('group').onchange();
el('search').value='SPARTAN';el('search').oninput();assert.equal(el('total').textContent,'1 / 114');
el('search').value='';el('search').oninput();assert.equal(el('total').textContent,'114 / 114');
for(const [i,f] of roster.entries()){
    el('search').value=f.story.title.split(' ').reverse().join(' ');el('search').oninput();
    assert(el('list').innerHTML.includes('data-i="'+i+'"'),f.story.title);
    see(i);
    assert.equal(el('scope').textContent.includes('service records'),i>=60&&i<100);
}
el('search').value='???';el('search').oninput();
assert.equal(el('total').textContent,'0 / 114');
el('search').onkeydown({key:'Escape',preventDefault(){}});
assert.equal(el('total').textContent,'114 / 114');
assert(el('search').focused);
el('search').value='seal navy';el('search').oninput();
el('search').onkeydown({key:'Enter',preventDefault(){}});
assert(el('banner').innerHTML.includes('NAVY SEAL'));
el('larger').onclick();assert.equal(el('reading').className,'large');
el('next').onclick();assert.equal(el('reading').className,'large');
el('larger').onclick();assert.equal(el('reading').className,'');
el('vs').onclick();assert.equal(el('study').hidden,false);
if(src.includes('function simulationCard()')){
    let tracked=0;
    for(let i=0;i<114;i++){
        see(i);
        if(el('sim-panel').hidden)continue;
        tracked++;
        el('sim-find').onclick();
        assert.notEqual(+el('right').value,i);
        assert(el('sim-result').textContent.includes('of 360 duels'));
        assert(el('sim-find').hidden);
        const before=el('sim-result').textContent;
        el('counts').onclick({target:{dataset:{n:'8'}}});
        assert.equal(el('sim-result').textContent,before);
    }
    see(85);
    el('right').onchange({target:{value:'108'}});
    assert(el('sim-result').textContent.includes('KSK won 273 of 360'));
    assert(el('sim-special').textContent.includes('1,698'));
    assert(el('sim-special').textContent.includes('73.7% at close range'));
    el('swap').onclick();
    assert(el('sim-result').textContent.includes('SEMINOLE WARRIOR won 87 of 360'));
    assert(!el('sim-special').hidden);
    el('sim-find').onclick();
    assert.equal(+el('right').value,111);
    assert(el('sim-special').hidden&&el('sim-result').textContent.includes('181 of 360'));
    see(85);el('sim-find').onclick();
    assert.equal(+el('right').value,71);
    assert(el('sim-result').textContent.includes('177 of 360'));
    console.log('Simulation guide coverage',tracked,'fighters. Swaps, separate sample sizes, nearest stable matches and opening damage verified.');
}
if(process.argv.includes('--practice')){
    for(let i=0;i<roster.length;i++){
        see(i);el('even').onclick();
        const j=+el('right').value;
        assert(j!==i&&j>=0&&j<114);
        const gap=k=>{
            const tape=trials[Math.max(i,k)*(Math.max(i,k)-1)/2+Math.min(i,k)];
            return Math.abs(tape.split('a').length-tape.split('b').length);
        };
        for(let k=0;k<114;k++)if(i!==k)assert(gap(j)<=gap(k));
        assert(el('balance').textContent.includes('64 games'));
        assert.equal(el('choices').innerHTML.split('Move protection').length-1,2);
        el('swap').onclick();assert.equal(+el('left').value,j);
        assert.equal(+el('right').value,i);
    }
    console.log('114 balanced choices, 12882 candidate comparisons, both roles and move cards passed');
}
el('swap').onclick();el('bio').onclick();assert.equal(el('profile').hidden,false);
el('arenas').onclick();
assert.equal(el('stage-nav').hidden,false);
const stages=new Set();
el('earlier').onclick();assert.equal(el('stage-picker').value,17);
el('later').onclick();
for(let i=0;i<18;i++){
    assert.equal(el('stage-picker').value,i);
    stages.add(crypto.createHash('sha256').update(el('shot').src).digest('hex'));
    el('later').onclick();
}
assert.equal(stages.size,18);assert.equal(el('stage-picker').value,0);
el('stage-picker').onchange({target:{value:'6'}});
assert(el('shot-title').textContent.includes('SAMURAI CASTLE'));
el('close-shot').onclick();el('inspect').onclick();assert.equal(el('stage-nav').hidden,true);
console.log('Distinct arenas',stages.size);
console.log('Field guide verified',titles.size,'profiles',chapters,'chapters',images.size,'unique portraits',poses,'attack images');
