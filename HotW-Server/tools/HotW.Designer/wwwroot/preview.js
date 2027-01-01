// Preview uses the game's first standing frame and the same tint blend as SpriteLibrary.
const sheets=new Map();
function renderSprite(canvas,d,context,size,x,y){
 const a=d.fields;
 if(isCube(d)){
   // The escaped Cube uses a mesh with two dark eyes instead of a character sheet.
   const unit=Math.max(1,Math.round(size/16));
   context.save();context.translate(x,y);context.scale(unit,unit);
   const face=(color,points)=>{
     context.beginPath();context.fillStyle=color;
     for(const p of points)context.lineTo(...p);
     context.closePath();context.fill();
   };
   face('#f6ffdc',[[-8,-13],[-3,-16],[8,-14],[3,-11]]);
   face('#939988',[[3,-11],[8,-14],[8,-3],[3,0]]);
   face('#dce3c9',[[-8,-13],[3,-11],[3,0],[-8,-2]]);
   context.fillStyle='#09080f';context.fillRect(-5,-8,1,3);context.fillRect(-1,-7,1,3);
   context.restore();return;
 }
 const code=d.id===24||d.id===26||d.id===28||d.id===29?'resident_'+d.id:a.ResidentVariant?'resident_'+a.ResidentVariant:a.ArtTemplate||a.SpriteKey;
 if(!code||!/^[a-z0-9_-]+$/i.test(code))return;
 if(!sheets.has(code)){
   const image=new Image();image.src='/sprites/'+code+'.png';sheets.set(code,image);
 }
 const image=sheets.get(code);
 function draw(){
   if(!canvas.isConnected||!image.naturalWidth)return;
   const px=a.ResidentVariant?image.width:image.width/2;
   const height=(code==='washed_larvae'||code==='maggot'||code==='rat'||code==='ditch_heron')?image.height/7:px;
   let temp=document.createElement('canvas');temp.width=px;temp.height=height;
   const g=temp.getContext('2d');g.drawImage(image,0,0,px,height,0,0,px,height);
   const data=g.getImageData(0,0,px,height),rgba=data.data;
   let left=px,top=px,right=0,bottom=0;
   for(let i=0;i<rgba.length;i+=4){
     if(!rgba[i+3])continue;
     const xx=i/4%px,yy=Math.floor(i/4/px);
     left=Math.min(left,xx);right=Math.max(right,xx);top=Math.min(top,yy);bottom=Math.max(bottom,yy);
     if(!a.ResidentVariant&&a.ArtTemplate&&a.Tint&&a.Tint!=='#000000'){
       for(let c=0;c<3;c++)rgba[i+c]*=.35+.65*parseInt(a.Tint.slice(1+c*2,3+c*2),16)/255;
     }
   }
   if(bottom<top)return;
   g.putImageData(data,0,0);
   const w=right-left+1,h=bottom-top+1;
   const zoom=Math.max(.25,size/Math.max(w,h));
   context.imageSmoothingEnabled=false;
   context.drawImage(temp,left,top,w,h,Math.round(x-w*zoom/2),Math.round(y-h*zoom),Math.round(w*zoom),Math.round(h*zoom));
 }
 if(image.complete)draw();else image.addEventListener('load',draw,{once:true});
}
// One shared fallback for unpublished designs and items awaiting artwork.
const itemArt=new Map();
function itemTile(g,d,size,x,y,key=data.itemIcons.includes(d.id)?d.id:'unknown'){
   let image=itemArt.get(key);
   if(!image){
     image=new Image();
     itemArt.set(key,image);
     image.src='/item-icons/'+key+'.png';
   }
   const draw=()=>{
     if(!g.canvas.isConnected || !image.naturalWidth)return;
     const side=g.canvas.width===64?56:64;
     g.imageSmoothingEnabled=false;
     g.drawImage(image,x-side/2,y-side/2,side,side);
     if(g.canvas.width>64 && tiered(d.fields)){
       g.save();
       g.font='bold 16px Georgia,serif';g.textBaseline='top';g.textAlign='left';
       g.lineWidth=3;g.lineJoin='round';g.strokeStyle='#000';g.fillStyle='#fff0b3';
       const label='T'+d.fields.Tier;
       g.strokeText(label,x-side/2+2,y-side/2+2);
       g.fillText(label,x-side/2+2,y-side/2+2);
       g.restore();
     }
   };
   if(image.complete && image.naturalWidth){draw();return;}
   if(!image.complete){
     image.addEventListener('load',draw,{once:true});
     if(key!=='unknown')image.addEventListener('error',()=>{if(g.canvas.isConnected)itemTile(g,d,size,x,y,'unknown');},{once:true});
     return;
   }
   if(key!=='unknown')itemTile(g,d,size,x,y,'unknown');
}
function portrait(c,d){
 const g=c.getContext('2d');
 if(d.kind==='table'){
   g.fillStyle='#e5b880';
   for(let i=16;i<=48;i+=16){g.fillRect(10,i-4,7,7);g.fillRect(24,i-3,29,5);}
 }else if(d.kind==='enemy')renderSprite(c,d,g,48,32,55);
 else itemTile(g,d,44,32,32);
}
function scene(canvas,d){
 const g=canvas.getContext('2d'),a=d.fields;
 let seed=63;
 const rnd=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
 const rect=(x,y,w,h,c)=>{g.fillStyle=c;g.fillRect(Math.floor(x),Math.floor(y),w,h);};
 const sky=g.createLinearGradient(0,0,0,113);
 sky.addColorStop(0,'#201922');sky.addColorStop(.56,'#914839');sky.addColorStop(1,'#45212a');rect(0,0,192,120,sky);
 const circle=(x,y,r,c)=>{g.fillStyle=c;g.beginPath();g.arc(x,y,r,0,Math.PI*2);g.fill();};
 circle(133,33,17,'#c67d56');circle(133,33,15,'#e3a16a');
 for(let i=0;i<34;i++)rect(rnd()*182,10+rnd()*49,6+rnd()*44,1+rnd()*2,'#26172655');
 for(let z=0;z<2;z++){
   const ink=['#432630','#241821'][z];
   for(let i=-5;i<195;i+=10)circle(i,61+z*8,4+rnd()*10,ink);
   for(let i=0;i<13;i++){
     const x=rnd()*192,h=13+rnd()*23;
     rect(x,68-h,1,h,ink);
     for(let k=0;k<6;k++)circle(x+rnd()*12-6,67-h+rnd()*9,3+rnd()*4,ink);
   }
 }
 rect(0,66,192,54,'#22181e');
 for(let i=0;i<192;i++)rect(i,65+rnd()*5,1,5+rnd()*6,'#54252a');
 for(let i=0;i<10;i++){
   const x=i*23-10,h=Math.floor(11+rnd()*12);
   rect(x,77-h,3,h,'#1c141b');rect(x,77-h,1,h,'#66373a');
 }
 for(let i=0;i<192;i++)rect(i,60+Math.sin(i*.28)*1.5,1,1,'#170f18');
 for(let y=78;y<120;y++){
   const edge=Math.max(0,1-Math.abs(y-94)/18);
   for(let x=0;x<192;x++){
     const k=rnd()*16+Math.max(0,1-Math.abs(x-96)/95)*edge*31;
     rect(x,y,1,1,'rgb('+(28+k)+','+(20+k*.6)+','+(27+k*.55)+')');
   }
 }
 for(let i=0;i<54;i++){
   const x=rnd()*192,y=75+rnd()*44;
   if(Math.abs(x-96)>35)rect(x,y,1+Math.floor(rnd()*3),1,'#ae504155');
 }
 for(const x of [15,172]){
    rect(x,16,3,70,'#17131b');rect(x-8,23,19,2,'#17131b');
    for(let i=0;i<62;i++)rect(x+i-28,25+Math.sin(i/21)*8,1,1,'#1c121b');
 }
 g.fillStyle='#100b12ab';g.beginPath();g.ellipse(96,95,33,6,0,0,2*Math.PI);g.fill();
 const vignette=g.createRadialGradient(96,60,45,96,60,120);
 vignette.addColorStop(0,'#100b1100');vignette.addColorStop(1,'#0b080fc9');rect(0,0,192,120,vignette);
 if(d.kind==='enemy')renderSprite(canvas,d,g,Math.min(86,55*a.SpriteScale),96,95);
 else itemTile(g,d,43,96,64);
}
// The server rolls inclusive integer damage, then scales and rounds each bolt.
function boltDamage(n){return scaledDamage(n,data.boltFraction);}
function scaledDamage(n,multiplier){
 const x=Math.fround(n*Math.fround(multiplier)), low=Math.floor(x);
 return Math.max(1,x-low===0.5?low+low%2:Math.round(x));
}
function damagePreview(w,add,npc=false){
 const {DamageMin:min,DamageMax:max}=w;
 let interval=w.Cooldown;
 if(npc&&w.Weapon==='Melee'&&interval>0){
   const wind=Math.max(.32,Math.min(.45,interval*.35)),swing=Math.max(.12,Math.min(.28,interval*.45));
   interval=Math.max(interval,wind+swing+.18);
   add('Melee wind-up',Number(wind.toFixed(3))+' s');
   add('Melee warning','Orange · '+({Bite:'Bite circle',Rake:'Forward strip',Scratch:'96° fan',Swing:'120° fan'})[w.Style]);
   if(selection.id===data.heron&&f().Weapon===data.bill&&!f().Static&&f().Speed>0)
     add('Carrion Crow','Flying peck','Favours banks. Untouchable in flight. A hit primes one fast 0.29 s follow-up. A miss leaves its beak stuck for 0.92 s after the swing.');
   else if(!f().Static&&selection.id!==data.dog&&f().Speed>0)
     add('Advancing strike','Up to '+data.advanceLimit+' tiles',data.advanceTime+' s preparation. Available every '+data.advanceCooldown+' s. The step deals no damage.');
 }
 const valid=Number.isInteger(min)&&Number.isInteger(max)&&min>=1&&max>=min&&max<=100000;
 const orb=w.Weapon==='Orb';
 const average=(min+max)/2;
 function dps(label,damage,seconds){
   const ok=valid&&Number.isFinite(seconds)&&seconds>=.05&&seconds<=60;
   const hint=ok?'Average damage per hit ÷ seconds per attack. Excludes reloads, bonuses and defences.':'Enter a valid damage range and interval.';
   add(label,ok?(damage/seconds).toFixed(2):'—',hint);
 }
 if(!orb||!starter(w))add(orb?'Cast damage':'Base damage',valid?min+' – '+max:'—');
 if(orb){
   add('Bolt damage',valid?boltDamage(min)+' – '+boltDamage(max):'—');
   let sum=0;
   if(valid)for(let roll=min;roll<=max;roll++)sum+=boltDamage(roll);
   dps('Bolt DPS',sum/(max-min+1),interval);
   if(!starter(w))dps('Cast DPS',average,w.CastTime);
 }else dps('DPS',average,interval);
 if(interval>0)add('Attacks / sec',(1/interval).toFixed(2));
}
// Audition the same mono samples as the client, without playing on field edits.
let audition;
function attackSounds(a,w,enemy){
 if(!w||w.Category!=='Weapon'||(enemy&&(a.Static||isCube(selection))))return [];
 const id=enemy?a.Weapon:selection.id;
 const motion=w.Motion==='Automatic'?data.motions[id]:w.Motion;
 const sounds=[];
 function cue(label,key,count=1){sounds.push({label,key,count});}
 if(w.Weapon==='Melee'){
   if(w.Style==='Bite')cue('Bite',enemy&&selection.id===data.larva||!enemy&&id===data.pincer?'pincer':enemy&&selection.id===data.maggot?'grub-bite':enemy&&selection.id===data.dog?'stray-bite':'bite',2);
   else if(w.Style==='Rake'&&id===data.bill)cue('Stab','heron-strike',2);
   else if(w.Style==='Rake')cue('Rake','rake',2);
   else if(w.Style==='Scratch')cue('Scratch','scratch',2);
   else if(enemy&&selection.id===data.rat)cue('Swipe','swipe',2);
   else if(motion==='Axe'||(w.Motion==='Automatic'&&w.IsTool))cue('Chop','axe',2);
   else cue('Swing','knife-swipe',3);
   if(!enemy&&!w.NpcOnly&&id!==data.lumberAxe&&!starter(w))cue('Dash','knife-dash',2);
 }else if(w.Weapon==='Firearm'){
   if(motion==='Smg')cue('SMG','smg',2);
   else if(motion==='Rifle')cue('Rifle','rifle',2);
   else cue('Pistol','pistol-shot',3);
   if(!enemy&&!w.NpcOnly)cue('Whip','whip');
 }else if(w.Weapon==='Orb'){
   cue('Bolt','orb-bolt',3);
   if(!starter(w))cue('Cast','orb-cast',2);
 }
 if(enemy){
   if(selection.id===data.larva){
     cue('Scuttle','step-larva',4);
     cue('Hurt','larva-hit');
     cue('Death','larva-death');
   }
   if(selection.id===data.heron){cue('Hurt','heron-hit');cue('Death','heron-death');}
   const pairs={Lunge:['lunge-ready','lunge'],Shove:['brace','shove'],Pulse:['pulse-ready','pulse'],
     Throw:['throw','throw-land'],Volley:['volley','volley-land'],ToxicSpit:selection.id===data.larva?['larva-spit','larva-spit-land']:['spit','spit-land']};
   for(const field of specialFields()){
     const name=field.slice(0,-6),pair=pairs[name];
     if(pair){cue(pretty(name)+' start',pair[0]);cue(pretty(name)+' hit',pair[1]);}
   }
 }
 return sounds;
}
function handlingMaterial(a){
 if(a.Handling && a.Handling!=='Automatic')return a.Handling;
 if(a.Category==='Weapon')return a.Weapon==='Orb'?'Stone':a.Weapon==='Firearm'?'Equipment':a.IsTool?'Wood':'Metal';
 if(a.Category==='Container')return a.IsBelt?'Equipment':'Cloth';
 return ({Ammo:'Metal',Chain:'Shiny',Armour:'Cloth',Hat:'Cloth',Ability:'Stone',Cartridge:'Plastic',Currency:'Paper',Material:'Wood',Placeable:'Wood'})[a.Category]||'Equipment';
}
function soundPreview(sounds,heading='Attack sounds'){
 if(!sounds.length)return;
 const box=document.createElement('section');
 box.innerHTML='<small>'+esc(heading)+' · 11,025 Hz</small><div class="sounds"></div>';
 for(const {label,key,count} of sounds){
   const button=document.createElement('button');
   button.type='button';
   button.textContent='▶ '+label;
   button.title=count>1?'Click again to cycle through '+count+' takes':'Play '+label;
   let take=0;
   button.onclick=()=>{
     const name=count===1?key:key+'-'+(1+take++%count);
     if(!audition)audition=new Audio();
     audition.volume=.65;
     audition.src='/combat-sounds/'+name+'.wav';
     audition.play().catch(err=>{if(err.name!=='AbortError')message('Could not play '+name,true);});
   };
   box.lastElementChild.append(button);
 }
 el('preview').querySelector('dl').after(box);
}
function preview(){
 if(kind==='table')return tablePreview();
 const a=f(),enemy=kind==='enemy',w=enemy?saved.get('item/'+a.Weapon)?.fields:a;
 const cube=isCube(selection),resident=variant(selection);
 const props=[],add=(name,value,hint)=>props.push('<div'+(hint?' class="dps" title="'+esc(hint)+'"':'')+'><dt>'+esc(name)+'</dt><dd>'+esc(value)+'</dd></div>');
 let effect="",subtitle=category(selection),note='';
 if(cube){
   subtitle='Cube Fall  ·  West Wood';
   add('Health',rangeValue(a,'MaxHp')+' HP');add('Control','Cartridge player');
 }else if(enemy){
   subtitle='Level '+rangeValue(a,'Level')+'  ·  '+(a.Faction?lookup('Faction',a.Faction):'From spawn point');
   add('Health',rangeValue(a,'MaxHp')+' HP');
   if(selection.id===data.larva){
     add('Body','Head + 5 sections','One health bar. Cut a section to shed it and the tail behind it. The front survives. Duplicates use a single sprite.');
     const fight=data.larvaFight;
     if(a.Weapon==data.pincer&&!a.Static&&a.Speed>0)add('Hunts','Maggots','Leads a moving Maggot with a short step before the jaws close. Player attack timing is unchanged.');
     const cuts=hp=>fight.cutPercent.map(percent=>Math.max(1,Math.round(hp*percent/100))).join(' / ');
     add('Cut damage',cuts(a.MaxHp),'Cumulative damage needed to sever each section, neck to tip. Hits reduce the same health bar. Damage already dealt is credited when shedding the tail. Bleeding is visual.');
     if(a.MaxHpTo>a.MaxHp)add('At max HP',cuts(a.MaxHpTo),'Damage needed per section at the high end of the health roll.');
     if(!a.Static){
       add('Bracing',Math.round(fight.brace*100)+'% per section','Each attached section reduces hit push and slow duration. Lose a section and the creature becomes easier to stagger.');
       if(a.Weapon==data.pincer&&a.Speed>0)add('Counterbite',fight.step+' tile step','After a cut, one bite can step towards prey with a '+fight.tell+' s warning. Sidestep the orange mark.');
     }
     add('Hunt',a.FullMoonOnly?'Full moon':a.NightOnly?'Night':'Day and night','6% per eligible wilderness pick before safe distance and space checks. Hunts Maggots and players.');
   }
   if(resident)add('Variant',resident,'Mirrored left and right, including work and carry poses.');
   if(selection.id===24)add('Routine','Sawmill','The Sawyer sells the Lumber Axe for $3. His portrait uses the same mill wall inside and out.');
   if(enemy&&Number(selection.id)===21)add('Shop assistant','West Wood','Only the runner assigned to the pawn shop tends the displays. Street runners keep their own routes.');
   if(a.Role==='Broker')add('Pawn shop','West Wood','Select a pocket in his dialogue to sell. He holds each lot for one or two realm days. Four listings rotate daily. Asks five times the bid, minimum 9 cents.');
   if(a.Role==='Stoker')add('Cinder Maw','West Wood','Follow the dirt path from the block. He carries scrap from the pile to the fire.');
   if(a.Role==='Banker')add('Storage',selection.id===26?'West Wood':'Account bank','Four slots for $2, then double each time. Shared across all realms and factions on this server. Contents survive death. The Hoarder also guards a scrunched tuna can in his corner.');
   if(selection.id===25)add('Quest','Jaw Collection','Five intact dog jaws for $5 and 30 XP. One turn-in per character.');
   if(a.Role!=='None'){add('Service',pretty(a.Role));add('Visitor reputation',pretty(a.RequiredRep));}
   add('Behaviour',a.Static?'Stationary':resident==='Peon runner'?'Flees':resident==='Peon'?'Flees at half HP':a.RetaliateOnly?'Retaliates':'Faction AI');
   if(!a.Static){
     add('Movement',pretty(a.MovementPattern));
     add('Player level-up',data.impact.pulseRadius+' tiles','Hostile creatures in sight are pushed away when a player levels up. No damage. Neutral animals are safe until provoked.');
     add('Follow-up push','+'+Math.round((data.impact.followUp-1)*100)+'%','Hits during the slow refresh it. The push bonus applies once per hit.');
     add('Hit slow',Math.round(data.impact.slow*100)+'% for '+data.impact.duration+' s','Movement penalty on taking a hit. Repeated hits refresh the effect.');
   }
   add('Weapon',w?.Name||'Missing weapon');add('Special',pretty(a.Special));
   if(!a.Static&&a.Special!=='None'){
     const rim={Lunge:'Speed lines',Shove:'Shock waves',Throw:'Cracks',Volley:'Triple marks',Pulse:'Ripples',ToxicSpit:'Droplets'};
     add('Special warning','Deep red'+(rim[a.Special]?' · '+rim[a.Special]:''));
   }
   for(const n of specialFields()){
     add(pretty(n.slice(0,-6))+' damage',rangeErrors.has(n)?'—':rangeValue(a,n)||inheritedDamage(n));
   }
   if(!a.Static&&a.Special==='ToxicSpit'&&w){
     add('Spit volley',selection.id===data.larva?'3 globs · 0.60 tile radius each':'1 glob · 0.60 tile radius');
     if(selection.id===data.larva)add('Spit cooldown',data.larvaFight.min+' to '+data.larvaFight.max+' s');
     add('Spit range','1.65–7.5 tiles');
     add('Spit timing','0.35 s cast · 0.65 s flight');
   }
 }else if(tiered(a))subtitle+='  ·  Tier '+a.Tier+(starter(a)?'  ·  Starter only':'');
 if(w&&w.Category==='Weapon'){
   damagePreview(w,add,enemy);
   if(!enemy&&w.IsTool&&w.Weapon==='Melee'&&!w.NpcOnly){
     add('Tree chopping',data.treeHealth+' HP','The amber X moves after each strike. Centre the pointer on it for double damage.');
   }
   add('Range',w.Range+' tiles');
   if(w.Weapon==='Melee'){
     if(w.Style==='Swing'&&w.Range>0){
       const visibleRange=Number((w.Range*(data.swipeFraction??.8)).toFixed(3));
       if(!enemy&&!w.NpcOnly)add('Held attack','Alternating swings');
       add('Visible swipe',visibleRange+(visibleRange===1?' tile':' tiles'));
     }
     add('Hit shape',pretty(w.Style));
   }
   if(!enemy&&w.Weapon==='Melee'&&!w.NpcOnly)add('Dash',selection.id===data.lumberAxe?'Unavailable':starter(w)?'Unlocks at Tier 1':'Available');
   if(w.Weapon==='Firearm')add('Magazine',w.AmmoCapacity+'  /  '+w.ReloadTime+' s reload');
   if(w.Weapon==='Orb')add('Charged cast',starter(w)?'Unlocks at Tier 1':w.CastTime+' s');
 }
 if(enemy){
   if(!cube){
     add('XP',rangeValue(a,'Xp'));
     for(const n of ['Speed','Sight','Leash','CastPreference','Radius','SpriteScale']){
       if(a[n+'To']>0&&visible(n))add(label[n]||pretty(n),rangeValue(a,n));
     }
   }
   if(!cube){
     const table=lootBase(), rows=[...(table?.fields.Drops||[]),...a.Drops];
     if(table)add('Base table',table.fields.Name);
     if(rows.length||section==='Rewards')add('Chance of any drop',chanceSummary(rows));
     if(section==='Rewards')for(const [name,odds] of gearOdds(rows))add(name,odds);
   }
 }else{
   if(a.Category==='Ability'){
     effect=data.abilityDetails[a.Ability]?.[a.Tier];
     if(!effect)add('Active effect',a.Ability?'Check tier':'Placeholder · None');
   }
   if(a.Category==='Container'){
     add('Fits',a.IsBelt?'Two belt sockets':'One spare bag socket');
     add('Capacity','+'+a.ContainerSlots+' item slots','Drag into the bags window (B). The first four pockets are permanent.');
     if(selection.id==70)add('Issued to','All new characters');
   }
   if(a.Category==='Chain')add('Passive',pretty(a.Passive));
   const h=data.impact;
   if(a.Stat_Hardiness>0)add('Damage and push','−'+Math.round(100*Math.min(h.cap,a.Stat_Hardiness*h.perPoint))+'%','With this item alone.');
   if(a.Stat_Quickness>0){
     const resist=Math.min(h.slowCap,a.Stat_Quickness*h.resist);
     add('Hit slow',+(100*h.slow*(1-resist)).toFixed(2)+'% for '+h.duration+' s',
       'With this item alone. Quickness reduces hit and projectile slow strength by '+Math.round(100*resist)+'%.');
   }
   for(const stat of data.stats)if(a['Stat_'+stat])add(stat,(a['Stat_'+stat]>0?'+':'')+a['Stat_'+stat]);
   const dollar=saved.get('item/44')?.fields;
   const fuel=selection.id===46 ? (dollar?.FuelPower||data.fuel[dollar?.Tier||0])/100 : a.FuelPower||data.fuel[a.Tier];
   add('Cinder Maw',fuel+' XP',selection.id===46?'Per cent. Derived from Dollars.':'Per item burned.');
   if(a.Category!=='Currency'&&!a.NpcOnly&&!starter(a))add('Pawn base',(a.PawnCents||data.pawnOverrides[selection.id]||data.pawn[a.Tier])+' cents','Before local stock and market changes. Starter gear is excluded.');
   if(a.MaxStack>1)add('Stack limit',a.MaxStack,'Per pocket. Equipment and cartridges always take one slot each.');
   if(selection.id===44)add('West Wood','$3 per Lumber Axe','The Sawyer works inside and outside the mill. The Hoarder charges $2 for the first four slots, then doubles the rent. Dollars use Paper by default.');
   if(selection.id===45)add('Jaw Collection','5 jaws for $5 and 30 XP','The Jaw Collector pays once per character.');
   if(selection.id===data.wood)add('Felled tree','3–5 Wood','Open the pile left by a felled tree.');
   if(selection.id===data.planks)add('Workshop','2 Wood per plank','Build in the wild. Posts and connected boards block movement, melee and shots. Open parts of each tile are clear.');
   if(starter(a))add('Issued to',data.playable.filter(id=>a.StarterFactions&(1<<id)).map(id=>lookup('Faction',id)).join(', ')||'Unassigned');
   else if(a.Category==='Weapon')add('Conquest reward',a.NoRandomLoot||a.IsTool||a.NpcOnly||a.UniqueFrom?'Excluded':'Eligible');
 }
 const cmd=enemy?'/spawn '+selection.id:'/testitem '+selection.id;
 if(cube)note='Test through Cube Fall. A spawned NPC cannot reproduce the cartridge escape.';
 else if(!enemy&&a.NpcOnly)note='Equip this weapon on an NPC in Combat and spawn that NPC to test it.';
 else if(dirty()||draft(selection))note='Save, apply and rebuild before testing changes.';
 else if(enemy&&isNew()&&a.Kind==='Pest')note='For wild spawns, add this name to Gameplay.Creatures on the server.';
 el('preview').innerHTML='<div class="bar"><small>Design preview</small><span class="pill">'+(enemy?'Standing pose':'Item tile')+'</span></div><canvas width="192" height="120"></canvas><h2>'+esc(a.Name||'Untitled')+'</h2><p>'+esc(subtitle)+'</p>'+
   (a.Description?'<p>'+esc(a.Description)+'</p>':'')+(effect?'<p class="effect">'+esc(effect).replaceAll('\n','<br>')+'</p>':'')+(enemy?levelPreview(a):'')+'<dl>'+props.join('')+'</dl><section><small>Admin test</small>'+
   (cube||(!enemy&&a.NpcOnly)?'':'<div class="command bar"><span id="cmd">'+cmd+'</span>'+btn('copy','Copy')+'</div>')+'<p>'+esc(note)+'</p></section>';
 if(!enemy&&a.Quality==='Custom'&&/^#[a-f0-9]{6}$/i.test(a.QualityColor))$('#preview h2').style.color=a.QualityColor;
 scene($('#preview canvas'),selection);
 // The client stores six poses per room, three rooms per NPC role.
 const voice=enemy?['Sawyer','Carpenter','Quartermaster','Elder','Collector','Banker','Broker','Stoker'].indexOf(a.Role):-1;
 if(voice>=0){
   const portraits=document.createElement('section');
   portraits.innerHTML='<small>Speaking portrait</small><div class="speakers"></div>';
   const rooms=voice===6?['Counter']:voice===7?['Clearing']:voice===0?['Mill wall']:voice===5?(selection.id===26?['Box room','Shout']:['Box room']):['Outside','Bulb light','Daylight'];
   rooms.forEach((label,i)=>{
     const face=document.createElement('div');
     face.className='speaker';
     face.style.backgroundPositionY=(-64*(voice===5?(i===1?24:16):voice*3+i))+'px';
     face.setAttribute('role','img');
     face.setAttribute('aria-label',label);
     face.title=label+' · Hover to preview speech motion';
     portraits.lastElementChild.append(face);
   });
   el('preview').querySelector('dl').after(portraits);
 }
 const sounds=attackSounds(a,w,enemy);
 if(enemy&&!isCube(selection)&&a.ResidentVariant!==21){
   const cue=selection.id===data.larva?'larva':selection.id===data.rat?'rat':selection.id===data.dog?'dog':selection.id===data.maggot?'grub':
       selection.id===data.heron?'crow':a.Kind==='Pest'?'wild':'human';
   const alertLabel=cue==='rat'?'Screech':cue==='grub'?'Growl':'Detection';
   soundPreview([{label:alertLabel,key:'alert-'+cue,count:2}],'Targets you');
 }
 if(w?.Weapon==='Firearm'&&w.ReloadTime>0)sounds.push({label:'Reload',key:'reload',count:1});
 soundPreview(sounds);
 if(enemy && !a.Static)soundPreview([{label:'Level up',key:'level-pulse',count:1},{label:'Death transition',key:'last-breath',count:1}],'Player feedback');
 if(enemy&&selection.id===26)soundPreview([{label:'Shout',key:'hoarder-shout',count:1},{label:'Flies',key:'can-flies',count:1}],'Tuna can');
 if(!enemy)soundPreview(['Remains','Dropped','Reward','Timber'].map(label=>({label,key:'loot-'+label.toLowerCase(),count:1})),'Open loot');
 if(enemy&&a.Role==='Banker')soundPreview(['open','close','rent','page','shift'].map(k=>({label:pretty(k),key:'locker-'+k,count:1})),'Storage');
 if(enemy&&(a.Role==='Broker'||Number(selection.id)===21))soundPreview(['pawn-tick','pawn-tock','pawn-wind','pawn-static','pawn-glass','pawn-rustle','pawn-clutter'].map(k=>({label:pretty(k),key:k,count:1})),'Pawn shop · clock and stock runner');
 if(enemy&&a.Role==='Broker'){
  soundPreview(['pawn-bell','pawn-tray','pawn-till'].map(k=>({label:pretty(k),key:k,count:1})),'Pawn shop');
  soundPreview(['atm-ready','atm-key','atm-cash','atm-denied'].map((key,i)=>({label:['Terminal wake-up','Keypad','Cash motor','Declined buzz'][i],key,count:key==='atm-key'?4:1})),'Outside ATM');
 }
 if(enemy&&a.Role==='Stoker')soundPreview(['scrap','maw-draft','maw-roar','coal','embers','wire','fault'].map(k=>({label:pretty(k),key:k,count:1})),'Cinder Maw and power lines');
 if(enemy&&a.Role==='Collector')soundPreview([{label:'Sleeve reveal',key:'aside',count:1}],'Jaw Collection');
 if(!enemy&&a.Category==='Cartridge'){
   const deck=['Open','Select','Insert','Swap','Power','Stop','Eject','Jam','Close'];
   soundPreview(deck.map(label=>({label,key:'console-'+label.toLowerCase(),count:1})),'Console hardware');
 }
 if(!enemy){
   const material=handlingMaterial(a),key=material.toLowerCase();
   soundPreview([{label:'Lift',key:key+'-lift',count:1},{label:'Place / loot',key:key+'-place',count:1}],material+' handling');
 }
}
fetch('/catalog').then(r=>r.json()).then(model=>{setup(model);go(first('enemy'));}).catch(e=>message('Could not load the game catalogue. '+e.message,true));
