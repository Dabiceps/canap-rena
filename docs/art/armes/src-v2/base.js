// v4 : la base des persos refaite. On juge le corps, le visage et les matières ; le costume est volontairement simple et le même partout.
// L = trait net ; M = sang d'étoile ; N = taillé au pinceau.
import {T,V,mix,sst,eul,cap,ell,box,ring,squash,blade,align,ik,mesh} from './kit.js';
import {Hero,mat,faceTex,lockGeo,band,cloth,INK,BONE} from './matiere.js';
function head(C,J,G,o){const R=G.R,Q=eul(o.hp??.03,o.hyaw||0,o.hroll||0),iQ=Q.clone().invert(),c=J.hd,L=(x,y,z)=>V(x*R,y*R,z*R).applyQuaternion(Q).add(c),E=(p,a,b,d)=>ell(L(...p),a*R,b*R,d*R,Q),f=o.f,j=o.st==='N'?1.1:1;
 const ps=[E([0,.22,-.1],.83,.8,.88),cap(L(0,-.12,.2),L(0,-.72,.38),.59*R,(f?.155:.225*j)*R),E([0,-.18,.3],f?.63:.64,.5,.5)];
 if(!f)ps.push(cap(L(-.35*j,-.52,.14),L(.35*j,-.52,.14),.18*R));
 const g=mesh(ps,{k:.06,cell:.0065}),p=g.attributes.position,n=g.attributes.normal,fu=new Float32Array(p.count*3),q=V(0,0,0),m=V(0,0,0);
 for(let i=0;i<p.count;i++){q.fromBufferAttribute(p,i).sub(c).applyQuaternion(iQ).multiplyScalar(1/R);m.fromBufferAttribute(n,i).applyQuaternion(iQ);fu.set([q.x,q.y,q.z>0?m.z:0],i*3);
  // ombre de visage propre : normales lissées vers un ovale, menton gardé
  const s=V(q.x*.95,(q.y+.05)*.45,q.z+.35).normalize(),k=q.z>0?.82*sst(-1.0,-.66,q.y):0;m.lerp(s,k).normalize().applyQuaternion(Q);n.setXYZ(i,m.x,m.y,m.z)}
 g.setAttribute('fu',new T.BufferAttribute(fu,3));C.geo(g,o.skin,{ty:'skin',mat2:mat(o.st,faceTex(o,C.P)),noRec:1});
 C.sdf(cap(L(0,-.3,.8),L(0,-.4,.875),.028*R,.05*R),o.skin,{ty:'skin',cell:.003,noLine:1,noRec:1});
 for(const s of[1,-1]){if(o.ear)C.geo(lockGeo([L(s*.74,-.2,-.02),L(s*.98,.02,-.2),L(s*1.3,.22,-.42),L(s*1.62,.5,-.66)],L(0,0,.9),.17*R,{th:.35,r0:.7}),o.skin,{ty:'skin',noRec:1});else C.sdf(E([s*.84,-.1,-.06],.09,.22,.15),o.skin,{ty:'skin',cell:.006,k:0})}
 return{E,L,R,c}}
// ---- coiffures : mèches en unités de tête [points, largeur, options]
const fr=(x0,x1,y1,w,z=.98)=>[[[x0*.3,1.02,-.25],[x0*.7,1.16,.3],[x0*1.02,.86,.86],[mix(x0,x1,.6),.5,1.03],[x1,y1,z]],w*1.22];
const side=(s,y,w,x=.86,z=.42)=>[[[s*.25,1.04,-.1],[s*.74,.84,.3],[s*.9,.25,z],[s*.9,mix(.2,y,.55),z+.1],[s*x,y,z+.16]],w*1.6];
const HAIR=[
 // homme : mèches relevées, balayées
 ()=>[fr(-.1,-.5,.2,.23),fr(.1,-.18,.12,.2),fr(.25,.22,.24,.2),fr(.45,.6,.16,.23),side(1,-.38,.18),side(-1,-.45,.18),
  ...[[-.75,.9],[-.35,1.18],[.1,1.3],[.5,1.16],[.85,.86]].map(([x,y],i)=>[[[x*.4,.8,.3],[x*.75,y+.02,.1],[x*1.15+.1,y+.18,-.45],[x*1.35+.25,y+.12+.06*(i%2),-1.05]],.42]),
  ...[-.95,-.5,0,.5,.95].map((x,i)=>[[[x*.6,.75,-.35],[x*1.05,.6,-.85],[x*1.15,.1,-1.12],[x*1.2+.12,-.35-.12*(i%2),-1.42]],.46]),
  ...[-.7,-.25,.25,.7].map((x,i)=>[[[x,.1,-.7],[x*1.05,-.35,-.95],[x*.95,-.8,-.86],[x*.95+.1,-1.12-.1*(i%2),-1.02]],.36])],
 // femme : longs, emportés
 ()=>[fr(-.15,-.56,.1,.24),fr(.05,-.22,.02,.2),fr(.2,.14,.16,.17),fr(.42,.62,.06,.24),side(1,-1.35,.2,.8),side(-1,-1.5,.2,.82),side(1,-.6,.15,.9,.3),
  ...[-.8,-.4,0,.4,.8].map(x=>[[[x*.3,1.0,.15],[x*.72,1.08,-.3],[x*.92,.6,-.88],[x*.98,-.35,-1.05]],.48]),
  ...[-1,-.66,-.33,0,.33,.66,1].map((x,i)=>[[[x*.8,.45,-.45],[x*.95,-.5,-.85],[x*1.05+.25,-1.9,-1.15-.1*(i%2)],[x*1.25+.9,-2.9-.35*(i%3),-1.55],[x*1.3+1.75,-3.5-.45*(i%2),-1.75]],.46,{n:34}])],
 // homme : longs attachés, raie au milieu
 ()=>[fr(-.12,-.62,-.02,.22),fr(.12,.62,.02,.22),side(-1,-.62,.17,.84,.52),side(1,-.5,.17,.82,.54),fr(0,-.16,.3,.1),
  ...[-.85,-.45,0,.45,.85].map(x=>[[[x*.35,1.0,.3],[x*.74,1.0-.3*x*x,-.15],[x*.66,.6-.1*x*x,-.8],[x*.15,.42,-1.2]],.36,{pw:.45}]),
  ...[-.6,-.2,.2,.6].map(x=>[[[x*1.2,-.35,-.4],[x*1.0,-.12,-.78],[x*.5,.25,-1.1],[0,.42,-1.2]],.28,{pw:.45}]),
  ...[-.3,0,.3].map((x,i)=>[[[0,.42,-1.15],[x+.15,.55,-1.75],[x+.5,-.5,-2.05],[x*1.6+.95,-1.7-.3*i,-1.95]],.27,{n:34}])],
 // femme : carré plongeant, longues mèches devant
 ()=>[fr(-.2,-.5,.08,.25),fr(0,-.16,.04,.22),fr(.22,.22,.08,.22),fr(.45,.6,.04,.24),side(1,-1.15,.26,.74),side(-1,-1.25,.26,.76),
  ...[-.85,-.45,0,.45,.85].map(x=>[[[x*.3,1.02,.15],[x*.76,1.1,-.3],[x*.98,.55,-.82],[x*1.0,-.5,-.95]],.5]),
  ...[-1,-.6,-.2,.2,.6,1].map((x,i)=>[[[x*.8,.55,-.35],[x*1.0,0,-.7],[x*1.06,-.62,-.82],[x*.98,-1.06+.1*(i%2),-.6]],.46])]];
function hair(C,h,o){const{E,L,R}=h,a=new T.Color(C.col(o.hair)),b=new T.Color(C.col(o.tip||o.hair)),st=o.st,cols=Array.from({length:33},(_,i)=>'#'+a.clone().lerp(b,i/32).getHexString());
 C.sdf(E([0,.27,-.14],.95,.88,.94),o.hair,{ty:'hair',noRec:1,cell:.009,cut:[E([0,-.28,.78],.78,.98,.66),E([0,-1.0,.1],1.2,.7,.95)],k:0});
 HAIR[o.style]().filter(o.hf||(()=>1)).forEach(([p,w,q={}],k)=>{const g=lockGeo(p.map(v=>L(...v)),L(0,.1,-.15),w*R*(st==='N'?1.12:1),{...q,th:st==='N'?.55:.4,tw:((k*37)%7-3)*.06}),ls=g.userData.ls;let i=0;
  C.geo(g,o.hair,{ty:'hair',noRec:1,paint:()=>[cols[Math.round(32*sst(o.t0??.5,1,ls[(i++)*2]))]],em:(x,y,z,n)=>st==='M'?sst(.45,.95,ls[n*2])*.9:0})})}
// ---- corps
function joints(G,o){const ln=o.lean||[0,0],sh=V(ln[0],G.sh,ln[1]),hd=V(sh.x*1.1+(o.hx||0),G.hd,sh.z+.03),hip=V(o.hip||0,G.hy,0),v=a=>V(...a),tw=o.tw||0,rl=o.rl||0;
 const J={hip,sh,hd,sL:V(sh.x+G.w,G.sh-.035+rl,sh.z+tw*.07),sR:V(sh.x-G.w,G.sh-.035-rl,sh.z-tw*.07),hL:v(o.hl),hR:v(o.hr),fL:v(o.fl),fR:v(o.fr)},ua=(G.sh-G.hy)*.62,ll=G.hy*.49;
 J.eL=ik(J.sL,J.hL,ua,ua*.98,V(.7,-.3,-.8));J.eR=ik(J.sR,J.hR,ua,ua*.98,V(-.7,-.3,-.8));
 for(const[S,k]of[[1,'L'],[-1,'R']]){const f=J['f'+k],an=J['a'+k]=V(f.x,f.y+.1,f.z-.02);J['h'+k+'p']=V(hip.x+S*G.hw,G.hy-.02,0);J['k'+k]=ik(J['h'+k+'p'],an,ll,ll,V(S*.25,0,1))}return J}
// membre musclé : suite de tronçons raccordés [t, rayon]
const limb=(a,b,L)=>L.slice(1).map(([q,s],i)=>cap(a.clone().lerp(b,L[i][0]),a.clone().lerp(b,q),L[i][1],s));
function hands(C,J,G,o,open){const m=G.hs;for(const[S,h,e]of[[1,J.hL,J.eL],[-1,J.hR,J.eR]]){const d=h.clone().sub(e).normalize(),f=V(0,0,1).addScaledVector(d,-d.z).normalize(),s=d.clone().cross(f).normalize(),at=(a,b,k)=>h.clone().addScaledVector(d,a*m).addScaledVector(f,b*m).addScaledVector(s,k*m),
  p=[cap(at(-.04,0,0),at(0,0,0),.026*m,.034*m),box(at(.012,0,0),.034*m,.034*m,.017*m,.014*m,new T.Quaternion().setFromRotationMatrix(new T.Matrix4().makeBasis(s,d,s.clone().cross(d))))];
  for(let i=0;i<4;i++){const k=(i-1.5)*.0185,l=[.9,1.05,1,.8][S>0?i:3-i];
   if(open&&S>0){const a=at(.04,0,k),b=at(.04+.04*l,.008+.006*i,k*1.35),q=at(.04+.085*l,.032+.008*i,k*1.6);p.push(cap(a,b,.0112*m,.0098*m),cap(b,q,.0098*m,.0052*m))}
   else{const b=at(.05,.04,k);p.push(cap(at(.036,.008,k),b,.0118*m),cap(b,at(.016,.05,k),.0118*m,.0098*m))}}
  if(open&&S>0)p.push(cap(at(-.01,.012,-.028),at(.03,.04,-.056),.0135*m,.0108*m),cap(at(.03,.04,-.056),at(.062,.05,-.058),.0108*m,.006*m));else p.push(cap(at(-.006,.02,-.026),at(.03,.052,-.02),.0135*m,.0115*m),cap(at(.03,.052,-.02),at(.04,.062,.008),.0115*m,.009*m));
  C.sdf(p,o.skin,{ty:'skin',k:.007,cell:.0048})}}
function torso(G,J,e=0){const f=G.f,{hip,sh}=J,b=G.b,P=t=>V(mix(hip.x,sh.x,t),mix(G.hy,G.sh,t),mix(0,sh.z,t)),c=P(.7),w=P(.3),nk=V(sh.x,G.sh+.055,sh.z),
 p=[squash(cap(P(-.04),P(.06),(f?.142:.128)*b+e,(f?.134:.124)*b+e),P(0),1.1,1,.84),squash(cap(P(.06),w,(f?.13:.122)*b+e,(f?.094:.112)*b+e),w,1.1,1,.84),squash(cap(w,c,(f?.094:.112)*b+e,(f?.136:.168)*b+e),c,f?1.1:1.2,1,.84),cap(J.sL.clone().lerp(sh,.2),J.sR.clone().lerp(sh,.2),(f?.05:.066)*b+e)];
 for(const s of[J.sL,J.sR])p.push(cap(s.clone().lerp(sh,.55).add(V(0,.01,0)),nk,.045*b+e,.05*b+e));
 for(const s of[1,-1])p.push(f?ell(c.clone().add(V(s*.06,-.01,.07)),.066+e,.062+e,.054+e):ell(c.clone().add(V(s*.085*b,.035,.085)),.095*b+e,.066*b+e,.05+e,eul(0,s*.25,0)));return p}
// tissu posé : à chaque angle et hauteur, le rayon passe au-dessus du corps et des bras, puis les plis sont détendus
const settle=(f,J,G,nu,nv)=>{const W=nu+1,H=nv+1,r=G.r,X=[],Y=[],Z=[],R=[],m=.03,B=torso(G,J,.016);
 for(const[s,e,h]of[[J.sL,J.eL,J.hL],[J.sR,J.eR,J.hR]])B.push(...limb(s,e,[[-.02,.064*r],[.18,.066*r],[.5,.053*r],[1,.04*r]]),...limb(e,h,[[0,.041*r],[.3,.05*r]]));
 for(let j=0;j<H;j++)for(let i=0;i<W;i++){const p=f(i/nu,j/nv),dx=p.x-J.sh.x,dz=p.z-J.sh.z,l=Math.hypot(dx,dz),n=j*W+i;X[n]=dx/l;Z[n]=dz/l;Y[n]=p.y;let q=.46;for(;q>l;q-=.004){let d=9;for(const c of B)d=Math.min(d,c.d(J.sh.x+X[n]*q,p.y,J.sh.z+Z[n]*q));if(d<m)break}R[n]=Math.max(l,q,j?R[n-W]:0)}
 const N0=R.slice();for(let k=0;k<60;k++){const A=R.slice();for(let j=2;j<H;j++)for(let i=0;i<W;i++){const n=j*W+i,l=i?A[n-1]:A[n],g=i<nu?A[n+1]:A[n],d=j<nv?A[n+W]:A[n];R[n]=Math.max(N0[n],(l+g+A[n-W]+d)/4)}}
 const P=R.map((q,n)=>V(J.sh.x+X[n]*q,Y[n],J.sh.z+Z[n]*q)),E=P.filter((_,n)=>n%W===0||n%W===nu||n>=W*nv);
 const F=(u,v)=>{const x=Math.min(1,Math.max(0,u))*nu,y=Math.min(1,Math.max(0,v))*nv,i=Math.min(nu-1,x|0),j=Math.min(nv-1,y|0),a=x-i,b=y-j,n=j*W+i;return P[n].clone().lerp(P[n+1],a).lerp(P[n+W].clone().lerp(P[n+W+1],a),b)};
 // distance au bord : liseré de largeur constante
 F.edge=(x,y,z)=>{let m=9;for(const e of E){const a=x-e.x,b=y-e.y,c=z-e.z;m=Math.min(m,a*a+b*b+c*c)}return Math.sqrt(m)*.62};return F};
export function fig(st,who,ps){return Pc=>{const C=new Hero(Pc,st,WHO[st][who].vt||'P'),o={...WHO[st][who],st},G={...GB[st][o.f?1:0],f:o.f},J=joints(G,ps),{skin}=o,suit=o.suit||'#33294a',met=o.met||'#e2c9a0',trim=o.trim||BONE,r=G.r;
 C.sdf(torso(G,J),suit,{k:.07,cell:.0095,paint:(x,y)=>[y<G.hy+.07?o.pants:suit]});C.sdf(cap(V(J.sh.x,G.sh,J.sh.z-.005),V(J.hd.x,J.hd.y-.06,J.hd.z-.03),G.nk*1.08,G.nk),skin,{ty:'skin'});
 cloth(C,(u,v)=>{const a=mix(.5,5.78,u),q=G.nk+.022+.028*v;return V(J.sh.x+Math.sin(a)*q*1.1,G.sh+.02+.085*v*(1-.3*Math.cos(a)),J.sh.z-.005+Math.cos(a)*q)},36,6,suit,{trimc:Pc,edge:.2,sides:'b'});
 // gilet croisé : encolure en V, emmanchures, liseré clair
 {const z=J.sh.z+.2,c0=V(J.sh.x,G.sh+.06,z),cut=[squash(box(c0,.19,.19,.3,0,eul(0,0,Math.PI/4)),c0,.5,1,1),cap(V(J.sh.x,G.sh,J.sh.z),V(J.sh.x,G.sh+.4,J.sh.z),.088,.16),box(V(J.sL.x+.13,G.sh,0),.1,.5,.5,0,eul(0,0,.12)),box(V(J.sR.x-.13,G.sh,0),.1,.5,.5,0,eul(0,0,-.12)),box(V(0,G.hy-.3,0),1,.34,1,0)];
  C.sdf(torso(G,J,.016),o.vest||'#efe4d6',{ty:'silk',k:.07,cell:.006,cut,dist:(x,y,z)=>{let d=9;for(const p of cut.slice(0,y>G.sh-.19?4:2))d=Math.min(d,p.d(x,y,z));return d}})}
 for(const[s,e,h]of[[J.sL,J.eL,J.hL],[J.sR,J.eR,J.hR]]){C.sdf([...limb(s,e,[[-.02,.064*r],[.18,.066*r],[.5,.053*r],[1,.04*r]]),...limb(e,h,[[0,.041*r],[.25,.05*r],[.6,.039*r],[.92,.027*r]])],skin,{ty:'skin',k:.03,cell:.0075});
  const a=e.clone().lerp(h,.36),b=e.clone().lerp(h,.86),q=r*G.ha,d=h.clone().sub(e);C.sdf(limb(a,b,[[0,.058*q],[.5,.048*q],[1,.04*q]]),o.lea,{ty:'leather',k:.01,cell:.0075});band(C,a,d,.061*q,.0085,met);band(C,b,d,.043*q,.0085,met)}
 // pèlerine courte : un pan plus long sur l'épaule gauche
 {const F=settle((u,v)=>{const a=mix(.7,5.65,u),t=Math.pow(v,.45),sn=Math.sin(a),cs=Math.cos(a),l=.2+.13*Math.pow(Math.max(0,sn),2)+.14*Math.pow(Math.max(0,-cs),2),w=.016*Math.sin(a*9)*v*v;return V(J.sh.x+sn*(mix(.07,G.w+.1*r,t)+w),G.sh+.075-.035*t-l*Math.pow(v,2.6),J.sh.z+cs*(mix(.07,.15*G.b+.07,t)+w)-.04*v*v)},J,G,120,30);cloth(C,F,120,30,'P',{ty:'silk',dist:F.edge,mat2:mat(st,null,trim)})}
 C.geo(new T.OctahedronGeometry(.026,0).scale(1.3,1,.6).translate(J.sh.x,G.sh-.005,J.sh.z+.115*Math.sqrt(G.b)),'PL',{glow:1});
 // jambes : pantalon ample pris dans la botte
 for(const[S,k]of[[1,'L'],[-1,'R']]){const a=J['h'+k+'p'],n=J['k'+k],an=J['a'+k],f=J['f'+k],w=r*G.pw,q=r*G.ha,fold=(x,y,z)=>.0035*Math.sin(y*58+Math.sin(x*22)*2+z*18)*sst(.16,.02,Math.abs(y-n.y))+.004*Math.sin(Math.atan2(z-n.z,x-n.x)*7+y*9);
  C.sdf([...limb(a,n,[[-.03,.1*r],[.3,.1*w],[.75,.083*w],[1,.074*w]]),...limb(n,an,[[0,.073*w],[.26,.077*w],[.42,.062*r]])],o.pants,{k:.045,cell:.0095,disp:fold});
  const yaw=Math.atan2(S*.3,1),fw=V(Math.sin(yaw),0,Math.cos(yaw)),m=G.ft,at=(x,y)=>f.clone().addScaledVector(fw,x*m).add(V(0,y*m,0)),t0=n.clone().lerp(an,.36);
  C.sdf([...limb(t0,an,[[0,.079*q],[.3,.072*q],[.8,.052*r],[1,.052*r]]),cap(at(-.03,.05),at(.06,.045),.046*m,.048*m),cap(at(.06,.045),at(.155,.028),.048*m,.022*m)],o.lea,{ty:'leather',k:.035,cell:.0085,cut:[box(V(f.x,f.y-.1,f.z),.5,.1,.5,0)],paint:(x,y)=>[y<f.y+.02?INK:o.lea]});
  band(C,t0,an.clone().sub(n),.083*q,.011,Pc);band(C,an.clone().add(V(0,.03,0)),V(0,1,0),.054*r,.008,met)}
 // ceinture et pans
 C.sdf(ring(V(J.hip.x,G.hy+.095,0),(G.f?.142:.148)*G.b+.012,(G.f?.11:.118)*G.b+.02,.013,.042),o.lea,{ty:'leather',k:0,cell:.008});C.geo(new T.OctahedronGeometry(.034,0).scale(1,1.3,.6).translate(J.hip.x,G.hy+.095,.12*G.b+.04),'PL',{glow:1});
 for(const[a0,a1]of[[.6,2.85],[-2.85,-.6]])cloth(C,(u,v)=>{const a=mix(a0,a1,u),w=.15*G.b+.02+v*.2,q=.02*v*Math.sin(u*16+v*3);return V(J.hip.x+Math.sin(a)*(w*1.1+q)+.14*v*v,G.hy+.07-v*.62*(1-.22*Math.abs(u*2-1)),Math.cos(a)*(w*.92+q)-.14*v*v)},40,24,'P',{ty:'silk',trimc:trim});
 cloth(C,(u,v)=>{const a=mix(-.5,.5,u);return V(J.hip.x+Math.sin(a)*(.15*G.b+.02)*(1.05-.25*v)-.02*v*v,G.hy+.07-v*.46*(1-.2*Math.abs(u*2-1)),Math.cos(a)*(.128*G.b+.02)+.05*v+.03*Math.sin(v*3))},18,20,'P',{ty:'silk',trimc:trim,edge:.07});
 hands(C,J,G,o,ps.open);hair(C,head(C,J,G,{...o,hyaw:ps.hyaw,hroll:ps.hroll,hp:ps.hp}),o);
 // lame
 if(ps.arme)ps.arme(C,J);else{const M=align(J.hR,V(...ps.sw),V(1,0,0)),A=[],B=[];for(let i=0;i<=20;i++){const t=i/20,w=G.bl*(1+.25*Math.sin(t*3))*(t>.82?(1-t)/.18:1)+.0008,q=t>.8?(1-t)/.2:1;A.push([.09+t*.98,w,.014*q+.001,.1*t*t]);B.push([.09+t*.9,w*.42,.0165*q+.001,.1*t*t+w*.4])}
  C.geo(blade(A),'#dfe6f2',{ty:'metal',mat:M});C.geo(blade(B),'PL',{glow:1,noLine:1,mat:M});C.geo(new T.CylinderGeometry(.0145,.0165,.22,10).translate(0,-.01,0),INK,{ty:'leather',mat:M});C.geo(blade([[.062,.07,.018],[.085,.085,.02],[.1,.03,.016]]),met,{ty:'metal',mat:M})}
 // sort : trois rubans de lumière autour d'un noyau
 if(ps.open&&!ps.arme){const p=J.hL.clone().addScaledVector(J.hL.clone().sub(J.eL).normalize(),.2).add(V(0,.06,.03));C.geo(new T.IcosahedronGeometry(.045,2),'PL',{glow:1,mat:new T.Matrix4().setPosition(p)});for(let i=0;i<3;i++)C.geo(lockGeo(Array.from({length:6},(_,k)=>{const a=i*2.09+k*.62,q=.075+.012*k;return p.clone().add(V(Math.cos(a)*q,-.05+.045*k,Math.sin(a)*q))}),p,.02,{n:18}),'PL',{glow:1})}
 if(st==='M')for(const[s,e]of[[J.sL,J.eL],[J.sR,J.eR]])for(let i=0;i<4;i++)C.geo(new T.SphereGeometry(.0075-.001*i,8,6),'PL',{glow:1,noLine:1,mat:new T.Matrix4().setPosition(s.clone().lerp(e,.3+.17*i).add(V(.012*Math.sin(i*4),0,.052*r)))});
 C.headY=J.hd.y-.06;return C}}
// R tête, w épaules, hw hanches, b buste, r membres, nk cou, hs mains, ft pieds, pw pantalon, ha évasement du cuir, bl lame ; [homme, femme]
const GB={L:[{hy:1.06,sh:1.52,hd:1.765,w:.222,hw:.088,b:.98,r:.95,nk:.052,R:.137,hs:1.08,ft:1.16,pw:1.08,ha:1.1,bl:.034},{hy:1.04,sh:1.45,hd:1.68,w:.165,hw:.086,b:.92,r:.8,nk:.037,R:.134,hs:.94,ft:1.05,pw:1.1,ha:1.15,bl:.03}],
 M:[{hy:1.1,sh:1.57,hd:1.82,w:.195,hw:.082,b:.9,r:.86,nk:.044,R:.135,hs:1.12,ft:1.1,pw:1.15,ha:1.1,bl:.03},{hy:1.08,sh:1.5,hd:1.735,w:.155,hw:.083,b:.86,r:.74,nk:.035,R:.131,hs:1,ft:1.02,pw:1.2,ha:1.15,bl:.028}],
 N:[{hy:1.0,sh:1.54,hd:1.79,w:.255,hw:.1,b:1.14,r:1.14,nk:.06,R:.134,hs:1.32,ft:1.3,pw:1.12,ha:1.32,bl:.052},{hy:1.02,sh:1.47,hd:1.71,w:.18,hw:.1,b:1.0,r:.94,nk:.042,R:.134,hs:1.12,ft:1.16,pw:1.2,ha:1.36,bl:.044}]};
const ST={ear:1,tip:'PL',suit:'#1f1840',pants:'#2c2354',lea:'#453a78',met:'#cfd6f5',trim:'#dfe2fb',lash:'#160d33',vest:'#3b3178',vt:'#dfe2fb'},BR={met:'#d9b36c',vest:'#4a3a44',vt:'#d9b36c',tip:'P',t0:.57};
const WHO={L:[
 {f:0,skin:'#f3c3a0',hair:'#f3efe9',tip:'P',t0:.72,style:0,lash:'#4a3550',browC:'#a497ad',pants:'#4a4066',lea:'#6a4650',brow:-.02},
 {f:1,skin:'#a8694a',hair:'#3d2350',tip:'P',t0:.6,style:1,pants:'#efe4d6',lea:'#57385c'},
 {f:0,skin:'#8a543c',hair:'#2c2236',tip:'P',t0:.7,style:2,pants:'#efe4d6',lea:'#5d3f3c',brow:-.03,smirk:.04},
 {f:1,skin:'#f7cdb0',hair:'#e4623f',tip:'#f7a35a',style:3,pants:'#4a4066',lea:'#6a4650',browC:'#9c3b2c'}],
 M:[
 {...ST,f:0,skin:'#8f84c9',hair:'#2d2258',style:0,browC:'#1d1440',brow:-.02},
 {...ST,f:1,skin:'#cfd3f2',hair:'#f1f0ff',style:1,browC:'#8d88bd',lash:'#2a1d55'},
 {...ST,f:0,skin:'#5b62a8',hair:'#dcdcf7',style:2,browC:'#b9b8e2',brow:-.03,smirk:.04},
 {...ST,f:1,skin:'#a47fc0',hair:'#2b1c50',style:3,browC:'#22153f'}],
 N:[
 {...BR,f:0,skin:'#dd9a72',hair:'#5a2f2a',style:0,pants:'#3d4a5c',lea:'#7c4a32',brow:-.035},
 {...BR,f:1,skin:'#8c5238',hair:'#efe3d2',style:1,pants:'#5b4560',lea:'#70402f',browC:'#b59f94'},
 {...BR,f:0,skin:'#70422f',hair:'#241d2b',style:2,pants:'#6b5a4a',lea:'#4d3540',brow:-.04,smirk:.04},
 {...BR,f:1,skin:'#efb990',hair:'#2f4a52',style:3,pants:'#5b4560',lea:'#7c4a32'}]};
const POSE=[
 {lean:[-.02,0],hip:.025,tw:.4,rl:-.012,hl:[.4,1.16,.26],hr:[-.36,.86,.1],fl:[.19,0,.12],fr:[-.11,0,-.06],hyaw:-.16,hroll:.04,open:1,sw:[-.5,-.75,.4]},
 {lean:[.02,0],hip:-.03,tw:-.3,rl:.012,hl:[.27,.84,.1],hr:[-.3,1.02,.28],fl:[.16,0,.1],fr:[-.08,0,-.04],hyaw:.14,hroll:-.05,sw:[-.25,1,.15]},
 {lean:[.02,.01],hip:-.02,tw:-.4,rl:.01,hl:[.34,.86,.06],hr:[-.36,.92,.26],fl:[.15,0,-.06],fr:[-.18,0,.14],hyaw:.12,hp:.06,sw:[-.55,-.55,.7]},
 {lean:[-.02,0],hip:.03,tw:.3,rl:-.012,hl:[.33,1.13,.26],hr:[-.3,.84,.06],fl:[.1,0,-.03],fr:[-.16,0,.12],hyaw:-.12,hroll:.05,open:1,sw:[-.4,-.85,.25]}];
export {head,hair,joints,limb,hands,torso,settle,GB,WHO,POSE};
export const DIRS4=Object.fromEntries(['L','M','N'].map(s=>[s,[0,1,2,3].map(i=>fig(s,i,POSE[i]))]));
