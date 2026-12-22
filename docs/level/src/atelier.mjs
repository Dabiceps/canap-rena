// Outils communs aux générateurs de maps (voir maps.mjs) : grille, rampes, départs, contrôles, écriture du JSON.
// Repère des planches : x à droite, z VERS la caméra. L'écriture retourne z (Unity : z vers le fond).
import fs from 'node:fs';import path from 'node:path';import {fileURLToPath} from 'node:url';
const L=(a,b,t)=>a+(b-a)*t,h3=(x,y,z)=>{const s=Math.sin(x*12.99+y*78.23+z*37.7)*43758.5;return s-Math.floor(s)};
export const n3=(x,y,z)=>{const i=Math.floor(x),j=Math.floor(y),k=Math.floor(z);let f=x-i,g=y-j,h=z-k;f=f*f*(3-2*f);g=g*g*(3-2*g);h=h*h*(3-2*h);return L(L(L(h3(i,j,k),h3(i+1,j,k),f),L(h3(i,j+1,k),h3(i+1,j+1,k),f),g),L(L(h3(i,j,k+1),h3(i+1,j,k+1),f),L(h3(i,j+1,k+1),h3(i+1,j+1,k+1),f),g),h)};
export const cl=(x,a=0,b=1)=>Math.max(a,Math.min(b,x));
const R=36,N=2*R,N4=[[1,0],[-1,0],[0,1],[0,-1]];

export class Grille{
 constructor(){this.C=Array.from({length:N*N},()=>({k:'.',zone:-1}));this.decor=[];this.notes=[]}
 at(x,z){return x<-R||z<-R||x>=R||z>=R?null:this.C[(z+R)*N+x+R]}
 cell(X,Z){return this.at(Math.floor(X),Math.floor(Z))}
 set(x,z,o){const c=this.at(x,z);if(!c)throw Error('hors grille '+x+','+z);for(const k in c)delete c[k];Object.assign(c,{zone:-1},o);return c}
 each(f){for(let z=-R;z<R;z++)for(let x=-R;x<R;x++)f(this.at(x,z),x,z,x+.5,z+.5)}
 floor(x,z,l,look){return this.set(x,z,{k:'floor',l,look})}
 // bloc plein posé au niveau l, haut de h. d : cassable. bo : renvoie les sorts
 wall(x,z,l,h,look,{d=false,bo=false}={}){return this.set(x,z,{k:'wall',l,h,look,d,bo})}
 // objet posé sur un sol plat : w x p cases, le coin en (x,z)
 pose(x,z,w,p,h,look,o){const f=[];for(let i=0;i<w;i++)for(let j=0;j<p;j++){const c=this.at(x+i,z+j);if(!c||c.k!=='floor'||f.length&&f[0].l!==c.l)return false;f.push(c);if(!o?.libre&&N4.some(([a,b])=>(q=>q.k==='wall'&&q.d&&q.creuse)(this.at(x+i+a,z+j+b))))return false}for(const c of f)Object.assign(c,{k:'wall',h,look,sol:c.look,d:!!o?.d,bo:!!o?.bo});return true}
 // rampe : (x,z) = case du pied la plus petite, dir [dx,dz] du bas vers le haut, w cases de front. Aplanit 1 case au pied et 1 en haut, puis comble jusqu'au sol voisin.
 rampe(x,z,dir,w,l,rise=1,len=2*rise,look){const[a,b]=dir,s=[Math.abs(b),Math.abs(a)];
  for(let j=0;j<w;j++){const px=x+s[0]*j,pz=z+s[1]*j;for(let i=0;i<len;i++)this.set(px+a*i,pz+b*i,{k:'ramp',l,dir,a:i*rise/len,b:(i+1)*rise/len,look});
   for(const[o,q,lv]of[[len,1,l+rise],[-1,-1,l]])for(let i=0;i<4;i++){const cx=px+a*(o+q*i),cz=pz+b*(o+q*i),c=this.at(cx,cz);if(i&&(c.k==='floor'&&c.l===lv))break;if(i&&c.k==='.')break;this.floor(cx,cz,lv,c.k==='floor'?c.look:look);this.at(cx,cz).fixe=true}}}
 // cherche la meilleure place pour monter sur ce morceau (cases S, de niveau l+1) depuis un sol de niveau l
 monte(S,l,w,loin=[]){let best=null;const has=new Set(S.map(([x,z])=>x+','+z)),low=(x,z)=>{const c=this.at(x,z);return c&&c.k==='floor'&&c.l===l&&!c.fixe};
  for(const[x,z]of S)for(const[a,b]of N4){const s=[Math.abs(b),Math.abs(a)];let ok=true;for(let j=0;j<w&&ok;j++){const X=x+s[0]*j,Z=z+s[1]*j;ok=has.has(X+','+Z)&&has.has((X+a)+','+(Z+b))&&low(X-a,Z-b)&&low(X-2*a,Z-2*b)&&low(X-3*a,Z-3*b)}
   if(!ok)continue;const p=[x+s[0]*(w-1)/2,z+s[1]*(w-1)/2],d=Math.min(99,...loin.map(q=>Math.hypot(q[0]-p[0],q[1]-p[1]))),score=d+.01*n3(x*7.3,1,z*7.3);if(!best||score>best.score)best={score,d,x:x-2*a,z:z-2*b,dir:[a,b],p}}
  return best}
 // morceaux de cases voisines qui passent le test
 morceaux(f){const seen=new Set(),out=[];this.each((c,x,z)=>{if(seen.has(x+','+z)||!f(c,x,z))return;const S=[],q=[[x,z]];seen.add(x+','+z);while(q.length){const[u,v]=q.pop();S.push([u,v]);for(const[a,b]of N4){const k=(u+a)+','+(v+b),o=this.at(u+a,v+b);if(o&&!seen.has(k)&&f(o,u+a,v+b)){seen.add(k);q.push([u+a,v+b])}}}out.push(S)});return out}
 thing(kind,X,Y,Z,{dx=0,dz=1,size=1,zone=null}={}){const c=this.cell(X,Z);this.decor.push({kind,X,Y,Z,dx,dz,size,zone:zone??(c?c.zone:-1),libre:zone===null})}
}

const DN={'1,0':'+x','-1,0':'-x','0,1':'-z','0,-1':'+z'}; // z retourné

/** Vérifie la map, place les départs s'ils manquent, écrit Resources/Maps/<ID>.json. */
export function finir(g,m){const lead=m.annonce??3;
 // une case de sol coupée du reste de sa zone (derrière un objet) tombe avec sa voisine
 {const seen=new Set();g.each((c,x,z)=>{if(c.k!=='floor'||seen.has(c))return;const S=[c],v=new Map(),q=[[x,z]];seen.add(c);while(q.length){const[a,b]=q.pop();for(const[i,j]of N4){const o=g.at(a+i,b+j);if(!o||o.k==='.'||o.k==='wall')continue;if(o.zone!==c.zone){v.set(o.zone,(v.get(o.zone)??0)+1);continue}if(!seen.has(o)&&o.k==='floor'){seen.add(o);S.push(o);q.push([a+i,b+j])}}}if(S.length<6&&v.size){const w=[...v].sort((a,b)=>b[1]-a[1])[0][0];for(const o of S)o.zone=w}})}
 // cadre
 let x0=99,x1=-99,z0=99,z1=-99;g.each((c,x,z)=>{if(c.k==='.')return;x0=Math.min(x0,x);x1=Math.max(x1,x);z0=Math.min(z0,z);z1=Math.max(z1,z)});
 const W=x1-x0+1,D=z1-z0+1,C=[];for(let z=z1;z>=z0;z--)for(let x=x0;x<=x1;x++)C.push(g.at(x,z));
 const I=(x,z)=>z*W+x,gone=new Set();let casse=false;
 const alive=c=>c&&c.k!=='.'&&!gone.has(c.zone),solid=c=>c.k==='wall'&&!(casse&&c.d);
 const top=c=>c.k==='ramp'?0:solid(c)?c.l+c.h:c.l; // un bloc se marche dessus
 const edge=(c,dx,dz)=>{if(c.k!=='ramp')return top(c);const a=c.dir[0],b=-c.dir[1],s=dx*a+dz*b;return c.l+(s>0?c.b:s<0?c.a:(c.a+c.b)/2)};
 const step=(x,z,dx,dz)=>{const X=x+dx,Z=z+dz;if(x<0||z<0||x>=W||z>=D||X<0||Z<0||X>=W||Z>=D)return false;const a=C[I(x,z)],b=C[I(X,Z)];return alive(a)&&alive(b)&&edge(b,-dx,-dz)<=edge(a,dx,dz)+.4};
 const dist=(src,back=false)=>{const d=new Float64Array(W*D).fill(Infinity),B=[];const push=(q,i)=>{const k=Math.round(q*4);(B[k]??=[]).push([q,i])};for(const i of src){d[i]=0;push(0,i)}
  for(let k=0;k<B.length;k++)for(let n=0;B[k]&&n<B[k].length;n++){const[q,i]=B[k][n];if(q>d[i])continue;const x=i%W,z=i/W|0,go=(a,b,c,e)=>back?step(a+c,b+e,-c,-e):step(a,b,c,e);
   for(const[dx,dz]of[[1,0],[-1,0],[0,1],[0,-1],[1,1],[1,-1],[-1,1],[-1,-1]]){if(dx&&dz?!(go(x,z,dx,0)&&go(x+dx,z,0,dz)&&go(x,z,0,dz)&&go(x,z+dz,dx,0)):!go(x,z,dx,dz))continue;const j=I(x+dx,z+dz),w=q+Math.hypot(dx,dz);if(w<d[j]-1e-9){d[j]=w;push(w,j)}}}
  return d};
 const err=[],out=[...g.notes],name=i=>`(${i%W},${i/W|0})`,flat=i=>alive(C[i])&&(C[i].k==='floor'||C[i].k==='ramp');
 const all=C.map((_,i)=>i),sols=all.filter(flat);
 // 1. tout le sol est relié dans les deux sens, et rien de ce qu'on atteint (dessus de bloc compris) n'est un piège
 const lien=(quoi,apres)=>{const s=all.filter(flat),o=s.reduce((b,i)=>b??i,null);let best=null;for(let t=0;t<s.length;t+=Math.max(1,s.length>>3)){const f=dist([s[t]]),b=dist([s[t]],true),n=s.filter(i=>f[i]<1e9&&b[i]<1e9).length;if(!best||n>best.n)best={n,f,b}}
  const no=s.filter(i=>best.f[i]===Infinity||best.b[i]===Infinity),trap=all.filter(i=>alive(C[i])&&best.f[i]<1e9&&best.b[i]===Infinity);const loin=apres?no.filter(i=>best.f[i]===Infinity&&best.b[i]===Infinity):no;if(loin.length)err.push(`${quoi} : ${loin.length} cases isolées ${loin.slice(0,12).map(name).join(' ')}`);else if(no.length&&!trap.length)out.push(`  (${quoi}, ${no.length} m² de hauteur sans rampe)`);if(trap.length)err.push(`${quoi} : ${trap.length} pièges ${trap.slice(0,12).map(name).join(' ')}`);return best};
 const M=lien('sol'),reach=M.f;
 casse=true;lien('tout cassé');casse=false;
 // 2. un bloc sur lequel on peut marcher, une fois cassé, donne sur un sol de sa base : jamais de trou fermé
 for(const i of all){const c=C[i];if(c.k!=='wall'||!c.d||reach[i]===Infinity)continue;const x=i%W,z=i/W|0;if(!N4.some(([a,b])=>x+a>=0&&z+b>=0&&x+a<W&&z+b<D&&(o=>o.k==='floor'&&o.l===c.l||o.k==='ramp'&&o.l===c.l&&o.a===0)(C[I(x+a,z+b)])))err.push('trou fermé si on casse '+name(i)+' '+c.look)}
 // 3. départs : loin les uns des autres, à égalité, à 2 cases du vide, sans rien contre soi
 const near=(i,r,f)=>{const x=i%W,z=i/W|0;for(let b=-r;b<=r;b++)for(let a=-r;a<=r;a++){const X=x+a,Z=z+b;if(f(X<0||Z<0||X>=W||Z>=D?{k:'.'}:C[I(X,Z)]))return true}return false};
 let S;{const k=sols.filter(i=>C[i].k==='floor'&&!near(i,2,c=>c.k==='.')&&!near(i,1,c=>c.k!=='floor'||c.l!==C[i].l)&&(!m.depart||m.depart(C[i]))),sel=[];for(const i of k)if(k.length<260||(i%W+(i/W|0)*3)%3===0)sel.push(i);
  const dd=new Map(sel.map(i=>[i,dist([i])])),pair=(a,b)=>(dd.get(a)[b]+dd.get(b)[a])/2;let s=7,best=null;const rnd=()=>(s=(s*16807)%2147483647)/2147483647;
  const score=q=>{const mean=q.map(a=>q.reduce((t,b)=>t+(a===b?0:pair(a,b)),0)/3),min=q.map(a=>Math.min(...q.filter(b=>b!==a).map(b=>pair(a,b))));return Math.min(...min)-.9*(Math.max(...mean)-Math.min(...mean))-.9*(Math.max(...min)-Math.min(...min))};
  for(let t=0;t<60;t++){let q=[0,1,2,3].map(()=>sel[rnd()*sel.length|0]),v=score(q);for(let u=0;u<1500;u++){const p=[...q];p[rnd()*4|0]=sel[rnd()*sel.length|0];if(new Set(p).size<4)continue;const w=score(p);if(w>v){v=w;q=p}}if(!best||v>best.v)best={v,q}}
  S=best.q}
 const cx=W/2,cz=D/2,spawns=S.map((i,slot)=>{const x=i%W,z=i/W|0;return{slot,x,z,yawDegrees:Math.round((Math.atan2(cx-x-.5,cz-z-.5)*180/Math.PI+360)%360)}});
 const P=S.map(a=>{const d=dist([a]),e=dist([a],true);return S.map(b=>(d[b]+e[b])/2)});P.forEach((r,i)=>out.push(`départ ${i} ${name(S[i])} niveau ${C[S[i]].l} : trajets ${r.map(v=>v.toFixed(0)).join(' ')} m, moyenne ${(r.reduce((a,b)=>a+b)/3).toFixed(1)}, plus proche ${Math.min(...r.filter((_,j)=>j!==i)).toFixed(0)}`));
 // 4. mort subite : on a le temps de sortir de chaque zone, et ce qui reste tient ensemble
 const zones=[...new Set(C.filter(c=>c.k!=='.').map(c=>c.zone))].sort((a,b)=>a-b),reste=zones.filter(z=>!m.ordre.includes(z));if(zones.includes(-1))err.push('cases sans zone');if(!reste.length)err.push('rien ne reste');
 const dead=new Set();for(const z of m.ordre){dead.add(z);const safe=all.filter(i=>flat(i)&&!dead.has(C[i].zone)),d=dist(safe,true);let worst=0,w=0;for(const i of all)if(alive(C[i])&&C[i].zone===z&&reach[i]<1e9&&d[i]>worst){worst=d[i];w=i}out.push(`zone ${z} : ${all.filter(i=>C[i].zone===z).length} m², fuite ${worst.toFixed(1)} m, ${(worst/6).toFixed(1)} s ${name(w)}`);if(worst/6>lead-.2)err.push(`zone ${z} : fuite trop longue ${name(w)}`);gone.add(z);lien('après la zone '+z,true)}
 out.push(`reste : ${all.filter(flat).length} m²`);gone.clear();
 // JSON
 const chars='0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ#@&%$!*+,-/:;<=>?^_|~',legend={'.':{kind:'void'}},key=new Map();let n=0;
 const r3=v=>Math.round(v*1000)/1000;
 const ch=c=>{if(c.k==='.')return'.';const o=c.k==='floor'?{kind:'floor',level:c.l}:c.k==='ramp'?{kind:'ramp',level:c.l,rises:DN[c.dir.join()],from:r3(c.a),to:r3(c.b)}:{kind:c.d?'cover':'wall',level:c.l,height:c.h,bounces:!!c.bo,destructible:!!c.d};if(c.look)o.look=c.look;if(c.sol)o.ground=c.sol;const k=JSON.stringify(o);if(!key.has(k)){if(n>=chars.length)throw Error('légende pleine');key.set(k,chars[n]);legend[chars[n++]]=o}return key.get(k)};
 const rows=f=>Array.from({length:D},(_,z)=>Array.from({length:W},(_,x)=>f(C[I(x,z)])).join(''));
 const things=g.decor.map(t=>({kind:t.kind,x:r3(t.X-x0),y:r3(t.Y),z:r3(z1+1-t.Z),yawDegrees:Math.round(Math.atan2(t.dx,-t.dz)*180/Math.PI),size:r3(t.size),zone:t.libre?(o=>o?o.zone:t.zone)(g.cell(t.X,t.Z)):t.zone}));for(const t of things)if(t.zone<0)err.push('décor sans zone '+t.kind);
 const inter=Math.min(5,Math.floor(10*(34-lead)/(m.ordre.length-1))/10); // tout est tombé à 84 s : le round est coupé à 90
 if(inter<lead)err.push("deux zones tremblent en même temps");
 const id=m.id.toUpperCase(),map={formatVersion:2,id:m.id,name:m.nom,view:m.vue,width:W,depth:D,cameraYawDegrees:m.yaw,cameraPitchDegrees:50,cameraFov:28,originX:-x0,originZ:z1+1,legend,grid:rows(ch),spawns,allowedEvents:[],decor:{things},
  suddenDeath:{zones:rows(c=>c.zone<0||c.k==='.'?'.':''+c.zone),collapseRings:m.ordre,intervalSeconds:inter,announceSeconds:lead}};
 const here=path.dirname(fileURLToPath(import.meta.url));fs.writeFileSync(path.join(here,`../../../game/Assets/_Project/Resources/Maps/${id}.json`),JSON.stringify(map,null,1)+'\n');
 const pic=c=>c.k==='.'?' ':c.k==='floor'?''+c.l:c.k==='ramp'?{'+x':'>','-x':'<','+z':'^','-z':'v'}[DN[c.dir.join()]]:c.bo?'B':c.d?(c.h>1?'#':'x'):'H',plan=rows(pic).map(r=>r.split(''));for(const s of spawns)plan[s.z][s.x]='JKLM'[s.slot];
 console.log(`== ${id} ${W} x ${D}, ${C.filter(c=>c.k!=='.').length} m², sol ${sols.length}, cassable ${C.filter(c=>c.d).length}, légende ${n}`);if(process.argv.includes('-v'))console.log(plan.reverse().map(r=>r.join('')).join('\n'));console.log(out.join('\n'));
 if(err.length){console.log('ERREURS\n'+err.join('\n'));process.exitCode=1}}
