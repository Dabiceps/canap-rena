// C. LES CARAPACES : une arme est un insecte qui dort ; pour frapper, elle ouvre sa carapace et la lumière est dessous.
import {T,V,mix,eul,cap,ell,NIGHT,INK,CREAM,LAQ,PI,gl,bz,M,sweep,plate,inset,ellp,smooth,bolt,cord} from './outils.js';
import {sst,box,mesh} from './kit.js';
const LQ={sp:1},rz=(a,x,y,z)=>new T.Matrix4().makeRotationZ(a).setPosition(x,y,z);
const wing=(C,pts,mat,on,c='P2')=>{if(on){plate(C,pts,[],'PL',{d:.008,b:0,glow:1,mat});plate(C,pts,[inset(pts,.012)],'P',{d:.02,b:.004,sp:1,mat})}else plate(C,pts,[],c,{d:.012,b:.003,sp:1,mat})};
const leaf=(L,w,S=1,n=22)=>{const a=[],k=[];for(let i=0;i<=n;i++){const t=i/n;a.push([S*(w*Math.pow(Math.sin(Math.pow(t,.72)*PI),.8)+.004),t*L]);k.push([-S*(w*.55*Math.sin(Math.pow(t,1.1)*PI)+.004),t*L])}return[...a,...k.reverse()]};
// élytres : deux demi-coques nervurées posées à y0, ouvertes de l'angle a
const elytra=(C,{y0,L,w,t,a=0,z=0,c='P',cell=.0095,tip=1})=>{for(const S of[1,-1]){const e=ell(V(0,L*.5,0),w,L*.53,t),f={b:e.b,d:(x,y,q)=>{const k=1+.3*tip*sst(L*.45,L,y);return e.d(x*k,y,q*k)*.8}};
 C.geo(mesh([f],{k:0,cell,cut:[box(V(-S*w*1.5+S*.004,L*.5,0),w*1.5,L,t*3,0)],disp:(x,y)=>-.006*Math.pow(Math.abs(Math.cos(x/w*PI*2.1)),14)*sst(.02,.12,y)*(1-sst(L*.8,L,y))}),c,{...LQ,mat:rz(-S*a,S*a*.12,y0,z)})}};
const eye=(C,p,r,on)=>C.geo(new T.SphereGeometry(r,16,12),on?'PL':'P',{glow:on,sp:1,mat:M(p)});
const horn=(C,P,r,c=LAQ,o={})=>sweep(C,P,t=>r*(1-t)**.8+.002,t=>r*.8*(1-t)**.8+.002,c,{...LQ,n:30,...o});
const ringed=(C,a,b,r,k)=>{const f=t=>r*(.88+.2*Math.abs(Math.sin(t*PI*k)));sweep(C,bz(V(0,a,0),V(0,b,0)),f,f,LAQ,{...LQ,n:k*10,paint:t=>Math.abs(Math.sin(t*PI*k))<.2?CREAM:LAQ})};
export const D=[
 {id:'c1',n:'La libellule',f(C,on){ringed(C,-.24,.06,.022,5);C.sdf([ell(V(0,.1,0),.06,.085,.055),ell(V(0,.2,0),.045,.06,.042)],LAQ,{...LQ,k:.02,cell:.007});for(const S of[1,-1])eye(C,V(S*.042,.04,.03),.036,on);
  const n=8;for(let i=0;i<n;i++){const y0=mix(.24,1.2,i/n),y1=mix(.24,1.2,(i+1)/n),w=mix(.05,.04,i/n),g=on?.012:.003;if(on)sweep(C,bz(V(0,y0-.01,0),V(0,y1+.01,0)),w*.62,.016,'PL',{...gl,n:2,sec:'hex'});sweep(C,bz(V(0,y0+g,0),V(0,y1-g,0)),t=>w*mix(.72,1.12,t),t=>mix(.018,.028,t),i%2?LAQ:'P',{...LQ,n:4,sec:'hex'})}
  sweep(C,bz(V(0,1.2,0),V(0,1.52,0)),t=>.046*(1-t)**.75+.001,t=>.02*(1-t)+.001,on?'PL':CREAM,{...LQ,n:16,sec:'dia',glow:on});
  for(const S of[1,-1])for(const[a,L,w,y]of on?[[1.22,.46,.06,.2],[1.78,.4,.065,.13]]:[[2.55,.36,.045,.16],[2.85,.32,.04,.12]])wing(C,leaf(L,w,S),rz(-S*a,S*.035,y,a>1.5?-.02:.02),on,'P')}},
 {id:'c2',n:'Le scarabée',f(C,on){ringed(C,-.38,.06,.027,6);C.sdf([ell(V(0,.15,0),.185,.095,.085),cap(V(-.12,.1,0),V(.12,.1,0),.06)],LAQ,{...LQ,k:.05,cell:.009});C.sdf(box(V(0,.225,0),.16,.012,.06,.01),CREAM,{...LQ,cell:.008});
  for(const S of[1,-1])horn(C,bz(V(S*.13,.12,0),V(S*.34,.06,0),V(S*.36,.3,0)),.042);
  elytra(C,{y0:.22,L:1.06,w:.2,t:.075,a:on?.17:0});if(on)sweep(C,bz(V(0,.2,0),V(0,1.55,0)),t=>.15*Math.pow(Math.sin((t*.96+.04)*PI),.6)*(1-.35*t)+.001,t=>.026*(1-t)+.001,'PL',{...gl,n:60,sec:'dia'});else sweep(C,bz(V(0,.22,0),V(0,1.3,0)),.006,.066,INK,{n:2,noLine:1,sec:'dia'})}},
 {id:'c3',n:'La mante',rot:1,f(C,on){C.sdf([cap(V(-.1,0,0),V(.1,0,0),.034),ell(V(0,.075,0),.07,.07,.05)],LAQ,{...LQ,k:.03,cell:.008});for(const S of[1,-1])eye(C,V(S*.055,.12,.02),.03,on);
  for(const S of[1,-1]){const F=bz(V(S*.08,0,0),V(S*.2,.22,0),V(S*.42,.3,0),V(S*.52,.2,0)),B=bz(V(S*.5,.23,0),V(S*.72,.2,0),V(S*.9,-.06,0),V(S*.7,-.42,0));
   const tooth=(P,t,a,l,r,back)=>{const p=P(t),d=P(t+.01).sub(P(t)).normalize(),n=V(d.y,-d.x,0).multiplyScalar(S);sweep(C,bz(p.clone().addScaledVector(n,a),p.clone().addScaledVector(n,l).addScaledVector(d,back)),q=>r*(1-q)+.001,q=>r*.85*(1-q)+.001,on?'PL':CREAM,{...LQ,glow:on,n:5})};
   sweep(C,F,t=>.032+.05*Math.sin(Math.min(1,t*1.05)*PI),t=>.02+.026*Math.sin(t*PI),'P',{...LQ,n:44});C.geo(new T.SphereGeometry(.046,18,14),CREAM,{...LQ,mat:M(V(S*.515,.215,0))});horn(C,B,.05,LAQ,{n:50});
   for(let i=0;i<6;i++)tooth(B,.16+i*.125,.015,.1-.008*i,.019,-.03);for(let i=0;i<4;i++)tooth(F,.3+i*.16,.05,.12,.016,0);
   cord(C,B(.95),V(0,on?-.6:-.4,0),B(.95),on)}if(on)bolt(C,-.6,.6)}},
 {id:'c4',n:'Le lucane',f(C,on){sweep(C,bz(V(0,-.02,-.04),V(0,-.07,-.2)),.022,.028,LAQ,{...LQ,n:10});C.sdf([ell(V(0,-.2,-.02),.11,.26,.06)],LAQ,{...LQ,cell:.009});
  C.sdf([ell(V(0,.12,.01),.155,.09,.075)],LAQ,{...LQ,cell:.008});C.sdf(box(V(0,.035,.02),.12,.012,.055,.01),CREAM,{...LQ,cell:.008});C.sdf([ell(V(0,.26,.01),.12,.085,.06),cap(V(-.1,.29,.01),V(.1,.29,.01),.045)],LAQ,{...LQ,k:.03,cell:.008});for(const S of[1,-1])eye(C,V(S*.135,.25,.02),.028,on);
  elytra(C,{y0:-.48,L:.52,w:.155,t:.1,z:.005,cell:.008,tip:.3});
  for(const S of[1,-1]){const P=bz(V(S*.08,.3,.01),V(S*.5,.38,.01),V(S*.52,.88,.01),V(S*.1,1.06,.01));sweep(C,P,t=>.05*(1-t)**.7+.004,t=>.036*(1-t)**.7+.003,'P',{...LQ,n:50,paint:t=>t<.12?CREAM:t>.86?LAQ:'P'});
   for(const[t,l]of[[.42,.13],[.66,.085],[.78,.06]]){const p=P(t),d=P(t+.01).sub(P(t)).normalize(),n=V(-d.y,d.x,0).multiplyScalar(S);sweep(C,bz(p,p.clone().addScaledVector(n,l*.6).addScaledVector(d,.02),p.clone().addScaledVector(n,l).addScaledVector(d,.06)),q=>.03*(1-q)+.001,q=>.022*(1-q)+.001,on?'PL':LAQ,{...LQ,glow:on,n:10})}
   if(on)wing(C,leaf(.5,.1,S),rz(-S*2,S*.05,.02,.03),1);cord(C,P(.5),V(0,on?.05:.33,.07),P(.5),on)}if(on)bolt(C,.05,1.2,.075)}},
 {id:'c5',n:'Le papillon',f(C,on){C.sdf([cap(V(0,.02,0),V(0,.22,0),.026,.04),cap(V(0,.24,0),V(0,.36,0),.05,.042)],LAQ,{k:.02,cell:.007,paint:(x,y)=>[y>.23&&y<.3?CREAM:(y*28|0)%2?LAQ:NIGHT]});C.sdf(ell(V(0,.42,0),.036,.036,.034),LAQ,{...LQ,cell:.006});for(const S of[1,-1]){eye(C,V(S*.026,.43,.02),.016,on);sweep(C,bz(V(S*.015,.45,0),V(S*.06,.58,0),V(S*.17,.62,0)),t=>.006+.016*Math.sin(t*PI),.004,CREAM,{n:20,sec:'hex'});
   const mat=new T.Matrix4().makeRotationY(-S*(on?.3:.95)),p=a=>smooth(a.map(([x,y])=>[S*x,y]),70),fw=[[.02,.34],[.14,.5],[.36,.64],[.47,.62],[.44,.48],[.37,.34],[.22,.25],[.03,.25]],hw=[[.02,.25],[.2,.24],[.34,.16],[.35,.02],[.27,-.1],[.2,-.14],[.17,-.04],[.08,.06]];
   for(const[w,cx,cy,r]of[[fw,.31,.47,.068],[hw,.235,.07,.055]]){const o=p(w);plate(C,o,[],'P',{d:.018,b:.004,mat,...LQ});plate(C,inset(o,.022),[],LAQ,{d:.024,b:0,mat,noLine:1,...LQ});plate(C,inset(o,.05),[],on?'PL':'P',{d:.029,b:0,mat,noLine:1,...(on?{glow:1}:LQ)});
    for(const[k,c,d]of[[1.25,LAQ,.033],[1,CREAM,.038],[.62,LAQ,.043],[.34,on?'PL':'P',.05]])plate(C,ellp(S*cx,cy,r*k,r*k*1.08,30),[],c,{d,b:0,mat,noLine:1,...(c==='PL'?{glow:1}:LQ)})}}}},
 {id:'c6',n:'La guêpe',f(C,on){ringed(C,-.85,.48,.021,9);C.sdf([ell(V(0,.5,0),.06,.07,.056)],LAQ,{...LQ,cell:.007});const r=t=>.112*Math.pow(Math.sin(Math.pow(t*.97+.02,.75)*PI),.85)+.006,Y=t=>V(0,mix(.56,1.12,t),0);
  for(let i=0;i<6;i++){const a=i/6,f=t=>r(t)*(1+.3*(t-a)),g=on&&!(i%2);sweep(C,Y,f,t=>f(t)*.85,i%2?LAQ:g?'PL':'P',{...LQ,glow:g,n:12,t0:a+.004,t1:a+1/6-.004})}
  sweep(C,bz(V(0,1.08,0),V(0,1.6,0)),t=>.03*(1-t)**.8+.001,t=>.026*(1-t)**.8+.001,on?'PL':CREAM,{...LQ,glow:on,n:24,sec:'dia'});
  for(const S of[1,-1]){wing(C,leaf(on?.48:.4,on?.085:.05,S),rz(-S*(on?1.15:2.72),S*.04,.52,-.02),on,'P');for(const y of[.5,.46])horn(C,bz(V(S*.04,y,0),V(S*.16,y+.02,.03),V(S*.15,y-.16,.05)),.013)}}},
 {id:'c7',n:'Les hannetons',pair:1,f(C,on){C.sdf([ell(V(0,0,.02),.1,.14,.075)],LAQ,{...LQ,cell:.008});C.sdf([ell(V(0,.15,.03),.115,.07,.075)],LAQ,{...LQ,cell:.007});C.sdf(box(V(0,.085,.035),.1,.01,.06,.01),CREAM,{...LQ,cell:.007});
  elytra(C,{y0:-.22,L:.31,w:.135,t:.11,z:.03,cell:.007,tip:.2});for(const S of[1,-1]){eye(C,V(S*.075,.2,.05),.024,on);horn(C,bz(V(S*.045,.2,.04),V(S*.13,.3,.05),V(S*.05,.42,.06)),.03,CREAM);for(let i=0;i<3;i++)horn(C,bz(V(S*.1,.06-.08*i,0),V(S*.2,.08-.09*i,0),V(S*.19,-.03-.1*i,-.06)),.014);
   if(on)for(const[a,L,w]of[[1.25,.42,.085],[1.95,.36,.08]])wing(C,leaf(L,w,S),rz(-S*a,S*.07,0,.06),1)}}}];
