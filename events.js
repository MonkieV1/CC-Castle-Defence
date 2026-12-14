function options(list,action){return '<div class="grid">'+list.map(i=>btn(icon(i)+(i?traits[i]:'Clear slot'),action+' '+i)).join('')+'</div>'}
function confirmAction(title,msg,action,label){modal(title,'<p>'+msg+'</p>'+btn(label,action,'danger wide')+btn('Cancel','close','wide'))}
async function action(str){
 let [a,...n]=str.split(' '),[i,k,v]=n.map(Number);
 if(busy&&a!=='close')return;
 switch(a){
 case 'focus':focusTrait=i;render();return;
 case 'close':dlg.close();return;
 case 'nav':if(draft)return confirmAction('Leave editor?','Your unsaved changes will be lost.','leave '+i,'Discard changes');go(i);return;
 case 'leave':dlg.close();go(i);return;
 case 'target':return modal('Target build',visibleBuilds((b,j)=>btn(icon(b.icon)+esc(b.name)+(active===j?' ✓':''),'use '+j,'wide '+(active===j?'soft':'')))+btn('Manage builds','leave 1','wide ghost'));
 case 'use':focusTrait=0;active=i;dlg.close();save();go(0);return;
 case 'trait':return modal(slots[i]+' · Trait '+(k+1),options(Array.from({length:draft?15:16},(_,j)=>j).filter(t=>!t||t===15||!(draft?draft.data:loadout)[i].some((x,j)=>j!==k&&x===t)),'set '+i+' '+k));
 case 'set':if(v>0&&v<15&&(draft?draft.data:loadout)[i].some((x,j)=>j!==k&&x===v))return notify('Already on this attachment.');if(!draft)scanWarning='';(draft?draft.data:loadout)[i][k]=v;if(!draft&&!loadout[i].includes(0))review.delete(i);break;
 case 'clear':return confirmAction('Clear loadout?','Your saved builds will stay here.','reset','Clear all traits');
 case 'reset':focusTrait=0;scanWarning='';loadout=blank();review.clear();break;
 case 'new':draft={name:'',icon:1,farm:false,data:blank()};editing=-1;break;
 case 'edit':draft=JSON.parse(JSON.stringify(builds[i]));editing=i<defaults.length?-1:i;if(i<defaults.length)draft.name+=' copy';break;
 case 'cancel':return go(1);
 case 'icons':return modal('Choose an icon',options(traits.slice(1,15).map((_,j)=>j+1),'icon'));
 case 'icon':draft.icon=i;break;
 case 'save':
 draft.name=draft.name.trim();
 if(!valid(draft.name))return notify('Enter a name without the | character.');
 if(!draft.data.flat().some(Boolean))return notify('Add at least one trait.');
 if(builds.some((b,j)=>j!==editing&&b.name.toLowerCase()===draft.name.toLowerCase()))return notify('Choose a different build name.');
 if(String(draft.data.flat())!==String(defaults[1].data.flat()))draft.farm=false;
 active=editing<0?builds.length:editing;builds[active]=draft;draft=null;window.scrollTo(0,0);break;
 case 'delete':return confirmAction('Delete build?','This removes the saved build from this browser.','remove','Delete build');
 case 'remove':if(editing<defaults.length)return;builds.splice(editing,1);if(active===editing)active=0;else if(active>editing)active--;draft=null;break;
 case 'share':{
 let code=await encode(builds[i]);modal('Share build','<p>'+esc(builds[i].name)+'</p><textarea aria-label="Build code" id="code" class="wide" readonly>'+code+'</textarea>'+btn('Copy code','copy','wide primary'));return}
 case 'copy':$('#code').select();try{await navigator.clipboard.writeText($('#code').value);dlg.close();notify('Build code copied')}catch{$('#code').before('Select the code and choose Copy.')}return;
 case 'import':modal('Import build','<textarea aria-label="Build code" id="code" class="wide" placeholder="Paste a CC1- code"></textarea><p id="error"></p>'+btn('Import build','read','wide primary'));return;
 case 'read':try{
 focusTrait=0;
 let b=await decode($('#code').value.trim()),name=b.name,j=2;
 // Reopen a previously imported layout without making a numbered duplicate.
 const existing=builds.findIndex(t=>t.icon===b.icon&&!!t.farm===b.farm&&
   (t.name===name||t.importName===name||(t===defaults[2]&&name==='Max boss damage'))&&String(t.data.flat())===String(b.data.flat()));
 if(existing>=0){active=existing;dlg.close();save();go(0);return}
 if(builds.some(t=>t.name===name))b.importName=name;
 while(builds.some(t=>t.name===b.name))b.name=name.slice(0,36)+' '+j++;
 active=builds.push(b)-1;dlg.close();save();go(0);return
 }catch{$('#error').textContent='Check that you copied the whole CC1 code.';return}break;
 case 'upload':$('#files').click();return;
 case 'paste':try{for(let entry of await navigator.clipboard.read()){let type=entry.types.find(t=>t.startsWith('image/'));if(type)return scanFiles([await entry.getType(type)])}}catch{}return notify('Use Choose photos or paste a screenshot with Ctrl + V.');
 }
 dlg.close();save();render()
}
async function pixels(file){
 if(!file.type.startsWith('image/'))throw Error();
 let img=new Image(),url=URL.createObjectURL(file);
 try{img.src=url;await img.decode();let c=document.createElement('canvas'),w=img.naturalWidth,h=img.naturalHeight,scale=Math.min(1,3600/Math.max(w,h));
 c.width=Math.round(w*scale);c.height=Math.round(h*scale);let ctx=c.getContext('2d',{willReadFrequently:true});ctx.drawImage(img,0,0,c.width,c.height);
 let result=identify(ctx.getImageData(0,0,c.width,c.height));c.width=c.height=1;return result
 }finally{URL.revokeObjectURL(url)}
}
async function scanFiles(files){
 if(busy||dlg.open||page===2||page===1&&!draft||!files.length)return;
 const before=(draft?draft.data:loadout).map(String);busy=true;let seen=new Set(),failed=0,partial=false;
 try{
 for(let file of files){
 notify('Reading screenshot…');
 try{
 let rows=await pixels(file);
 if(rows[-1]){
 let row=rows[-1];delete rows[-1];
 modal('Which attachment?',slots.map((s,i)=>'<button class="wide" data-slot="'+i+'">'+part(i)+s+'</button>').join(''));
 dlg.returnValue='';await new Promise(resolve=>dlg.addEventListener('close',resolve,{once:true}));if(dlg.returnValue)rows[dlg.returnValue]=row
 }
 if(!Object.keys(rows).length)failed++;
 for(let [idx,row] of Object.entries(rows)){
 let i=+idx;if(!slots[i])continue;
 row=checkRow(row);if(row.includes(0))partial=true;
 if(draft)draft.data[i]=row.map(v=>v===15?0:v);
 else{loadout[i]=row;review.delete(i);if(row.includes(0))review.add(i)}
 seen.add(i)
 }
 }catch{failed++}
 }
 if(!draft)scanWarning=(failed||!seen.size)?'Some screenshots failed. Scan again before spending tokens.':seen.size<7&&loadout.flat().every(Boolean)?'Only part of this scan was updated. Check the other attachments.':'';
 if(seen.size){save();render();const rows=draft?draft.data:loadout;
 const changed=[...seen].filter(i=>String(rows[i])!==before[i]).length;
 notify(failed?'Some screenshots failed. Check the scan.':partial?'Some traits were unclear. Check the marked slots.':seen.size+' of 7 read. '+(changed?changed+' changed.':'No changes.'))}
 else {if(!draft){save();render()}notify('No cards found. Try a clear full screenshot or tap a slot to enter traits.')}
 }finally{busy=false}
}
document.addEventListener('click',e=>{let b=e.target.closest('button');if(!b)return;if(b.dataset.slot!=null)return dlg.close(b.dataset.slot);if(b.dataset.action)action(b.dataset.action).catch(()=>notify('This feature requires a secure HTTPS connection.'))});
$('#files').onchange=e=>{let files=[...e.target.files];e.target.value='';scanFiles(files)};
document.addEventListener('paste',e=>{if(!dlg.open&&e.clipboardData.files.length){e.preventDefault();scanFiles([...e.clipboardData.files])}});
document.ondragover=e=>{e.preventDefault();$('.hero')?.classList.add('drop')};
document.ondragleave=()=>$('.hero')?.classList.remove('drop');
document.ondrop=e=>{e.preventDefault();$('.hero')?.classList.remove('drop');scanFiles([...e.dataTransfer.files])};
render()