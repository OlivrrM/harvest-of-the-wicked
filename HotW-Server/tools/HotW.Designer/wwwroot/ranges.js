'use strict';
// Keep incomplete text across tabs without replacing the last valid numeric values.
const rangeErrors=new Map();
const specialKeys=()=>data.layout.enemy['Special damage'];
const isSpecialDamage=n=>specialKeys().includes(n);
function emptySpecialDamage(){
 return Object.fromEntries(specialKeys().flatMap(n=>[[n,0],[n+'To',0]]));
}
// Mirror TrySpecial's choices. A volley narrowed by cover still rolls volley damage.
function specialFields(){
 const a=f(),w=saved.get('item/'+a.Weapon)?.fields;
 if(a.Static||a.Special==='None'||!w||isCube(selection))return [];
 if(a.Special!=='Automatic')return [a.Special+'Damage'];
 if(w.Weapon==='Melee')return selection.id===data.dog?['LungeDamage']:['LungeDamage','ShoveDamage'];
 const names=['ShoveDamage'];
 if(w.Weapon==='Orb'||a.ResidentVariant===data.neighbour)names.push('PulseDamage');
 if(w.Weapon!=='Orb'){
   if(a.Kind!=='Boss'&&a.ResidentVariant!==data.watcher)names.push('ThrowDamage');
   names.push('VolleyDamage');
 }
 return names;
}
function inheritedDamage(n){
 const w=saved.get('item/'+f().Weapon).fields;
 function hit(roll){
   if(n==='ToxicSpitDamage')return Math.max(1,Math.round(roll*.8));
   if(n==='ShoveDamage')return Math.max(1,Math.floor(roll/2));
   if(n==='LungeDamage')return scaledDamage(roll,data.dashMultiplier);
   return roll;
 }
 const low=hit(w.DamageMin),high=hit(w.DamageMax);
 return low===high?String(low):low+'–'+high;
}
const units=n=>n==='CastPreference'?100:1;
const displayNumber=(n,x)=>units(n)===100?Number((x*100).toFixed(6)):x;
function rangeValue(a,n){
 if(isSpecialDamage(n)&&!a[n])return '';
 const low=displayNumber(n,a[n]),high=a[n+'To'];
 return high>0?low+'–'+displayNumber(n,high):String(low);
}
function rangeControl(n,title){
 const a=f(), err=rangeErrors.get(n), original=saved.get(key(selection))?.fields;
 const changed=err||original?.[n]!==a[n]||(original?.[n+'To']||0)!==(a[n+'To']||0);
 const ranged=a[n+'To']>0;
 const placeholder=isSpecialDamage(n)?'Weapon · '+inheritedDamage(n):'';
 return '<div class="range-control"><label for="stat-'+n+'" class="'+(changed?'changed':'')+'"><span>'+esc(title)+'</span></label>'+
   '<div class="range-input"><input id="stat-'+n+'" data-field="'+n+'" data-range="'+n+'" type="text" placeholder="'+esc(placeholder)+'" spellcheck="false" aria-describedby="error-'+n+'" aria-invalid="'+!!err+'" value="'+esc(err?.text??rangeValue(a,n))+'" title="Enter one value or two separated by a dash">'+
   '<button type="button" data-do="range:'+n+'" aria-pressed="'+ranged+'" aria-label="Toggle range for '+esc(title)+'" title="Switch between a fixed value and a range">A–B</button></div>'+
   '<small id="error-'+n+'">'+esc(err?.message??'')+'</small></div>';
}
function readRange(t){
 const n=t.dataset.range,a=f(),err=el('error-'+n),factor=units(n),damage=isSpecialDamage(n),bounds=damage?[1,100000]:data.spawnRanges[n];
 const match=t.value.trim().replace(/,/g,'.').match(/^(\d+(?:\.\d*)?|\.\d+)(?:\s*[-–—]\s*(\d+(?:\.\d*)?|\.\d+))?$/);
 const low=Number(match?.[1]),high=Number(match?.[2]??low);
 const integer=data.schema.enemy.find(x=>x.name===n).type==='Int32';
 let error='';
 if(!match)error=damage&&!t.value.trim()?'':'Enter a number or A–B.';
 else if(integer&&(!Number.isInteger(low)||!Number.isInteger(high)))error='Use whole numbers.';
 else if(high<low)error='The second value must be at least the first.';
 else if(low<bounds[0]*factor||high>bounds[1]*factor)error='Allowed values are '+bounds[0]*factor+' to '+bounds[1]*factor+'.';
 if(error)rangeErrors.set(n,{text:t.value,message:error});
 else{
   rangeErrors.delete(n);
   a[n]=match?low/factor:0;
   a[n+'To']=match?.[2]!==undefined?high/factor:0;
 }
 err.textContent=error;t.setAttribute('aria-invalid',String(!!error));
 t.nextElementSibling.setAttribute('aria-pressed',String(!!match?.[2]));
 const old=saved.get(key(selection))?.fields;
 t.closest('.range-control').querySelector('label').classList.toggle('changed',!!error||old?.[n]!==a[n]||(old?.[n+'To']||0)!==a[n+'To']);
 title();preview();
}
function toggleRange(n){
 const input=el('stat-'+n);
 if(isSpecialDamage(n)&&!f()[n]){
   const base=inheritedDamage(n);
   input.value=base.includes('–')?base:base+'–'+base;
   readRange(input);input.focus();input.select();return;
 }
 const low=String(displayNumber(n,f()[n]));
 const ranged=input.nextElementSibling.getAttribute('aria-pressed')==='true';
 input.value=ranged?low:low+'–'+low;
 readRange(input);input.focus();
 input.setSelectionRange(ranged?0:low.length+1,input.value.length);
}

// Show the integer values covered by each level's slice of the percentile interval.
// Adjacent slices can share a value when the number of outcomes doesn't divide evenly.
function levelPreview(a){
 const count=a.LevelTo-a.Level+1;
 if(!(count>1))return '';
 const stats=['MaxHp','Xp'].filter(n=>a[n+'To']>a[n]);
 if(!stats.length)return '';
 function limits(n,i){
   const width=a[n+'To']-a[n]+1;
   const from=a[n]+Math.floor(i*width/count);
   const to=a[n]+Math.ceil((i+1)*width/count)-1;
   return from===to?from:from+'–'+to;
 }
 const rows=Array.from({length:count},(_,i)=>
   '<tr><th scope="row">'+(a.Level+i)+'</th>'+stats.map(n=>'<td>'+limits(n,i)+'</td>').join('')+'</tr>');
 return '<section class="levels"><small>Preferred ranges</small><div><table><thead><tr><th>Level</th>'+
  stats.map(n=>'<th>'+(n==='MaxHp'?'HP':'XP')+'</th>').join('')+'</tr></thead><tbody>'+rows.join('')+
  '</tbody></table></div><p>Each stat uses its level’s range for '+(data.levelBandChance*100)+
  '% of rolls. The rest use the full range.</p></section>';
}
