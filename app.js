const $=s=>document.querySelector(s), slots=['Stock','Rear Grip','Magazine','Foregrip','Laser','Silencer','Sight'],traits=['Add trait','Damage','Crit Damage','Magazine Size','Crit Chance','Fire Rate','Double Shot','Reload Speed','Giant Slayer','Bounce','Piercing','Gold Drop','Accuracy','Drop Chance','Move Speed','Locked'];
const make=(name,icon,str,farm=false)=>({name,icon,farm,data:str.split(' ').map(s=>[...s].map(x=>parseInt(x,16)))}),blank=()=>slots.map(()=>[0,0,0]);
const defaults=[make('All-round damage',1,'123 456 165 728 162 982 156'),make('Gold & drops',11,'BD0 BD0 BD0 BD0 BD0 BD0 BD0',true),make('Max Boss Damage (Original)',8,'123 456 165 728 862 182 158'),
 make('Max Boss Damage',8,'128 456 165 728 862 123 158'),
 make('Nightmare Endless',6,'123 456 165 728 162 182 156'),
 make('Hard Endless',9,'123 456 125 729 162 126 156')];
let scanWarning='';
let builds=defaults.slice(),active=0,loadout=blank(),page=0,draft=null,editing=-1,timer,busy=false,review=new Set();
try{let s=JSON.parse(localStorage.getItem('cc-web-v1'));if(s){builds=defaults.concat(s.custom);const oldCount=s.presetCount||3;
 active=s.active>=oldCount?s.active+defaults.length-oldCount:s.active;
 if(!builds[active])active=0;
 loadout=s.loadout;review=new Set(s.review);scanWarning=s.scanWarning||'';}}catch{}

function checkRow(row){
 // With no evidence for which copy is right, flag both.
 return row.map(v=>v>0&&v<15&&row.indexOf(v)!==row.lastIndexOf(v)?0:v)
}
loadout=loadout.map((row,i)=>{
 const safe=checkRow(row);
 if(String(safe)!==String(row))review.add(i);
 return safe
});
const paths={scan:'M8 3H4a1 1 0 0 0-1 1v4m13-5h4a1 1 0 0 1 1 1v4M3 16v4a1 1 0 0 0 1 1h4m13-5v4a1 1 0 0 1-1 1h-4M3 12h18',build:'M2 7l10-5 10 5-10 5zM2 12l10 5 10-5M2 17l10 5 10-5',help:'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M9 9a3 3 0 1 1 4 2.8q-1 .3-1 2M12 17h.01',photo:'M5 3h14q2 0 2 2v14q0 2-2 2H5q-2 0-2-2V5q0-2 2-2M3 17l6-6 4 4 3-3 5 5M16 8h.1',paste:'M9 5H5v16h14V5h-4M9 3h6v4H9zM9 12h6M9 16h4',lock:'M5 10h14v11H5zM8 10V7a4 4 0 0 1 8 0v3M12 14v3',down:'M6 9l6 6 6-6',plus:'M12 5v14M5 12h14',close:'M6 6l12 12M18 6L6 18'};
const svg=k=>paths[k]?'<svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round"><path d="'+paths[k]+'"/></svg>':'';
const esc=s=>String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const sprite=(name,w,h,view,cl)=>'<svg class="'+cl+'" aria-hidden="true" viewBox="'+view+'" overflow="hidden"><image href="'+name+'.png" width="'+w+'" height="'+h+'"/></svg>';
const icon=i=>!i?'':i===15?svg('lock'):[11,13].includes(i)?sprite('Drops',306,117,'7 '+(i===11?71:17)+' 40 40','ico'):sprite('Traits',614,337,([1,3,5,7,12,14].includes(i)?0:309)+' '+([0,42,97,149,43,94,151,201,312,205,259,91,256,37,311][i]-21)+' 42 42','ico');
const part=i=>sprite('Attachments',971,154,([826,692,423,558,289,156,22][i])+' 37 123 100','part');
const btn=(text,action,cl='',label='')=>'<button type="button" data-action="'+action+'" class="'+cl+'" '+(label?'aria-label="'+esc(label)+'"':'')+'>'+text+'</button>';
const dlg=$('dialog');
function modal(title,body){dlg.innerHTML='<div class="row"><h2>'+title+'</h2>'+btn(svg('close'),'close','ghost','Close')+'</div>'+body;if(!dlg.open)dlg.showModal()}
function notify(s){clearTimeout(timer);$('#notice').textContent=s;timer=setTimeout(()=>$('#notice').textContent='',4500)}
function save(){try{localStorage.setItem('cc-web-v1',JSON.stringify({active,loadout,presetCount:defaults.length,scanWarning,custom:builds.slice(defaults.length),review:[...review]}))}catch{notify('Browser storage unavailable. Copy your build code before leaving.')}}
function advice(data,wanted,farm){
 // Each copy can satisfy one requirement. Use the saved layout only to break ties.
 const need=wanted.map(row=>row.filter(v=>v>0&&v<15)),out=data.map(row=>row.map(()=>0));
 function take(row,v){
  const k=row.indexOf(v);
  if(k<0)return false;
  row.splice(k,1);
  return true
 }
 data.forEach((row,i)=>row.forEach((v,k)=>{if(take(need[i],v))out[i][k]=-1}));
 if(!farm)data.forEach((row,i)=>row.forEach((v,k)=>{
  if(!out[i][k]&&need.some(r=>take(r,v)))out[i][k]=-1
 }));
 const spare=[];
 data.forEach((row,i)=>row.forEach((v,k)=>{
  if(out[i][k]||v<=0||v>=15)return;
  if(farm&&v===14)out[i][k]=-2;
  if(!row.includes(0))spare.push({i,k})
 }));
 spare.sort((a,b)=>out[b.i][b.k]-out[a.i][a.k]);
 const missing=need.flat();
 for(const {i,k} of spare){
  // Farming needs one of each drop trait per attachment.
  const pool=farm?need[i]:missing;
  if(!pool.length)continue;
  const j=pool.findIndex(v=>!data[i].includes(v)&&!out[i].includes(v));
  if(j>=0)out[i][k]=pool.splice(j,1)[0]
 }
 return out
}
let focusTrait=0;
function choices(data,wanted,farm,focus=0){
 const real=v=>v>0&&v<15, count=rows=>{const n=Array(15).fill(0);for(const v of rows.flat())if(real(v))n[v]++;return n};
 const have=count(data),need=count(wanted),plan=data.map(row=>row.map(()=>0));
 const missing=need.map((n,t)=>Math.max(0,n-have[t]));
 const ids=missing.map((_,i)=>i).filter(t=>missing[t]);
 const result={plan,missing,ids,have,need,limits:[],selected:0,rows:0,message:''};
 const stop=message=>({...result,message});
 const repeated=r=>new Set(r.filter(real)).size!==r.filter(real).length;
 const bad=data.findIndex(repeated);
 if(bad>=0)return stop('Check '+slots[bad]+'. The same trait appears twice.');
 if(scanWarning&&!scanWarning.startsWith('Only part'))return stop(scanWarning);
 const gaps=data.findIndex((row,i)=>review.has(i)&&row.includes(0)); if(gaps>=0)return stop('Check '+slots[gaps]+'. Tap Review to fill in unreadable traits.'); if(data.flat().includes(0))return stop(data.flat().some(Boolean)?'Fill missing traits or mark locked slots to see your options.':'Scan your gear or enter your traits below.');
 if(wanted.some(repeated))return stop('Check the build for repeated traits.');
 const selected=ids.includes(focus)?focus:ids[0]||0;
 result.selected=selected;
 const used=new Set();
 data.forEach((row,i)=>{
  let eligible=false;
  row.forEach((v,k)=>{
   if(!real(v))return;
   if(have[v]<=need[v])plan[i][k]=-1;
   else if(selected&&!row.includes(selected)){
    plan[i][k]=selected;eligible=true;
    if(need[v])used.add(v)
   }else if(farm&&v===14)plan[i][k]=-2;
  });
  if(eligible)result.rows++
 });
 result.limits=[...used].map(v=>traits[v]+' ×'+(have[v]-need[v]));
 if(!selected)result.message='Build matched. No changes needed.';
 return result
}
function summary(r){
 if(r.message)return '<div class="advice '+(r.message.startsWith('Build matched')?'complete':'')+'">'+r.message+'</div>';
 const chips=r.ids.map(t=>btn(icon(t)+traits[t]+' ×'+r.missing[t],'focus '+t,'pick '+(r.selected===t?'primary':''))).join('');
 const n=Math.min(r.rows,r.missing[r.selected]);
 let hint=n?'Pick any one amber slot for '+traits[r.selected]+'. Update your scan after a swap.':'No direct swap for '+traits[r.selected]+'. Keep your required traits.';
 if(r.limits.length)hint+=' Max to replace: '+r.limits.join(', ')+'.';
 return '<div class="advice"><div class="controls"><strong>Still needed</strong>'+chips+'</div><div class="hint">'+hint+'</div></div>'
}

function table(data,plans){
 return slots.map((name,i)=>'<div class="line"><div class="item">'+part(i)+name+'</div>'+data[i].map((v,k)=>{

 let a=plans?.[i][k]||0,style=!v?'blank':a===-1?'good':a===-2?'optional':a>0?'bad':'';
 let text=!v?(review.has(i)&&!draft?'Review':'+ Add trait'):traits[v];
 let note=a===-2?'Optional':a>0?(builds[active].farm&&v===14?'Optional swap':'Option'):'';
 return btn(icon(v)+'<span>'+text+(note?'<small>'+note+'</small>':'')+'</span>','trait '+i+' '+k,'chip '+style,name+', trait '+(k+1)+', '+text+' '+note)
 }).join('')+'</div>').join('')
}
function upload(){return '<div class="controls">'+btn(svg('photo')+'Choose photos','upload','primary')+btn(svg('paste')+'Paste','paste')+'</div>'}
function scanner(){
 let b=builds[active],need=b.data.flat().filter(Boolean),locked=loadout.flat().filter(v=>v===15).length;
 const result=choices(loadout,b.data,b.farm,focusTrait);
 const got=need.filter((v,i)=>need.slice(0,i).filter(t=>t===v).length<result.have[v]); const checking=review.size>0||(scanWarning&&!scanWarning.startsWith("Only part"))||loadout.some(row=>new Set(row.filter(v=>v&&v<15)).size!==row.filter(v=>v&&v<15).length);
 const meter=checking?'<strong>Check scan</strong>':'<div class="row"><strong>'+got.length+' / '+need.length+' matched</strong><span class="accent">'+Math.round(100*got.length/need.length)+'%</span></div>'+track(got.length,need.length);
 let totals=[...new Set(need)].map(v=>{let n=need.filter(t=>t===v).length,g=got.filter(t=>t===v).length;return '<div class="total '+(n===g?'met':'')+'"><div class="row"><div class="item">'+icon(v)+traits[v]+'</div><b>'+g+' / '+n+'</b></div>'+track(g,n)+'</div>'}).join('');
 return '<section class="hero"><h1>Scan your loadout</h1><p>Drop a full row or individual attachment screenshots.</p>'+upload()+'<div class="note">'+svg('lock')+'Screenshots stay on this device</div></section>'+
 '<section class="card row wrap"><div class="target"><span class="caps">Target build</span>'+btn(icon(b.icon)+'<span class="truncate">'+esc(active===2?defaults[3].name:b.name)+'</span>'+svg('down'),'target')+'</div><div class="progress">'+meter+'</div></section>'+
 '<section class="card table">'+summary(result)+'<div class="row"><div><h2>Your loadout</h2><small>'+(locked?locked+' locked · ':'')+'Green means keep. Amber slots are alternatives. Tap a trait to update it.'+(scanWarning.startsWith('Only part')?' Other rows kept from your last scan.':'')+'</small></div>'+btn('Clear','clear','ghost')+'</div>'+
 '<div class="line caps"><span>Attachment</span><span>Trait 1</span><span>Trait 2</span><span>Trait 3</span></div>'+table(loadout,result.plan)+'</section>'+
 '<details class="card"><summary style="cursor:pointer;font-weight:700">Trait totals</summary><p>'+(b.farm?'One Gold Drop and one Drop Chance per attachment. Move Speed is optional.':'Traits count across all attachments. Each copy counts once.')+'</p><div class="grid">'+totals+'</div></details>'
}
function track(g,n){return '<div class="track"><div style="width:'+g*100/n+'%"></div></div>'}
// Keep both boss layouts addressable by old saved indices and share codes.
function visibleBuilds(renderBuild){
 return builds.map((b,i)=>{
  if(i===2)return '';
  if(i===3&&active===2)return renderBuild({...builds[2],name:builds[3].name},2);

  return renderBuild(b,i)
 }).join('')
}
function library(){return '<div class="row title wrap"><h1>Builds</h1><div class="controls">'+btn('Import code','import')+btn(svg('plus')+'New build','new','primary')+'</div></div>'+visibleBuilds((b,i)=>'<section class="card tile '+(active===i?'chosen':'')+'">'+icon(b.icon)+'<div class="text"><h3>'+esc(b.name)+'</h3><p>'+(['General damage across waves and bosses','Gold Drop and Drop Chance · Move Speed optional','Raids · Sacred Deagle','Raids · Sacred Deagle','Nightmare waves · Sacred Deagle','Hard waves · Sacred Deagle'][i]||'Custom build')+'</p></div><div class="controls">'+btn('Share','share '+i)+btn(i<defaults.length?'Customise':'Edit','edit '+i)+btn(active===i?'Open scanner':'Use build','use '+i,active===i?'primary':'soft')+'</div></section>')}
function editor(){return '<div class="row title"><h2>'+(editing<0?'New build':'Edit build')+'</h2><div class="controls">'+btn('Cancel','cancel','ghost')+btn('Save build','save','primary')+'</div></div><div class="card"><label for="name">Build name</label><div class="field">'+btn(icon(draft.icon)+svg('down'),'icons','','Change icon')+'<input id="name" maxlength="45" placeholder="My build" value="'+esc(draft.name)+'"></div><p>Pick traits below or fill from screenshots. Locked slots are left blank.</p>'+upload()+'</div><div class="card table">'+table(draft.data)+'</div>'+(editing>=defaults.length?btn('Delete build','delete','danger'):'')}
function help(){return '<div class="guide"><h1 class="title">How to use</h1>'+[
 ['photo','Choose a screenshot','Select a build and scan your own gear. See the required counts under Trait totals. On your phone, tap Choose photos. On PC, paste with Ctrl + V or drop files. Keep the complete card borders and labels visible.'],
 ['scan','Check your results','Green means keep. Select a missing trait to highlight all the spare slots that can take it. Amber slots are alternatives. Stop when the missing count reaches zero. Tap any slot to correct a result or mark it locked. Check the scan before spending currency.'],
 ['build','Make a build','Go to Builds and choose New build. Tap the icon to change it, pick traits or scan a screenshot, then save. Customising a preset creates a copy.'],
 ['paste','Share with friends','Choose Share to copy a CC1 code. Use Import code to bring in a friend’s build from the web or Windows app. Anyone with the code can read the build name.'],
 ['lock','Your privacy','Photos are processed in this tab. Builds and detected traits stay in this browser. Clearing site data removes them. Save your codes to move between devices.'],
 ['help','While playing','Tap a changed trait or scan again to refresh the counts. The floating overlay is available in the <a href="https://github.com/MonkieV1/CC-Castle-Defence/releases/latest">Windows app</a>.']
 ].map(([k,h,p])=>'<section class="card"><h3 class="badge">'+svg(k)+h+'</h3><p>'+p+'</p></section>').join('')+'</div>'}
function render(){
 $('nav').innerHTML=['Scanner','Builds','How to use'].map((t,i)=>btn(svg(['scan','build','help'][i])+t,'nav '+i,page===i?'active':'')).join('');
 $('main').innerHTML=draft?editor():[scanner,library,help][page]();
 if(draft)$('#name').oninput=e=>draft.name=e.target.value
}
function go(i){page=i;draft=null;render();window.scrollTo(0,0)}
async function encode(b){
 let a=[...b.data.flat(),b.icon],bytes=[];
 for(let i=0;i<22;i+=2)bytes.push(a[i]*16+a[i+1]);
 bytes.push(+b.farm,...new TextEncoder().encode(b.name));
 bytes.push(...new Uint8Array(await crypto.subtle.digest('SHA-256',new Uint8Array(bytes))).slice(0,4));
 return 'CC1-'+btoa(String.fromCharCode(...bytes)).replaceAll('+','-').replaceAll('/','_').replace(/=+$/,'')
}
const valid=name=>name.trim()&&name.length<=45&&!/[|\x00-\x1f\x7f-\x9f]/.test(name);
async function decode(str){
 if(!/^CC1-[A-Za-z0-9_-]{23,216}$/.test(str))throw Error();
 let bytes=Uint8Array.from(atob(str.slice(4).replaceAll('-','+').replaceAll('_','/')),c=>c.charCodeAt(0));
 let a=Array.from(bytes.slice(0,11)).flatMap(n=>[n>>4,n&15]),icon=a.pop(),name=new TextDecoder('utf-8',{fatal:true}).decode(bytes.slice(12,-4)),farm=!!bytes[11];
 let b={icon,name,farm,data:slots.map((_,i)=>a.slice(3*i,3*i+3))};
 if(!valid(name)||!icon||icon>14||a.includes(15)||!a.some(Boolean)||(farm&&String(a)!==String(defaults[1].data.flat()))||await encode(b)!==str)throw Error();
 return b
}

