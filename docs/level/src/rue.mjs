// La rue des lanternes : reprend la grille validée (docs/art/map/src/lieux.js, d='rue') et écrit game/Assets/_Project/Resources/Maps/RUE.json.
// Usage : node docs/level/src/rue.mjs        (écrit le JSON, puis affiche le plan et les contrôles : accès, équité, fuite avant chute)
// Repère : la planche a z vers la caméra ; Unity a z vers le fond. gz = 12 - z, gx = x + 20, niveau = y + 2 (rue du bas 0 à 3, rue du haut 2 à 5).
import fs from 'node:fs';import path from 'node:path';import {fileURLToPath} from 'node:url';
const W=37,D=26,X0=-20,ZT=12;
const m=x=>Math.round(2.1*Math.sin((x+3)/5.2)),h=x=>x<-11?0:x<-2?1:x<7?2:3,sec=h;
const C=Array.from({length:W*D},()=>({k:'.',zone:-1})),inn=(x,z)=>x>=X0&&x<X0+W&&ZT-z>=0&&ZT-z<D;
const at=(x,z)=>inn(x,z)?C[(ZT-z)*W+x-X0]:null,put=(x,z,o)=>{const c=at(x,z);if(!c)throw Error('hors grille '+x+','+z);Object.assign(c,o)};
// rues : zones 0 à 3 = rue du bas, 4 à 7 = rue du haut (d'ouest en est)
for(let x=X0;x<X0+W;x++){const b=m(x);for(let z=b-11;z<b;z++)if(inn(x,z))put(x,z,{k:'floor',l:h(x)+2,zone:4+sec(x)});for(let z=b;z<=b+10;z++)if(inn(x,z))put(x,z,{k:'floor',l:h(x),zone:sec(x)})}
// maisons creuses, murs cassables, toit. Porte de 2 cases côté rue : on peut toujours ressortir.
const roofs=[];
const house=(x0,x1,z0,l,ht,zone,tint,paint,door)=>{const z1=z0+3,up=zone>=4;
 for(let x=x0;x<=x1;x++){for(let z=z0-3;z<z0;z++){const c=at(x,z);if(!c)continue;if(up)Object.assign(c,{k:'.',l:0,zone:-1});else if(c.k==='floor'&&c.zone<4)Object.assign(c,{l:l+2,zone:zone+4})}
  for(let z=z0;z<=z1;z++){const w=x===x0||x===x1||z===z0||z===z1,o=z===z1&&door.includes(x);put(x,z,w&&!o?{k:'wall',l,h:ht,d:1,look:paint,zone}:{k:'floor',l,look:'wood',zone})}}
 roofs.push({x0:x0-X0,x1:x1-X0,z0:ZT-z1,z1:ZT-z0,y:l+ht,rise:ht>2?1.5:1.05,tint})};
const mid=(a,b)=>m((a+b)>>1);
house(-19,-14,mid(-19,-14)-11,2,3,4,0,'plaster',[-17,-16]);house(-10,-5,mid(-10,-5)-11,3,3,5,1,'plaster2',[-7,-6]);house(-1,3,mid(-1,3)-11,4,4,6,2,'plaster',[1,2]);house(4,6,mid(4,6)-11,4,3,6,0,'plaster2',[5]);house(8,14,mid(8,14)-11,5,3,7,1,'plaster',[10,11]);
house(-19,-14,mid(-19,-14),0,2,0,2,'plaster2',[-16,-15]);house(-10,-5,mid(-10,-5),1,2,1,0,'plaster',[-8,-7]);house(-1,4,mid(-1,4),2,2,2,1,'plaster2',[1,2]);house(8,14,mid(8,14),3,2,3,2,'plaster',[11,12]);
// rampes : 2 cases pour 1 m dans les rues, 4 cases pour 2 m entre les rues (26 degrés partout)
for(const i of[-12,-3,6]){for(let j=0;j<4;j++)for(let s=0;s<2;s++){for(const[z,l,zone]of[[m(i)-5+j,h(i)+2,4+sec(i)],[m(i)+6+j,h(i),sec(i)]])put(i-1+s,z,{k:'ramp',l,r:'+x',a:s*.5,b:s*.5+.5,zone})}
 for(const x of[i-1,i])for(let s=0;s<4;s++)put(x,m(i)+3-s,{k:'ramp',l:h(x),r:'+z',a:s*.5,b:s*.5+.5,zone:sec(x)})}
// entre l'escalier et le haut de la rue, pas de marche cachée : la case d'arrivée est au niveau de la rue du haut
// caisses cassables (1 m), cloches de bronze (2 x 2, 1,6 m, renvoient les sorts)
for(const[x,o,w]of[[-7,-2,1],[1,-2,1],[11,-2,2],[-17,-2,1],[-18,9,2],[-9,9,1],[1,9,2],[10,9,1],[14,7,1],[-6,7,1]])for(let i=0;i<w;i++){const c=at(x+i,m(x)+o);if(c.k!=='floor')throw Error('caisse '+x);Object.assign(c,{k:'cover',h:1,d:1,look:'crate'})}
for(const[x,z]of[[-10,m(-10)-7],[12,m(12)-5],[0,m(0)+5],[-20,m(-19)+5]])for(let i=0;i<2;i++)for(let j=0;j<2;j++){const c=at(x+i,z+j);if(c.k!=='floor'||c.l!==at(x,z).l)throw Error('cloche '+x);Object.assign(c,{k:'wall',h:1.6,bo:1,look:'bell'})}
// départs : [x, z, regard]
const S=[[-8,m(-8)+6],[3,m(3)-4],[8,m(8)+6],[-15,m(-15)-4]];
const spawns=S.map(([x,z],slot)=>{const c=at(x,z);if(c.k!=='floor')throw Error('départ '+slot+' '+c.k);return{slot,x:x-X0,z:ZT-z}});
const cx=W/2,cz=D/2;for(const s of spawns)s.yawDegrees=Math.round((Math.atan2(cx-s.x-.5,cz-s.z-.5)*180/Math.PI+360)%360);
// décor sans collision
const decor={garlands:[-16.5,-8.5,0,8.5,13].map(x=>{const i=Math.round(x),b=m(i),y=h(i)+5.3;return{x0:x-.6-X0,y0:y,z0:ZT+1-(b-7.2),x1:x+.7-X0,y1:y-1.1,z1:ZT+1-(b+.4),zone:4+sec(i)}}),
 lamps:[-18,-10,-1,8,15].map(x=>({x:x+.5-X0,y:h(x),z:ZT+1-(m(x)+10.4),zone:sec(x)}))};

// légende et grilles
const chars='0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ#@&%$',legend={'.':{kind:'void'}},key=new Map();let n=0;
const ch=c=>{if(c.k==='.')return'.';const o=c.k==='floor'?{kind:'floor',level:c.l}:c.k==='ramp'?{kind:'ramp',level:c.l,rises:c.r,from:c.a,to:c.b}:{kind:c.k,level:c.l,height:c.h,bounces:!!c.bo,destructible:!!c.d};if(c.look)o.look=c.look;const k=JSON.stringify(o);if(!key.has(k)){key.set(k,chars[n]);legend[chars[n++]]=o}return key.get(k)};
const rows=f=>Array.from({length:D},(_,z)=>Array.from({length:W},(_,x)=>f(C[z*W+x])).join(''));
const order=[3,0,1,2,4,7,5],LEAD=3;
const map={formatVersion:2,id:'rue',name:'La rue des lanternes',view:'lanterns',width:W,depth:D,cameraYawDegrees:-14,cameraPitchDegrees:50,cameraFov:28,legend,grid:rows(ch),spawns,allowedEvents:[],roofs,decor,
 suddenDeath:{zones:rows(c=>c.zone<0?'.':''+c.zone),collapseRings:order,intervalSeconds:5,announceSeconds:LEAD}};

// ---- contrôles (règles du jeu : on monte de 0,4 m au plus, on descend librement)
const gone=new Set(),I=(x,z)=>z*W+x,ok=c=>c&&!gone.has(c.zone)&&(c.k==='floor'||c.k==='ramp');
const edge=(c,dx,dz)=>c.k!=='ramp'?c.l:c.l+(c.r==='+x'?(dx?(dx>0?c.b:c.a):(c.a+c.b)/2):(dz?(dz>0?c.b:c.a):(c.a+c.b)/2));
const step=(x,z,dx,dz)=>{const a=C[I(x,z)],X=x+dx,Z=z+dz;if(x<0||z<0||x>=W||z>=D||!ok(a))return false;if(X<0||Z<0||X>=W||Z>=D)return false;const b=C[I(X,Z)];return ok(b)&&edge(b,-dx,-dz)<=edge(a,dx,dz)+.4};
const dist=(sx,sz,back=false)=>{const d=new Float64Array(W*D).fill(Infinity),Q=[[0,sx,sz]];d[I(sx,sz)]=0;while(Q.length){Q.sort((a,b)=>a[0]-b[0]);const[q,x,z]=Q.shift();if(q>d[I(x,z)])continue;for(const[dx,dz]of[[1,0],[-1,0],[0,1],[0,-1],[1,1],[1,-1],[-1,1],[-1,-1]]){const X=x+dx,Z=z+dz,go=(a,b,c,e)=>back?step(a+c,b+e,-c,-e):step(a,b,c,e);if(dx&&dz?!(go(x,z,dx,0)&&go(X,z,0,dz)&&go(x,z,0,dz)&&go(x,Z,dx,0)):!go(x,z,dx,dz))continue;if(X<0||Z<0||X>=W||Z>=D)continue;const k=q+Math.hypot(dx,dz);if(k<d[I(X,Z)]-1e-9){d[I(X,Z)]=k;Q.push([k,X,Z])}}}return d};
const walk=C.flatMap((c,i)=>ok(c)?[i]:[]),out=[];
const s0=spawns[0],from=dist(s0.x,s0.z),to=dist(s0.x,s0.z,true);
const no=walk.filter(i=>from[i]===Infinity||to[i]===Infinity);
out.push(`surface ${C.filter(c=>c.zone>=0).length} m², praticable ${walk.length}, cases isolées ou sans sortie : ${no.length} ${no.map(i=>`(${i%W},${i/W|0})`).join(' ')}`);
const P=spawns.map(a=>{const d=dist(a.x,a.z);return spawns.map(b=>d[I(b.x,b.z)])});
P.forEach((r,i)=>out.push(`départ ${i} (${spawns[i].x},${spawns[i].z}) : trajets ${r.map(v=>v.toFixed(0)).join(' ')} m, moyenne ${(r.reduce((a,b)=>a+b)/3).toFixed(1)}, plus proche ${Math.min(...r.filter((_,j)=>j!==i)).toFixed(0)}`));
// fuite : de chaque case d'une zone annoncée, distance jusqu'à une case qui reste debout
const dead=new Set();for(const z of order){dead.add(z);let worst=0,wx='';for(const i of walk){if(C[i].zone!==z)continue;const d=dist(i%W,i/W|0);let b=Infinity;for(const j of walk)if(!dead.has(C[j].zone))b=Math.min(b,d[j]);if(b>worst){worst=b;wx=`(${i%W},${i/W|0})`}}out.push(`zone ${z} : fuite la plus longue ${worst.toFixed(1)} m, ${(worst/6).toFixed(1)} s à 6 m/s ${wx}`);if(worst/6>LEAD)out.push("  TROP LONG");gone.add(z)}
const here=path.dirname(fileURLToPath(import.meta.url)),file=path.join(here,'../../../game/Assets/_Project/Resources/Maps/RUE.json');
fs.writeFileSync(file,JSON.stringify(map,null,1)+'\n');
const pic=c=>c.k==='.'?'.':c.k==='floor'?(c.look?'_':c.l):c.k==='ramp'?(c.r==='+x'?'>':'^'):c.look==='bell'?'B':c.look==='crate'?'c':'#';
const plan=rows(pic).map(r=>r.split(''));for(const s of spawns)plan[s.z][s.x]='JKLM'[s.slot];
console.log(plan.reverse().map(r=>r.join('')).join('\n'));console.log(out.join('\n'));console.log('légende',n);
