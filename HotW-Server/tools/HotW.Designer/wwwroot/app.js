'use strict';
const $=s=>document.querySelector(s), el=id=>document.getElementById(id);
const esc=x=>String(x??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const pretty=s=>String(s).replace(/^Stat_/,'').replace(/([a-z])([A-Z])/g,'$1 $2').replace('Smg','UZI').replace('Rifle','Rifle').replace(/^Npc$/,'NPC');
const label={FuelPower:'Fuel power (0 = tier)',PawnCents:'Pawn value in cents (0 = tier)',Handling:"Item sound material",MovementPattern:'Combat movement',Xp:'XP reward',MaxHp:'Max HP',LootTable:'Base loot table',WorldCaches:'Use for world caches',Kind:'NPC type',Role:'Service',RequiredRep:'Minimum foreign reputation',ResidentVariant:'West Wood variant',RetaliateOnly:'Only attack in retaliation',Speed:'Speed (tiles/s)',Sight:'Sight (tiles)',Leash:'Leash (tiles)',Radius:'Collision radius',Static:'Stationary',Special:'Special attack',CastPreference:'Charged casts (%)',SpriteKey:'Sprite key',ArtTemplate:'Fallback sprite',Tint:'Fallback tint',Color:'Item colour',NoRandomLoot:'Exclude from conquest weapon rewards',NpcOnly:'NPC weapon only',MaxStack:'Stack limit',DamageMin:'Minimum damage',DamageMax:'Maximum damage',Style:'Hit shape',Motion:'Animation',IsTool:'Can chop trees',Range:'Range (tiles)',Cooldown:'Attack interval (s)',ReloadTime:'Reload time (s)',AmmoCapacity:'Magazine size',BigProjectileRadius:'Charged radius',BigProjectileSpeed:'Charged speed',CastTime:'Cast duration (s)',Ammo:'Ammunition',IsBelt:'Fits belt slots',PlacesBlock:'Block to place',Ability:'Active effect',Passive:'Passive effect'};
const groups={table:{Overview:['Identity','Contents']},enemy:{Overview:['Identity','Movement'],Combat:['Combat','Special damage'],Rewards:['Rewards'],Appearance:['Appearance','Habitat']},item:{Overview:['Identity','Equipment'],Combat:['Weapon','Firearm','Projectiles'],Stats:['Stat bonuses'],Loot:['Loot']}};
const key=d=>d.kind+'/'+d.id;
let data,base,applied,saved,drafts,deletions,retired,selection,section='Overview',scope='enemy',kind='enemy',busy=false,notice,ready=false;
const f=()=>selection.fields;
const isNew=()=>!base.has(key(selection));
const retailOnly=()=>el('retailOnly').checked;
const included=d=>!retailOnly()||d.retail;
const catalogue=k=>[...saved.values()].filter(d=>d.kind===k&&included(d));
const first=k=>catalogue(k).find(d=>d.id===(k==='enemy'?16:1))||catalogue(k)[0];
const dirty=()=>selection&&(rangeErrors.size>0||saved.get(key(selection))?.retail!==selection.retail||JSON.stringify(saved.get(key(selection))?.fields)!==JSON.stringify(f()));
const draft=d=>drafts.has(key(d));
const effective=d=>({...d,retail:d.retail??base.get(key(d))?.retail??false,fields:{...(d.kind==='item'?{StarterFactions:0,Handling:'Automatic',Quality:'Standard',QualityColor:'#E3BF86'}:d.kind==='enemy'?{MovementPattern:'Direct',...emptySpecialDamage()}:{}),...base.get(key(d))?.fields,...d.fields}});
const subtype=d=>d.kind==='enemy'?d.fields.Kind:d.fields.Category==='Weapon'?d.fields.Weapon:d.fields.Category;
const isCube=d=>d.kind==='enemy'&&d.id===data.escapedCube;
const variant=d=>d.fields.ResidentVariant?lookup('ResidentVariant',d.fields.ResidentVariant):'';
const category=d=>d.kind==='table'?'Loot table':isCube(d)?'Cube Fall':d.fields.ResidentVariant&&d.fields.Role==='None'?'Civilian':
 d.kind==='enemy'&&d.fields.Role!=='None'?'Service NPC':pretty(subtype(d));
const tiered=a=>['Weapon','Armour','Ability','Chain'].includes(a.Category);
const starter=a=>tiered(a)&&a.Tier===0;
const detail=d=>variant(d)||category(d);
const family=d=>category(d)+(d.fields.NpcOnly?' · NPC':'');
const items=()=>[...saved.values()].filter(d=>d.kind==='item');
const lookup=(name,value)=>pretty(data.choices[name]?.[value]??value);
const copy=obj=>JSON.parse(JSON.stringify(obj));
const btn=(action,text,cls='')=>'<button type="button" class="'+cls+'" data-do="'+action+'">'+text+'</button>';
const option=(v,s,active)=>'<option value="'+esc(v)+'" '+(String(v)===String(active)?'selected':'')+'>'+esc(s)+'</option>';
function message(text,bad=false){
 clearTimeout(notice);el('toast').textContent=text;el('toast').className='show'+(bad?' bad':'');
 notice=setTimeout(()=>el('toast').className='',bad?8500:3500);
}
function setup(model){
 data=model;base=new Map(data.originals.map(d=>[key(d),d]));
 applied=new Map(data.db.published.map(d=>[key(d),effective(d)]));
 drafts=new Map(data.db.drafts.map(d=>[key(d),effective(d)]));
 saved=new Map([...base,...applied,...drafts]);
 retired=new Set(data.db.retiredItemIds);
 deletions=new Set(data.db.pendingItemDeletes);
 for(const id of deletions){
   const k='item/'+id;
   drafts.set(k,saved.get(k));
   saved.delete(k);
 }
 el('build').textContent='Content designer   /   Build '+data.build;
 el('review').textContent='Drafts  ·  '+drafts.size;
 el('apply').disabled=busy||(!drafts.size&&data.inSync);
 if(!data.inSync)message('The game source needs refreshing. Review your drafts and apply to regenerate it.',true);
}
function go(d,target=d?.kind||scope){
 const switched=scope!==target||!ready;
 if(switched)el('search').value='';
 kind=scope=target;section='Overview';ready=true;
 filters(!switched);
 rangeErrors.clear();
 selection=d?copy(d):null;
 if(!selection){
   library();
   el('title').innerHTML=kind==='table'?'<div class="empty-tables"><small>Shared rewards</small><h2>No loot tables in this view</h2><p class="hint">Create a table to share drops across NPCs. You can also give a single NPC its own drops under Rewards.</p>'+btn('new','+ New loot table','gold')+'</div>':'<h2>No retail '+(kind==='enemy'?'NPCs':'items')+' yet</h2><p>Uncheck “Only show retail content” to browse all designs.</p>';
   for(const id of ['fields','preview','sections','state'])el(id).replaceChildren();
   el('reset').disabled=el('save').disabled=true;
   return;
 }
 render();$('#list button.active')?.scrollIntoView({block:'nearest'});el('fields').scrollTop=0;el('preview').scrollTop=0;
}
function showSaved(){
 const d=selection&&saved.get(key(selection));
 const old=section;
 if(!d||!included(d)){go(first(kind));return;}
 go(d);section=old;form();
}
function canLeave(){return !dirty()||confirm('Discard the unsaved changes to this design? Saved drafts will stay.');}
function filters(keep=false){
 const old=el('filter').value;
 const choices=new Set(scope==='table'?[]:catalogue(scope).map(category));
 el('filter').innerHTML=['All '+(scope==='table'?'loot tables':scope==='enemy'?'NPCs':'items'),'Drafts','My designs',...[...choices].sort()] .map(x=>option(x,x,keep?old:null)).join('');
}
function tag(d){
 return draft(d)?'Draft':applied.has(key(d))?'Applied':base.has(key(d))?'Game':'New';
}
function library(){
 for(const b of document.querySelectorAll('.tabs button'))b.classList.toggle('on',b.dataset.do===scope);
 const term=el('search').value.trim().toLowerCase(), filter=el('filter').value;
 el('create').textContent=scope==='table'?'+  New loot table':scope==='item'?'+  New item':'+  New NPC';
 const rows=catalogue(scope).filter(d=>
   (filter.startsWith('All ')||filter==='Drafts'&&draft(d)||filter==='My designs'&&!base.has(key(d))||category(d)===filter)&&
   (d.fields.Name+' '+d.id+' '+category(d)+' '+detail(d)+' '+(d.fields.Role||'')).toLowerCase().includes(term))
   .sort((a,b)=>Number(draft(b))-Number(draft(a))||Number(base.has(key(a)))-Number(base.has(key(b)))||a.fields.Name.localeCompare(b.fields.Name));
 el('list').innerHTML=rows.map(d=>'<button class="row '+(selection&&key(d)===key(selection)?'active':'')+'" data-pick="'+key(d)+'"><div class="icon"><canvas width="64" height="64"></canvas></div><span>'+esc(d.fields.Name)+'<em>'+esc(detail(d))+'  ·  '+(scope==='table'?d.fields.Drops.length+' rows':isCube(d)?'Escape':scope==='enemy'?'Lv. '+rangeValue(d.fields,'Level'):d.fields.NpcOnly?'NPC only':tiered(d.fields)?'Tier '+d.fields.Tier:'#'+d.id)+'</em></span>'+(draft(d)?'<i class="dot">◆</i>':'')+'</button>').join('')||'<p class="empty">No matches. Try another filter or create a design.</p>';
 for(const b of el('list').children)if(b.dataset.pick)portrait(b.querySelector('canvas'),saved.get(b.dataset.pick));
}
function available(g){
 const a=f(),w=a.Weapon;
 if(isCube(selection))return g==='Identity';
 if(kind==='enemy'&&selection.id===data.larva&&g==='Appearance')return false;
 if(g==='Special damage')return specialFields().length>0;
 if(kind==='enemy')return true;
 if(g==='Weapon')return a.Category==='Weapon';
 if(g==='Firearm')return w==='Firearm';
 if(g==='Projectiles')return w==='Firearm'||w==='Orb';
 if(g==='Stat bonuses')return ['Armour','Ability','Chain'].includes(a.Category);
 if(g==='Equipment')return ['Ability','Chain','Container','Placeable'].includes(a.Category);
 if(g==='Loot')return a.Category==='Weapon'&&!a.NpcOnly&&!starter(a);
 return true;
}
function visible(n){
 const a=f(),c=a.Category,w=a.Weapon;
 if(isCube(selection))return ['Name','MaxHp'].includes(n);
 switch(n){
 case 'MovementPattern':return !a.Static;
 case 'Quality':return true;
 case 'QualityColor':return a.Quality==='Custom';
 case 'Role':return a.Kind==='Npc'&&!a.ResidentVariant&&(isNew()||a.Role!=='None');
 case 'RequiredRep':return a.Role!=='None';
 case 'ResidentVariant':return a.Kind==='Npc'&&a.Role==='None'&&(isNew()||!!a.ResidentVariant);
 case 'ArtTemplate':case 'SpriteKey':case 'Tint':return !a.ResidentVariant;
 case 'Tier':return tiered(a);
 case 'StarterFactions':return starter(a);
 case 'FuelPower':return selection.id!==46;
 case 'PawnCents':return c!=='Currency'&&!starter(a)&&!a.NpcOnly;
 case 'MaxStack':return ['Ammo','Material','Currency','Placeable','Trophy'].includes(c);
 case 'NpcOnly':return c==='Weapon';
 case 'Ability':case 'Passive':case 'IsBelt':case 'PlacesBlock':return c===({Ability:'Ability',Passive:'Chain',IsBelt:'Container',PlacesBlock:'Placeable'})[n];
 case 'Motion':return w!=='Orb';
 case 'Style':case 'IsTool':return w==='Melee';
 case 'BigProjectileSpeed':case 'BigProjectileRadius':case 'CastTime':return w==='Orb'&&!starter(a);
 case 'CastPreference':return saved.get('item/'+w)?.fields.Weapon==='Orb';
 case 'NightOnly':case 'FullMoonOnly':return a.Kind==='Pest';
 case 'Leash':return a.Kind!=='Pest';
 default:return true;
 }
}
const percent=k=>k==='CastPreference';
function input(n){
 if(n==='Drops')return dropEditor();
 const a=f(),v=a[n],s=data.schema[kind].find(x=>x.name===n);
 const title=label[n]||pretty(n);
 if(kind==='enemy'&&isSpecialDamage(n))return rangeControl(n,pretty(n.slice(0,-6))+' damage');
 if(kind==='enemy'&&data.spawnRanges[n])return rangeControl(n,title);
 const changed=saved.get(key(selection))?.fields[n]!==v;
 let opts=data.choices[n]?Object.entries(data.choices[n]).map(([v,l])=>[v,pretty(l)]):s?.options?.map(x=>[x,pretty(x)]);
 if(n==='StarterFactions'){
   const boxes=data.playable.map(id=>'<label class="check"><input type="checkbox" data-starter="'+id+'" '+(v&(1<<id)?'checked':'')+'><span>'+esc(lookup('Faction',id))+'</span></label>');
   return '<div class="full starter"><strong>Starting gear</strong><p class="hint">Issued only at character creation. Choose one item per slot for each faction. Leave all unticked to keep it unassigned.</p><div>'+boxes.join('')+'</div></div>';
 }
 if(n==='Tier'){
   const max=a.Category==='Ability'&&a.Ability?data.activeTiers:['Chain','Ability'].includes(a.Category)?data.limits.accessory:data.limits.tier;
   opts=Array.from({length:max+1},(_,i)=>[i,i?'Tier '+i:'Tier 0 · Starter only']).slice(a.NpcOnly||a.Category==='Ability'&&a.Ability?1:0);
 }
 if(n==='LootTable'){
   const tables=[...saved.values()].filter(d=>d.kind==='table'&&(included(d)||d.id===v));
   opts=[[0,'None'],...tables.map(d=>[d.id,d.fields.Name+' · #'+d.id])];
 }
 if(kind==='enemy'&&n==='Weapon'){
   opts=items().filter(d=>(included(d)||d.id===v)&&d.fields.Category==='Weapon'&&!starter(d.fields)).sort((a,b)=>a.fields.Name.localeCompare(b.fields.Name)).map(d=>[d.id,d.fields.Name+'  ·  '+category(d)+(d.fields.NpcOnly?' / NPC':'')]);
 }
 if(n==='Ability')opts=opts.filter(([k])=>+k===0||a.Tier>=1&&a.Tier<=data.activeTiers).map(([k,l])=>[k,+k===0?'Placeholder · No active effect':data.abilityNames[k]]);
 if(n==='Role')opts=opts.filter(([k])=>!['Collector','Broker','Stoker'].includes(k)||!isNew()&&k===a.Role);
 if(n==='Motion')opts=opts.filter(([k])=>(a.Weapon==='Melee'?['Automatic','Blade','Axe']:['Automatic','Pistol','Smg','Rifle']).includes(k));
 if(n==='Kind'&&isNew())opts=[['Npc','NPC'],['Pest','Wild pest']];
 if(n==='Special'&&a.Static)opts=opts.filter(([k])=>['None','Automatic'].includes(k));
 if(n==='ArtTemplate')opts=[['','None'],...[...new Set([...base.values()].filter(d=>d.kind==='enemy'&&!isCube(d)&&!d.fields.ResidentVariant&&included(d)).map(d=>d.fields.ArtTemplate||d.fields.SpriteKey).concat(v||[]))].sort().map(k=>[k,k])];
 if(n==='Ammo'&&!a.NpcOnly)opts=opts.filter(([k])=>k!=='None');
 if(n==='Faction'&&a.Faction===0&&opts)opts=opts.map(([k,v])=>[k,+k===0?'From spawn point':v]);
 const locked=n==='MaxStack'&&selection.id===46||n==='Tier'&&selection.id===data.lumberAxe||isCube(selection)&&n==='Name'||(!isNew()&&['Role','ResidentVariant','Kind','Faction','Ammo','PlacesBlock','IsBelt','NpcOnly'].includes(n)&&!(n==='Ammo'&&a.Weapon==='Firearm'))||
   (applied.has(key(selection))&&['NpcOnly','IsBelt'].includes(n))||(n==='Faction'&&a.Kind==='Pest');
 const attr=' data-field="'+n+'" '+(locked?'disabled':'');
 let box;
 if(typeof v==='boolean')box='<input type="checkbox"'+attr+(v?' checked':'')+'>';
 else if(opts)box='<select'+attr+'>'+opts.map(x=>option(...x,v)).join('')+'</select>';
 else if(s?.type==='UInt32')box='<div class="color"><input type="color" aria-label="'+title+' swatch" data-color="'+n+'" value="'+esc(v)+'"><input maxlength="7"'+attr+' value="'+esc(v)+'"></div>';
 else if(n==='Description')box='<textarea maxlength="480"'+attr+'>'+esc(v)+'</textarea>';
 else if(typeof v==='string')box='<input type="text" maxlength="64"'+attr+' value="'+esc(v)+'">';
 else box='<input type="number" step="'+(s?.type==='Single'?'any':'1')+'"'+attr+' value="'+(percent(n)?+(100*v).toFixed(6):v)+'">';
 const caption='<span>'+esc(title)+'</span>';
 return '<label class="'+(changed?'changed ':'')+(['Description','Weapon','Name'].includes(n)?'full ':'')+(typeof v==='boolean'?'check':'')+'">'+(typeof v==='boolean'?box+caption:caption+box)+'</label>';
}
const movementHelp={
 Direct:'Pursue the target and stop within striking distance.',
 Slither:'Approach in slow bends with brief pauses between contractions.',
 Skitter:'Jink towards a moving target, cut in and slip around one shoulder between swipes.',
 Weave:'Jink quickly from side to side while closing the gap.',
 Flank:'Open with a wide side approach, then turn in. Lunges wait through the first 0.8 seconds.',
 HitAndRun:'Peel away after a strike, then turn back for another pass.',
 Orbit:'Circle at preferred firing distance, or circle between melee attacks.',
 KeepDistance:'Back away when crowded and hold a band of space before closing again.'
};
function form(){
 const sections=Object.entries(groups[kind]).filter(([,v])=>v.some(available));
 if(!sections.some(([k])=>k===section))section=sections[0][0];
 el('sections').innerHTML=sections.map(([k])=>btn('tab:'+k,k,k===section?'on':'')).join('');
 const statHint=kind==='enemy'&&section!=='Combat'?'<p class="roll-info">Enter a fixed value or a range like <b>2–5</b>. Higher levels tend to roll higher values at spawn.</p>':'';
 el('fields').innerHTML=statHint+groups[kind][section].filter(available).map(g=>{
   const names=(g==='Special damage'?specialFields():isCube(selection)?['Name','MaxHp']:data.layout[kind][g]).flatMap(k=>k==='Stats'?data.stats.map(s=>'Stat_'+s):[k]).filter(visible);
   const hint=({Identity:kind==='table'?'Changing this table updates every NPC that uses it. Only one table can supply world caches.':isCube(selection)?'The Cube is controlled by the Cube Fall finale. Its health here applies when it reaches West Wood.':
      f().ResidentVariant?'The variant determines the resident’s animations and behaviour. Street routes and house visits need a neighbourhood spawn point.':
      kind==='enemy'&&f().Role==='Banker'?'Bankers open the same personal storage across all realms. Reputation applies to visitors from other factions.':'',
      Equipment:f().Category==='Ability'&&!f().Ability?'You can save with just a name. This item can be equipped but has no active effect. Select tier 1 or 2 to assign Vanish, Fear or Blind.':f().Category==='Ability'?'Vanish II lasts longer and is harder to detect. Fear II and Blind II cover a wider area.':f().Category==='Chain'?'Reserve the colour for one stone in the final artwork. Tiles still use placeholders. Choose None for a stat-only chain.':'',
      Movement:f().Static?'Stationary NPCs ignore combat movement.':movementHelp[f().MovementPattern],
      'Special damage':'Enter a number or range per hit, before wilderness bonuses and defences. Clear a field to use the weapon formula shown in grey. Normal attacks stay unchanged.',
      Combat:f().Static?'Stationary NPCs use normal attacks only.':f().Special==='ToxicSpit'&&selection.id===data.larva?'The neck takes the most damage to sever. A cut can trigger a counterbite. Three locked landing spots. Sidestep beyond the outer marks or dodge between them. A bite consumes a Maggot. Slither adds winding movement on the hunt.':f().Special==='ToxicSpit'?'Toxic Spit leads steady movement and locks one landing spot 1.65–7.5 tiles away. It winds up for 0.35 s. Leave the 0.60-tile radius before it lands at 1 s. The projectile slow is 45% for 1.6 s before Quickness. The initial hit also slows movement.':'Automatic follows the weapon. A selected special replaces the automatic choices when in range.',Rewards:'Create shared drops in Loot tables. Leave the base set to None to use only individual drops.',Habitat:f().Kind==='Pest'?'Wild pests need their name in Gameplay.Creatures. Biome 0 allows all regions.':'NPCs are available by command. Placement uses world spawn points.',Loot:'Conquest rewards are separate. Use NPC Rewards or Loot tables for enemy drops.',Appearance:f().ResidentVariant?'Resident poses come from the West Wood animation sheet.':'Use scale 1 for native pixel density. For a smaller base sprite, render it smaller at 64 pixels per tile. Tint applies to borrowed sprites.', 'Stat bonuses':'Bonuses apply while equipped. Hardiness resists damage and knockback. Quickness resists hit and projectile slows. Both reduce their effects by 1% per point, up to 80%.',Weapon:'Use final damage values, including the built-in damage scaling.'})[g];
   return '<fieldset><legend>'+g+'</legend>'+names.map(input).join('')+(g==='Identity'?'<label class="check retail" title="Include this design in the retail filter. This does not control spawning or loot."><input id="retail" type="checkbox"'+(selection.retail?' checked':'')+'><span>Retail content</span></label>':'')+'</fieldset>'+(hint?'<p class="hint">'+hint+'</p>':'');
 }).join('');
}
function title(){
 if(!selection)return;
 const remove=kind==='item'&&isNew()?btn('delete','Delete','danger'):'';
 el('title').innerHTML='<div class="row"><div><small>'+esc(detail(selection))+' &nbsp; / &nbsp; #'+selection.id+' &nbsp; / &nbsp; '+tag(selection)+'</small><h1>'+esc(f().Name||'Untitled')+'</h1></div><div class="item-actions">'+remove+(isCube(selection)||['Ammo','Cartridge'].includes(f().Category)?'':btn('clone','Duplicate'))+'</div></div>';
 el('state').textContent=rangeErrors.size?'Check '+[...rangeErrors.keys()].map(n=>label[n]||pretty(n)).join(', '):dirty()?'Unsaved changes':draft(selection)?'Draft saved':applied.has(key(selection))?'Applied to source':'Game definition';
 el('save').disabled=busy||!dirty()||rangeErrors.size>0;el('reset').disabled=!dirty()&&!draft(selection)&&(!applied.has(key(selection))||isNew());
 el('reset').textContent=dirty()?'Reset':draft(selection)?'Discard draft':applied.has(key(selection))&&!isNew()?'Restore original':'Reset';
}
function render(){library();title();form();preview();}
function update(e){
 if(e.target.dataset.starter){
   const bit=1<<Number(e.target.dataset.starter);
   f().StarterFactions=e.target.checked?f().StarterFactions|bit:f().StarterFactions&~bit;
   title();preview();return;
 }
 if(e.target.dataset.range)return readRange(e.target);
 if(e.target.dataset.part)return changeDrop(e);
 if(e.target.id==='retail'){
   selection.retail=e.target.checked;
   e.target.closest('label').classList.toggle('changed',selection.retail!==saved.get(key(selection))?.retail);
   title();preview();return;
 }
 let n=e.target.dataset.field||e.target.dataset.color;
 if(!n)return;
 const a=f(),t=e.target;
 let value=t.type==='checkbox'?t.checked:t.value;
 if(typeof a[n]==='number'||t.type==='number'){
    value=t.value===''?null:Number(value)/(percent(n)?100:1);
 }
 a[n]=value;
 if(n==='NpcOnly'&&value&&starter(a))a.Tier=1;
 if((n==='Tier'||n==='NpcOnly')&&!starter(a))a.StarterFactions=0;
 if(n==='Static'&&value&&a.Special!=='Automatic')a.Special='None';
 if(t.dataset.color)document.querySelector('[data-field="'+n+'"]').value=value;
 if(n==='Kind'&&value==='Pest'){
   a.Role='None';a.ResidentVariant=0;
   a.Faction=Number(Object.keys(data.choices.Faction).find(k=>data.choices.Faction[k]==='Pests'));
 }
 if(n==='NpcOnly'&&!value&&a.Ammo==='None'&&a.Weapon==='Firearm')a.Ammo='Medium';
 if(n==='FullMoonOnly'&&value)a.NightOnly=true;
 if(n==='NightOnly'&&!value)a.FullMoonOnly=false;
 t.closest('label').classList.toggle('changed',saved.get(key(selection))?.fields[n]!==value);
 if(kind==='enemy'&&['Special','Weapon','Static','ResidentVariant','Kind'].includes(n)){
   // Do not let an invalid hidden field block saves after switching the move set.
   for(const name of rangeErrors.keys())if(isSpecialDamage(name)&&!specialFields().includes(name))rangeErrors.delete(name);
 }
 if(['Tier','Quality','Ability','NpcOnly','Kind','Role','ResidentVariant','Weapon','MovementPattern','Special','Static','LootTable','FullMoonOnly','NightOnly'].includes(n))form();
 title();preview();
}
function dialog(title,body,actions=''){
 el('dialog').innerHTML='<div class="bar"><h2>'+title+'</h2>'+btn('close','✕','ghost')+'</div>'+body+(actions?'<div class="actions">'+actions+'</div>':'');
 if(!el('dialog').open)el('dialog').showModal();
}
function suggestId(){
 let id=data.first;
 while(saved.has(kind+'/'+id)||kind==='item'&&(deletions.has(id)||retired.has(id)))id++;
 return id;
}
function create(clone){
 if(!canLeave())return;
 if(kind==='table')return createTable(clone);
 const templates=catalogue(kind).filter(d=>!isCube(d)&&!['Currency','Cartridge','Ammo'].includes(d.fields.Category));
 const blanks=kind==='item'?data.blankGear:[];
 if(!templates.length&&!blanks.length){message('Uncheck “Only show retail content” to use the full template library.');return;}
 const d=clone?selection:templates.find(x=>x.id===(kind==='enemy'?50:1))||templates[0];
 const sorted=templates.sort((a,b)=>category(a).localeCompare(category(b))||a.fields.Name.localeCompare(b.fields.Name));
 const families=[...new Set([...sorted.map(family),...blanks.map(a=>a.Category)])].sort();
 const noun=kind==='enemy'?'NPC':'item';
 const intro=blanks.length?'Start with blank gear or copy an existing item. Each new item gets its own ID.':retailOnly()?'Showing retail templates. Uncheck “Only show retail content” in the library to use other families.':'Your copy gets its own ID and can be tuned independently.';
 const initial=d?family(d):families[0];
 dialog('New '+noun,'<p>'+intro+'</p><label><span>Template family</span><select id="family">'+families.map(k=>option(k,k,initial)).join('')+'</select></label><label id="sourceLabel"><span>Based on</span><select id="template"></select></label><p id="blankHint" class="hint"></p><label><span>Name</span><input id="newName" maxlength="64" placeholder="Give it a name" value="'+esc(clone?d.fields.Name+' copy':'')+'"></label>',btn('close','Cancel')+btn('create','Create '+noun,'gold'));
 function templatesForFamily(){
   const type=el('family').value, blank=blanks.some(a=>a.Category===type);
   const chosen=clone||!blank?d&&key(d):'blank';
   const options=sorted.filter(x=>family(x)===type).map(x=>option(key(x),x.fields.Name+(variant(x)?' · '+variant(x):'')+(tiered(x.fields)?' · Tier '+x.fields.Tier:''),chosen));
   if(blank)options.unshift(option('blank',type==='Ability'?'Name only · Placeholder':'Blank '+type.toLowerCase(),chosen));
   const select=el('template');
   select.innerHTML=options.join('');
   el('sourceLabel').style.display=blank&&options.length===1?'none':'';
   select.onchange=()=>{
     el('blankHint').textContent=select.value!=='blank'?'':type==='Ability'?'Give it a name and save the draft to use it in loot tables. Starts at Tier 1 with no active effect or bonuses.':'Starts at Tier 1 with no bonuses. Set the tier on Overview and add bonuses on Stats.';
   };
   select.onchange();
 }
 el('family').onchange=templatesForFamily;templatesForFamily();
 el('newName').focus();el('newName').select();
}
function make(){
 const template=el('template').value,source=saved.get(template),id=suggestId();
 const fields=copy(template==='blank'?data.blankGear.find(a=>a.Category===el('family').value):source.fields);
 fields.Name=el('newName').value.trim();
 if(!fields.Name){el('newName').focus();return;}
 if(kind==='enemy'){
   fields.ArtTemplate=fields.ArtTemplate||fields.SpriteKey;fields.SpriteKey='enemy_'+id;
   fields.PestSlot=-1;fields.FactionVariant=false;
   if(fields.Kind==='Boss')fields.Kind='Npc';
   if(!fields.Faction)fields.Faction=Number(Object.keys(data.choices.Faction).find(k=>data.choices.Faction[k]==='Hollow'));
 }else{
   fields.StarterFactions=0;fields.UniqueFrom=0;fields.NoRandomLoot=fields.Category==='Weapon';
   if(source&&fields.Motion==='Automatic'&&data.motions[source.id])fields.Motion=data.motions[source.id];
 }
 el('search').value='';el('filter').selectedIndex=0;
 el('dialog').close();go({kind,id,fields,retail:retailOnly()});
}
async function request(action,entry){
 if(busy)return;
 busy=true;el('dialog').close();title();
 try{
   const response=await fetch('/edit/'+action,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({entry,revision:data.revision})});
   const result=await response.json();
   if(!response.ok)throw Error(result.error||'Could not save. Reopen the designer.');
   setup(result);busy=false;
   showSaved();
   if(action==='apply')dialog('Applied to game source','<p>Close the client and server when you are ready. Run <b>Build Designs.bat</b> in the project folder, then restart both. The test command is on the right of each design.</p>',btn('close','Done','gold'));
   else if(action==='delete')message('Item marked for deletion. Undo in Drafts before applying.');
   else if(action==='undoDelete')message('Item restored.');
   else message(action==='discard'?'Saved version restored.':'Draft saved.');
 }catch(err){message(err.message,true);}
 finally{busy=false;title();el('apply').disabled=!drafts.size&&data.inSync;}
}
function review(apply){
 if(dirty()){message('Save your current changes or reset them first.',true);return;}
 const list=[...drafts.values()].map(d=>{
   const label=esc(d.fields.Name)+'<em>'+esc(detail(d))+' · #'+d.id+'</em>';
   if(d.kind==='item'&&deletions.has(d.id))return '<div class="choice removal"><span>Delete '+label+'</span>'+btn('undoDelete:'+d.id,'Undo')+'</div>';
   return '<button class="choice" data-pick="'+key(d)+'"><span>'+label+'</span></button>';
 }).join('');
 dialog(apply?'Apply to game?':'Saved drafts', '<p>'+(apply?'Write all saved drafts into the shared client and server source. This does not modify running worlds.':'Select a draft to continue editing it. Apply when all designs are ready.')+'</p>'+(list||'<p>No pending drafts.</p>'),btn('close','Close')+(apply?btn('confirm','Apply all','gold'):''));
}
function confirmDelete(){
 if(!selection||kind!=='item'||!isNew())return;
 const item=key(selection), name='<b>'+esc(f().Name||'Untitled')+'</b> (#'+selection.id+')';
 if(!saved.has(item)){
   dialog('Discard new item?','<p>Discard '+name+' and its unsaved changes?</p>',btn('close','Cancel')+btn('discardNew','Discard','danger'));
   return;
 }
 const warning=applied.has(item)?' Once rebuilt, copies of this item will disappear from saved inventories. Its ID will stay retired.':'';
 dialog('Delete item?','<p>Remove '+name+' from the library? Undo in Drafts until you apply changes.'+warning+'</p>'+
   (dirty()?'<p>Unsaved changes to this item will be lost.</p>':'')+
   (f().StarterFactions?'<p>This will leave its starting gear slot empty.</p>':''),
   btn('close','Cancel')+btn('confirmDelete','Delete item','danger'));
}
function action(a){
 if(busy)return;
 if(a==='delete')return confirmDelete();
 if(a==='discardNew'){el('dialog').close();go(first(kind));return;}
 if(a==='confirmDelete')return request('delete',selection);
 if(a.startsWith('undoDelete:'))return request('undoDelete',drafts.get('item/'+a.split(':')[1]));
 if(a.startsWith('range:'))return toggleRange(a.slice(6));
 if(a==='save'&&rangeErrors.size){message(el('state').textContent,true);return;}
 if(a.startsWith('tab:')){section=a.slice(4);form();preview();el('fields').scrollTop=0;return;}
 if(a==='addDrop'||a.startsWith('removeDrop:'))return editRows(a);
 if(a==='enemy'||a==='item'||a==='table'){
   if(a!==scope&&canLeave())go(first(a),a);
 }else if(a==='new'||a==='clone')create(a==='clone');
 else if(a==='create')make();
 else if(a==='close')el('dialog').close();
 else if(a==='save'&&dirty())request('save',selection);
 else if(a==='apply'||a==='drafts')review(a==='apply');
 else if(a==='confirm')request('apply');
 else if(a==='copy')navigator.clipboard.writeText(el('cmd').textContent).then(()=>message('Test command copied.')).catch(()=>message('Select the command and copy it manually.'));
 else if(a==='reset'){
   if(dirty()&&canLeave())showSaved();
   else if(!dirty()&&draft(selection)&&confirm('Discard this saved draft?'))request('discard',selection);
   else if(!dirty()&&!draft(selection)&&base.has(key(selection))&&confirm('Stage a return to the original game definition?'))request('save',base.get(key(selection)));
 }else if(a==='help')dialog('Using the designer','<p>Use Quality preview to choose a title tint. It never edits equipment tiers or saves colours. To use a tint, select Custom under Quality and enter the hex colour. Standard keeps the original gold. The Jaw Collector pays $5 and 30 XP for five intact dog jawbones. Detection plays when a hostile NPC selects you. Click again to audition the alternate take. Preview the Hoarder’s shout and flies on his NPC page, and the four loot sounds on any item. The Sawyer has his own work apron and sells the Lumber Axe for $3. Choose Paper under Item sound material for loose bills and folded notes. Preview the rustle with Lift and Place / loot. Edit their names on the original records to keep their jobs, voices and portraits. Adjust chance and quantity on Rewards for Dollars and jawbones.</p><p><b>Only show retail content</b> filters both libraries and templates. Uncheck it to see all starting points. Set <b>Retail content</b> on Overview and save to change membership. This label only affects the designer. Applying always includes all saved drafts.</p><p>In <b>Items → New item</b>, choose Armour, Chain or Ability even with the retail filter on. Vanish, Fear and Blind support tiers 1 and 2. Other tiers can be saved as placeholders. Check the preview for range, effects and cooldown. Blank gear starts at Tier 1. Add bonuses under Stats and optional chain passives on Overview. The Rewards and loot table previews show the chance of at least one item of each gear type and tier. Each row rolls separately, so several items can drop together. A placeholder ability needs only a name. Save its draft to use it in drops, then assign an effect later without changing its ID.</p><p>Type ranges like 2-5 in NPC fields marked A–B, or click A–B to select an upper value. The server rolls the level first. Each ranged spawn stat usually rolls in the corresponding part of its range and can occasionally roll anywhere in it. A fixed level keeps the full range equally likely. For wild pests, an explicit level or health range replaces the distance bonus for that stat.</p><p>Choose <b>Combat movement</b> under NPCs → Overview. It controls pursuit in open space. Stuns, obstacles, retreat and committed attacks take priority. Orange melee indicators show the full damaging shape. Special attacks have a deep red edge with a bright highlight. Look for speed lines on lunges, shock waves on shoves, cracks on throws, triple marks on volleys, ripples on pulses and droplets on Toxic Spit. Mobile attackers can step into a marked strike. Rat uses Skitter with Rat Swipe and no special. The Carrion Crow uses Direct pursuit and steps sideways during Carrion Peck. It needs an extra 0.74 seconds to pull its bill free after a miss. It evades hits during takeoff and chains one faster peck after a hit. This behaviour belongs to the original NPC with this weapon. The crow shares the Rat base loot table. For players, holding primary with a Swing weapon alternates the direction of the cut. The Stray Dog keeps its simple chase. Spit, throws, volleys and lunges can lead moving targets before the warning locks.</p><p>On <b>NPCs → Combat</b>, set damage separately for each special. Enter 36–40 for a fresh roll on each hit or 38 for a fixed hit. Clear the field to restore weapon-based damage. Automatic shows a field for each available move. These values replace the entire special damage formula before wilderness bonuses and defences.</p><p>Save loot tables to share drops between NPCs. The Rewards tab combines a base table with independent individual rolls. A 100% row always drops. A single Dollar from a pest has a 1 in 12 chance to become two. Use Quality preview to compare colours without editing your designs.</p><p>Choose an NPC or item to edit it, or duplicate a template for a new ID. The template determines the weapon family or item category. New weapons start outside conquest rewards. The live DPS estimate divides average damage by the attack interval. It assumes every hit lands and excludes reloads, stat bonuses and target defences. Orbs show basic bolts and charged casts separately.</p><p><b>Tier 0</b> is starting equipment. Empty Wicked revivals reuse their starting equipment. Select factions under Starting gear. To replace a starter, untick the faction on the old item and save before assigning its replacement. Apply both drafts together. Tier 1 unlocks melee dashes and charged orb casts. The Lumber Axe never dashes.</p><p><b>Save draft</b> (Ctrl+S) stores your work locally. Eligible saved items appear on the Combat and Rewards tabs. Reset discards the current edit or draft. Reset an applied built-in to stage its original values.</p><p><b>Delete</b> beside Duplicate marks a custom item for removal. Remove any NPC or loot references first. Undo a deletion in Drafts before applying. Built-in items can be hidden with the retail filter.</p><p><b>Apply to game</b> writes all saved designs to shared source. Run Build Designs.bat with the game and server closed. Restart both and use the admin commands shown beside the preview.</p><p>The preview shows the tier over the game’s numbered 32×32 artwork. Keep early robes black or near-black and reserve strong colours for endgame robes. Use a single sign of wear, like a torn hem or an elbow patch, and keep small fastenings subdued. Items awaiting artwork show a red question mark. For chain variants, change only the inset gem. The icon tool reads each published chain colour when the PNGs are rebuilt. Containers open four spaces each. Duplicate a bag or pouch belt to keep its socket type. Press B to equip one extra bag and two belts. The first bag (70) is permanent. Forestry is paused. Fuel power gives XP per item burned. One hundred cents always yield the same XP as one dollar. Pawn value sets the base offer before stock and price changes. Goods wait one or two full day/night cycles before rotating through four listings at five times the bid (at least 9 cents). Select Coin handling for loose change. Zero uses the tier curve. Admins can open F3 and press End to respawn as The Wicked. Cartridges share a worn plastic shell with individual illustrated labels. Creature attack icons are for the designer only. See Designs/README.md for art, spawning and loot details.</p>',btn('close','Done','gold'));
}
document.addEventListener('click',e=>{
 const b=e.target.closest('button');if(!b)return;
 if(b.dataset.pick&&canLeave()){el('dialog').close();
   const d=saved.get(b.dataset.pick);
   if(!included(d))el('retailOnly').checked=false;
   go(d);}
 if(b.dataset.do)action(b.dataset.do);
});
el('fields').oninput=update;el('fields').onsubmit=e=>e.preventDefault();
el('retailOnly').onchange=()=>{
 if(busy){el('retailOnly').checked=!retailOnly();return;}
 if(!selection||!included(selection)){
   if(!canLeave()){el('retailOnly').checked=false;return;}
   go(first(scope));return;
 }
 filters(true);library();form();
};
el('filter').onchange=library;el('search').oninput=library;
document.addEventListener('keydown',e=>{
 if(e.ctrlKey&&e.key.toLowerCase()==='s'){e.preventDefault();if(!el('dialog').open)action('save');}
 if(el('dialog').open&&e.key==='Enter'&&e.target.id==='newName')make();
});
window.onbeforeunload=e=>{if(dirty()){e.preventDefault();e.returnValue='';}};
