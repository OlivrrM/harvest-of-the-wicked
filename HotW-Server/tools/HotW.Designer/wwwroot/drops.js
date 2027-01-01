'use strict';
// NPCs store just the table ID. Always resolve inherited rows from the current draft.
const lootBase=()=>saved.get('table/'+f().LootTable);
const dropItems=()=>items().filter(d=>!d.fields.NpcOnly&&!starter(d.fields)).sort((a,b)=>a.fields.Name.localeCompare(b.fields.Name));
const dropLabel=r=>saved.get('item/'+r.item)?.fields.Name||'Choose item';
const quantity=r=>r.min===r.max?r.min:r.min+'–'+r.max;
function chanceSummary(rows){
 const none=rows.reduce((p,r)=>p*(1-Math.min(100,Math.max(0,r.chance))/100),1);
 const chance=100*(1-none);
 return chance>0&&chance<.0001?'<0.0001%':chance<100&&chance>99.9999?'>99.9999%':Number(chance.toFixed(4))+'%';
}
// A group succeeds when at least one of its independent rows succeeds.
function gearOdds(rows){
 const groups=new Map();
 for(const r of rows){
   const item=saved.get('item/'+r.item)?.fields;
   if(!item||!tiered(item))continue;
   const label='T'+item.Tier+' '+item.Category.toLowerCase();
   if(!groups.has(label))groups.set(label,[]);
   groups.get(label).push(r);
 }
 return [...groups].sort(([a],[b])=>a.localeCompare(b,undefined,{numeric:true})).map(([label,entries])=>[label,chanceSummary(entries)]);
}
function dropSummary(rows){
 return '<dl>'+rows.map(r=>'<div><dt>'+esc(dropLabel(r))+' × '+esc(quantity(r))+'</dt><dd>'+esc(r.chance)+'%</dd></div>').join('')+'</dl>';
}
function dropEditor(){
 const shared=kind==='table',table=lootBase(),choices=dropItems();
 const rows=f().Drops.map((r,i)=>{
   const opts=choices.filter(d=>included(d)||d.id===r.item);
   const number=(field,title,max)=>'<label><span>'+title+'</span><input data-row="'+i+'" data-part="'+field+'" type="number" min="'+(field==='chance'?0:1)+'" max="'+max+'" step="'+(field==='chance'?'any':1)+'" value="'+esc(r[field])+'"></label>';
   const limit=saved.get('item/'+r.item)?.fields.MaxStack;
   return '<div class="drop-row"><label class="pick"><span>Item'+(limit?' · Stack limit '+limit:'')+'</span><select data-row="'+i+'" data-part="item">'+option(0,'Choose item',r.item)+opts.map(d=>option(d.id,(tiered(d.fields)?'T'+d.fields.Tier+' · ':'')+d.fields.Name+' · #'+d.id,r.item)).join('')+'</select></label>'+
     number('chance','Chance %',100)+number('min','Min',limit||9999)+number('max','Max',limit||9999)+
     '<button type="button" class="remove" title="Remove drop" aria-label="Remove drop '+(i+1)+'" data-do="removeDrop:'+i+'">×</button></div>';
 }).join('');
 return '<div class="full drops">'+(table?'<div class="inherited"><small>From '+esc(table.fields.Name)+'</small>'+dropSummary(table.fields.Drops)+'</div>':'')+
   '<div class="bar"><strong>'+(shared?'Table drops':'Individual drops')+'</strong>'+btn('addDrop','+ Add drop')+'</div>'+
   '<p class="hint">Each row rolls separately. Min and Max set the quantity for one stack. Use 100% to guarantee a drop.</p>'+
   rows+(!rows?'<p class="drop-empty">'+(shared?'This table is empty.':'No individual drops.')+'</p>':'')+'</div>';
}
function changeDrop(e){
 const t=e.target,r=f().Drops[+t.dataset.row],part=t.dataset.part;
 r[part]=t.value===''?null:Number(t.value);
 if(part==='item'){
   const limit=saved.get('item/'+r.item)?.fields.MaxStack||1;
   r.min=Math.min(r.min||1,limit);r.max=Math.min(r.max||1,limit);
   form();
 }
 title();preview();
}
function editRows(action){
 const rows=f().Drops;
 if(action==='addDrop')rows.push({item:0,chance:100,min:1,max:1});
 else rows.splice(Number(action.split(':')[1]),1);
 form();title();preview();
 if(action==='addDrop')el('fields').querySelector('.drop-row:last-child select')?.focus();
}
function createTable(clone){
 const fields=clone?copy(f()):{Name:'',WorldCaches:false,Drops:[]};
 fields.Name=clone?fields.Name+' copy':'';
 fields.WorldCaches=false;
 el('search').value='';el('filter').selectedIndex=0;
 go({kind:'table',id:suggestId(),fields,retail:retailOnly()});
 const name=$('[data-field="Name"]');name.focus();name.select();
}
function tablePreview(){
 const refs=[...saved.values()].filter(d=>d.kind==='enemy'&&d.fields.LootTable===selection.id);
 el('preview').innerHTML='<div class="bar"><small>Loot table</small><span class="pill">#'+selection.id+'</span></div><h2>'+esc(f().Name||'Untitled')+'</h2>'+
  '<dl><div><dt>Chance of any drop</dt><dd>'+esc(chanceSummary(f().Drops))+'</dd></div>'+
  gearOdds(f().Drops).map(([label,odds])=>'<div><dt>'+esc(label)+'</dt><dd>'+esc(odds)+'</dd></div>').join('')+'</dl>'+dropSummary(f().Drops)+
  '<section><small>Used by</small>'+(f().WorldCaches?'<p>World caches</p>':'')+
  (refs.map(d=>'<button class="choice" data-pick="'+key(d)+'">'+esc(d.fields.Name)+' · #'+d.id+'</button>').join('')||
   '<p>Save this table, then select it under Rewards on an NPC.</p>')+'</section>';
}
