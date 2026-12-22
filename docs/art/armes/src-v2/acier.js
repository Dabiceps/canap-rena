// Armes v2 : lame de métal et garde, stylisées. Repère : main à l'origine, +y vers la pointe, x la largeur (tranchant côté +x), z l'épaisseur.
import {T,V,mix,cap,ell,sheet,CREAM,PI,bz,M,sweep,plate,crease,ellp} from './outils.js';
import {sst,box,ring} from './kit.js';
import {Hero} from './matiere.js';
const HI='#e9eef6',ST='#b3bfd1',SD='#8592aa',SP='#5d6880',DK='#3b3f52',LEA='#4a2f2c',WOOD='#5a3a35',me={ty:'metal'},le={ty:'leather'};
// couleurs validées de la magie (coordination/sessions/da-magie.md) : « moyen » sur le tranchant, « cœur » au centre du trait
export const EL={feu:'#FF6A14',glace:'#78D2F4',foudre:'#A050FF',pure:'#5FE0AE'};
const COEUR={[EL.feu]:'#FFF1B8'};
// lame : P(t) ligne, rows(t) = points [x,z] de gauche à droite, cols = une couleur par facette, 'E' = tranchant
function lame(C,P,rows,cols,el,n=64){const A={steel:[[],[]],edge:[[],[]]},R=[];
 for(let i=0;i<=n;i++){const t=i/n,p=P(t),d=P(Math.min(1,t+.003)).sub(P(Math.max(0,t-.003))).normalize(),s=V(d.y,-d.x,0);R.push(rows(t).map(([x,z])=>[p.clone().addScaledVector(s,x),z]))}
 const tri=(b,c,...v)=>v.forEach(q=>{b[0].push(q.x,q.y,q.z);b[1].push(c)}),at=([p,z],k)=>V(p.x,p.y,p.z+z*k);
 for(let i=0;i<n;i++)for(let j=0;j<cols.length;j++)for(const k of[1,-1]){const a=at(R[i][j],k),b=at(R[i][j+1],k),c=at(R[i+1][j],k),d=at(R[i+1][j+1],k),e=cols[j]==='E',q=e?A.edge:A.steel,col=e?HI:cols[j];if(e&&el){[0,.34,.66,1].slice(0,3).forEach((u,m,U)=>{const w=U[m+1]??1,A0=a.clone().lerp(b,u),B0=a.clone().lerp(b,w),C0=c.clone().lerp(d,u),D0=c.clone().lerp(d,w),h=m===1?COEUR[el]||'#FFFFFF':el;k>0?tri(q,h,A0,B0,D0,A0,D0,C0):tri(q,h,A0,D0,B0,A0,C0,D0)});continue}k>0?tri(q,col,a,b,d,a,d,c):tri(q,col,a,d,b,a,c,d)}
 // dos et talon fermés
 for(let i=0;i<n;i++)for(const j of[0,cols.length]){if(R[i][j][1]<.003)continue;const a=at(R[i][j],1),b=at(R[i][j],-1),c=at(R[i+1][j],1),d=at(R[i+1][j],-1);j?tri(A.steel,SP,a,b,d,a,d,c):tri(A.steel,SP,a,d,b,a,c,d)}
 for(const[nm,[X,K]]of Object.entries(A)){if(!X.length)continue;const G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(X,3));let i=0;const lit=nm==='edge'&&el;C.geo(crease(G,.985),lit?el:ST,lit?{glow:1,paint:()=>[K[i++]]}:{...me,paint:()=>[K[i++]]})}}
// poignée : cuir, deux lacets croisés à la couleur du joueur
function grip(C,a,b,r=.019,lw=.0085){sweep(C,bz(V(0,a,0),V(0,b,0)),t=>r*(1+.12*Math.sin(t*PI)),t=>r*(1+.12*Math.sin(t*PI)),LEA,{n:16,...le});const L=b-a,N=L/.085;for(const s of[1,-1])sweep(C,t=>{const q=s*t*N*2*PI,k=r*(1.1+.12*Math.sin(t*PI));return V(Math.cos(q)*k,a+t*L,Math.sin(q)*k)},lw,.0065,'P',{n:Math.round(N*22),ty:'cloth'})}
const tail=(C,p,d,len,w,ph=0)=>{let i=0;const nu=6,nv=26,N=(nu+1)*(nv+1);C.geo(sheet((u,v)=>p.clone().addScaledVector(d,v*len).add(V((u-.5)*2*w+Math.sin(v*6+ph)*.035*v,0,Math.sin(v*5+ph)*.05*v+(u-.5)*w)),nu,nv,.008),'P',{ty:'cloth',paint:()=>[(i++%N)/(nu+1)>=nv-1?CREAM:'P']})};
const spike=(C,P,w,h,c=ST,o={})=>sweep(C,P,t=>w*Math.pow(1-t,.75)+.0015,t=>h*Math.pow(1-t,.6)+.0015,c,{sec:'dia',n:26,...me,...o});
// ================= D. TENDUE : droite, fine, deux tranchants
const dW=(b,w,s)=>t=>(t<.3?mix(b,w,sst(0,.3,t)):t<.74?mix(w,s,sst(.3,.74,t)):s*Math.pow(Math.max(0,(1-t)/.26),.78))+.0006;
const dBlade=(C,y0,L,[b,w,s],th,el)=>{const W=dW(b,w,s);lame(C,bz(V(0,y0,0),V(0,y0+L,0)),t=>{const x=W(t),e=x*.36,k=Math.min(1,x/(s*.55)),f=x*.17*(1-sst(.5,.66,t));return[[-x,0],[-x+e,th*.8*k],[-f,th*k],[f,th*k],[x-e,th*.8*k],[x,0]]},['E',ST,SP,SD,'E'],el,90)};
const dGuard=(C,y,k)=>{C.sdf([box(V(0,y,0),.034*k,.022*k,.021*k,.008)],DK,{...me,cell:.005});spike(C,bz(V(.02*k,y,0),V(.1*k,y-.03*k,0),V(.13*k,y+.05*k,0),V(.21*k,y+.12*k,0)),.02*k,.014*k);spike(C,bz(V(-.02*k,y,0),V(-.08*k,y-.02*k,0),V(-.09*k,y+.03*k,0),V(-.13*k,y+.06*k,0)),.02*k,.014*k);
 C.geo(new T.CylinderGeometry(.03*k,.026*k,.028*k,6).scale(1,1,.62).translate(0,y+.034*k,0),'P',me)};
const dPom=(C,y,k=1)=>spike(C,bz(V(0,y+.015,0),V(0,y-.075*k,0)),.026*k,.02*k,ST,{n:8});
// ================= E. LARGE : un tranchant, dos droit, bout coupé en biais
const eBlade=(C,y0,L,[bk,b,s],th,el,nt=1)=>lame(C,bz(V(0,y0,0),V(0,y0+L,0)),t=>{const c=.76,tip=Math.max(0,(t-c)/(1-c)),q=nt&&t>.5&&t<.585?Math.min(1,(t-.5)/.012,(.585-t)/.06)*bk*.42:0,l=-bk+q,r=t<c?mix(b,s,Math.pow(t/c,1.5)):mix(s,-bk+.003,Math.pow(tip,1.25)),e=Math.min((r-l)*.42,.2*b+.3*(s*.42)),m=mix(l,r-e,.34);return[[l,th*.75],[l+(m-l)*.5,th],[m,th*.94],[r-e,th*.8],[Math.max(r,l+.0008),0]]},[SP,SD,ST,'E'],el,120);
const eGuard=(C,y,k)=>{plate(C,[[-.07*k,y-.028*k],[.085*k,y-.028*k],[.125*k,y-.075*k],[.15*k,y-.06*k],[.125*k,y+.02*k],[.085*k,y+.038*k],[-.07*k,y+.038*k],[-.095*k,y+.005*k]],[],ST,{d:.062*k,b:.011*k,...me});plate(C,[[-.062*k,y-.02*k],[.078*k,y-.02*k],[.106*k,y+.004*k],[.08*k,y+.03*k],[-.062*k,y+.03*k],[-.082*k,y+.005*k]],[],'P',{d:.078*k,b:.005*k,ty:'cloth'})};
const virole=(C,y,k=1)=>C.geo(new T.CylinderGeometry(.03*k,.03*k,.034*k,8).translate(0,y,0),'P',{ty:'cloth'});
const ringP=(C,y,k=1)=>C.geo(new T.TorusGeometry(.03*k,.0105*k,8,24),SD,{...me,mat:M(V(0,y-.03*k,0))});
// ================= F. COURBE : un tranchant, dos à crans
const fBlade=(C,P,[b,s,bk],th,el,nt=2,n=110)=>lame(C,P,t=>{const k=t<.62?mix(b,s,sst(0,.62,t)):s*Math.pow(Math.max(0,(1-t)/.38),.72),e=Math.max(.0008,k*.5);let l=-bk*Math.pow(Math.max(0,1-t),.35)*(1+.25*t);for(let i=0;i<nt;i++){const a=.56+i*.11;if(t>a-.075&&t<a+.004)l-=bk*.75*Math.pow((t<a?(t-a+.075)/.075:(a+.004-t)/.004),1.6)}const z=th*Math.min(1,(k-l)/(s*.8));return[[l,z*.7],[l*.35,z],[k-e,z*.78],[k+.0008,0]]},[SP,ST,'E'],el,n);
const fGuard=(C,y,k)=>{const P=bz(V(-.15*k,y+.12*k,0),V(-.13*k,y-.035*k,0),V(0,y-.05*k,0),V(.17*k,y-.05*k,0),V(.2*k,y+.15*k,0)),w=t=>.003+.028*k*Math.pow(Math.sin(t*PI),.7);sweep(C,P,w,t=>.002+.02*k*Math.pow(Math.sin(t*PI),.6),ST,{sec:'dia',n:50,...me});C.geo(new T.CylinderGeometry(.034*k,.034*k,.022*k,18).scale(1,1,.66).translate(0,y+.018*k,0),'P',me)};
const fPom=(C,y,k=1)=>spike(C,bz(V(0,y+.012,0),V(.004,y-.05*k,0),V(.05*k,y-.075*k,0),V(.07*k,y-.03*k,0)),.021*k,.018*k,SD);
// ================= armes de jet et livre, communs aux trois styles
const fleche=(C,a,b,el,z=0,x=0)=>{sweep(C,bz(V(x,a,z),V(x,b-.06,z)),.0075,.0075,WOOD,{n:4,...le});const G=new T.ConeGeometry(.024,.1,4).scale(1,1,.55).translate(x,b-.03,z);C.geo(crease(G,.9),el||HI,el?{glow:1}:me);for(const s of[1,-1])plate(C,[[s*.004,a+.02],[s*.034,a-.005],[s*.034,a+.06],[s*.004,a+.11]],[],'P',{d:.006,b:0,ty:'cloth',mat:M(V(x,0,z))})};
const corde=(C,a,m,b)=>{for(const[p,q]of[[a,m],[m,b]])sweep(C,bz(p,q),.0042,.0042,CREAM,{n:3,noLine:1})};
// arc : bois sombre, bouts et renforts d'acier, poignée lacée
function arc(C,el,{pts,w,h,steel}){for(const S of[1,-1]){const P=bz(...pts.map(([x,y])=>V(S*x,y,0)));sweep(C,P,w,h,WOOD,{sec:'bar',n:50,...le});steel(C,P,S);const e=P(.955);corde(C,e,V(0,el?-.46:e.y,0),e)}
 sweep(C,bz(V(-.085,.012,0),V(0,.03,0),V(.085,.012,0)),.032,.028,LEA,{n:12,...le});for(const x of[-.075,-.045,.045,.075])C.geo(new T.TorusGeometry(.031,.0075,6,20).rotateY(PI/2),'P',{mat:M(V(x,.018,0))});if(el)fleche(C,-.46,.5,el,.03)}
const sleeve=(C,P,a,b,w,h,c,o={})=>sweep(C,P,w,h,c,{sec:'bar',n:24,t0:a,t1:b,...me,...o});
function arbalete(C,el,limb,trois){sweep(C,bz(V(0,-.46,-.085),V(0,-.24,-.05),V(0,-.06,0),V(0,.62,0)),t=>mix(.034,.024,sst(0,.5,t)),t=>.026+.036*Math.pow(1-t,2.2),WOOD,{sec:'bar',n:40,...le});sweep(C,bz(V(0,-.08,.032),V(0,.6,.03)),.013,.008,SD,{sec:'bar',n:4,...me});
 C.sdf(box(V(0,-.07,.02),.03,.045,.036,.008),ST,{...me,cell:.006});sweep(C,bz(V(0,-.05,-.03),V(0,-.06,-.1),V(0,-.12,-.1)),.007,.007,SD,{n:12,...me});sweep(C,bz(V(0,-.13,-.04),V(0,-.17,-.16)),.02,.024,LEA,{n:6,...le});
 for(const y of[-.4,-.36,-.32])C.geo(new T.TorusGeometry(.052,.009,6,20).rotateX(PI/2).scale(.8,1,1.15),'P',{mat:M(V(0,y,-.075))});
 C.sdf(box(V(0,.5,.0),.055,.045,.044,.01),'P',{...me,cell:.006});for(const S of[1,-1]){const e=limb(C,S);corde(C,e,V(0,el?-.02:Math.max(.12,e.y),.045),e)}
 C.geo(new T.TorusGeometry(.05,.01,6,20,PI).rotateZ(0),SD,{...me,mat:M(V(0,.6,0))});if(trois)for(const x of[-.046,0,.046])fleche(C,(el?-.02:.2)+(x?-.05:0),x?.72:.8,el,.05,x);else fleche(C,el?-.02:.2,.8,el,.05)}
// grimoire : vrai livre, couverture à la couleur du joueur, ferrures d'acier ; fermé au repos, ouvert à l'attaque
function livre(C,el,{coin,motif,k=1,blocs}){const W=.29,H=.4;if(!el){C.sdf(box(V(0,H/2,0),W/2-.012,H/2-.014,.034,.006),CREAM,{cell:.006});for(const z of[1,-1]){C.sdf(box(V(0,H/2,z*.041),W/2,H/2,.009,.008),'P',{ty:'cloth',cell:.0055});for(const a of[1,-1])coin(C,a*.5*W,H/2,H/2,z*.041,k);if(z>0)motif(C,V(0,H/2,.053),1)}
  sweep(C,bz(V(-W/2,0,0),V(-W/2,H,0)),.016,.05,'P',{n:12,...le});for(const y of[.09,.2,.31])C.geo(new T.TorusGeometry(.046,.009,6,20).scale(.5,1,1).rotateX(PI/2),ST,{...me,mat:M(V(-W/2+.004,y,0))});C.sdf(box(V(W/2+.004,H/2,0),.011,.035,.054,.005),ST,{...me,cell:.005});return}
 sweep(C,bz(V(0,0,-.03),V(0,H,-.03)),.03,.016,'P',{n:10,...le});
 for(const S of[1,-1]){const m=new T.Matrix4().makeRotationY(-S*.28);plate(C,[[S*.012,0],[S*(W+.02),0],[S*(W+.02),H],[S*.012,H]],[],'P',{d:.018,b:.004,ty:'cloth',mat:m.clone().setPosition(0,0,-.03)});coin(C,S*(W+.02),H/2,H/2,0,k,m.clone().setPosition(0,0,-.03));
  const pg=(u,k=0)=>{const x=.006+u*(W-.012);return V(x*Math.cos(.28)-0,0,-.012+x*Math.sin(.28)+.045*Math.sin(Math.pow(u,.6)*PI)+.012+k)};
  let i=0;C.geo(sheet((u,v)=>{const p=pg(S>0?u:1-u);return V(S*p.x,.014+v*(H-.028),p.z)},18,4,.03),CREAM,{paint:()=>[(i++/95|0)%2?'#d8c4a4':CREAM]});
  for(let j=0;j<7;j++){const y=H-.06-j*.044,a=.16,b=j===6||j===2?.55:.88;sweep(C,t=>{const p=pg(mix(a,b,t),.0175);return V(S*p.x,y,p.z)},.0065,.003,el,{n:10,glow:1,noLine:1})}}
 if(blocs)blocs(C,W,H);
 sweep(C,bz(V(.005,H-.01,.02),V(.02,H*.4,.045),V(.03,-.12,.03)),.011,.003,'P',{n:20})}
const tri=(C,x,cy,hh,z,n,s,m)=>{for(const b of[1,-1]){const X=Math.sign(x),y=cy+b*hh;plate(C,s.map(([a,c])=>[x-X*a*.085*n+X*.006,y-b*c*.085*n+b*.006]),[],ST,{d:.028,b:.004,...me,mat:m||M(V(0,0,z))})}};
const FD={bow:{pts:[[.06,.015],[.28,.15],[.58,.04],[.7,-.26],[.88,-.17]],w:t=>mix(.026,.012,t),h:t=>mix(.022,.01,t),steel:(C,P,S)=>{spike(C,t=>P(mix(.8,1,t)),.019,.015);sleeve(C,P,.2,.3,.03,.026,ST);sleeve(C,P,.3,.34,.028,.024,'P')}}};
const eArc=(C,S)=>{const P=bz(V(S*.04,.5,0),V(S*.2,.53,0),V(S*.36,.46,0),V(S*.44,.32,0));sweep(C,P,t=>mix(.04,.026,t),t=>mix(.03,.018,t),SD,{sec:'bar',n:20,...me});sleeve(C,P,.3,.42,.044,.036,ST);sleeve(C,P,.86,1,.034,.026,ST);return P(.95)};
export const ARMES={
 D:[{id:'d1',n:'Épée légère',f(C,el){grip(C,-.1,.07);dGuard(C,.09,.9);dPom(C,-.1);dBlade(C,.12,1.06,[.03,.024,.04],.012,el)}},
  {id:'d2',n:'Épée lourde',f(C,el){grip(C,-.32,.08,.023);dGuard(C,.11,1.45);dPom(C,-.32,1.35);dBlade(C,.16,1.32,[.07,.056,.1],.02,el)}},
  {id:'d3',n:'Dague',f(C,el){grip(C,-.07,.05,.017);dGuard(C,.068,.68);dPom(C,-.07,.8);dBlade(C,.09,.46,[.027,.022,.036],.011,el)}},
  {id:'d4',n:'Lance',f(C,el){hampe(C);dGuard(C,.63,.85);dBlade(C,.65,.6,[.032,.026,.06],.015,el)}},
  {id:'d5',n:'Arc',rot:1,f(C,el){arc(C,el,FD.bow)}},
  {id:'d6',n:'Arbalète',f(C,el){arbalete(C,el,(C,S)=>{const P=bz(V(S*.04,.5,0),V(S*.22,.6,0),V(S*.36,.5,0),V(S*.46,.28,0));sweep(C,P,t=>mix(.02,.007,t),t=>mix(.024,.01,t),ST,{sec:'dia',n:30,...me});return P(.97)})}},
  {id:'d7',n:'Grimoire',f(C,el){livre(C,el,{coin:(C,x,c,h,z,n,m)=>tri(C,x,c,h,z,n,[[0,0],[1.1,0],[.32,.32],[0,1.1]],m),motif:(C,p)=>plate(C,[[0,.1],[.025,0],[0,-.1],[-.025,0]],[],ST,{d:.016,b:.004,...me,mat:M(p)})})}}],
 E:[{id:'e1',n:'Épée légère',f(C,el){grip(C,-.1,.06,.02,.0125);eGuard(C,.09,.9);virole(C,-.1,.9);ringP(C,-.12,1.05);eBlade(C,.11,.98,[.034,.034,.072],.014,el)}},
  {id:'e2',n:'Épée lourde',f(C,el){grip(C,-.32,.07,.025,.0155);eGuard(C,.11,1.5);virole(C,-.31,1.25);ringP(C,-.34,1.35);eBlade(C,.15,1.28,[.075,.065,.165],.024,el)}},
  {id:'e3',n:'Dague',f(C,el){grip(C,-.09,.05,.02,.0125);eGuard(C,.075,.82);virole(C,-.085,.9);ringP(C,-.1,1);eBlade(C,.095,.56,[.036,.038,.084],.015,el,0)}},
  {id:'e4',n:'Lance',f(C,el){hampe(C);eGuard(C,.62,.92);for(const y of[.3,-.7])C.geo(new T.CylinderGeometry(.027,.027,.1,14).translate(0,y,0),'P',{ty:'cloth'});eBlade(C,.64,.62,[.036,.036,.1],.016,el)}},
  {id:'e5',n:'Arc',rot:1,f(C,el){arc(C,el,{pts:[[.06,.01],[.3,.11],[.52,.04],[.66,-.1],[.74,-.3]],w:t=>mix(.04,.024,t),h:t=>mix(.028,.016,t),steel:(C,P,S)=>{sleeve(C,P,.22,.36,.047,.035,ST);sleeve(C,P,.36,.62,.039,.03,'P');sleeve(C,P,.62,.7,.042,.032,ST);sleeve(C,P,.86,1,.034,.024,ST)}})}},
  {id:'e6',n:'Arbalète',f(C,el){arbalete(C,el,eArc)}},
  {id:'e7',n:'Grimoire',f(C,el){livre(C,el,{coin:(C,x,c,h,z,n,m)=>tri(C,x,c,h,z,n,[[0,0],[1,0],[1,.35],[.35,1],[0,1]],m),k:1.3,blocs:(C,W,H)=>{for(const b of[1,-1]){const y=H/2+b*H/2,p=(a,q)=>a.map(([x,v])=>[x,y+b*v]);plate(C,p([[-.075,-.03],[.075,-.03],[.1,.0],[.075,.045],[-.075,.045],[-.1,0]]),[],ST,{d:.085,b:.01,...me});plate(C,p([[-.055,-.014],[.055,-.014],[.072,.004],[.055,.029],[-.055,.029],[-.072,.004]]),[],'P',{d:.096,b:.004,ty:'cloth'})}
   for(const S of[1,-1])plate(C,[[S*(W-.015),H/2-.05],[S*(W+.035),H/2-.05],[S*(W+.06),H/2-.028],[S*(W+.06),H/2+.028],[S*(W+.035),H/2+.05],[S*(W-.015),H/2+.05]],[],ST,{d:.05,b:.007,...me,mat:new T.Matrix4().makeRotationY(-S*.28).setPosition(0,0,-.02)})},motif:(C,p)=>{plate(C,[[-.07,-.05],[.05,-.05],[.085,.0],[.05,.05],[-.07,.05]],[[[-.045,-.025],[.035,-.025],[.052,0],[.035,.025],[-.045,.025]]],ST,{d:.018,b:.004,...me,mat:M(p)})}})}}],
 F:[{id:'f1',n:'Épée légère',f(C,el){grip(C,-.1,.07);fGuard(C,.095,.78);fPom(C,-.1);fBlade(C,bz(V(0,.11,0),V(.03,.5,0),V(.075,.95,0),V(-.13,1.3,0)),[.026,.05,.02],.012,el,1)}},
  {id:'f2',n:'Épée lourde',f(C,el){grip(C,-.32,.08,.023);fGuard(C,.115,1.2);fPom(C,-.32,1.3);fBlade(C,bz(V(0,.14,0),V(.02,.55,0),V(.14,1.05,0),V(-.2,1.58,0)),[.055,.14,.048],.022,el,2)}},
  {id:'f3',n:'Dague',f(C,el){grip(C,-.07,.05,.017);fGuard(C,.068,.56);fPom(C,-.07,.8);fBlade(C,bz(V(0,.08,0),V(.07,.24,0),V(-.06,.4,0),V(-.03,.62,0)),[.022,.042,.016],.011,el,0)}},
  {id:'f4',n:'Lance',f(C,el){hampe(C);fGuard(C,.63,.72);fBlade(C,bz(V(0,.65,0),V(.0,.9,0),V(.09,1.1,0),V(-.13,1.42,0)),[.03,.085,.028],.015,el,1)}},
  {id:'f5',n:'Arc',rot:1,f(C,el){arc(C,el,{pts:[[.06,.015],[.26,.3],[.66,.2],[.86,-.16],[.66,-.34]],w:t=>mix(.028,.013,t),h:t=>mix(.024,.011,t),steel:(C,P,S)=>{spike(C,t=>P(mix(.74,1,t)),.022,.017);sleeve(C,P,.16,.26,.032,.028,'P');for(const t of[.42,.55]){const p=P(t),d=P(t+.01).sub(P(t)).normalize(),n=V(-d.y,d.x,0).multiplyScalar(S);spike(C,bz(p,p.clone().addScaledVector(n,.05),p.clone().addScaledVector(n,.07).addScaledVector(d,.05)),.026,.016)}}})}},
  {id:'f6',n:'Arbalète',f(C,el){arbalete(C,el,(C,S)=>{const P=bz(V(S*.04,.5,0),V(S*.22,.78,0),V(S*.56,.6,0),V(S*.44,.26,0));sweep(C,P,t=>mix(.024,.005,t),t=>mix(.024,.007,t),ST,{sec:'dia',n:40,...me});return P(.93)})}},
  {id:'f7',n:'Grimoire',f(C,el){livre(C,el,{coin:(C,x,c,h,z,n,m)=>tri(C,x,c,h,z,n,[[0,0],[1.15,0],[.75,.2],[.4,.4],[.2,.75],[0,1.15]],m),motif:(C,p)=>{const o=ellp(0,0,.085,.085,24,.5,5.78),q=ellp(.03,0,.066,.066,24,5.6,.68);plate(C,[...o,...q],[],ST,{d:.016,b:.003,...me,mat:M(p)})}})}}]};
function hampe(C){sweep(C,bz(V(0,-.8,0),V(0,.6,0)),.0175,.0175,WOOD,{n:20,...le});spike(C,bz(V(0,-.79,0),V(0,-.94,0)),.022,.022,SD,{n:8});for(const y of[-.78,.36,.56])C.geo(new T.CylinderGeometry(.023,.023,.03,14).translate(0,y,0),ST,me);const L=.17;for(const s of[1,-1])sweep(C,t=>V(Math.cos(s*t*4*PI)*.0195,.375+t*L,Math.sin(s*t*4*PI)*.0195),.0085,.006,'P',{n:44})}
// ================= G. LARGE, une garde par arme (demande du client du 2026-12-22) : chaque garde vient du geste de docs/design/ARMES.md
// lame large générale : c = début de la coupe du bout, inv = pointe côté tranchant (couperet), crans = [début, fin] dans le dos
const gBlade=(C,y0,L,[bk,b,s],th,el,{c=.76,p=1.5,inv,crans=[],n=120}={})=>lame(C,bz(V(0,y0,0),V(0,y0+L,0)),t=>{const u=Math.max(0,(t-c)/(1-c));let l=-bk;for(const[a,z]of crans)if(t>a&&t<z)l+=Math.min(1,(t-a)/.012,(z-t)/((z-a)*.7))*bk*.42;
 let r=t<c?mix(b,s,Math.pow(t/c,p)):s;if(inv)l=mix(l,s-.003,u);else if(u)r=mix(s,-bk+.003,Math.pow(u,1.15));const e=Math.min((r-l)*.42,.2*b+.3*(s*.42)),m=mix(l,r-e,.34);return[[l,th*.75],[l+(m-l)*.5,th],[m,th*.94],[r-e,th*.8],[Math.max(r,l+.0008),0]]},[SP,SD,ST,'E'],el,n);
const dep=(a,x,y,k=1)=>a.map(([u,v])=>[x+u*k,y+v*k]);
// épée lourde : cadre ouvert, la deuxième main passe dedans ; pommeau en masse carrée
const gCadre=C=>{plate(C,[[-.105,.09],[.125,.09],[.165,.13],[.165,.3],[.125,.345],[-.075,.345],[-.125,.295],[-.125,.11]],[[[-.066,.15],[-.066,.265],[-.048,.283],[.088,.283],[.106,.265],[.106,.15]]],ST,{d:.082,b:.012,...me});
 for(const q of[[[.119,.14],[.153,.14],[.153,.29],[.119,.29]],[[-.113,.14],[-.079,.14],[-.079,.285],[-.113,.285]]])plate(C,q,[],'P',{d:.098,b:.005,ty:'cloth'})};
const gMasse=C=>{plate(C,[[-.045,-.42],[.045,-.42],[.058,-.40],[.058,-.345],[.045,-.325],[-.045,-.325],[-.058,-.345],[-.058,-.40]],[],SD,{d:.09,b:.014,...me})};
// dague : pas de barre, un anneau pour l'index côté tranchant ; talon en coin
const gIndex=C=>{plate(C,[[-.04,.045],[.05,.045],[.062,.06],[.05,.105],[-.034,.105],[-.05,.09]],[],ST,{d:.05,b:.008,...me});plate(C,ellp(.064,.022,.056,.058,24),[ellp(.064,.022,.031,.033,24)],ST,{d:.03,b:.006,...me});plate(C,[[-.034,.056],[.046,.056],[.04,.096],[-.03,.096]],[],'P',{d:.06,b:.004,ty:'cloth'});
 plate(C,[[-.026,-.085],[.026,-.085],[.02,-.125],[-.012,-.165],[-.026,-.125]],[],SD,{d:.034,b:.006,...me})};
// lance : deux crochets inégaux tournés vers le porteur, manchon à la couleur du joueur, talon en masse (le manche repousse)
const gLance=C=>{sweep(C,bz(V(0,-.86,0),V(0,.6,0)),.0175,.0175,WOOD,{n:20,...le});for(const[y,h,r]of[[.38,.2,.028],[-.66,.12,.028]])C.geo(new T.CylinderGeometry(r,r,h,12).translate(0,y,0),'P',{ty:'cloth'});for(const y of[.27,.49,-.59,-.73])C.geo(new T.CylinderGeometry(.031,.031,.022,12).translate(0,y,0),ST,me);
 C.geo(crease(new T.CylinderGeometry(.036,.047,.13,6).translate(0,-.9,0)),SD,me);
 plate(C,[[-.036,.55],[.036,.55],[.088,.50],[.125,.415],[.152,.425],[.142,.53],[.095,.605],[.046,.665],[-.042,.665],[-.075,.615],[-.105,.55],[-.1,.49],[-.078,.485],[-.062,.53]],[],ST,{d:.05,b:.009,...me});plate(C,[[-.03,.575],[.034,.575],[.07,.585],[.036,.645],[-.032,.645],[-.056,.6]],[],'P',{d:.06,b:.004,ty:'cloth'})};
// disque : grand anneau d'acier interrompu par une poignée droite ; tranchant dehors, plus large à l'opposé de la main
const gDisque=(C,el)=>{const R=.37,a=.56,cx=R*Math.cos(a),Y=R*Math.sin(a),P=t=>{const q=-PI+a+t*2*(PI-a);return V(cx+R*Math.cos(q),R*Math.sin(q),0)};
 lame(C,P,t=>{const k=Math.sin(t*PI),w=mix(.036,.082,k*k);let l=-w;for(const z of[.27,.73])if(Math.abs(t-z)<.022)l+=w*.5*Math.min(1,(.022-Math.abs(t-z))/.007);const r=.05+.012*k,e=.036;return[[l,.013],[l+(r-e-l)*.32,.02],[r-e,.017],[r,0]]},[SD,ST,'E'],el,72);
 for(const S of[1,-1]){plate(C,dep([[-.05,-.035],[.04,-.035],[.062,.0],[.05,.05],[-.02,.062],[-.058,.02]].map(([x,y])=>[x,S*y]),0,S*Y),[],SD,{d:.066,b:.011,...me});plate(C,dep([[-.036,-.02],[.03,-.02],[.044,.002],[.036,.036],[-.014,.044],[-.04,.014]].map(([x,y])=>[x,S*y]),0,S*Y),[],'P',{d:.078,b:.005,ty:'cloth'})}
 grip(C,-Y+.02,Y-.02,.021,.013)};
const eI=i=>ARMES.E[i].f;
ARMES.G=[{id:'g1',n:'Épée légère',f:eI(0)},
 {id:'g2',n:'Épée lourde',f(C,el){grip(C,-.32,.1,.025,.0155);gCadre(C);gMasse(C);gBlade(C,.33,1.12,[.085,.1,.15],.026,el,{c:.87,inv:1,p:1,crans:[[.1,.17],[.21,.28]]})}},
 {id:'g3',n:'Dague',f(C,el){grip(C,-.09,.05,.02,.0125);gIndex(C);gBlade(C,.1,.47,[.032,.05,.066],.014,el,{c:.42,p:1})}},
 {id:'g4',n:'Lance',f(C,el){gLance(C);gBlade(C,.655,.56,[.04,.05,.072],.017,el,{c:.3,p:1})}},
 {id:'g5',n:'Arc',rot:1,f:eI(4)},
 {id:'g6',n:'Arbalète',f(C,el){const S0=eArc;arbalete(C,el,S0,1)}},
 {id:'g7',n:'Disque',f:gDisque}];
export const forge=(d,i,P,el)=>{const C=new Hero(P,'N');ARMES[d][i].f(C,el&&EL[el]);return C};
