// A. Le Vif : un liquide lourd. Il coule, éclabousse, fige, retombe.
import {V,mix,cap,ell,TAU,TR,cl,ph,out,rn,pol} from './outils.js';
const H=V(.42,1.12,.42);
// couronne d'éclaboussure
export function crown(F,o,R,h,el,N=13,fl=.35){if(h<.06)return;const ac=F.pal[el],ps=[],fire=el==='fire',ice=el==='ice',sh=el==='shock';
 ps.push({b:ell(V(o.x,h*.2,o.z),R+.3,R+.3,R+.3).b.clone(),d:(x,y,z)=>{const q=Math.hypot(x-o.x,z-o.z),r=R*(1+.12*cl(y/h)),u=Math.abs(q-r)-.075,v=Math.abs(y-h*.17)-h*.3;return Math.max(u,v)*.9}});
 for(let i=0;i<N;i++){const a=i/N*TAU+rn(i)*.22,k=.7+rn(i+9)*.5,b=pol(a,R*1.02,h*.3,o),e=pol(a,R*(1+fl*k),h*k,o);
  if(ice)F.tip('ice',pol(a,R*.96,-.05,o),e.clone().sub(b).add(V(0,.1,0)),h*k*1.35,.21,i,'P',.6);
  else if(sh){ps.push(cap(b,e,.12,.015));if(i%2===0)F.zig(e,pol((i+2)/N*TAU+rn(i+2)*.22,R*(1+fl*(.7+rn(i+11)*.5)),h*(.7+rn(i+11)*.5),o),.14,.045,ac,i,5)}
  else if(fire){ps.push(cap(b,e,.15,.07));F.tip('fire',e.clone().add(V(0,-.12,0)),V(Math.sin(a)*.35,1,Math.cos(a)*.35),h*.75*k,.15,i,'P',.3)}
  else{ps.push(cap(b,e,.13,.05),ell(e,.1,.12,.1))}}
 F.liq(ps,{cell:.06,k:.22})}
const puddle=(F,o,r,open,s=1)=>{if(r<.05)return;const rf=a=>r*(1+.13*Math.sin(a*5+s)+.08*Math.sin(a*9+s*2));F.blot(o,rf,open?[[.04,TR],[0,'P']]:[[.045,TR],[0,'P'],[-.14,'P2']])};
const drops=(F,o,n,r,t,v=1.6,s=0)=>{if(t<=0)return;for(let i=0;i<n;i++){const a=rn(i+s)*TAU,q=(.4+rn(i+s+20)*.9)*v,y=o.y+q*1.5*t-5.2*t*t+rn(i+3)*.3;if(y<.05)continue;F.drop(pol(a,q*t*1.3+.1,y,V(o.x,0,o.z)),r*(.5+rn(i+s+7)*.8)*(1-t*.5),1.35)}};
export const vif={
 proj(F,t,el){const Z=4.3;if(t<.2){const k=out(t/.2),ps=[ell(H,.06+.17*k,.06+.15*k,.06+.17*k),cap(H,V(H.x+.02,H.y-.5*k,H.z),.07,.02)];for(let i=0;i<4;i++){const a=i/4*TAU+t*20;ps.push(ell(V(H.x+Math.cos(a)*.42*(1.1-k),H.y+Math.sin(a)*.3*(1.1-k),H.z),.06,.06,.06))}F.liq(ps,{cell:.03,k:.12});if(k>.4)for(let i=0;i<4;i++)F.tip(el,H,V(Math.cos(i*1.6),.8,Math.sin(i*1.6)),.36*k,.07,i)}
  else if(t<.46){const z=mix(.6,Z-.3,ph(t,.2,.46)),c=V(.2,1.08,z),ps=[ell(c,.25,.24,.33)],g=ph(t,.2,.28);for(let i=1;i<=7;i++){const s=i/7,q=V(c.x+Math.sin(i*1.3+F.f)*.06*s,c.y-.1*s*s+Math.cos(i+F.f*.7)*.05*s,z-s*1.7*g);ps.push(i<5?ell(q,.21*(1-s)+.04,.2*(1-s)+.04,.24):ell(q,.06,.06,.11))}F.liq(ps,{cell:.04,k:.18});
   for(let i=0;i<7;i++){const a=i/7*TAU+.3;F.tip(el,V(c.x+Math.cos(a)*.16,c.y+Math.sin(a)*.16,z-.05-.12*(i%2)),V(Math.cos(a),Math.sin(a)+.15,-1.15),.62+.2*rn(i),.12,i)}
   F.band(s=>V(.2,0,z-1.2+1.5*s),s=>.15*Math.sin(s*3.14),[[0,'#5f5768']])}
  else{const k=ph(t,.46,.6),d=ph(t,.6,.95),c=V(.15,1.1,Z);if(k<1||d<.15){const g=out(k),ps=[ell(c,.3*(1-k*.3),.36,.2)];for(let i=0;i<11;i++){const a=i/11*TAU+rn(i)*.3,l=(.55+rn(i+4)*.6)*g*(1-d*3),e=V(c.x+Math.cos(a)*l,c.y+Math.sin(a)*l*.95,c.z-.35*g+rn(i)*.2);ps.push(cap(c,e,.13,.04));if(!el)ps.push(ell(e,.08,.08,.08));else F.tip(el,e.clone().lerp(c,.25),e.clone().sub(c),.5*g,.12,i,'P',.35)}F.liq(ps,{cell:.045,k:.16})}
   drops(F,c,16,.13,k*.25+d*.75,1.5);puddle(F,V(.1,0,Z),.75*out(ph(t,.5,.66))*(1-ph(t,.74,.95)),t>.66)}},
 expl(F,t,el){const o=V(0,0,3.1);if(t<.28){const k=ph(t,0,.28);puddle(F,o,.25+.75*out(k),0,t*9);F.ring(o,1.75,.07);const y=mix(3,.2,k*k);F.liq([cap(V(o.x,y,o.z),V(o.x,y+.5,o.z),.24,.04)],{cell:.04});for(let i=0;i<5;i++){const a=i/5*TAU+t*8;F.tip(el,pol(a,.5,0,o),V(0,1,0),.4*k,.1,i)}}
  else{const u=ph(t,.28,.48),d=ph(t,.56,.82),ice=el==='ice',R=mix(.45,1.35,out(u))+(ice?0:d*.2),h=1.35*Math.sin(Math.min(1,u*1.15)*1.57)*(ice?1-ph(t,.66,.86):1-d);puddle(F,o,(1.35+.4*out(u))*(1-ph(t,.8,.97)),t>.6,2);crown(F,o,R,h,el);drops(F,V(0,.6,3.1),18,.14,ph(t,.3,.95),2.3,5)}},
 trail(F,t,el){const g=ph(t,.06,.42),d=ph(t,.66,.96),at=s=>V(Math.sin(s*5)*.35,0,.5+4.4*s*Math.max(.02,g)),w=s=>(.36+.07*Math.sin(s*19+1))*cl(Math.sin(s*Math.PI)*3)*(1-d)*(d>0?cl(1.4*Math.sin(s*22)+1.6-d*2.6):1);if(g<.04){F.drop(V(0,.2,.5),.2);return}
  F.band(at,w,d>0?[[.045,TR],[0,'P']]:[[.05,TR],[0,'P'],[-.13,'P2']],120);
  if(d<.6){for(const S of[1,-1]){const P=[];for(let i=0;i<=24;i++){const s=.03+.94*i/24,p=at(s),q=at(s+.01).sub(at(s-.01)).normalize(),ww=w(s)-.05;P.push(V(p.x+q.z*ww*S,.04,p.z-q.x*ww*S))}if(!d)F.sweep(P,()=>.055,'P',{n:70,m:6})}
   for(let i=0;i<11;i++){const s=(i+.5)/11,p=at(s);F.tip(el,V(p.x+(rn(i+5)-.5)*.35,0,p.z),V((rn(i)-.5)*.5,1,(rn(i+2)-.5)*.5),(.45+rn(i)*.4)*(1-d*1.5)*cl(g*3*(1.2-s)),.14,i)}}
  if(g<1){const e=at(1);F.liq([ell(V(e.x,.5,e.z),.2,.2,.28),cap(V(e.x,.45,e.z-.2),V(e.x,.1,e.z-.7),.14,.05)],{cell:.04})}},
 sword(F,t,el){if(t<.22){const k=out(t/.22),a0=-1.5;F.sweep([pol(a0,.6,.95),pol(a0,1.1,1),pol(a0,1.65,1.05)],s=>.07+.07*Math.sin(s*9+F.f)*k,'P',{n:24});for(let i=0;i<3;i++)F.tip(el,pol(a0,.8+i*.35,1),V(.1,1,0),.4*k,.07,i);return}
  const u=out(ph(t,.22,.42)),d=ph(t,.5,.9),a0=mix(-1.6,.4,out(d)),a1=mix(-1.5,1.5,u);if(a1-a0<.1||d>=1)return;const ps=[],N=16;// nappe déchirée : trois filets qui se rejoignent, des doigts qui s'en arrachent
  for(const[R,f,g,r]of[[1.42,.12,.8,.085],[1.68,0,1,.12],[1.95,.3,.94,.075]]){let p=null;for(let i=0;i<=N;i++){const s=mix(f,g,i/N),a=mix(a0,a1,s),e=Math.sin(Math.PI*i/N)**.6,q=pol(a,R+.07*Math.sin(s*23+R*9)+.3*d*s,.98+.1*Math.sin(s*7+R)-d*.55*s);if(p)ps.push(cap(p,q,Math.max(.02,r*(1-d*.75)*e)));p=q}}
  for(let i=0;i<11;i++){const a=mix(a0,a1,(i+.9)/11.6),l=(.3+.45*rn(i+2))*u*(1-d),k=pol(a-.06,1.85,1),e=pol(a+.16,1.95+l,1.02+.18*rn(i));ps.push(cap(k,e,.11*(1-d*.6),.035),ell(e,.06,.06,.06))}F.liq(ps,{cell:.045,k:.17});
  if(d<.75)for(let i=0;i<9;i++){const s=(i+.8)/9.4,a=mix(a0,a1,s);F.tip(el,pol(a,2+.3*d,.98),V(Math.sin(a+.5),.25,Math.cos(a+.5)),(.55+.3*rn(i))*(1-d),.11,i)}
  for(let i=0;i<12;i++){const a=mix(a0,a1,rn(i)),q=ph(t,.3+rn(i+3)*.15,.95);if(q>0&&q<.9)F.drop(pol(a,2.1+q*1.2,1+q*.7-q*q*1.8),.1*(1-q))}},
 dash(F,t,el){const E=4.2,a=ph(t,0,.2),b=ph(t,.2,.46),c=ph(t,.46,.62),d=ph(t,.62,.95);if(t<.2){puddle(F,V(0,0,0),.75*out(a),0);F.liq([ell(V(0,.35*(1-a)+.1,0),.4+.1*a,.75*(1-a)+.1,.4+.1*a),...[0,1,2,3,4].map(i=>cap(pol(i*1.26,.45,.05),pol(i*1.26,.35,1.1*(1-a)),.14,.05))])}
  else if(t<.46){const z=mix(0,E,b),q=Math.max(0,z-2.6),ps=[ell(V(0,.2,z),.42,.28,.5)];for(let i=1;i<9;i++){const s=i/9;ps.push(ell(V(Math.sin(i*1.4)*.12,.12,mix(z,q,s)),.36*(1-s)+.06,.2*(1-s)+.05,.3))}for(const S of[1,-1])for(let i=0;i<4;i++){const k=V(S*.3,.2,z+.15-i*.5);ps.push(cap(k,k.clone().add(V(S*(.5-.08*i),.42-.1*i+.1*rn(i+F.f),-.55)),.15,.04))}F.liq(ps,{cell:.055});for(let i=0;i<6;i++){const s=i/6;F.tip(el,V((i%2?.25:-.25),.2,mix(z,q,s)),V(i%2?.8:-.8,.8,-.6),.7*(1-s*.5),.12,i)}F.band(s=>V(0,0,mix(-.2,z+.4,s)),s=>.4*Math.sin(s*3.1),[[.045,TR],[0,'P'],[-.13,'P2']])}
  else{const h=Math.sin(Math.PI*cl(c*.8+.12))*(1-d);puddle(F,V(0,0,E),1.0*(1-d),t>.66);if(c<1||d<.3)crown(F,V(0,0,E),.62+.25*c,h,el,9,.4);drops(F,V(0,.5,E),10,.11,ph(t,.46,.95),1.6);if(c<1)F.band(s=>V(0,0,mix(E*c,E-.4,s)),s=>.34*Math.sin(s*3.1)*(1-c),[[.045,TR],[0,'P']])}
  return t<.2?{s:1-.95*a,z:0}:t<.46?{s:0,z:0}:{s:out(ph(t,.46,.58)),z:E}}
};
