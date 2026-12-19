// B. LE CREUX : une arme est un contour, la partie qui frappe est un trou, et la magie remplit le trou.
import {T,V,mix,cap,IVORY,LAQ,PI,bz,M,sweep,plate,film,inset,ellp,bolt,cord} from './outils.js';
import {sst} from './kit.js';
const IV={sp:1};
const hole=(C,h,on,d=.05,o={})=>{plate(C,inset(h,-.004),[inset(h,.014)],'P',{d:d+.012,b:.003,sp:1,...o});if(on)film(C,inset(h,.013),o)};
const frame=(C,out,hs,on,d=.05,o={})=>{plate(C,out,hs,IVORY,{d,b:.011,...IV,...o});hs.forEach(h=>hole(C,h,on,d,o))};
const stick=(C,a,b,r=.02,z=0)=>sweep(C,bz(V(0,a,z),V(0,b,z)),r*1.05,r*.95,LAQ,{sec:'bar',n:20,sp:1});
// lame courbe entre deux bords ; le trou suit la même courbe, à la part f de la largeur
const curved=(R,Q,f,a,b,n=36)=>{const cut=(e,t0,t1)=>{const r=[],l=[];for(let i=0;i<n;i++){const t=mix(t0,t1,i/(n-1)),p=R(t),q=Q(t),k=e+(e?.5-e:0)*Math.pow(Math.abs(2*i/(n-1)-1),8)*.96;r.push(p.clone().lerp(q,k));l.push(p.clone().lerp(q,1-k))}return[...r,...l.reverse()].map(p=>[p.x,p.y])};return[cut(0,0,.995),cut(f,a,b)]};
const P2=(...a)=>bz(...a.map(([x,y])=>V(x,y,0)));
export const B=[
 {id:'b1',n:'Le chas',f(C,on){stick(C,-.24,.1);const[o,h]=curved(P2([.045,.07],[.17,.45],[.15,1.0],[-.07,1.5]),P2([-.045,.07],[-.06,.5],[.04,1.0],[-.07,1.5]),.27,.1,.84);frame(C,o,[h],on,.036);
  plate(C,[[-.03,.06],[.03,.06],[.1,.1],[.17,.2],[.1,.02],[.03,-.01],[-.03,-.01],[-.08,.02]],[],IVORY,{d:.05,b:.006,...IV});frame(C,ellp(0,-.29,.06,.06,26),[ellp(0,-.29,.034,.034,22)],on,.03)}},
 {id:'b2',n:'La porte',f(C,on){stick(C,-.36,.16,.025);const[o,h]=curved(P2([.1,.13],[.2,.4],[.46,.95],[.36,1.35],[-.12,1.62]),P2([-.1,.13],[-.22,.45],[-.12,.8],[.1,1.2],[-.12,1.62]),.17,.16,.85);frame(C,o,[h],on,.066);
  plate(C,[[-.055,.09],[.055,.09],[.04,.18],[-.04,.18]],[],LAQ,{d:.08,b:.01,sp:1});frame(C,ellp(0,-.42,.07,.07,26),[ellp(0,-.42,.038,.038,22)],on,.045)}},
 {id:'b3',n:'Le croissant',rot:1,f(C,on){const cy=-.42,ar=(R,c,a0,a1)=>ellp(0,c,R,R*.94,44,a0,a1),o=[...ar(.7,cy+.1,-.22,PI+.22),...ar(.62,cy-.02,PI+.02,-.02)],h=[1,-1].map(S=>{const p=[];for(let i=0;i<=26;i++){const t=mix(.06,1.34,i/26);p.push([S*Math.cos(t)*.665,cy+.1+Math.sin(t)*.625])}for(let i=26;i>=0;i--){const t=mix(.1,1.34,i/26);p.push([S*Math.cos(t)*.632,cy+.005+Math.sin(t)*.603])}return p}),dm=[[-.04,.24],[0,.31],[.04,.24],[0,.17]];
  frame(C,o,h,on,.05);plate(C,[[-.085,.07],[-.11,.12],[-.13,.29],[0,.36],[.13,.29],[.11,.12],[.085,.07]],[dm],IVORY,{d:.075,b:.012,...IV});hole(C,dm,on,.075);C.sdf(cap(V(-.085,.06,0),V(.085,.06,0),.03),LAQ,{sp:1,cell:.008});
  cord(C,V(-.67,-.46,0),V(0,on?-.6:-.46,0),V(.67,-.46,0),on);if(on)bolt(C,-.6,.62)}},
 {id:'b4',n:"L'équerre",f(C,on){sweep(C,bz(V(0,-.42,-.03),V(0,.75,-.03)),t=>mix(.045,.025,sst(0,.4,t)),.032,LAQ,{sec:'bar',n:20,sp:1});sweep(C,bz(V(0,-.02,-.05),V(0,-.07,-.2)),.02,.028,LAQ,{sec:'bar',n:4,sp:1});
  const h=S=>[[S*.036,.28],[S*.36,.185],[S*.385,.215],[S*.036,.79]];frame(C,[[0,.98],[-.06,.9],[-.5,.2],[-.47,.12],[-.38,.1],[0,.2],[.38,.1],[.47,.12],[.5,.2],[.06,.9]],[h(1),h(-1)],on,.05,{mat:M(V(0,0,.03))});
  cord(C,V(-.46,.12,.03),V(0,on?-.12:.1,.06),V(.46,.12,.03),on);plate(C,[[-.065,-.44],[.065,-.44],[.05,-.36],[-.05,-.36]],[],IVORY,{d:.11,b:.012,...IV,mat:M(V(0,0,-.03))});if(on)bolt(C,-.12,1.16,.075)}},
 {id:'b5',n:'La pleine lune',f(C,on){const c=.3,hf=(S,r,x,a0,a1)=>Array.from({length:26},(_,i)=>{const t=mix(a0,a1,i/25);return[S*(x+Math.cos(t)*r),c+Math.sin(t)*r]});
  for(const S of[1,-1]){const mat=new T.Matrix4().makeRotationY(-S*(on?.34:.85)),cr=hf(S,.27,.03,-.9,1.5),ci=hf(S,.2,-.03,-.62,1.22).reverse();frame(C,[...hf(S,.35,.01,-PI/2,PI/2)],[[...cr,...ci],hf(S,.13,.04,-PI/2,PI/2)],on,.042,{mat})}
  sweep(C,bz(V(0,-.1,0),V(0,.7,0)),.026,.026,'P',{sp:1,n:24,paint:t=>(t*6|0)%2?'P':LAQ})}},
 {id:'b6',n:'La fourche',f(C,on){stick(C,-.85,.6,.019);const R=s=>P2([s*.03,.44],[s*.5,.72],[s*.12,1.12],[0,1.6]),[o,h]=curved(R(1),R(-1),.2,.14,.8);frame(C,o,[h],on,.044);
  for(const S of[1,-1])sweep(C,P2([S*.03,.52],[S*.22,.46],[S*.27,.66]),t=>.026*(1-t)+.003,t=>.02*(1-t)+.003,IVORY,{sec:'bar',n:20,sp:1});frame(C,ellp(0,-.9,.06,.06,26),[ellp(0,-.9,.034,.034,22)],on,.036)}},
 {id:'b7',n:"L'anneau",f(C,on){const o=[];for(let i=0;i<7;i++)for(let j=0;j<10;j++){const t=(i+j/10)/7*2*PI,r=mix(.4,.505,Math.pow(j/10,1.6));o.push([Math.cos(t)*r,Math.sin(t)*r])}
  frame(C,o,[1,-1].map(S=>ellp(0,S*.03,.315,.315*S,30,.12,PI-.12)),on,.05);sweep(C,bz(V(-.29,0,0),V(.29,0,0)),.028,.032,LAQ,{sec:'bar',n:20,sp:1})}}];
