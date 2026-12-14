// Same reference samples and anchor geometry as the Windows app.
const refs=(()=>{
 const bytes=Uint8Array.from(atob(patterns),c=>c.charCodeAt(0)),view=new DataView(bytes.buffer);
 let pos=0;function int(){pos+=4;return view.getInt32(pos-4,true)}
 function read(n){pos+=n;return bytes.subarray(pos-n,pos)}
 const out={i:[],o:[],d:[]};
 for(let n=int();n--;){let k=String.fromCharCode(...read(bytes[pos++]));for(let t=int();t--;)out[k[0]].push([+k.slice(1),read(int())])}
 return out
})();
function identify({width:w,height:h,data:p}){
 const result={};
 function sample(x,y,W,H,type='i'){
  let l=w,t=h,r=0,b=0,label=type!='i';
  for(let j=Math.max(0,y|0);j<Math.min(y+H,h);j++)for(let i=Math.max(0,x|0);i<Math.min(x+W,w);i++){
   let q=(j*w+i)*4;
   if(label?p[q]>155&&p[q+1]>130&&p[q+2]>95:Math.max(p[q],p[q+1],p[q+2])>87){
    l=Math.min(l,i);r=Math.max(r,i);t=Math.min(t,j);b=Math.max(b,j)
   }
  }
  if(r-l<3||b-t<4)return -1;
  let nx=label?48:14,ny=label?12:14,v=[Math.min(255,40*(r-l+1)/(b-t+1)|0)],green=0;
  for(let j=0;j<ny;j++)for(let i=0;i<nx;i++){
   let R=0,G=0,B=0;
   for(let a=1;a<6;a+=2)for(let c=1;c<6;c+=2){
    let q=((t+Math.floor((j*6+a)*(b-t+1)/(ny*6)))*w+l+Math.floor((i*6+c)*(r-l+1)/(nx*6)))*4;
    R+=p[q];G+=p[q+1];B+=p[q+2]
   }
   v.push(R/9|0);if(!label){v.push(G/9|0,B/9|0);if(G>765&&G>R*1.45&&G>B*1.3)green++}
  }
  if(green>=14)return 13;
  let best=label?56:47,id=0;
  for(const [k,u] of refs[type]){
   let d=0;for(let i=1;i<v.length;i++)d+=Math.abs(v[i]-u[i]);
   d=d/v.length+Math.abs(v[0]-u[0])*(label?1.5:.45);
   if(d<best){best=d;id=k+1}
  }
  return label?id-1:Math.max(0,id-1)
 }
 function plus(x,y,s){
  let grey=0,n=0;
  for(let j=y-.6*s|0;j<=y+.6*s;j++)for(let i=x-.6*s|0;i<=x+.6*s;i++){
   if(i<0||j<0||i>=w||j>=h)return false;
   let q=(j*w+i)*4,r=p[q];n++;
   if(r>60&&r<155&&p[q+2]>=r&&p[q+2]-r<50&&Math.abs(p[q+1]-r)<25)grey++
  }
  return grey>.09*n&&grey<.62*n
 }
 function lines(teal){
  let list=[];
  for(let y=0;y<h;y++){
   let start=-1;
   for(let x=0;x<=w;x++){
    let q=4*(y*w+x),r=p[q],g=p[q+1],b=p[q+2];
    if(x<w&&(teal?r<102&&g>98&&b>100&&g-r>45&&Math.abs(g-b)<49:Math.max(r,g,b)>115)){
     if(start<0)start=x
    }else if(start>=0){
     if(x-start>=Math.max(48,w/19|0))list.push({x:start,y,n:x-start});start=-1
    }
   }
  }return list
 }
 const runs=lines(true),slots=[0,1,2];
 for(let {x,y,n} of runs){
  if(n<=w*.2||n>=w*.52)continue;
  let s=n/621;if(!plus(x-456*s,y+100*s,38*s))continue;
  for(let idx=2;idx>=0;idx--){
   let top=y-idx*388.5*s;if(top<0||top+955*s>=h)continue;
   let id=sample(x-1262*s,top+758*s,580*s,115*s,'d');if(id<0)continue;
   let row=slots.map(k=>plus(x-456*s,top+(388.5*k+100)*s,38*s)?15:Math.max(0,sample(x-337*s,top+(388.5*k+103)*s,63*s,65*s)));
   if(row.includes(0)&&runs.some(z=>z.y>y&&z.y-y<6&&Math.abs(z.x-x)<6&&z.n>n))continue;
   return {[id]:row}
  }
 }
 for(let a of runs){
  let {x,y,n}=a;if(n<w*.075||n>w*.35)continue;
  let s=n/252,find=(d,e)=>runs.find(z=>Math.abs(z.x-x)<n*.035&&Math.abs(z.n-n)<n*.05&&Math.abs(z.y-y-d*s)<e*s);
  let b=find(389,12),c=find(778,16);if(!b||!c)continue;s=(c.y-y)/777;
  let row=[a,b,c].map(z=>Math.max(0,sample(z.x-705*s,z.y+103*s,63*s,65*s)));
  if(row.some(Boolean))return {[sample(x-1630*s,y+758*s,580*s,115*s,'d')]:row}
 }
 function overview(x,y,s){return slots.map(i=>{
  let k=sample(x+(39+102*i)*s,y-165*s,56*s,60*s);
  return k<0?plus(x+(67+102*i)*s,y-61*s,11*s)?15:0:k
 })}
 let anchor,count=0;
 for(let {x,y,n} of lines(false).reverse()){
  let s=n/339;if(y<290*s||n<w*.08||(n>w*.22&&n<w*.53))continue;
  let id=sample(x+13*s,y-279*s,313*s,43*s,'o');if(id<0||result[id])continue;
  let row=overview(x,y,s);if(!row.some(Boolean))continue;
  result[id]=row;anchor??={x,y,s,id};if(++count===7)break
 }
 if(count>=3)for(let i=0;i<7;i++)if(!result[i]){
  let {x,y,s,id}=anchor; x+=(i-id)*358.4*s;
  if(x>=-3&&x+336*s<=w){let row=overview(x,y,s);if(row.some(v=>v&&v<15))result[i]=row}
 }
 return result
}