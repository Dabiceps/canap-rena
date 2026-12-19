// v2 : une seule base (homme / femme), et des pièces qui se combinent : coiffure, tenue, relique (morceau d'arène en lévitation), couleur.
import {T,V,mix,sst,eul,cap,ell,box,ring,squash,sheet,blade,tube,align,field,Char} from './kit.js';
import {body,trim} from './persos.js';
const GM={hy:1.09,sh:1.6,hd:1.855,w:.235,hw:.092,r:.9,b:.95,R:.138},GF={hy:1.08,sh:1.55,hd:1.795,w:.178,hw:.098,r:.79,b:.79,R:.136};
const INK='#231a2e',CREAM='#f3e6cf',NIGHT='#34304a',NIGHT2='#48425f',STONE='#5f5872';
const gl={glow:1};
// tissu avec liseré : paint reçoit (u,v)
export function cloth(C,f,nu,nv,c,{th=.014,edge=.05,trimc=CREAM,sides='b',col}={}){const W=nu+1,N=W*(nv+1);let i=0;C.geo(sheet(f,nu,nv,th),c,{paint:()=>{const j=i++%N,u=(j%W)/nu,v=Math.floor(j/W)/nv;if(sides.includes('b')&&v>1-edge||sides.includes('l')&&u<edge*.9||sides.includes('r')&&u>1-edge*.9)return[trimc];return col?col(u,v):[c]}})}
// trait de lumière posé sur une nappe
function rune(C,f,uv,r=.0105,off=.018){const p=uv.map(([u,v])=>{const e=.01,a=f(Math.min(1,u+e),v).sub(f(Math.max(0,u-e),v)),b=f(u,Math.min(1,v+e)).sub(f(u,Math.max(0,v-e))),n=a.cross(b).normalize();return f(u,v).addScaledVector(n,off)});for(let i=0;i<p.length-1;i++){C.geo(new T.CapsuleGeometry(r,p[i].distanceTo(p[i+1]),3,6),'PL',{...gl,noLine:1,mat:align(p[i].clone().lerp(p[i+1],.5),p[i+1].clone().sub(p[i]))})}}
export const chevrons=(C,f,u0,u1,v0,v1,n,o)=>{for(let i=0;i<n;i++){const v=mix(v0,v1,(i+.5)/n),h=(v1-v0)/n*.34;rune(C,f,[[u0,v-h],[(u0+u1)/2,v+h],[u1,v-h]],.011,o)}};
// mèche : courbe de Bézier effilée
function lock(a,b,c,r,n=6){const P=t=>V((1-t)**2*a.x+2*t*(1-t)*b.x+t*t*c.x,(1-t)**2*a.y+2*t*(1-t)*b.y+t*t*c.y,(1-t)**2*a.z+2*t*(1-t)*b.z+t*t*c.z),R=t=>r*Math.pow(1-t,.75)*(.82+.6*t*(1-t)*2)+.002,o=[];for(let i=0;i<n;i++)o.push(cap(P(i/n),P((i+1)/n),R(i/n),R((i+1)/n)));return o}
export function head(C,J,G,o){const R=G.R,Q=eul(o.hp??.06,o.hyaw||0,o.hroll||0),c=J.hd,L=(x,y,z)=>V(x*R,y*R,z*R).applyQuaternion(Q).add(c),E=(p,a,b,d)=>ell(L(...p),a*R,b*R,d*R,Q);J.L=L;J.R=R;
 const f=o.f,ps=[E([0,.2,-.1],.82,.8,.86),E([0,-.2,.12],f?.64:.67,.56,.62),E([0,-.7,.36],f?.15:.21,f?.14:.17,.2),cap(L(0,-.12,.72),L(0,-.3,.79),.045*R,.055*R)];
 C.sdf(ps,o.skin,{k:.05,cell:.0075});for(const S of[1,-1])C.sdf(cap(L(S*.8,-.02,-.05),L(S*.95,.14,-.2),.1*R,.05*R),o.skin,{cell:.007});
 const F=field(ps,.05),proj=(x,y,off)=>{let z=1.3;for(let i=0;i<40;i++){const p=L(x,y,z),d=F(p.x,p.y,p.z)/R;if(d<.003)break;z-=d*.8}return L(x,y,z+off)};
 // traits du visage : petites surfaces collées sur la peau
 const decal=(pts,off,col,g)=>{const s=new T.Shape(pts.map(p=>new T.Vector2(p[0],p[1]))),q=new T.ShapeGeometry(s),p=q.attributes.position,n=q.attributes.normal,nv=V(0,0,1).applyQuaternion(Q);for(let i=0;i<p.count;i++){const a=proj(p.getX(i),p.getY(i),off);p.setXYZ(i,a.x,a.y,a.z);n.setXYZ(i,nv.x,nv.y,nv.z)}C.geo(q,col,{noLine:1,...(g||{})})};
 const oval=(x,y,a,b,n=18)=>Array.from({length:n},(_,i)=>[x+Math.cos(i/n*6.283)*a,y+Math.sin(i/n*6.283)*b]);
 for(const S of[1,-1]){const m=p=>p.map(([x,y])=>[S*x,y>.24?y*.9:y*.8]),t=f?.02:-.015;
  decal(m([[.15,-.06],[.2,.1],[.34,.165],[.5,.15+t],[.585,.07+t],[.53,-.07],[.4,-.13],[.25,-.125]]),.035,'#fbf4ea');
  decal(m(oval(.365,.015,.115,.145)),.048,'P');decal(m(oval(.365,.035,.068,.1)),.058,INK);decal(oval(S*.365-.045,.075,.034,.04,10),.07,'#ffffff',gl);
  decal(m([[.13,-.02],[.18,.13],[.34,.215],[.52,.2+t],[.67,.13+t*3],[.59,.1+t],[.5,.14+t],[.34,.15],[.2,.08]]),.066,INK);
  decal(m([[.14,.27+(o.brow||0)],[.36,.37],[.62,.35+t],[.37,.425]]),.05,o.hairD||o.hair);}
 decal([[-.12,-.48],[.05,-.5],[.17,-.455+(o.smirk||.02)],[.05,-.525]],.04,'#7a3038');
 if(!o.noHair)hair(C,J,E,L,R,o);return{E,L,R}}
export const HAIR=[
 // 0 : pointes balayées vers l'arrière
 (L,l)=>[[[0,.8,.35],[.1,1.25,.25],[.35,1.62,-.35],.4],[[-.35,.7,.35],[-.5,1.15,.2],[-.45,1.5,-.5],.38],[[.45,.65,.25],[.85,1.0,.1],[1.1,1.25,-.5],.36],[[0,.75,-.3],[.05,1.3,-.7],[-.1,1.35,-1.5],.46],[[-.5,.45,-.35],[-.95,.8,-.7],[-1.15,.75,-1.25],.4],[[.5,.3,-.5],[.95,.5,-.9],[1.1,.3,-1.45],.4],[[0,.1,-.7],[0,.2,-1.2],[.1,-.2,-1.75],.45],[[-.4,-.1,-.6],[-.7,-.2,-1],[-.85,-.65,-1.2],.34],[[.4,-.2,-.6],[.6,-.35,-1],[.7,-.8,-1.1],.34],[[.3,.82,.5],[.1,.75,.95],[-.32,.38,.92],.2],[[.5,.7,.45],[.65,.6,.8],[.62,.2,.82],.18],[[-.55,.62,.45],[-.78,.4,.6],[-.74,-.1,.6],.17]],
 // 1 : longue queue haute emportée par le vent
 (L,l)=>[[[0,.85,-.55],[.2,1.6,-1.1],[.7,1.2,-1.9],.42],[[.3,1.4,-1.1],[2.0,1.6,-1.6],[2.5,-.8,-1.9],.56],[[.3,1.2,-1.1],[1.6,.8,-1.9],[3.1,-1.7,-1.8],.46],[[.3,1.1,-1.1],[1.0,0,-1.9],[2.0,-2.9,-1.7],.44],[[-.25,.85,.5],[-.62,.75,.85],[-.66,.05,.78],.24],[[.15,.88,.5],[.3,.85,.95],[.0,.35,.93],.2],[[.4,.8,.45],[.75,.65,.75],[.68,.05,.72],.22],[[-.68,.3,.35],[-.98,-.4,.45],[-.72,-1.5,.5],.17],[[.7,.3,.35],[1.0,-.4,.42],[.85,-1.35,.45],.16]],
 // 2 : mi-longs, raie de côté, mèches vers la nuque
 (L,l)=>[[[.3,.95,.2],[-.2,1.1,.75],[-.75,.2,.85],.3],[[.35,.95,.3],[.25,.95,.9],[-.25,.25,.97],.2],[[.4,.9,.2],[.9,.7,.5],[.82,-.35,.6],.26],[[-.6,.5,.2],[-1.05,.1,.25],[-.8,-.95,.35],.26],[[.65,.4,-.1],[1.1,-.2,-.1],[1.05,-1.2,-.1],.34],[[-.65,.35,-.3],[-1.1,-.3,-.45],[-1.1,-1.3,-.35],.36],[[0,.2,-.7],[.1,-.6,-1.1],[.25,-1.6,-1.15],.5],[[-.4,.1,-.6],[-.6,-.7,-1.0],[-.65,-1.55,-1.0],.42],[[.45,.1,-.55],[.75,-.6,-.9],[1.0,-1.45,-.95],.4]],
 // 3 : carré court, une longue mèche d'un seul côté
 (L,l)=>[[[-.1,.95,.3],[-.55,.95,.8],[-.72,.1,.8],.28],[[0,.95,.35],[0,.95,.92],[-.3,.3,.95],.2],[[.1,.95,.3],[.55,.95,.8],[.5,.2,.86],.26],[[.65,.5,.15],[1.1,.1,.35],[.82,-.8,.5],.32],[[-.65,.5,.1],[-1.15,-.3,.4],[-.85,-2.6,.75],.3],[[-.6,.4,-.3],[-1.15,0,-.4],[-1.0,-.85,-.1],.36],[[.6,.4,-.3],[1.15,0,-.45],[1.0,-.8,-.15],.36],[[0,.3,-.7],[0,-.2,-1.35],[.05,-.95,-.95],.52],[[-.4,.3,-.6],[-.75,-.2,-1.1],[-.6,-.95,-.75],.42],[[.4,.3,-.6],[.75,-.2,-1.1],[.65,-.9,-.75],.42]]];
function hair(C,J,E,L,R,o){const c=J.hd,H=HAIR[o.style],ps=[];H(L).forEach(([a,b,d,r])=>ps.push(...lock(L(...a),L(...b),L(...d),r*R)));
 const far=o.style===1?2.0:o.style===3?1.75:1.5;const p=(x,y,z)=>{const d=Math.hypot(x-c.x,y-c.y,z-c.z)/R;return[d>far?'P':o.hair,d>far?1.02:mix(.9,1.06,sst(-.5,1,(y-c.y)/R))]};
 C.sdf([E([0,.3,-.16],.94,.86,.94)],o.hair,{cell:.009,cut:[E([0,-.24,.78],.74,.86,.62),E([0,-.9,.1],1.2,.62,.9)],paint:p});C.sdf(ps,o.hair,{k:.012,cell:.0085,paint:p})}
// ---- reliques : morceaux de l'arène en lévitation
function stone(C,p,x,y,z,q,o={}){const iq=q.clone().invert(),e=.0125,sd=Math.sin(p.x*91+p.y*57)*.5+.5,at=(a,b)=>V(a*x,b*y,0).applyQuaternion(q).add(p);C.sdf(box(p,x,y,z,.006,q),STONE,{k:0,cell:.0062,cut:[box(at(sd>.5?1:-1,1),x*(.28+.25*sd),y*(.2+.14*sd),z*2,0,q.clone().multiply(eul(0,0,.5-sd))),box(at(sd>.5?-1.02:1.02,-.98),x*.24,y*(.16+.14*sd),z*2,0,q.clone().multiply(eul(0,0,sd)))],paint:(a,b,d)=>{const t=V(a,b,d).sub(p).applyQuaternion(iq);return trim(t,x,y,z,e)?[CREAM]:[o.c||STONE]}});
 for(const s of[1,-1]){const n=o.n||1;for(let i=0;i<n;i++){const yy=mix(-y,y,(i+.5)/n),h=y/n*.36,P=[[-x*.62,-h],[0,h],[x*.62,-h]].map(([a,b])=>V(a,yy+b,s*(z+.004)).applyQuaternion(q).add(p));for(let j=0;j<2;j++)C.geo(new T.CapsuleGeometry(.0155,P[j].distanceTo(P[j+1]),3,6),'PL',{...gl,noLine:1,mat:align(P[j].clone().lerp(P[j+1],.5),P[j+1].clone().sub(P[j]))})}}}
export const spark=(C,p,s=.03,d=V(.2,1,.1))=>C.geo(new T.OctahedronGeometry(1,0).scale(s*.75,s*2.2,s*.6),'PL',{...gl,mat:align(p,d)});
const RELIC=[
 // pans de mur déployés derrière les épaules
 (C,J)=>{const b=V(J.sh.x,J.sh.y+.02,J.sh.z-.3);[[-.43,.36,.5,.17,.27],[-.6,-.1,1.0,.13,.22],[.43,.36,-.5,.17,.27],[.6,-.1,-1.0,.13,.22]].forEach(([x,y,r,hx,hy],i)=>{const p=b.clone().add(V(x,y,-.02*i)),q=eul(-.1,x*-.5,r);stone(C,p,hx,hy,.045,q,{n:2});spark(C,b.clone().add(V(x*.52,y*.6+.05,.0)),.035,V(x,y+.2,0))})},
 // arche brisée en auréole derrière le dos
 (C,J)=>{const c=V(J.sh.x,J.sh.y+.12,J.sh.z-.32);for(let i=0;i<8;i++){if(i===5)continue;const a=mix(-.55,Math.PI+.15,i/7),r=.56+(i>5?.08:0),p=c.clone().add(V(Math.cos(a)*r,Math.sin(a)*r,0));stone(C,p,.125,.112,.06,eul(0,0,a-Math.PI/2+(i===7?.25:0)))}for(let i=0;i<4;i++){const a=mix(1.75,2.25,i/3);spark(C,c.clone().add(V(Math.cos(a)*.5,Math.sin(a)*.52,0)),.028,V(Math.cos(a),Math.sin(a),0))}},
 // marches qui montent en spirale autour du corps
 (C,J)=>{for(let i=0;i<6;i++){const a=2.5+i*.62,r=.6+.02*i,p=V(J.sh.x*.5+Math.cos(a)*r,.62+i*.2,-.08+Math.sin(-a)*r*-.75-.12);p.z=-.12-Math.abs(Math.sin(a))*.34;stone(C,p,.175-.008*i,.12,.05,eul(.1-Math.PI/2,0,-a*.5,));spark(C,p.clone().add(V(.02,-.1,0)),.022)}},
 // couronne de claveaux en orbite inclinée autour des hanches
 (C,J)=>{const q=eul(.28,0,-.3);for(let i=0;i<9;i++){if(i===2)continue;const a=i/9*6.283+.35,p=V(Math.cos(a)*.62,.02*Math.sin(i*4),Math.sin(a)*.56).applyQuaternion(q).add(V(0,J.hip.y+.16,0));stone(C,p,.125,.085,.05,q.clone().multiply(eul(0,Math.PI/2-a,0)))}}];
// ---- tenues
const wind=(v,k=1)=>V(.16*v*v*k,0,-.16*v*k);
export function sleeve(C,J,S,c,len=1.1,rad=.15){const e=S>0?J.eL:J.eR,h=S>0?J.hL:J.hR,d=h.clone().sub(e),y=d.clone().normalize(),x=V(1,0,0).addScaledVector(y,-y.x).normalize(),z=x.clone().cross(y);
 const f=(u,v)=>{const a=-u*Math.PI*2*S,r=mix(.05,rad,Math.pow(v,1.3))*(1+.07*Math.sin(a*5)*v),dn=Math.max(0,-(x.y*Math.cos(a)+z.y*Math.sin(a)));return e.clone().addScaledVector(d,v*len*.92-.05).addScaledVector(x,Math.cos(a)*r).addScaledVector(z,Math.sin(a)*r).add(V(0,-dn*.12*v*v,0))};cloth(C,f,36,14,c,{edge:.12})}
export function bodice(C,G,J,c,open=.05){const s=J.s,lo=V(0,G.hy+.06,0),hi=V(J.sh.x*.85,mix(G.hy,G.sh,.74),J.sh.z*.9);C.sdf([squash(cap(lo,lo.clone().lerp(hi,.4),.152*G.b,.136*G.b),lo,1.1,1,.87),squash(cap(lo.clone().lerp(hi,.4),hi,.136*G.b,.184*G.b),lo,1.13,1,.89),cap(J.sL.clone().lerp(J.sh,.12),J.sR.clone().lerp(J.sh,.12),.08*G.b+.008)],c,{k:.07,cell:.011,cut:[...(open?[box(V(J.sh.x*.8,G.sh+.02,J.sh.z+.2),open,.26*s,.17,0,eul(0,0,0))]:[]),cap(V(J.sh.x,G.sh+.02,J.sh.z),V(J.sh.x,G.sh+.3,J.sh.z),.075,.12)],paint:(x,y,z)=>open&&Math.abs(Math.abs(x-J.sh.x*.8)-open)<.016&&z>.02&&y>G.sh-.25*s?[CREAM]:[c]})}
export function collar(C,G,J,c,h=.14,flare=.07,gap=.5){cloth(C,(u,v)=>{const a=mix(gap,Math.PI*2-gap,u),r=.078+flare*v;return V(J.sh.x+Math.sin(a)*r*1.12,J.sh.y+.03+h*v*(1-.25*Math.cos(a)),J.sh.z+Math.cos(a)*r)},40,8,c,{edge:.16})}
export function tail(C,G,J,a0,a1,len,c,o={}){const f=(u,v)=>{const a=mix(a0,a1,u),r=.14*G.b+.012+v*(o.fl??.2),w=wind(v,o.w??1);return V(Math.sin(a)*r*1.1+w.x+.018*Math.sin(u*14+v*4)*v,G.hy+.07-v*len*(1-.12*Math.cos((u-.5)*Math.PI)*(o.pt??-1)),Math.cos(a)*r*.95+w.z)};cloth(C,f,26,24,c,{edge:.05,sides:o.sides||'blr'});return f}
export function obi(C,G,J,c='#2a2338',h=.075){C.sdf(ring(V(0,G.hy+.075,0),.15*G.b+.004,.124*G.b+.004,.016,h),c,{k:0,cell:.011});C.geo(new T.OctahedronGeometry(.045,0).scale(1,1.15,.5).translate(0,G.hy+.075,.124*G.b+.035),'PL',gl)}
const OUTFIT=[
 // manteau fendu de duelliste-mage
 (C,G,J)=>{bodice(C,G,J,'P');collar(C,G,J,'P',.17,.09,.62);for(const S of[1,-1]){const f=tail(C,G,J,S>0?.5:-2.95,S>0?2.95:-.5,.74,'P');chevrons(C,f,S>0?.12:.62,S>0?.38:.88,.5,.88,3);sleeve(C,J,S,'P',.95,.125)}obi(C,G,J)},
 // tunique croisée, manches larges, long pan devant
 (C,G,J)=>{bodice(C,G,J,CREAM,0);cloth(C,(u,v)=>{const a=mix(-.9,.75,v);return V(J.sh.x*.8+Math.sin(a)*.2*G.b*1.06,mix(J.sh.y+.0,G.hy+.13,v)-u*.075,J.sh.z*.8+Math.cos(a)*.178*G.b+.012)},8,26,'P',{sides:'lr',edge:.16});collar(C,G,J,'P',.07,.03,.35);
  const f=tail(C,G,J,-.5,.5,.7,'P',{fl:.1,w:.35});chevrons(C,f,.3,.7,.34,.86,4);tail(C,G,J,.7,2.9,.6,'P');tail(C,G,J,-2.9,-.7,.6,'P');for(const S of[1,-1])sleeve(C,J,S,'P',1.0,.17);obi(C,G,J,'P2',.085)},
 // veste courte et grande écharpe au vent
 (C,G,J)=>{bodice(C,G,J,CREAM);C.sdf([ell(V(J.sh.x,J.sh.y+.055,J.sh.z+.02),.15,.062,.135),ell(V(J.sh.x+.04,J.sh.y+.03,J.sh.z+.07),.12,.05,.1)],'P',{k:.02,cell:.01});
  for(const[S,l,y]of[[1,1.0,.1],[-1,.78,-.02]]){const f=(u,v)=>V(J.sh.x+S*.06+.02+(S>0?.62:.16)*v+(u-.5)*(.1+.16*v)*(S>0?.5:1),J.sh.y+.04-l*v*.78+.24*Math.sin(v*3)*.5+(u-.5)*.16*v,J.sh.z-.12-.36*v+.04*Math.sin(v*8+u*2));cloth(C,f,10,34,'P',{edge:.05});chevrons(C,f,.2,.8,.62,.93,3)}
  const f=tail(C,G,J,.35,2.95,.46,'P',{fl:.15,w:.5});chevrons(C,f,.1,.3,.3,.85,3);tail(C,G,J,-2.95,-.35,.46,'P',{fl:.15,w:.5});for(const S of[1,-1])sleeve(C,J,S,'P',.7,.085);obi(C,G,J)},
 // demi-cape asymétrique, bras nu marqué de lumière
 (C,G,J)=>{bodice(C,G,J,NIGHT2,.03);const f=(u,v)=>{const a=mix(-.35,3.5,u),r=.16*Math.sqrt(G.b)+.05+.2*v;return V(J.sh.x+.03+Math.sin(a)*r*1.05+.1*v*v,J.sh.y+.05-Math.pow(v,1.1)*(.62+.2*Math.sin(u*Math.PI)),J.sh.z+Math.cos(a)*r*.9-.12*v+.016*Math.sin(u*24)*v)};cloth(C,f,56,24,'P',{edge:.06,sides:'blr'});chevrons(C,f,.3,.48,.46,.86,3);
  collar(C,G,J,CREAM,.11,.05,.5);const g=tail(C,G,J,-.75,.35,.62,'P',{fl:.1,w:.3});chevrons(C,g,.3,.7,.4,.86,3);tail(C,G,J,-2.8,-.95,.5,NIGHT2,{fl:.15});obi(C,G,J,'P2')
  ;const e=J.eR,s=J.sR,h=J.hR;for(const t of[.35,.6,.85]){const p=s.clone().lerp(e,t);C.geo(new T.TorusGeometry(.054*G.r+.004,.006,6,24),'PL',{...gl,noLine:1,mat:new T.Matrix4().makeRotationFromQuaternion(new T.Quaternion().setFromUnitVectors(V(0,0,1),e.clone().sub(s).normalize())).setPosition(p)})}}];
function magicSword(C,h,dir,len,up){const M=align(h,dir,up);C.geo(blade([[.1,.055,.016],[len*.3,.042,.016],[len*.72,.062,.014],[len,.002,.002]]),'#e8edf4',{mat:M});C.geo(blade([[.1,.034,.021],[len*.3,.026,.021],[len*.7,.038,.019],[len*.9,.002,.004]]),'PL',{...gl,mat:M,noLine:1});
 C.geo(new T.CylinderGeometry(.016,.018,.2,8).translate(0,0,0),INK,{mat:M});for(const S of[1,-1])C.geo(blade([[0,.02,.016],[.06,.026,.016],[.15,.002,.002]]),CREAM,{mat:M.clone().multiply(new T.Matrix4().makeRotationZ(-S*1.15).setPosition(S*.012,.09,0))});C.geo(new T.OctahedronGeometry(.03,0).translate(0,-.12,0),'PL',{...gl,mat:M})}
export function spell(C,p){C.geo(new T.IcosahedronGeometry(.075,0),'PL',{...gl,mat:new T.Matrix4().setPosition(p)});for(const[r,a,b]of[[.14,1.2,.3],[.19,1.75,-.35]])C.geo(new T.TorusGeometry(r,.0105,6,40),'PL',{...gl,noLine:1,mat:new T.Matrix4().makeRotationFromQuaternion(eul(a,b,0)).setPosition(p)});for(let i=0;i<5;i++)spark(C,p.clone().add(V(Math.cos(i*1.3)*.2,.05+.09*i-.1,Math.sin(i*2.1)*.12)),.024)}
const POSE=[
 {lean:[.02,.03],tw:.5,hl:[.42,1.12,.28],hr:[-.4,.86,.12],fl:[.2,0,.16],fr:[-.16,0,-.16],hyaw:-.12,sp:1,sw:[-.45,-.7,.5]},
 {lean:[-.03,.02],tw:-.4,hl:[.34,.92,.2],hr:[-.4,1.16,.24],fl:[.12,0,.2],fr:[-.15,0,-.12],hyaw:.12,hroll:.06,sw:[-.35,.9,.15]},
 {lean:[.03,.06],tw:.4,hl:[.4,.9,.02],hr:[-.36,.9,.3],fl:[.2,0,.2],fr:[-.2,0,-.18],hyaw:.1,sw:[-.5,-.25,.85]},
 {lean:[-.02,.03],tw:.4,hl:[.3,1.1,.3],hr:[-.42,.9,.06],fl:[.1,0,.2],fr:[-.16,0,-.1],hyaw:-.1,sp:1,sw:[-.4,-.85,.25]}];
const WHO=[
 {f:0,skin:'#e9b48e',hair:'#f2ece6',hairD:'#a99aa8',style:0},
 {f:1,skin:'#8d5638',hair:'#3a2742',hairD:'#1f1526',style:1},
 {f:0,skin:'#c98a62',hair:'#3b2c3c',hairD:'#241a28',style:2,brow:-.03},
 {f:1,skin:'#f0c4a2',hair:'#c9563f',hairD:'#7d2f28',style:3}];
export const hero=(w,o,r,p=w)=>P=>{const C=new Char(P),who=WHO[w],G=who.f?GF:GM,ps=POSE[p],bare=o===3;
 const J=body(C,G,{...ps,noHead:1,noBelt:1,noCol:1,noHem:1,noCuff:1,c:{skin:who.skin,top:NIGHT,sleeve:bare?who.skin:NIGHT,pants:NIGHT,boots:o===1?NIGHT2:'#3c3148',glove:'#3c3148',hand:o===3?who.skin:who.skin}});
 for(const[k,f]of[[J.kL,J.fL],[J.kR,J.fR]]){const a=V(f.x,f.y+.1,f.z-.02),t=k.clone().lerp(a,.18),d=a.clone().sub(k).normalize();C.sdf([cap(t,t.clone().addScaledVector(d,.1),.088*G.r,.07*G.r)],CREAM,{cell:.011});C.geo(new T.TorusGeometry(.064*G.r,.009,6,24).rotateX(Math.PI/2),'PL',{...gl,noLine:1,mat:new T.Matrix4().setPosition(k.clone().lerp(a,.82))})}
 head(C,J,G,{...who,hyaw:ps.hyaw,hroll:ps.hroll});OUTFIT[o](C,G,J);if(r>=0)RELIC[r](C,J);
 magicSword(C,J.hR,V(...ps.sw),1.0,V(1,0,0));if(ps.sp)spell(C,J.hL.clone().add(V(.02,.2,.06)));return C};
export const DIRS2={
 D:[hero(0,0,0),hero(1,1,1),hero(2,2,2),hero(3,3,3)],      // les 4 joueurs
 E:[0,1,2,3].map(()=>hero(1,1,1)),                          // recolor : même perso, 4 couleurs
 F:[hero(0,0,0,0),hero(0,1,1,1),hero(0,2,2,2),hero(0,3,3,3)], // reskin : même homme, 4 tenues
 G:[hero(3,0,0,0),hero(3,1,1,1),hero(3,2,2,2),hero(3,3,3,3)]};// reskin : même femme, 4 tenues

// mannequin : corps v2 sans relique ni épée, pose libre ; rend le Char et ses articulations
export const mannequin=(w,o,ps,P)=>{const C=new Char(P),who=WHO[w],G=who.f?GF:GM,bare=o===3;const J=body(C,G,{...ps,noHead:1,noBelt:1,noCol:1,noHem:1,noCuff:1,c:{skin:who.skin,top:NIGHT,sleeve:bare?who.skin:NIGHT,pants:NIGHT,boots:o===1?NIGHT2:'#3c3148',glove:'#3c3148',hand:who.skin}});
 for(const[k,f]of[[J.kL,J.fL],[J.kR,J.fR]]){const a=V(f.x,f.y+.1,f.z-.02),t=k.clone().lerp(a,.18),d=a.clone().sub(k).normalize();C.sdf([cap(t,t.clone().addScaledVector(d,.1),.088*G.r,.07*G.r)],CREAM,{cell:.011})}
 head(C,J,G,{...who,hyaw:ps.hyaw||0,hroll:ps.hroll||0});OUTFIT[o](C,G,J);return{C,J}};
