// v5 : 8 tenues complètes sur la base « Taillé au pinceau » (N). Un vestiaire de pièces, puis une recette par DA.
import {T,V,mix,sst,eul,cap,ell,box,ring,squash,blade,align,field} from './kit.js';
import {Hero,mat,lockGeo,band,cloth,INK,BONE} from './matiere.js';
import {head,hair,joints,limb,hands,torso,settle,GB,WHO,POSE} from './base.js';
const TAU=Math.PI*2,qy=d=>new T.Quaternion().setFromUnitVectors(V(0,1,0),d.clone().normalize());
// avance depuis l'extérieur jusqu'à la surface, puis affine : des bandes lisses
const hit=(g,q0)=>{let q=q0;for(;q>0&&g(q)>0;q-=.006);let a=q,b=q+.006;for(let i=0;i<7;i++){const m=(a+b)/2;g(m)>0?b=m:a=m}return b};
// ---- vestiaire : chaque pièce reçoit X={C,J,G,o,P}
// rayon du torse (épaisseur e) à un angle et une hauteur
const radius=(X,e)=>{const{J,G}=X,f=field(torso(G,J,e),.07),c=y=>{const t=Math.min(1,Math.max(0,(y-G.hy)/(G.sh-G.hy)));return[mix(J.hip.x,J.sh.x,t),mix(0,J.sh.z,t)]};
 return(a,y)=>{const[cx,cz]=c(y),s=Math.sin(a),k=Math.cos(a);const q=hit(q=>f(cx+s*q,y,cz+k*q),.36);return V(cx+s*(q+.004),y,cz+k*(q+.004))}};
// bande autour du torse : ceinture, obi, bandage
const belt=(X,y,h,col,{e=.02,tilt=0,ty='leather',trimc,edge=.16,pat,rib=0}={})=>{const R=radius(X,e);cloth(X.C,(u,v)=>{const a=u*TAU;return R(a,y+tilt*Math.sin(a)+(v-.5)*h+rib*Math.sin(a*3+v*9))},72,10,col,{ty,trimc:trimc||col,edge,sides:'b',pat:pat||(trimc?(u,v)=>v<edge?trimc:null:null)})};
// sangle en travers : devant et dos
const strap=(X,s,col,w=.058)=>{const{C,J,G}=X,f=field(torso(G,J,.034),.07);for(const b of[1,-1])cloth(C,(u,v)=>{const x=mix(-s*.15,s*.085,v)+J.sh.x*v+(u-.5)*w*.8,y=mix(G.hy+.09,G.sh+.052,v)+(u-.5)*w*s*.7;const z=hit(z=>f(x,y,J.sh.z*v+b*z),.36);return V(x,y,J.sh.z*v+b*(z+.003))},4,40,col,{ty:'leather',trimc:col})};
// coque du buste : gilet, veste, manteau ; open : moitié d'ouverture devant, neck 'v' | 'rond' | 'croise'
const shell=(X,col,{e=.02,ty='cloth',neck='v',open=0,low=.02,arm=.13,trim,depth=.19}={})=>{const{C,J,G}=X,z=J.sh.z+.2,c0=V(J.sh.x,G.sh+.06,z),cut=[];
 if(neck==='v')cut.push(squash(box(c0,depth,depth,.3,0,eul(0,0,Math.PI/4)),c0,.5,1,1));if(neck==='croise')cut.push(squash(box(c0,.15,.15,.3,0,eul(0,0,Math.PI/4)),c0,.5,1,1));
 cut.push(cap(V(J.sh.x,G.sh+.02,J.sh.z),V(J.sh.x,G.sh+.4,J.sh.z),neck==='rond'?.07:.085,.16));
 if(open)cut.push(box(V(mix(J.hip.x,J.sh.x,.5),G.sh-.3,z),open,.6,.3,0,eul(0,0,-(J.sh.x-J.hip.x)*2)));
 cut.push(box(V(J.sL.x+arm,G.sh,0),.1,.5,.5,0,eul(0,0,.12)),box(V(J.sR.x-arm,G.sh,0),.1,.5,.5,0,eul(0,0,-.12)),box(V(0,G.hy+low-.4,0),1,.4,1,0));
 C.sdf(torso(G,J,e),col,{ty:trim?'silk':ty,k:.07,cell:.0065,cut,mat2:trim?mat('N',null,C.col(trim)):null,dist:trim?(x,y,zz)=>{let d=9;for(const p of cut.slice(0,-3))d=Math.min(d,p.d(x,y,zz));return Math.min(d,y-(G.hy+low))}:null})};
const revers=(X,col,e=.03)=>{const{C,J,G}=X,f=field(torso(G,J,e),.07),y0=G.sh+.05,y1=G.sh-.152;for(const[sg,end]of[[1,y1-.01],[-1,G.hy+.13]])cloth(C,(u,v)=>{const y=mix(y0,end,v),t=Math.min(1,(y-G.hy)/(G.sh-G.hy)),cx=mix(J.hip.x,J.sh.x,t),x=cx+sg*(.1*(y-y1)/(y0-y1))-sg*(u-.5)*.044+sg*.004,z=hit(z=>f(x,y,J.sh.z*t+z),.36);return V(x,y,J.sh.z*t+z+(sg<0?.006:.002))},5,40,col,{trimc:col})};
// manches ajustées : to = 0..2 (épaule, coude, main), w largeur ; only 'L' | 'R'
const sleeve=(X,col,{to=1.5,w=1.25,ty='cloth',cuff,only,puff=0}={})=>{const{C,J,G}=X,r=G.r*w;for(const k of only?[only]:['L','R']){const s=J['s'+k],e=J['e'+k],h=J['h'+k],g=to>1,A=g?e:s,B=g?h:e,d=B.clone().sub(A),p=A.clone().lerp(B,g?to-1:to),D=d.clone().normalize();
  const ps=limb(s,e,[[-.05,.068*r],[.3,(.068+puff*.4)*r],[.7,(.058+puff)*r],[1,(.052+puff)*r]]);if(g)ps.push(...limb(e,h,[[0,(.052+puff)*r],[.5,(.052+puff)*r],[1,(.044+puff*.5)*r]]));
  C.sdf(ps,col,{ty,k:.03,cell:.0075,cut:[box(p.clone().addScaledVector(D,.25),.2,.25,.2,0,qy(D))],disp:(x,y,z)=>.003*Math.sin(y*60+x*25+z*20)});
  if(cuff)C.sdf(cap(p.clone().addScaledVector(D,-.022),p.clone().addScaledVector(D,.006),(.056+puff*.6)*r,(.058+puff*.6)*r),cuff,{ty,k:0,cell:.007})}};
// manche ample qui pend sous l'avant-bras
const wide=(X,col,{w=.12,drop=.2,trimc=BONE,lin,only,from=.15,end=.95,pat}={})=>{const{C,J,G}=X;for(const k of only?[only]:['L','R']){const e=J['e'+k],h=J['h'+k],s=J['s'+k],d=h.clone().sub(e).normalize(),dn=V(0,-1,0).addScaledVector(d,d.y).normalize(),sd=d.clone().cross(dn).normalize(),r=G.r;
  C.sdf(limb(s,e,[[-.05,.086*r],[.5,.083*r],[1,.074*r]]),col,{k:.03,cell:.008});
  const f=(q)=>(u,v)=>{const a=u*TAU,c=Math.cos(a),R=mix(.062*r,w,Math.pow(v,.8))*q;return e.clone().lerp(h,mix(-.08,end,v)+.1*v*Math.max(0,c)).addScaledVector(dn,c*R+Math.max(0,c)*drop*v*v*q).addScaledVector(sd,Math.sin(a)*R*(1-.35*v))};
  cloth(C,f(1),44,20,col,{trimc,edge:.14,sides:'b',pat});if(lin)cloth(C,f(.9),44,14,lin,{trimc:lin})}};
const LEG={ample:[.1,.12,.099,.088,.092,.074],serre:[.1,.094,.074,.06,.06,.05],jupe:[.105,.125,.14,.145,.16,.18],sarouel:[.11,.135,.125,.115,.12,.06]},legP=(X,type)=>{const{J,G}=X,r=G.r,K=LEG[type],end=type==='jupe'?.9:type==='sarouel'?.82:type==='serre'?.5:.42;return['L','R'].map(k=>{const a=J['h'+k+'p'],n=J['k'+k],an=J['a'+k];return[...limb(a,n,[[-.03,K[0]*r],[.3,K[1]*r],[.75,K[2]*r],[1,K[3]*r]]),...limb(n,an,[[0,K[3]*r],[end*.6,K[4]*r],[end,K[5]*r]])]})};
// pan de tissu à la taille : a0..a1 angles (0 devant), l longueur, wind poussée, pt pointe
const pan=(X,a0,a1,l,col,{y0=.07,fl=.2,wind=.1,pt=.15,trimc=BONE,edge=.05,w0=0,ty='cloth',sides='blr',pat,nu=40,fold=.02,lift=0}={})=>{const{C,J,G}=X,nv=26,W=nu+1,B=[...legP(X,X.leg).flat(),...['L','R'].map(k=>cap(J['k'+k],J['a'+k],.085*G.r,.06*G.r))],O=[],D=[],R=[];
 for(let j=0;j<=nv;j++)for(let i=0;i<W;i++){const u=i/nu,v=j/nv,a=mix(a0,a1,u),w=.15*G.b+.02+w0+fl*Math.pow(v,.9),q=fold*v*Math.sin(a*8+v*2),x=Math.sin(a)*(w*1.1+q)+wind*v*v,z=Math.cos(a)*(w*.92+q)-wind*v*v,y=G.hy+y0-v*l*(1-pt*Math.abs(u*2-1))+lift*v*v,L=Math.hypot(x,z),n=j*W+i;O.push(y);D.push([x/L,z/L]);let c=.52;for(;c>L;c-=.006){let d=9;for(const p of B)d=Math.min(d,p.d(J.hip.x+x/L*c,y,z/L*c));if(d<.02+w0)break}R.push(Math.max(L,c,j?R[n-W]:0))}
 const N=R.slice();for(let k=0;k<26;k++){const A=R.slice();for(let j=1;j<=nv;j++)for(let i=0;i<W;i++){const n=j*W+i;R[n]=Math.max(N[n],((i?A[n-1]:A[n])+(i<nu?A[n+1]:A[n])+A[n-W]+(j<nv?A[n+W]:A[n]))/4)}}
 const P=R.map((q,n)=>V(J.hip.x+D[n][0]*q,O[n],D[n][1]*q));
 cloth(C,(u,v)=>{const x=u*nu,y=v*nv,i=Math.min(nu-1,x|0),j=Math.min(nv-1,y|0),n=j*W+i;return P[n].clone().lerp(P[n+1],x-i).lerp(P[n+W].clone().lerp(P[n+W+1],x-i),y-j)},nu,nv,col,{ty,trimc,edge,sides,pat})};
// pèlerine posée sur les épaules
const mantle=(X,col,{a0=.7,a1=5.65,l=.2,side=.13,back=.14,trim=BONE,ty='silk'}={})=>{const{C,J,G}=X,r=G.r,F=settle((u,v)=>{const a=mix(a0,a1,u),t=Math.pow(v,.45),sn=Math.sin(a),cs=Math.cos(a),L=l+side*Math.max(0,sn)**2+back*Math.max(0,-cs)**2,w=.016*Math.sin(a*9)*v*v;return V(J.sh.x+sn*(mix(.07,G.w+.1*r,t)+w),G.sh+.085-.035*t-L*Math.pow(v,2.6),J.sh.z+cs*(mix(.07,.15*G.b+.07,t)+w)-.04*v*v)},J,G,120,30);cloth(C,F,120,30,col,{ty,dist:F.edge,mat2:mat('N',null,C.col(trim))})};
// grande cape dans le dos
const cape=(X,col,{l=1,w=1,wind=.16,trimc=BONE,edge=.05,pat,a=1.75,cutx=0,ty='cloth'}={})=>{const{C,J,G}=X;cloth(C,(u,v)=>{const b=mix(-a,a,u),s=Math.sin(b*.9),k=Math.cos(b*.9),R=(G.w*.92+.05+.14*v)*w;return V(J.sh.x+s*R+wind*v*v+cutx*v*s,G.sh+.075-.045*Math.abs(s)-.02*k-l*v*(1-cutx*(u-.5)),J.sh.z-(.06+k*(.1*G.b+.06)+.2*v*v+wind*v*v*.6+.02*v*Math.sin(b*7)))},56,34,col,{trimc,edge,pat,ty})};
const collar=(X,col,{h=.085,r=.022,fl=.028,trimc,a=.5,edge=.2}={})=>{const{C,J,G}=X;cloth(C,(u,v)=>{const b=mix(a,TAU-a,u),q=G.nk+r+fl*v;return V(J.sh.x+Math.sin(b)*q*1.1,G.sh+.02+h*v*(1-.3*Math.cos(b)),J.sh.z-.005+Math.cos(b)*q)},40,8,col,{trimc:trimc||col,edge,sides:'b'})};
const jonc=(X,col,{e=.016,w=.0085}={})=>{const{C,J,G}=X,f=field(torso(G,J,e),.07),pts=[];for(let i=0;i<40;i++){const a=i/40*TAU,r=y=>.072+.24*Math.max(0,y-G.sh-.02),g=y=>f(J.sh.x+Math.sin(a)*r(y),y,J.sh.z+Math.cos(a)*r(y));const y=hit(d=>g(G.sh-.12+d),.3)+G.sh-.12;pts.push(V(J.sh.x+Math.sin(a)*r(y),y+.001,J.sh.z+Math.cos(a)*r(y)))}
 C.geo(new T.TubeGeometry(new T.CatmullRomCurve3(pts,true),100,w,8,true),col)};
const scarf=(X,col,{w=.034,tails=2,len=.75,dir=1,trimc=BONE,pat}={})=>{const{C,J,G}=X,c=V(J.sh.x,G.sh+.062,J.sh.z),q=G.nk+.034;C.sdf([ring(c,q*1.2,q*1.12,w*.72,w*.75,eul(.16,0,.1)),ring(c.clone().add(V(0,-.028,.012)),q*1.5,q*1.35,w*.6,w*.5,eul(.24,0,-.16))],col,{k:.02,cell:.0075,disp:(x,y,z)=>.0035*Math.sin(Math.atan2(z-c.z,x-c.x)*5+y*70)});
 for(let i=0;i<tails;i++)cloth(C,(u,v)=>{const t=v*len*(1-.25*i);return V(J.sh.x+dir*(.06+.07*i+t*.55)+(u-.5)*.05,G.sh+.06-t*(.42+.2*i)+(u-.5)*(.09+.05*v)+.045*Math.sin(v*7+i*2)*v,J.sh.z-.11-t*.62+.02*i)},10,36,col,{trimc,edge:.07,sides:'b',pat})};
const hoodUp=(X,h,col,{trimc,tip=1}={})=>{const{C}=X,{E,L,R}=h,op=cap(L(0,-.04,.5),L(0,-.02,2),.86*R,.98*R),op2=cap(L(0,-.85,.4),L(0,-1.2,2),.5*R,.7*R);C.sdf([E([0,.1,-.16],1.4,1.44,1.42),cap(L(0,.8,-.75),L(0,.85,-1.5-.25*tip),.62*R,.12*R),cap(L(0,-.75,-.3),L(0,-1.2,-.2),.85*R,1.0*R)],col,{ty:'silk',k:.06,cell:.006,cut:[E([0,.06,-.06],1.2,1.25,1.2),cap(L(0,-.9,-.1),L(0,-1.5,0),.84*R,.94*R),op,op2],dist:(x,y,z)=>Math.min(op.d(x,y,z),op2.d(x,y,z))*.75,mat2:mat('N',null,C.col(trimc))})};
const hoodDown=(X,col,{w=1,trimc}={})=>{const{C,J,G}=X,c=V(J.sh.x,G.sh+.06,J.sh.z-.03),q=G.nk+.05;C.sdf([ring(c,q*1.45*w,q*1.3*w,.02,.022,eul(.38,0,0)),squash(ell(c.clone().add(V(0,-.035,-.135)),.13*w,.1*w,.07*w),c,1,1,1)],col,{k:.05,cell:.0085,cut:[ell(c.clone().add(V(0,.07,-.09)),.085*w,.09*w,.055*w)]})};
const fur=(X,col,col2,{n=20,l=.15,rows=3,a0=.45,drop=.1}={})=>{const{C,J,G}=X;for(let k=0;k<rows;k++)for(let i=0;i<n;i++){const a=mix(a0,TAU-a0,(i+.5*(k%2))/(n-.5)),s=Math.sin(a),c=Math.cos(a),j=Math.sin(i*7.3+k*3.1),q=.085+.048*k,f=V(s*1.35,0,c),P=(r,y)=>V(J.sh.x+f.x*r,G.sh+y,J.sh.z+f.z*r),L=l*(1+.25*j);
  C.geo(lockGeo([P(q*.75,.07-.02*k),P(q+.045,.075-.028*k),P(q+.07+L*.45,.03-.035*k),P(q+.075+L*.7,-.02-drop*(.6+.4*j)-.03*k)],V(J.sh.x,G.sh-.1,J.sh.z),.055,{n:10,th:.5}),(i+k)%3?col:col2,{noRec:1})}};
const hat=(X,h,col,{bandc,brim=2.15,tall=1.5}={})=>{const{C}=X,{L,R}=h,q=eul(-.06,0,.05),c=L(0,.62,-.1);C.sdf([squash(cap(c,c,brim*R,brim*R),c,1,.045,1)],col,{k:0,cell:.009,disp:(x,y,z)=>.0,cut:[]});
 C.sdf([cap(L(0,.6,-.1),L(.02,1.15,-.15),1.22*R,.88*R),cap(L(.02,1.15,-.15),L(.1,.95+tall*.5,-.45),.86*R,.42*R),cap(L(.1,.95+tall*.5,-.45),L(.35,.9+tall*.75,-1.15),.4*R,.07*R)],col,{k:.05,cell:.0085,cut:[box(L(0,.1,0),.4,.5*R,.4,0)]});if(bandc)C.sdf(ring(L(0,.8,-.12),1.2*R,1.2*R,.07*R,.12*R,q),bandc,{k:0,cell:.007})};
const bandeau=(X,h,col,{tails=1,y=.5,wd=.1}={})=>{const{C}=X,{L,R}=h;C.sdf(ring(L(0,y+.02,-.06),1.05*R,1.13*R,.035*R,wd*R,h.Q.clone().multiply(eul(-.24,0,0))),col,{k:0,cell:.0065});if(tails)for(const s of[-1,1])cloth(C,(u,v)=>L(s*.1+s*.35*v+.9*v*v+(u-.5)*.1,y-.16-1.5*v+.5*v*v+(u-.5)*.3,-1.24-.9*v),5,18,col,{trimc:col})};
const mask=(X,h,col)=>{const{C}=X,{E,L,R}=h;C.sdf([E([0,-.18,.3],.74,.6,.7),cap(L(0,-.12,.2),L(0,-.72,.38),.65*R,.27*R)],col,{k:.06,cell:.0065,cut:[box(L(0,.5,.2),.4,.78*R,.4,0,eul(.1,0,0))],disp:(x,y,z)=>.0015*Math.sin(y*140+x*20)})};
// jambes. type : 'ample' (pris dans la botte), 'serre', 'jupe' (hakama), 'sarouel'
const legs=(X,{type='ample',col,boot,top=.36,met,cuff,foot=1,wrap,sole=INK,ty='cloth'})=>{const{C,J,G}=X,r=G.r,LP=legP(X,type);C.sdf([...torso(G,J,.009),cap(V(J.hip.x,G.hy-.03,0),V(J.hip.x,G.hy-.05,.0),.1*r,.095*r)],col,{ty,k:.07,cell:.009,cut:[box(V(0,G.hy+.5,0),1,.43,1,0)]});for(const[S,k]of[[1,'L'],[-1,'R']]){const n=J['k'+k],an=J['a'+k],f=J['f'+k],m=G.ft*foot,yaw=Math.atan2(S*.3,1),fw=V(Math.sin(yaw),0,Math.cos(yaw)),at=(x,y)=>f.clone().addScaledVector(fw,x*m).add(V(0,y*m,0)),cutb=[box(V(f.x,f.y-.1,f.z),.5,.1,.5,0)];
  C.sdf(LP[S>0?0:1],col,{ty,k:.045,cell:.009,disp:type==='jupe'?(x,y,z)=>.009*Math.abs(Math.sin(Math.atan2(z-n.z,x-n.x)*4.5))*sst(G.hy,G.hy-.25,y):(x,y,z)=>.0035*Math.sin(y*58+Math.sin(x*22)*2+z*18)*sst(.16,.02,Math.abs(y-n.y)),cut:type==='jupe'?[box(V(f.x,f.y-.12,f.z),.5,.2,.5,0)]:[]});
  const q=r*(type==='serre'?1.0:1.2),t0=n.clone().lerp(an,top);C.sdf([...(top<1?limb(t0,an,[[0,.075*q],[.35,.07*q],[.8,.052*r],[1,.05*r]]):[]),cap(at(-.03,.05),at(.06,.045),.046*m,.048*m),cap(at(.06,.045),at(.155,.03),.048*m,foot>1.15?.036*m:.022*m)],boot,{ty:'leather',k:.035,cell:.008,cut:cutb,paint:(x,y)=>[y<f.y+(foot>1.15?.034:.02)?sole:boot]});
  if(cuff&&top<1)C.sdf(cap(t0.clone().lerp(an,-.02),t0.clone().lerp(an,.14),.086*q,.078*q),cuff,{ty:'leather',k:0,cell:.0075});if(met)band(C,an.clone().add(V(0,.03,0)),V(0,1,0),.054*r,.008,met);
  if(wrap)for(let i=0;i<6;i++){const t=.5+.085*i;C.geo(new T.TorusGeometry(.061*r,.0125,6,24),wrap,{mat:new T.Matrix4().makeRotationFromQuaternion(new T.Quaternion().setFromUnitVectors(V(0,0,1),an.clone().sub(n).normalize().add(V(.18*(i%2?1:-1),0,.1)).normalize())).setPosition(n.clone().lerp(an,t))})}}};
const arms=(X)=>{const{C,J,G,o}=X,r=G.r*(X.ar||1);for(const[s,e,h]of[[J.sL,J.eL,J.hL],[J.sR,J.eR,J.hR]])C.sdf([...limb(s,e,[[-.02,.068*r],[.18,.072*r],[.5,.058*r],[1,.042*r]]),...limb(e,h,[[0,.043*r],[.25,.053*r],[.6,.041*r],[.92,.028*r]])],o.skin,{ty:'skin',k:.03,cell:.0075})};
const bracer=(X,col,{a=.3,b=.88,q=1.15,met,only,n}={})=>{const{C,J,G}=X,r=G.r*q;for(const k of only?[only]:['L','R']){const e=J['e'+k],h=J['h'+k],A=e.clone().lerp(h,a),B=e.clone().lerp(h,b),d=h.clone().sub(e);if(n){for(let i=0;i<n;i++)C.geo(new T.TorusGeometry(mix(.05,.034,i/n)*r,.0105,6,24),col,{mat:new T.Matrix4().makeRotationFromQuaternion(new T.Quaternion().setFromUnitVectors(V(0,0,1),d.clone().normalize().add(V(.15*(i%2?1:-1),.1,0)).normalize())).setPosition(A.clone().lerp(B,i/(n-1)))});continue}
  C.sdf(limb(A,B,[[0,.058*r],[.5,.048*r],[1,.04*r]]),col,{ty:'leather',k:.01,cell:.0075});if(met){band(C,A,d,.06*r,.0085,met);band(C,B,d,.043*r,.0085,met)}}};
const pad=(X,k,col,{s=1,n=3,trim}={})=>{const{C,J,G}=X,S=k==='L'?1:-1,c=J['s'+k];for(let i=0;i<n;i++){const p=c.clone().add(V(S*(.01+.028*i),.03-.042*i,0)),R=(.105-.006*i)*G.r*s;C.sdf(ell(p,R,R*.8,R*1.12,eul(0,0,-S*.5)),i%2&&trim?trim:col,{ty:'leather',k:0,cell:.0075,cut:[ell(p.clone().add(V(-S*.012,-.02,0)),R*.95,R*.78,R*1.06,eul(0,0,-S*.5)),box(p.clone().add(V(0,-.12,0)),.3,.1,.3,0,eul(0,0,-S*.5))]})}};
const pouch=(X,a,col,s=1)=>{const p=radius(X,.04)(a,X.G.hy+.045);X.C.sdf([box(p,.034*s,.042*s,.022,.014,eul(0,a,0)),box(p.clone().add(V(Math.sin(a)*.012,.022*s,Math.cos(a)*.012)),.037*s,.018*s,.02,.012,eul(0,a,0))],col,{ty:'leather',k:0,cell:.006})};
const buttons=(X,xs,n,col,e=.03)=>{const{C,J,G}=X,f=field(torso(G,J,e),.07);for(const x0 of xs)for(let i=0;i<n;i++){const y=mix(G.sh-.07,G.hy+.15,i/(n-1)),t=(y-G.hy)/(G.sh-G.hy),x=mix(J.hip.x,J.sh.x,t)+x0*mix(.7,1,t);const z=hit(z=>f(x,y,z),.36);C.geo(new T.SphereGeometry(.0125,10,8),col,{ty:'metal',mat:new T.Matrix4().makeScale(1,1,.6).setPosition(x,y,z+.003)})}};
const knot=(X,col,{tails=[.5,.4],x=.11,trimc=BONE,y=.06}={})=>{const{C,J,G}=X,p=radius(X,.045)(Math.asin(Math.min(.95,x/.16)),G.hy+y);C.sdf([ell(p,.034,.03,.026),cap(p,p.clone().add(V(.05,.02,.012)),.016,.026),cap(p,p.clone().add(V(-.045,.018,.012)),.016,.024)],col,{k:.012,cell:.006});tails.forEach((l,i)=>cloth(C,(u,v)=>p.clone().add(V((i?-.02:.03)+(u-.5)*(.055+.02*v)+.1*v*v*(i?.5:1.4),-v*l,.012+.05*v-.07*v*v+.012*Math.sin(v*6+i))),8,22,col,{trimc,edge:.08,sides:'b'}))};
const sword=(X,ps)=>{const{C,J,G,o}=X,M=align(J.hR,V(...ps.sw),V(1,0,0)),A=[],B=[];for(let i=0;i<=20;i++){const t=i/20,w=G.bl*(1+.25*Math.sin(t*3))*(t>.82?(1-t)/.18:1)+.0008,q=t>.8?(1-t)/.2:1;A.push([.09+t*.98,w,.014*q+.001,.1*t*t]);B.push([.09+t*.9,w*.42,.0165*q+.001,.1*t*t+w*.4])}
 C.geo(blade(A),'#dfe6f2',{ty:'metal',mat:M});C.geo(blade(B),'PL',{glow:1,noLine:1,mat:M});C.geo(new T.CylinderGeometry(.0145,.0165,.22,10).translate(0,-.01,0),INK,{ty:'leather',mat:M});C.geo(blade([[.062,.07,.018],[.085,.085,.02],[.1,.03,.016]]),o.met,{ty:'metal',mat:M});
 if(ps.open){const p=J.hL.clone().addScaledVector(J.hL.clone().sub(J.eL).normalize(),.2).add(V(0,.06,.03));C.geo(new T.IcosahedronGeometry(.045,2),'PL',{glow:1,mat:new T.Matrix4().setPosition(p)});for(let i=0;i<3;i++)C.geo(lockGeo(Array.from({length:6},(_,k)=>{const a=i*2.09+k*.62,q=.075+.012*k;return p.clone().add(V(Math.cos(a)*q,-.05+.045*k,Math.sin(a)*q))}),p,.02,{n:18}),'PL',{glow:1})}};
// motifs de bord
const hem=(a,b,c,n=14)=>(u,v)=>{if(v>.965)return a;if(v>.8){const z=Math.abs(((u*n)%1)-.5)*2;return v>.83+.1*z?b:c}if(v>.775)return a;return null};
const stripes=(a,l)=>(u,v)=>l.some(([p,q])=>v>p&&v<q)?a:null;
// sous une coiffe, les racines sont tassées contre le crâne
const tasse=([x,y,z])=>[Math.abs(x)>.7?x*.9:x,y>.6?.6+(y-.6)*.55:y,y>.6&&z>.6?z*.9:z];
const noTop=p=>p[0].every(q=>q[1]<1.2),front=p=>p[0].every(q=>q[2]>-.3);
// ---- les 8 DA. g : carrure (facteurs sur la base N), o : couleurs, t : tenue
const DA={
P:{cap:[3],leg:'ample',ar:.84,g:{w:.96,b:.94,r:.95,hy:1.03},o:{met:'#b9a58c'},t(X,i){const{o}=X,c='#5a3d2e',d='#33303f';
 shell(X,'#eadcc6',{e:.012,neck:'v',depth:.15});shell(X,'P',{e:.032,ty:'cloth',neck:'v',open:.06,depth:.2,low:.0,arm:.15});
 const L=[.82,.62,.9,.7][i];pan(X,.42,TAU-.42,L,'P',{fl:.24,wind:.16,trimc:c,edge:.05,nu:90,pt:.08,w0:.012});
 sleeve(X,'P',{to:i%2?1.5:1.35,w:1.3,cuff:c});belt(X,X.G.hy+.09,.05,c,{e:.045});strap(X,i%2?1:-1,c);pouch(X,i%2?-.9:.9,'#7a5238');pouch(X,i%2?-1.5:1.5,'#6a4732',.85);
 scarf(X,['#e9dcc3','#e9dcc3','#e9dcc3','#e9dcc3'][i],{tails:i===1||i===2?2:1,len:.7,dir:i%2?-1:1,trimc:'P',pat:stripes('P',[[.68,.74],[.8,.86]])});
 legs(X,{col:d,boot:'#4b3327',top:.3,cuff:'#7a5238'});bracer(X,c,{a:.55,b:.9});if(i===0)collar(X,'P',{h:.1,r:.06,fl:.05,a:.9})},
 hd(X,h,i){if(i===3)hat(X,h,'#5a3d2e',{bandc:'P',brim:1.75,tall:.2});if(i===2)bandeau(X,h,'P')},hf:[null,null,null,noTop]},
Q:{leg:'jupe',ar:1,g:{w:1.06,b:1.02,r:1.06},o:{met:'#a9a4ad'},t(X,i){const k='#2a2936',w='#ece4d8';
 shell(X,w,{e:.012,neck:'v',depth:.15});shell(X,'P',{e:.026,neck:'croise',low:.02,arm:i%2?.12:.14});revers(X,w);
 if(i===0)sleeve(X,'P',{to:.55,w:1.4,cuff:w});if(i===1)wide(X,'P',{w:.1,drop:.16,trimc:w,end:.55});if(i===2)sleeve(X,'P',{to:.9,w:1.45,cuff:w,only:'L'});if(i===3)sleeve(X,'P',{to:1.3,w:1.5,cuff:w});
 belt(X,X.G.hy+.11,.13,w,{e:.034,ty:'cloth',rib:.004});belt(X,X.G.hy+.11,.032,'P',{e:.046,ty:'cloth'});knot(X,w,{tails:[.52,.4],trimc:'P',x:i%2?-.1:.1});
 pan(X,.5,2.2,.3,'P',{fl:.1,trimc:w,wind:.04,pt:.1});pan(X,-2.2,-.5,.3,'P',{fl:.1,trimc:w,wind:.04,pt:.1});
 legs(X,{type:i===3?'sarouel':'jupe',col:k,boot:'#3a3038',top:.62,wrap:i===3?w:null,foot:.95});bracer(X,w,{a:.3,b:.92,n:8,q:1.1})},
 hd(X,h,i){if(i===0||i===2)bandeau(X,h,w2)}},
R:{cap:[0,2,3],leg:'serre',ar:.84,g:{w:.88,b:.88,r:.84,hy:1.05,nk:.95},o:{met:'#c8c3dc'},t(X,i){const n='#2b2a55',n2='#3f3d78',w='#e6e1f2';
 shell(X,n2,{e:.014,neck:'rond'});shell(X,n,{e:.028,neck:'v',trim:w,depth:.2,low:0,arm:.15});wide(X,n,{w:[.17,.15,.13,.18][i],drop:[.2,.3,.12,.22][i],trimc:'P',lin:'P'});
 pan(X,.2,TAU-.2,[.8,.86,.74,.8][i],n,{fl:.24,wind:.12,trimc:'P',edge:.1,nu:100,pt:.03,pat:hem(w,'P',n2,22)});pan(X,-.34,.34,.7,'P',{fl:.14,wind:.03,trimc:w,pt:.2,w0:.045,edge:.06});
 belt(X,X.G.hy+.1,.07,'P',{e:.04,ty:'cloth',trimc:w});jonc(X,n2);collar(X,n,{h:.11,r:.03,fl:.045,trimc:'P',a:.6});if(i!==1)mantle(X,'P',{a0:.55,a1:TAU-.55,l:.12,side:.06,back:.12,trim:w});if(i===1)cape(X,'P',{l:.95,trimc:w,wind:.2});
 legs(X,{col:'#1f1e3c',type:'serre',boot:n2,top:.3})},
 hd(X,h,i){if(i===0||i===3)hat(X,h,'#2b2a55',{bandc:'P',brim:i?2.0:2.3,tall:i?1.2:1.9});if(i===2)hoodUp(X,h,'P',{trimc:'#e6e1f2'})},hf:[noTop,null,front,noTop]},
S:{cap:[0,2,3],leg:'serre',ar:.84,g:{w:.93,b:.9,r:.9,hy:1.02},o:{met:'#8e929c'},t(X,i){const k='#2b2d35',g='#4a4e57',l='#3a2f33';
 shell(X,g,{e:.016,neck:'rond',ty:'leather'});sleeve(X,k,{to:1.95,w:1.1});belt(X,X.G.hy+.085,.055,l,{e:.03});belt(X,X.G.hy+.2,.03,l,{e:.026,tilt:.03});strap(X,1,l,.035);if(i!==1)strap(X,-1,l,.035);
 if(i===0)mantle(X,'P',{a0:.4,a1:TAU-.4,l:.2,side:.2,back:.3,trim:k,ty:'silk'});if(i===1)mantle(X,'P',{a0:.45,a1:TAU-.45,l:.15,side:.1,back:.2,trim:k});if(i===1)cape(X,'P',{l:.78,trimc:k,wind:.13,cutx:.18});if(i===2){mantle(X,'P',{a0:.3,a1:TAU-.3,l:.14,side:.08,back:.2,trim:k});cape(X,'P',{l:1.0,wind:.16,trimc:k})}if(i===3)mantle(X,'P',{a0:.5,a1:4.1,l:.2,side:.32,back:.2,trim:k});
 const kp=i===1?'P':k,kt=i===1?k:'P';pan(X,.75,2.4,.42,kp,{fl:.1,trimc:kt,wind:.06});pan(X,-2.4,-.75,.42,kp,{fl:.1,trimc:kt,wind:.06});pouch(X,.45,l,.9);pouch(X,-.45,l,.9);
 legs(X,{type:'serre',col:'#34363f',boot:'#26252c',top:.12,cuff:l,foot:.98});bracer(X,l,{met:'#8e929c',a:.35});if(i===3)pad(X,'R',g,{trim:k});jonc(X,k)},
 hd(X,h,i){if(i!==1)hoodUp(X,h,'P',{trimc:'#2b2d35',tip:i===2?1.6:.6});else hoodDown(X,'P');if(i!==3)mask(X,h,'#2b2d35')},glove:'#26252c',hf:[front,null,front,front]},
T:{leg:'ample',ar:1,g:{w:1.13,b:1.12,r:1.16,hs:1.12,ft:1.08,hy:.98},o:{met:'#b08a5a'},skinTop:1,t(X,i){const l='#6b4330',l2='#8a5a3c',f=['#e8dcc8','#6d5a50','#3d3438','#c9b294'][i],f2='P';
 if(X.G.f){belt(X,X.G.sh-.16,.17,l,{e:.016,trimc:'P',edge:.14});strap(X,1,l,.03);strap(X,-1,l,.03)}else{strap(X,i?-1:1,l,.05);}
 fur(X,f,f2,{l:[.17,.13,.2,.13][i],n:[26,22,28,22][i],drop:[.1,.08,.16,.06][i]});cape(X,'P',{l:i%2?.6:.85,wind:.18,trimc:f,edge:.07});
 belt(X,X.G.hy+.085,.1,l,{e:.026,trimc:l2});pan(X,-.5,.5,.62,'P',{fl:.1,wind:.02,pt:-.15,trimc:BONE,pat:hem(BONE,BONE,'P',5),w0:.02});pan(X,.65,2.9,i%2?.5:.36,l2,{fl:.14,trimc:f,edge:.16,wind:.06});pan(X,-2.9,-.65,i%2?.5:.36,l2,{fl:.14,trimc:f,edge:.16,wind:.06});if(i%2)pan(X,2.3,4,.75,'P',{fl:.2,trimc:BONE,wind:.12});
 legs(X,{col:'#4a3f44',boot:l,top:.34,cuff:f,foot:1.1});bracer(X,l,{q:1.35,a:.22,met:'#b08a5a'});},
 hd(X,h,i){if(i===1||i===3)bandeau(X,h,'P',{tails:i===1?1:0,wd:.08})}},
U:{cap:[1,2],leg:'serre',ar:.84,g:{w:1.0,b:.95,r:.92,hy:1.06},o:{met:'#d8d3c6'},t(X,i){const w='#efe9df',k='#26283a';
 shell(X,'P',{e:.026,neck:'rond',trim:w,low:i%2?.06:.0,arm:.15});sleeve(X,'P',{to:1.75,w:1.18,cuff:w});buttons(X,[.055,-.055],4,'#e9e4d6',.034);jonc(X,w,{e:.026});
 belt(X,X.G.hy+.09,.05,w,{e:.036});if(i!==3)strap(X,i%2?-1:1,w,.036);
 if(i===0)mantle(X,k,{a0:.9,a1:3.9,l:.3,side:.22,back:.2,trim:w});if(i===1)cape(X,k,{l:.62,trimc:w,wind:.14,w:.95});if(i===2){pan(X,.5,TAU-.5,.62,'P',{fl:.2,trimc:w,wind:.12,nu:90,w0:.008});pad(X,'L',k,{n:2,trim:w});pad(X,'R',k,{n:2,trim:w})}if(i===3){mantle(X,k,{a0:.6,a1:TAU-.6,l:.14,side:.08,back:.1,trim:w});}
 if(i%2)pan(X,.45,TAU-.45,.26,'P',{fl:.13,trimc:w,wind:.04,nu:90,w0:.005});else if(!i){pan(X,1.9,3.1,.6,'P',{fl:.16,trimc:w,wind:.1});pan(X,-3.1,-1.9,.6,'P',{fl:.16,trimc:w,wind:.1})}
 legs(X,{type:'serre',col:w,boot:k,top:.16,cuff:'P',foot:.98})},
 hd(X,h,i){if(i===2||i===1){const{C}=X,{L,R}=h;C.sdf([squash(cap(L(i===1?.18:-.18,1.0,.0),L(i===1?.18:-.18,1.0,.0),1.2*R,1.2*R),L(0,1.0,0),1,.3,1)],'#26283a',{k:0,cell:.008});C.sdf(ring(L(0,.82,-.02),1.12*R,1.14*R,.04*R,.09*R,eul(-.08,0,i===1?-.08:.08)),'P',{k:0,cell:.0065})}},glove:'#efe9df',hf:[null,noTop,noTop,null]},
V:{cap:[2],leg:'ample',ar:.84,g:{w:1.02,b:1.0,r:1.0,hs:1.14,ft:1.16,hy:.98},o:{met:'#9aa3ad'},t(X,i){const k='#262733',g='#b9b6bd',w='#eeebe6';
 shell(X,w,{e:.012,neck:'rond',low:-.02});jonc(X,w,{e:.01,w:.0135});shell(X,'P',{e:.05,neck:'v',open:.035,depth:.15,low:[.14,.17,.02,.12][i],arm:.16});sleeve(X,i===2?k:'P',{to:[1.85,1.8,1.8,.75][i],w:1.4,puff:.016,cuff:k});
 belt(X,X.G.hy+[.15,.18,.04,.13][i],.045,k,{e:.052,ty:'cloth'});if(i!==1)hoodDown(X,i===2?'P':k,{w:1.1});else collar(X,k,{h:.08,r:.04,fl:.03,a:.4});
 belt(X,X.G.hy+.055,.04,k,{e:.026});pan(X,-.2,.28,.5,'P',{fl:.08,wind:.02,trimc:k,w0:.012,pt:0});if(i===2||i===3)pan(X,1.8,4.4,i===2?.5:.35,'P',{fl:.14,trimc:k,wind:.08});if(i===0||i===3)strap(X,i?-1:1,k,.05);pouch(X,i%2?-1:1,k,1.2);
 legs(X,{type:i%2?'sarouel':'ample',col:g,boot:i%2?w:k,top:i%2?.8:.5,cuff:null,foot:1.22,sole:'P'});bracer(X,k,{a:.75,b:.93,only:'L'})},
 hd(X,h,i){const{C}=X,{E,L,R}=h;if(i===2){C.sdf([E([0,.3,-.14],1.24,1.1,1.24)],'P',{k:0,cell:.0075,cut:[box(L(0,-.45,0),.4,.95*R,.4,0,eul(-.16,0,0))],disp:(x,y,z)=>.0035*Math.abs(Math.sin(Math.atan2(z-h.c.z,x-h.c.x)*13))});C.sdf(ring(L(0,.5,-.12),1.2*R,1.22*R,.06*R,.13*R,eul(-.16,0,0)),'#262733',{k:0,cell:.0065})}if(i===3||i===0)bandeau(X,h,i?'P':'#262733',{tails:0,wd:.13})},glove:'#262733',hf:[null,null,p=>noTop(p)||p[0].some(q=>q[2]<-1.5),null]},
W:{court:1,cap:[0,1,3],leg:'sarouel',ar:1,g:{w:.97,b:.92,r:.94,hy:1.03},o:{met:'#c79a5b'},t(X,i){const c='#efe3cb',s='#c9a67c',b='#7d4a3a';
 shell(X,c,{e:.02,neck:'v',depth:.19,trim:'P',arm:.12});if(i===1)wide(X,c,{w:.1,drop:.14,trimc:'P',end:.7,pat:null});if(i===3)sleeve(X,c,{to:1.4,w:1.5,puff:.014,cuff:'P'});
 belt(X,X.G.hy+.1,.12,'P',{e:.032,ty:'cloth',trimc:b,rib:.006});knot(X,'P',{tails:[.6,.45],trimc:c,x:i%2?.1:-.1});
 pan(X,.35,2.9,[.62,.78,.5,.66][i],c,{fl:.17,trimc:'P',pat:hem(b,'P',c,9),wind:.12,nu:60});pan(X,-2.9,-.35,[.62,.78,.5,.66][i],c,{fl:.17,trimc:'P',pat:hem(b,'P',c,9),wind:.12,nu:60});
 if(i===0)cape(X,'P',{l:.8,wind:.24,trimc:c,pat:hem(c,c,b,16)});if(i===1||i===3)mantle(X,'P',{a0:.35,a1:TAU-.35,l:.14,side:.1,back:.22,trim:c});if(i===2){mantle(X,'P',{a0:1.0,a1:4.4,l:.2,side:.3,back:.34,trim:c})}
 legs(X,{type:'sarouel',col:s,boot:b,top:.78,met:'#c79a5b',foot:.95});bracer(X,b,{met:'#c79a5b',a:.45});for(const k of['L','R'])if(i!==1&&i!==3)band(X.C,X.J['s'+k].clone().lerp(X.J['e'+k],.55),X.J['e'+k].clone().sub(X.J['s'+k]),.062*X.G.r,.01,'#c79a5b')},
 hd(X,h,i){const{C}=X,{E,L,R}=h;if(i===0||i===3){const c=i?'#efe3cb':'P';for(let k=0;k<3;k++)C.sdf(ring(L(0,.5+.2*k,-.1),(1.16-.07*k)*R,(1.18-.07*k)*R,.1*R,.1*R,eul(-.12+.1*k,0,[.16,-.16,.1][k])),c,{k:.0,cell:.007,disp:(x,y,z)=>.0025*Math.sin(Math.atan2(z-h.c.z,x-h.c.x)*14+y*90)});C.sdf(E([0,.6,-.14],1.22,.86,1.24),c,{cell:.008,k:0,cut:[box(L(0,-.1,0),.4,.6*R,.4,0)]});cloth(C,(u,v)=>L(.2+(u-.5)*(.7+.4*v)+1.1*v*v,.3-2.2*v,-1.15-.9*v+.1*Math.sin(u*9)),16,24,c,{trimc:i?'P':'#efe3cb',edge:.08})}
  if(i===1){hoodUp(X,h,'#efe3cb',{trimc:'P',tip:.1})}if(i===2){bandeau(X,h,'P',{wd:.14})}},hf:[noTop,front,null,noTop]}
};
const w2='#ece4d8';
const fig5=(d,i)=>Pc=>{const D=DA[d],who=WHO.N[i],C=new Hero(Pc,'N','P'),o={...who,...D.o,st:'N',hf:(D.hf||[])[i]||undefined,hm:(D.cap||[]).includes(i)?(D.court===i?p=>{const[x,y,z]=tasse(p);return[y<-.2?x*.82:x,y<-.2?-.2+(y+.2)*.45:y,z]}:tasse):undefined},G={...GB.N[who.f],f:who.f};if(i===0){o.t0=.62}
 for(const[k,v]of Object.entries(D.g)){if(k==='hy')G.hy=v+(who.f?.01:0);else G[k]*=v}
 const ps=POSE[i],J=joints(G,ps),X={C,J,G,o,P:Pc,leg:D.leg,ar:D.ar},sk=o.skin;
 C.sdf(torso(G,J),sk,{ty:'skin',k:.07,cell:.009});C.sdf(cap(V(J.sh.x,G.sh,J.sh.z-.005),V(J.hd.x,J.hd.y-.06,J.hd.z-.03),G.nk*1.08,G.nk),sk,{ty:'skin'});
 arms(X);D.t(X,i);hands(C,J,G,{...o,skin:D.glove||sk},ps.open);const h=head(C,J,G,{...o,hyaw:ps.hyaw,hroll:ps.hroll,hp:ps.hp});hair(C,h,o);D.hd(X,h,i);sword(X,ps);C.headY=J.hd.y-.06;return C};
export const DIRS5=Object.fromEntries(Object.keys(DA).map(d=>[d,[0,1,2,3].map(i=>fig5(d,i))]));
