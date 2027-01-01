'use strict';
const by=id=>document.getElementById(id);
const picker=by('picker'),hex=by('hex'),items=by('items');
const gold='#e3bf86';
function tint(value){
 const mix=p=>'rgb('+[121,96,71].map((v,i)=>Math.round(v*(1-p)+p*parseInt(value.slice(i*2+1,i*2+3),16))).join(',')+')';
 const css=by('preview').style;
 css.setProperty('--title',value);
 css.setProperty('--rim',mix(value===gold?0:.44));
 css.setProperty('--icon',mix(value===gold?0:.63));
 by('swatch').textContent='Preview · '+value.toUpperCase();
 by('status').textContent='';
}
function set(value){picker.value=value;hex.value=picker.value.toUpperCase();tint(picker.value)}
picker.oninput=()=>set(picker.value);
hex.oninput=()=>{if(/^#?[a-f0-9]{6}$/i.test(hex.value)){picker.value='#'+hex.value.replace('#','');tint(picker.value)}};
hex.onchange=()=>set(picker.value);
by('reset').onclick=()=>set(gold);
by('copy').onclick=async()=>{
 try{await navigator.clipboard.writeText(picker.value.toUpperCase());by('status').textContent='Copied '+picker.value.toUpperCase()}
 catch(e){hex.focus();hex.select();by('status').textContent='Press Ctrl+C to copy'}
};
function node(parent,tag,cl,text){
 const el=document.createElement(tag);el.className=cl;el.textContent=text||'';parent.appendChild(el);return el;
}
function load(data){
 const all=new Map();
 for(const a of data.originals.concat(data.db.published,data.db.drafts)){
   if(a.kind!=='item')continue;
   const before=all.get(a.id)||{};
   all.set(a.id,{...before,...a.fields,id:a.id,retail:a.retail??before.retail});
 }
 const rows=[...all.values()].filter(a=>a.retail&&!a.NpcOnly&&a.Name).sort((a,b)=>a.Name.localeCompare(b.Name));
 for(const a of rows)items.add(new Option(a.Name,a.id));
 if(rows.some(a=>a.id===1001))items.value='1001';
 function render(box,a){
   box.replaceChildren();
   const head=node(box,'header'),art=node(head,'div','icon'),desc=node(head,'div');
   const img=node(art,'img'); img.alt='';
   if(data.itemIcons.includes(a.id))img.src=data.images?.[a.id]||'/item-icons/'+a.id+'.png';
   const gear=['Weapon','Armour','Chain','Ability'].includes(a.Category);
   if(gear)node(art,'div','tier','T'+a.Tier);
   node(desc,'strong','',a.Name);
   const row=node(desc,'div','kind',(a.Category==='Weapon'?a.Weapon:a.Category)+(gear?'   ·   Tier '+a.Tier:''));
   let lines=[];
   if(a.Category==='Weapon'){
     let mean=(a.DamageMin+a.DamageMax)/2;
     if(a.Weapon==='Orb'){
       const bolt=n=>{const f=Math.fround(Math.fround(data.boltFraction)*n);return Math.max(1,f%1===.5?2*Math.round(f/2):Math.round(f))};
       let sum=0;for(let n=a.DamageMin;n<=a.DamageMax;n++)sum+=bolt(n);
       mean=sum/(1+a.DamageMax-a.DamageMin);lines.push('Bolt damage '+bolt(a.DamageMin)+' to '+bolt(a.DamageMax));
     }else lines.push('Damage '+a.DamageMin+' to '+a.DamageMax);
     node(row,'span','',Number((mean/a.Cooldown).toFixed(2))+' DPS');
     lines.push('Range '+a.Range,'Cooldown '+a.Cooldown+'s');
   }
   for(const k of Object.keys(a))if(k.startsWith('Stat_')&&a[k])lines.push((a[k]>0?'+':'')+a[k]+' '+k.slice(5));
   if(lines.length)node(box,'div','line',lines.join('\n'));
   const cmd=a.Weapon==='Firearm'?'AIM':a.Tier>0&&a.Weapon==='Orb'?'CAST':a.Tier>0&&a.Weapon==='Melee'&&a.id!==data.lumberAxe?'DASH':'';
   if(cmd)node(box,'div','line action',cmd+'  ·  '+(cmd==='DASH'?'Right-click':'Hold right-click'));
   if(a.Description)node(box,'div','line note',a.Description);
 }
 items.onchange=()=>{for(const id of ['standard','preview'])render(by(id),all.get(Number(items.value)))};
 items.onchange();set(gold);
}
if(window.snapshot)load(window.snapshot);
else fetch('/catalog').then(r=>r.json()).then(load).catch(()=>by('status').textContent='Open Quality preview from the running designer.');
