// A. L'ÉTOFFE : une arme est une seule bande de tissu, souple dans la main, raide et coupante au bout.
import {T,V,mix,cap,ell,sheet,NIGHT,INK,CREAM,PI,gl,bz,sweep,plate,grip,bolt,cord,band,streamer,knot} from './outils.js';
import {sst} from './kit.js';
// bande à plat dans le plan de l'arme, le long d'une courbe ; w(v) demi-largeur
const along=(P,w,S,bulge=.05)=>(u,v)=>{const p=P(v),d=P(Math.min(1,v+.01)).sub(P(Math.max(0,v-.01))).normalize(),n=V(-d.y,d.x,0).multiplyScalar(S);return p.addScaledVector(n,(u-.5)*2*w(v)).add(V(0,0,bulge*Math.cos(u*PI)*Math.sin(v*PI)+.02*Math.sin(v*9)))};
export const A=[
 {id:'a1',n:'La vrille',f(C,on){grip(C,-.2,.13);const L=1.28,w=v=>.072*sst(-.05,.1,v)*(v>.72?Math.pow(Math.max(0,(1-v)/.28),.8):1)+.002;
  band(C,(u,v)=>{const a=3.3*PI*Math.min(1,v/.78)*(1-.18*v)+.2,s=(u-.5)*2*w(v);return V(Math.cos(a)*s,.1+v*L,Math.sin(a)*s)},10,150,on,{tr:.16});
  knot(C,V(0,.11,0),.034);streamer(C,V(0,-.19,0),V(.45,-.75,-.1),.46,.04,on)}},
 {id:'a2',n:'Le grand pli',f(C,on){grip(C,-.36,.14,.025);const W=.185,top=x=>1.42-.5*(x+W)/(2*W),bot=.17;
  plate(C,[[-W*.92,bot+.03],[W*.92,bot+.03],[W*.92,top(W*.92)-.03],[-W*.92,top(-W*.92)-.03]],[],on?'PL':NIGHT,{d:.018,b:0,glow:on,noLine:1});
  for(const z of[1,-1])for(const S of[1,-1])band(C,(u,v)=>{const inn=S*((on?.085:.022)*Math.sin(Math.pow(v,.8)*PI)-.012*(1-v)),x=mix(S*(W+.012*Math.sin(v*PI)),inn,u);return V(x,mix(bot-.05*Math.sin((x+W)/(2*W)*PI),top(x),v),z*(.012+.034*Math.sin(u*PI*.82)*(S>0?1:.8)+(S>0?.006:0)))},16,46,0,{tr:.085,ends:'es',both:1,th:.012});
  for(const S of[1,-1])band(C,(u,v)=>{const t=v*PI;return V(S*(.02+.14*Math.sin(t)),.15+.045*(1-Math.cos(t))-.1*v,(u-.5)*.1+.02*Math.cos(t))},8,26,0,{tr:.14,both:1});
  knot(C,V(0,.14,0),.052);streamer(C,V(0,-.35,0),V(.5,-.7,-.1),.42,.045,0,1)}},
 {id:'a3',n:'La volée',rot:1,f(C,on){C.sdf([cap(V(-.09,0,0),V(.09,0,0),.032)],INK,{cell:.008});const py=on?-.42:-.13,wd=v=>.105*Math.pow(Math.sin(Math.min(1,v*1.02+.1)*PI*.92),.8)+.008;
  for(const S of[1,-1]){const P=bz(V(S*.05,0,0),V(S*.3,.34,0),V(S*.66,.16,0),V(S*.86,-.34,0),V(S*.62,-.34,0));
   band(C,along(P,wd,S),12,60,0,{tr:.1,both:1});
   const in2=along(P,v=>wd(v)*.5,S,0);for(const z of[.045,-.045])C.geo(sheet((u,v)=>in2(u,v*.96+.02).add(V(0,0,z)),8,60,.006),on?'PL':NIGHT,{glow:on,noLine:1});
   cord(C,P(.82),V(0,py,0),P(.82),on);streamer(C,V(S*.05,-.02,0),V(S*.4,-.6,-.2),.3,.03,0,S)}
  knot(C,V(0,.03,.02),.055);if(on)bolt(C,py,.62)}},
 {id:'a4',n:'Le nœud',f(C,on){sweep(C,bz(V(0,-.42,-.02),V(0,.1,0),V(0,.62,0)),t=>mix(.05,.026,sst(0,.4,t)),t=>mix(.05,.03,sst(0,.4,t)),INK,{sec:'bar',n:30,paint:(t,k)=>k===1?CREAM:INK});sweep(C,bz(V(0,-.02,-.02),V(0,-.06,-.17)),.02,.026,INK,{sec:'bar',n:4});
  const e2=V(0,.8,.6),e3=V(0,-.6,.8);for(const S of[1,-1]){
   band(C,(u,v)=>{const t=v*2*PI,x=.25*(1-Math.cos(t)),y=.135*Math.sin(t)*(1-.35*Math.cos(t)),w=mix(.05,.12,sst(0,.4,x*2));return V(S*(.03+x),.44,.055).addScaledVector(e2,y-.06*x).addScaledVector(e3,(u-.5)*1.6*w)},10,72,on,{tr:.12,flip:S>0?1:0});
   streamer(C,V(S*.03,.4,.04),V(S*.55,-.6,.05),.34,.045,0,S*2);cord(C,V(S*.5,.4,.07),V(0,on?.02:.3,.06),V(S*.5,.4,.07),on)}
  knot(C,V(0,.45,.06),.062);if(on)bolt(C,.02,.86,.075);else sweep(C,bz(V(0,.3,.06),V(0,.8,.06)),t=>t>.8?.03*(1-t)/.2+.001:.01,.01,CREAM,{sec:'dia',n:20})}},
 {id:'a5',n:"L'accordéon",f(C,on){const n=8,H=.4,at=(q,v)=>{const a=mix(1.02,-1.02,q/n)*(on?1:.62),r=.2+v*H;return V(-Math.sin(a)*r*1.05,Math.cos(a)*r-.16,(q%2?.055:-.055)*(on?1:.8))};
  for(let k=0;k<n;k++){const f=(u,v)=>at(k,v).lerp(at(k+1,v),u),nr=f(1,.5).sub(f(0,.5)).cross(f(.5,1).sub(f(.5,0))).normalize();
   band(C,f,6,16,0,{tr:.07,ends:'es',both:1,out:k%2?NIGHT:'P',th:.012});
   for(const z of[1,-1]){const o=nr.clone().multiplyScalar(z*.012);if(k%2){if(on)C.geo(sheet((u,v)=>f(mix(.12,.88,u),mix(.08,.92,v)).add(o),4,4,.003),'PL',gl)}
    else for(let j=0;j<3;j++){const v=.3+j*.2,a=f(.25,v).add(o),m=f(.5,v+.07).add(o),b=f(.75,v).add(o);for(const[p,q]of[[a,m],[m,b]])sweep(C,bz(p,q),.007,.007,on?'PL':CREAM,{n:2,noLine:1,glow:on})}}}
  knot(C,V(0,.02,0),.05);streamer(C,V(.02,0,0),V(.4,-.8,0),.3,.035,0);streamer(C,V(-.02,0,0),V(-.35,-.8,0),.24,.035,0,2)}},
 {id:'a6',n:"L'enroulée",f(C,on){sweep(C,bz(V(0,-.85,0),V(0,.5,0)),.02,.02,INK,{n:60,paint:t=>t<.03||Math.abs(t-.5)<.02||Math.abs(t-.78)<.02?CREAM:INK});const R=y=>.115*Math.pow(Math.max(0,1-y),.85)*(1+.25*Math.sin(y*PI));
  C.geo(new T.LatheGeometry(Array.from({length:24},(_,i)=>new T.Vector2(Math.max(.0005,R(i/23)*.82),.38+i/23*1.02)),20),on?'PL':NIGHT,{glow:on,noLine:1});
  band(C,(u,v)=>{const a=v*10*PI,y=Math.min(1,v*.93+u*(on?.085:.125)-.02),r=R(Math.max(0,y))+.004+.028*(1-u)*(1-v);return V(Math.cos(a)*r,.36+y*1.04,Math.sin(a)*r)},8,170,0,{tr:.2,both:1,th:.01});
  knot(C,V(0,.34,0),.042);streamer(C,V(0,.33,0),V(.45,-.75,0),.5,.05,0);streamer(C,V(0,.33,0),V(-.3,-.85,0),.36,.045,0,2)}},
 {id:'a7',n:'Le balluchon',f(C,on){sweep(C,bz(V(0,-.45,0),V(0,.6,0)),.024,.024,INK,{n:50,paint:t=>t<.04||Math.abs(t-.6)<.02?CREAM:INK});const ag=(x,z)=>Math.atan2(x,z);
  C.sdf([ell(V(0,.78,0),.27,.215,.225),cap(V(0,.9,0),V(0,1.01,0),.11,.045)],'P',{k:.1,cell:.0105,disp:(x,y,z)=>.016*Math.cos(ag(x,z)*9)*sst(.66,.98,y)+.012*Math.cos(ag(x,z)*7+1)*(1-sst(.58,.75,y)),paint:(x,y,z)=>{const s=y-.03*Math.sin(ag(x,z)*2);return[Math.abs(s-.7)<.013||Math.abs(s-.655)<.007?CREAM:y>.84&&Math.cos(ag(x,z)*9)<-.72?'P2':'P']}});
  if(on)for(let i=0;i<9;i++){const t=(i+.5)/9*2*PI,q=(r,y)=>V(Math.sin(t)*r,y,Math.cos(t)*r*.86);sweep(C,bz(q(.05,1.0),q(.11,.97),q(.21,.94),q(.278,.79)),s=>.017*Math.sin(PI*(s*.9+.05))+.002,.014,'PL',{...gl,n:20})}
  knot(C,V(0,1.02,0),.06);for(const S of[1,-1])band(C,(u,v)=>{const w=.085*Math.pow(Math.sin(Math.min(1,v+.08)*PI),.7)+.004;return V(S*(.03+v*.264),1.03+v*.198,0).add(V(-S*(u-.5)*w*1.2,(u-.5)*w*1.6-.12*v*v,.03*Math.cos(u*PI)+.02))},8,24,on,{tr:.14,flip:S>0?0:1})}}];
