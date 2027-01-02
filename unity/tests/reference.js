// 用網頁版的原始程式產生標準答案（src/index.html 的物理與抽籤），給 C# 比對
const fs=require('fs'),path=require('path'),vm=require('vm');
const src=fs.readFileSync(path.join(__dirname,'../../src/index.html'),'utf8'),cut=(a,b)=>{const i=src.indexOf(a),j=src.indexOf(b,i);if(i<0||j<0)throw Error('找不到 '+a);return src.slice(i,j)};
// 兩邊都改用只含四則運算的三角函數和對數，結果才會逐位元相同
const PI=Math.PI,red=x=>x-Math.floor(x/(2*PI)+.5)*(2*PI),sin=x=>{x=red(x);let t=x,s=x,q=x*x;for(let i=1;i<16;i++){t=-t*q/((2*i)*(2*i+1));s+=t}return s},
at=z=>{z=z/(1+Math.sqrt(1+z*z));z=z/(1+Math.sqrt(1+z*z));let q=z*z,t=z,s=0;for(let i=0;i<24;i++){s+=t/(2*i+1);t=-t*q}return 4*s},
M=Object.create(Math,{sin:{value:sin},cos:{value:x=>sin(x+PI/2)},atan2:{value:(y,x)=>{if(x===0&&y===0)return 0;if(Math.abs(x)>=Math.abs(y)){const a=at(y/x);return x>0?a:y>=0?a+PI:a-PI}return(y>0?PI/2:-PI/2)-at(x/y)}},
 log:{value:x=>{let k=0;while(x<.75){x*=2;k--}while(x>1.5){x/=2;k++}const z=(x-1)/(x+1),q=z*z;let t=z,s=0;for(let i=0;i<24;i++){s+=t/(2*i+1);t*=q}return 2*s+k*0.6931471805599453}},random:{value:()=>R(),writable:true}});
let R=Math.random;
let code=cut('const G=9.81','const $=i=>')+"const q={arc:60,arcL:60,rows:10,cols:15,angle:30,pitch:1.5,nail:2,e:.65,mu:.3,jit:5},g=geom(q),NS=g.m+1,calm={matches:false},TGP=.2;let score=0,n=0,off=0,mv=0,mvT=0,tgP=null,tgNew,sp,wh,bh,box;const LV=[[2],[4],[8],[16]];"
 +cut('const rnd=n=>','const STAGE=')+cut('const STAGE=','const LUCKY=')+cut('const LUCKY=','let level=0')+cut('function light(){','const hint=()')
 +";globalThis.API={launch:(v,o,u,x)=>launch(q,g,v,o.sp,o.wh,u,undefined,o.bh,o.tg,x),rng,draw:(s,a,b)=>{score=s;n=a;off=b;light();return{n,off,mv,tg:tgP,sp,wh,bh,box}},tgt:targetAt}";
if((code.match(/Math\.min\(1,f\)\*\*2/g)||[]).length!==1)throw Error('次方寫法變了');code=code.replace('Math.min(1,f)**2','(Math.min(1,f)*Math.min(1,f))');
const ctx={Math:M,console};vm.createContext(ctx);vm.runInContext(code,ctx);const A=ctx.API,KN=['split','burst','magnet','bump','gold'],PN=[null,'clone','navi','drill'],EN=['nail','split','burst','magnet','bump','gold','chest','worm','out','hole','shield','target','clone','push','thud','fling','click'];
const N=+process.argv[2]||300,hx=v=>{const b=Buffer.alloc(8);b.writeDoubleBE(v);return b.toString('hex')},hl=h=>h.slot>=0?'s'+h.slot:h.r+','+h.j,out=[];
for(let i=0;i<N;i++){const score=[0,2500,6000,10000,20000][i%5],r=A.rng(i+1);R=r;const o=A.draw(score,0,0);
 out.push(['L',o.n,o.off,o.mv,o.tg?o.tg.k+','+hx(o.tg.s)+','+hx(o.tg.t):'-',o.sp.map(s=>KN.indexOf(s.k)+','+s.r+','+s.j).join(';'),o.wh.map(w=>hl(w[0])+'/'+hl(w[1])).join(';'),o.bh.map(hl).join(';'),o.box?o.box.r+','+o.box.j:'-'].join(' '));
 const pw=PN[i%7<4?0:i%7-3],v=1.9+2.1*r(),navi=pw==='navi'?{i:o.off,mv:o.mv,mvT:0}:null,x=A.launch(v,o,r,{box:o.box,pw,navi});
 out.push(['S',hx(x.T),x.balls.length,x.ev.length,x.ev.map(e=>EN.indexOf(e.k)).join(','),hx(x.ev.reduce((a,e)=>a+e.t+(e.x||0)+(e.v||0),0))].join(' '));
 for(const b of x.balls){let s=0;for(const p of b.p)s+=p;out.push(['B',b.p.length,hx(s),hx(b.x),hx(b.y),b.bin,b.lane?1:0,b.gold?1:0,b.t1<Infinity?hx(b.t1):'-',b.fin===null?'-':hx(b.fin)].join(' '))}}
console.log(out.join('\n'));
