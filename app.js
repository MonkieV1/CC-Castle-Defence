const $=s=>document.querySelector(s), slots=['Stock','Rear Grip','Magazine','Foregrip','Laser','Silencer','Sight'],traits=['Add trait','Damage','Crit Damage','Magazine Size','Crit Chance','Fire Rate','Double Shot','Reload Speed','Giant Slayer','Bounce','Piercing','Gold Drop','Accuracy','Drop Chance','Move Speed','Locked'];
const make=(name,icon,str,farm=false)=>({name,icon,farm,data:str.split(' ').map(s=>[...s].map(x=>parseInt(x,16)))}),blank=()=>slots.map(()=>[0,0,0]);
const defaults=[make('All-round damage',1,'123 456 165 728 162 982 156'),make('Gold & drops',11,'BD0 BD0 BD0 BD0 BD0 BD0 BD0',true),make('Max boss damage',8,'123 456 165 728 862 182 158')];
let builds=defaults.slice(),active=0,loadout=blank(),page=0,draft=null,editing=-1,timer,busy=false,review=new Set();
try{let s=JSON.parse(localStorage.getItem('cc-web-v1'));if(s){builds=defaults.concat(s.custom);active=s.active;loadout=s.loadout;review=new Set(s.review)}}catch{}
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
function save(){try{localStorage.setItem('cc-web-v1',JSON.stringify({active,loadout,custom:builds.slice(3),review:[...review]}))}catch{notify('Browser storage unavailable. Copy your build code before leaving.')}}
function advice(row,wanted,farm){
 let need=wanted.filter(Boolean),out=row.map(v=>{let i=need.indexOf(v);if(i<0)return 0;need.splice(i,1);return -1});
 let order=[0,1,2];if(farm)order.sort((a,b)=>(row[a]===14)-(row[b]===14));
 for(let i of order)if(!out[i]&&row[i]<15){
  if(need.length&&!row.includes(0))out[i]=need.shift();
  else if(farm&&row[i]===14)out[i]=-2
 }return out
}
function table(data,plans){
 return slots.map((name,i)=>'<div class="line"><div class="item">'+part(i)+name+'</div>'+data[i].map((v,k)=>{
 let a=plans?.[i][k]||0,style=!v?'blank':a===-1?'good':a===-2?'optional':a>0?'bad':'';
 let text=!v?(review.has(i)&&!draft?'Review':'+ Add trait'):traits[v];
 let note=a===-1?'✓ Keep':a===-2?'Optional':a>0?'→ '+traits[a]:'';
 return btn(icon(v)+'<span>'+text+(note?'<small>'+note+'</small>':'')+'</span>','trait '+i+' '+k,'chip '+style,name+', trait '+(k+1)+', '+text+' '+note)
 }).join('')+'</div>').join('')
}
function upload(){return '<div class="controls">'+btn(svg('photo')+'Choose photos','upload','primary')+btn(svg('paste')+'Paste','paste')+'</div>'}
function scanner(){
 let b=builds[active],plans=loadout.map((r,i)=>advice(r,b.data[i],b.farm)),need=b.data.flat().filter(Boolean),got=loadout.flat().filter((v,i)=>plans.flat()[i]===-1),locked=loadout.flat().filter(v=>v===15).length;
 let totals=[...new Set(need)].map(v=>{let n=need.filter(t=>t===v).length,g=got.filter(t=>t===v).length;return '<div class="total '+(n===g?'met':'')+'"><div class="row"><div class="item">'+icon(v)+traits[v]+'</div><b>'+g+' / '+n+'</b></div>'+track(g,n)+'</div>'}).join('');
 return '<section class="hero"><h1>Scan your loadout</h1><p>Drop a full row or individual attachment screenshots.</p>'+upload()+'<div class="note">'+svg('lock')+'Screenshots stay on this device</div></section>'+
 '<section class="card row wrap"><div class="target"><span class="caps">Target build</span>'+btn(icon(b.icon)+'<span class="truncate">'+esc(b.name)+'</span>'+svg('down'),'target')+'</div><div class="progress"><div class="row"><strong>'+got.length+' / '+need.length+' matched</strong><span class="accent">'+Math.round(100*got.length/need.length)+'%</span></div>'+track(got.length,need.length)+'</div></section>'+
 '<section class="card table"><div class="row"><div><h2>Your loadout</h2><small>'+(locked?locked+' locked · ':'')+'Tap a slot to add or correct a trait</small></div>'+btn('Clear','clear','ghost')+'</div>'+
 '<div class="line caps"><span>Attachment</span><span>Trait 1</span><span>Trait 2</span><span>Trait 3</span></div>'+table(loadout,plans)+'</section>'+
 '<section class="card"><h2>Trait totals</h2><p>Matches count on the same attachment in any order.'+(b.farm?' Move Speed is optional.':'')+'</p><div class="grid">'+totals+'</div></section>'
}
function track(g,n){return '<div class="track"><div style="width:'+g*100/n+'%"></div></div>'}
function library(){return '<div class="row title wrap"><h1>Builds</h1><div class="controls">'+btn('Import code','import')+btn(svg('plus')+'New build','new','primary')+'</div></div>'+builds.map((b,i)=>'<section class="card tile '+(active===i?'chosen':'')+'">'+icon(b.icon)+'<div class="text"><h3>'+esc(b.name)+'</h3><p>'+(['General damage across waves and bosses','Gold Drop and Drop Chance · Move Speed optional','Single-target boss fights'][i]||'Custom build')+'</p></div><div class="controls">'+btn('Share','share '+i)+btn(i<3?'Customise':'Edit','edit '+i)+btn(active===i?'Selected':'Use build','use '+i,active===i?'primary':'soft')+'</div></section>').join('')}
function editor(){return '<div class="row title"><h2>'+(editing<0?'New build':'Edit build')+'</h2><div class="controls">'+btn('Cancel','cancel','ghost')+btn('Save build','save','primary')+'</div></div><div class="card"><label for="name">Build name</label><div class="field">'+btn(icon(draft.icon)+svg('down'),'icons','','Change icon')+'<input id="name" maxlength="45" placeholder="My build" value="'+esc(draft.name)+'"></div><p>Pick traits below or fill from screenshots. Locked slots are left blank.</p>'+upload()+'</div><div class="card table">'+table(draft.data)+'</div>'+(editing>=3?btn('Delete build','delete','danger'):'')}
function help(){return '<div class="guide"><h1 class="title">How to use</h1>'+[
 ['photo','Choose a screenshot','Select your target build in Scanner. On your phone, tap Choose photos. On PC, paste with Ctrl + V or drop files. Keep the complete card borders and labels visible.'],
 ['scan','Check your results','Green means keep. Red shows the replacement below the current trait. Tap any slot to correct a result or mark it locked. Check the scan before spending currency.'],
 ['build','Make a build','Go to Builds and choose New build. Tap the icon to change it, pick traits or scan a screenshot, then save. Customising a preset creates a copy.'],
 ['paste','Share with friends','Choose Share to copy a CC1 code. Use Import code to bring in a friend’s build from the web or Windows app. Anyone with the code can read the build name.'],
 ['lock','Your privacy','Photos are processed in this tab. Builds and detected traits stay in this browser. Clearing site data removes them. Save your codes to move between devices.'],
 ['help','While playing','Return to this tab and scan again after a reroll. The floating overlay is available in the <a href="https://github.com/MonkieV1/CC-Castle-Defence/releases/latest">Windows app</a>.']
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