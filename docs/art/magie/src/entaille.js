// B. L'Entaille : la magie coupe le décor. Derrière : le noir étoilé. Les lèvres : la couleur du joueur.
import {T,V,mix,TAU,TR,cl,ph,out,rn,pol} from './outils.js';
// M(u,v)->V : u dans [0,1] le long de la coupure, v en mètres en travers ; w ouverture ; lip rayon des lèvres
export function tear(F,M,w,{lip=.06,n=40,jag=.22,sd=0}={}){const pr=u=>Math.max(0,Math.sin(Math.PI*u))**.75*(1+jag*(rn(Math.round(u*n)+sd)-.5)*2),L=[],R=[];for(let i=0;i<=n;i++){const u=i/n,k=w*pr(u);L.push(M(u,k));R.push(M(u,-k*(.85+.3*rn(i+sd+50))))}
 if(w>.02){const P=[],I=[];for(let i=0;i<=n;i++){P.push(L[i].x,L[i].y,L[i].z,R[i].x,R[i].y,R[i].z);if(i){const a=i*2;I.push(a-2,a-1,a,a-1,a+1,a)}}const G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(P,3));G.setIndex(I);F.flat(G,'VOID',5,0)}
 const r=s=>lip*(.25+Math.max(0,Math.sin(Math.PI*s))**.5*(.85+.3*rn(Math.round(s*30)+sd)));F.sweep(L,r,'P',{lin:1,n:n*2,m:6});F.sweep(R,r,'P',{lin:1,n:n*2,m:6})}
export function stitch(F,M,k,l=.2){for(let i=0;i<k;i++){const u=(i+.7)/(k+.4);F.sweep([M(u-.012,-l),M(u,0).add(V(0,.05,0)),M(u+.014,l)],()=>.028,'P',{n:6,m:5})}}
const go=(F,el,M,k,l,r,dir,s0=0)=>{for(let i=0;i<k;i++){const u=.12+.76*(i+.5)/k;F.tip(el,M(u,0),dir(u,i),l*(.7+.6*rn(i+s0)),r,i+s0,F.pal[el]||'PL',2)}};
const face=F=>{const v=V(0,0,1).cross(F.cam).normalize();if(v.y<0)v.negate();return v};
const star=(R,o,sd=0)=>a=>{const n=8,x=((a/TAU*n)%n+n)%n,i=Math.floor(x),f=x-i,tri=1-2*Math.abs(f-.5),len=R*(.62+.55*rn(i+sd));return len*(o*.36+(1-o*.36)*tri**(1.2+2.6*(1-o)))};
export const entaille={
 proj(F,t,el){const v=face(F),Z=4.4,y=1.1,Mz=(c,l)=>(u,w)=>V(.2,y,c+(u-.5)*l).addScaledVector(v,w);if(t<.2){const k=t/.2,M=(u,w)=>V(.42,1.15+(u-.5)*1.1*out(Math.min(1,k*2)),.5+w);tear(F,M,.24*ph(k,.45,1),{lip:.05});if(k>.6)go(F,el,M,4,.4*k,.08,(u,i)=>V(0,u-.4,i%2?1:-1),3)}
  else if(t<.46){const z=mix(.8,Z-.6,ph(t,.2,.46)),g=ph(t,.2,.28),M=Mz(z,1.7);F.sweep([V(.2,y,z-.7),V(.2,y,z-1.5*g-.8),V(.2,y,z-2.4*g-.81)],s=>.045*(1-s),'P',{n:16,m:6});go(F,el,M,6,.62,.12,(u,i)=>v.clone().multiplyScalar(i%2?1:-1).add(V(0,.15,-.75)));tear(F,M,.3,{lip:.085,jag:.12})}
  else{const k=out(ph(t,.46,.53)),d=ph(t,.6,.82),e=ph(t,.82,.97),c=V(.1,y,Z);for(const S of[1,-1]){const ax=V(0,0,S*.8).addScaledVector(v,.85).normalize(),nx=V(0,0,.85).addScaledVector(v,-S*.8).normalize(),l=2.5*k*(1-e);if(l<.1)continue;const M=(u,w)=>c.clone().addScaledVector(ax,(u-.5)*l).addScaledVector(nx,w).addScaledVector(F.cam,.5+S*.05);tear(F,M,.3*k*(1-d),{lip:.075*(1-e),sd:S*9+20});if(d<.7)go(F,el,M,6,.75*(1-d),.13,(u,i)=>nx.clone().multiplyScalar(i%2?1:-1).add(V(0,.3,-.2)),S*5+9);if(d>.6)stitch(F,M,5,.17*(1-e))}}},
 expl(F,t,el){const o=V(0,0,3.1),k=out(ph(t,.26,.36)),d=ph(t,.56,.8),e=ph(t,.84,.98),R=1.75;if(t<.26)F.ring(o,R,.07);
  const w=t<.26?.05:mix(.15,1,k)*(1-d),rr=R*(t<.26?out(t/.26)*.8:1)*(1-e);if(rr<.1)return;
  if(w>.12){const f=star(rr,w);F.blot(o,f,[[.06,TR],[0,'P'],[-.11,'VOID']],192);const P=[];for(let i=0;i<192;i++){const a=i/192*TAU;P.push(pol(a,Math.max(.05,f(a)-.05),.05,o))}F.sweep(P,()=>.06*(.5+w*.5),'P',{closed:1,n:260,m:6})}
  else for(let i=0;i<8;i++){const a=(i+.5)/8*TAU,l=rr*(.62+.55*rn(i)),M=(u,v)=>pol(a,u*l,.04,o).add(V(Math.cos(a)*v,0,-Math.sin(a)*v));F.sweep([0,.3,.6,1].map(u=>M(u,(rn(i+u*7)-.5)*.12)),s=>.055*(1.1-s),'P',{n:14,m:6});if(d>0&&!e&&l>.3)stitch(F,M,3,.15)}
  if(k>0&&d<.8){const l=1.5*k*(1-d*1.1);for(let i=0;i<12;i++){const a=i/12*TAU+.2,q=i%3?.75:.25;F.tip(el,pol(a,q*(.7+.5*rn(i)),0,o),V(Math.sin(a)*q*.7,1,Math.cos(a)*q*.7),l*(.6+.6*rn(i+4))*(i%3?1:1.25),.19,i,F.pal[el]||'PL',2)}}},
 trail(F,t,el){const g=ph(t,.05,.42),d=ph(t,.66,.88),e=ph(t,.88,.99),L=4.5*Math.max(.03,g),M=(u,w)=>V(Math.sin(u*g*5)*.3+w,.045,.4+u*L*(1-e*.5)),w=.34*(1-d);if(e>=1)return;tear(F,M,w,{lip:.07*(1-e),n:60,jag:.35});F.band(u=>M(u,0),u=>(w+.12)*Math.max(0,Math.sin(Math.PI*u))**.6,[[.04,TR]]);if(d<.7)go(F,el,M,10,.75*(1-d)*cl(g*2),.14,(u,i)=>V((rn(i)-.5)*.6,1,(rn(i+3)-.5)*.5));if(d>.6&&!e)stitch(F,M,9,.2);
  if(g<1&&g>.03){const z=.4+L,v=face(F);tear(F,(u,q)=>V(Math.sin(g*5)*.3,.75,z+(u-.6)).addScaledVector(v,q),.2)}},
 sword(F,t,el){if(t<.22){const k=out(t/.22);F.sweep([pol(-1.5,.55,.95),pol(-1.5,.55+1.2*k,1.02)],()=>.04,'P',{lin:1,n:8,m:6});go(F,el,u=>pol(-1.5,.6+1.1*u,1),3,.45*k,.08,()=>V(0,1,0));return}
  const u=out(ph(t,.22,.38)),d=ph(t,.54,.78),e=ph(t,.8,.96),a1=mix(-1.45,1.5,u),a0=-1.5,M=(s,w)=>pol(mix(a0,a1,s),1.7+w*.9-.2*(1-Math.sin(Math.PI*s)),1+.06*Math.sin(s*5));if(e>=1)return;tear(F,M,.42*(1-d)*Math.min(1,u*1.4),{lip:.08*(1-e),n:54,jag:.1});if(d<.75)for(let i=0;i<8;i++){const s=(i+.9)/8.8,a=mix(a0,a1,s);F.tip(el,pol(a,1.75,1),V(Math.sin(a),.35,Math.cos(a)),(1+.4*rn(i))*(1-d)*u,.13,i,F.pal[el]||'PL',2)}if(d>.6&&!e)stitch(F,M,7,.16)},
 dash(F,t,el){const E=4.2,a=ph(t,0,.12),b=ph(t,.12,.22),c=ph(t,.2,.44),d=ph(t,.42,.52),e=ph(t,.62,.9),ax=V(F.cam.x,0,F.cam.z).normalize(),sd=V(ax.z,0,-ax.x),side=(u,i)=>sd.clone().multiplyScalar(i%2?1:-1).add(V(0,.35,0));
  const door=(z,w,h)=>{if(h<.05)return;const M=(u,v)=>V(0,1.15+(u-.5)*2.5*h,z).addScaledVector(sd,v).addScaledVector(ax,-.45);tear(F,M,w,{lip:.085,n:36});return M};
  if(t<.44){const M=door(0,.62*Math.sin(Math.PI*cl(ph(t,.02,.36)*.96+.02)),out(a)*(1-ph(t,.36,.44)));if(M&&t>.06&&t<.28)go(F,el,M,6,.7,.11,side)}
  if(t>.2&&t<.7){const q=ph(t,.5,.7);F.sweep([V(0,.04,mix(.2,E,q*.95)),V(.08,.04,mix(.2,E,Math.max(q*.97,c*.5))),V(-.05,.04,mix(.25,E+.05,Math.max(q,c)))],()=>.05*(1-q*.6),'P',{n:20,m:6});if(q<.4&&c>.1)stitch(F,(u,v)=>V(v,.04,mix(.3,E*c,u)),Math.round(8*c),.14)}
  if(t>.38){const M=door(E,.66*Math.sin(Math.PI*cl(ph(t,.38,.82)*.9+.08)),out(d)*(1-e));if(M&&t<.66)go(F,el,M,7,.95*d*(1-ph(t,.56,.66)),.13,side,7)}
  return t<.22?{s:1,sx:1-.97*b,z:0}:t<.42?{s:0,z:0}:{s:1,sx:Math.max(.03,out(d)),z:E}}
};
