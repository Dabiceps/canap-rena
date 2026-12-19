// v3 : trois pistes anime parties de zéro. Où vit la magie ? H = cheveux, I = vêtement, K = corps. Même gabarit homme / femme partout.
import {T,V,mix,sst,eul,cap,ell,box,ring,squash,sheet,blade,tube,align,Char} from './kit.js';
import {body} from './persos.js';
import {cloth,head,bodice,collar,tail,HAIR,spark} from './heros.js';
const GM={hy:1.09,sh:1.6,hd:1.855,w:.235,hw:.095,r:.92,b:.95,R:.138},GF={hy:1.08,sh:1.55,hd:1.795,w:.178,hw:.1,r:.8,b:.79,R:.136};
const gl={glow:1},BONE='#eee3d3',INK='#231a2e',DARK='#2e2942',PLUM='#463a5e';
const pts=(a,n)=>new T.CatmullRomCurve3(a).getPoints(n);
// mèche le long d'une courbe : racine en couleur, pointe en lumière
function strand(a,r,{n=20,split=.6,prof=t=>Math.pow(Math.sin(Math.PI*Math.min(1,t*.62+.3)),.8)*(1-t*t*.9)}={}){const p=pts(a,n),root=[],tip=[];for(let i=0;i<n;i++){const t=i/n,q=cap(p[i],p[i+1],r*prof(t)+.003,r*prof((i+1)/n)+.002);(t<split?root:tip).push(q);if(Math.abs(t-split)<1/n)root.push(q)}return{root,tip,end:p[n],dir:p[n].clone().sub(p[n-2])}}
function mane(C,J,list,o={}){const c=J.hd,root=[],tip=[];for(const[a,r,k]of list){const s=strand(a,r,{...o,...k});root.push(...s.root);tip.push(...s.tip);for(let i=1;i<4;i++)spark(C,s.end.clone().addScaledVector(s.dir.clone().normalize(),.06*i).add(V(.02*Math.sin(i*5+r*90),.02*Math.cos(i*3),0)),.024-.004*i,s.dir)}
 C.sdf(root,'P',{k:.02,cell:.0105,paint:(x,y,z)=>['P',mix(.5,1.08,sst(.08,.42,Math.hypot(x-c.x,y-c.y,z-c.z)))]});C.sdf(tip,'PL',{k:.016,cell:.0105,...gl})}
// calotte et frange
function scalp(C,h,c,fr,paint){const{E,L,R}=h;C.sdf(E([0,.3,-.16],.94,.86,.94),c,{cell:.009,cut:[E([0,-.24,.78],.74,.86,.62),E([0,-.9,.1],1.2,.62,.9)],paint});const p=[];for(const[a,b,d,r]of fr){const q=pts([L(...a),L(...b),L(...d)],8);for(let i=0;i<8;i++)p.push(cap(q[i],q[i+1],r*R*Math.pow(1-i/8,.7)+.002,r*R*Math.pow(1-(i+1)/8,.7)+.002))}C.sdf(p,c,{k:.01,cell:.0085,paint})}
const FR=[HAIR[0](0).slice(9),HAIR[1](0).slice(4),HAIR[2](0).slice(0,5),HAIR[3](0).slice(0,5),
 [[[-.1,.9,.45],[-.5,.8,.9],[-.68,.0,.8],.26],[[.1,.9,.45],[.5,.8,.9],[.68,.0,.8],.26],[[0,.92,.4],[.05,.85,.95],[.1,.35,.95],.17],[[.65,.5,.2],[.95,.1,.4],[.78,-.7,.5],.2],[[-.65,.5,.2],[-.95,.1,.4],[-.78,-.7,.5],.2]]];
// mains avec doigts : poing fermé sur la garde, ou main ouverte qui lance
function hands(C,J,G,cl,cr,open){const m=G.r*1.05;for(const[S,h,e,c]of[[1,J.hL,J.eL,cl],[-1,J.hR,J.eR,cr]]){const d=h.clone().sub(e).normalize(),f=V(0,0,1).addScaledVector(d,-d.z).normalize(),s=d.clone().cross(f).normalize(),p=[ell(h,.036*m,.042*m,.036*m)],at=(a,b,k)=>h.clone().addScaledVector(d,a*m).addScaledVector(f,b*m).addScaledVector(s,k*m);
  for(let i=0;i<4;i++){const k=(i-1.5)*.02;if(open&&S>0)p.push(cap(at(.03,.0,k),at(.075,.012,k*1.5),.0125*m,.011*m),cap(at(.075,.012,k*1.5),at(.115-Math.abs(i-1.4)*.01,.035,k*1.9),.011*m,.007*m));else p.push(cap(at(.022,.026,k),at(.044,.034,k),.0135*m),cap(at(.044,.034,k),at(.04,.0,k),.013*m,.011*m))}
  p.push(open&&S>0?cap(at(0,.02,-.035*S),at(.045,.06,-.06*S),.014*m,.009*m):cap(at(.0,.034,-.02),at(.03,.052,.012),.014*m,.011*m));C.sdf(p,c,{k:.008,cell:.0062})}}
function pants(C,G,J,c,w=1){for(const[S,k,f]of[[1,J.kL,J.fL],[-1,J.kR,J.fR]]){const a=V(S*G.hw,G.hy+.02,0),b=V(f.x,f.y+.2,f.z-.02);C.sdf([cap(a,k,.112*G.r,.105*G.r*w),cap(k,b,.105*G.r*w,.125*G.r*w),cap(b,b.clone().add(V(0,-.055,0)),.125*G.r*w,.05)],c,{k:.06,cell:.013});C.geo(new T.TorusGeometry(.062*G.r,.012,6,24).rotateX(Math.PI/2),BONE,{mat:new T.Matrix4().setPosition(V(f.x,f.y+.125,f.z-.015))})}}
const choker=(C,G,J)=>C.geo(new T.TorusGeometry(.058*Math.sqrt(G.b)+.004,.011,8,28).rotateX(Math.PI/2),'PL',{...gl,mat:new T.Matrix4().setPosition(V(J.sh.x*1.05,J.sh.y+.075,J.sh.z+.005))});
const wrapBelt=(C,G,J,c,h=.06)=>C.sdf(ring(V(0,G.hy+.07,0),.158*G.b+.004,.132*G.b+.004,.016,h),c,{k:0,cell:.011});
function sabre(C,h,dir,o={}){const l=o.l||1.1,M=align(h,dir,o.up||V(1,0,0)),c=o.c??.14,n=22,w=o.w||.034,A=[],B=[];for(let i=0;i<=n;i++){const t=i/n,x=c*t*t,ww=w*(o.pr?o.pr(t):1)*(t>.86?(1-t)/.14:1)+.001;const q=t>.8?(1-t)/.2:1;A.push([.1+t*l,ww,.013*q+.001,x]);B.push([.1+t*l*.93,ww*.5,.016*q+.001,x+w*.35*q])}
 C.geo(blade(A),o.col||'#e9edf5',{mat:M});C.geo(blade(B),'PL',{...gl,noLine:1,mat:M});C.geo(new T.CylinderGeometry(.015,.017,.26,8).translate(0,-.02,0),INK,{mat:M});C.geo(new T.TorusGeometry(.04,.011,6,20).rotateX(Math.PI/2).translate(0,.105,0),BONE,{mat:M})}
// sort dans la main ouverte : flamme anime en langues
function cast(C,h,s=1){C.geo(new T.IcosahedronGeometry(.055*s,1),'PL',{...gl,mat:new T.Matrix4().setPosition(h)});for(let i=0;i<7;i++){const a=i/7*6.283,p=h.clone().add(V(Math.cos(a)*.07*s,.07*s,Math.sin(a)*.07*s));C.geo(new T.OctahedronGeometry(1,0).scale(.022*s,(.1+.05*Math.sin(i*2.4))*s,.018*s),'PL',{...gl,mat:align(p,V(Math.cos(a+.9)*.7,1,Math.sin(a+.9)*.7))})}C.geo(new T.TorusGeometry(.15*s,.007,6,40),'PL',{...gl,noLine:1,mat:new T.Matrix4().makeRotationFromQuaternion(eul(1.3,.3,0)).setPosition(h)})}
const POSE=[
 // fente, lame basse derrière, sort lancé devant
 {lean:[.05,.1],tw:.9,hl:[.46,1.16,.42],hr:[-.5,.92,-.12],fl:[.2,0,.36],fr:[-.22,0,-.34],hyaw:.06,open:1,sw:[-.75,-.35,-.6]},
 // en lévitation, une jambe repliée
 {lean:[-.03,-.02],tw:-.3,hl:[.44,.98,.18],hr:[-.36,1.22,.28],fl:[.1,.22,.1],fr:[-.1,.4,-.26],hyaw:-.1,hroll:-.07,open:1,sw:[-.4,.95,.1]},
 // épée sur l'épaule, décontracté
 {lean:[-.04,0],tw:.2,hl:[.3,.94,.1],hr:[-.34,1.3,.2],fl:[.16,0,.14],fr:[-.16,0,-.06],hyaw:.16,hroll:.08,sw:[.3,.55,-.8]},
 // garde basse croisée
 {lean:[0,.08],tw:-.7,hl:[.42,1.06,.1],hr:[-.2,.94,.4],fl:[.24,0,-.18],fr:[-.16,0,.28],hyaw:.04,open:1,sw:[-.7,.1,.7]}];
const WHO=[
 {f:0,skin:'#c88a62',hairD:'#3a2430',brow:-.03},{f:1,skin:'#f0c6a6',hairD:'#5a3440'},
 {f:0,skin:'#efc09a',hairD:'#4a3038'},{f:1,skin:'#83503a',hairD:'#20141f',brow:-.02}];
function base(P,i,o){const C=new Char(P),w=WHO[i],G=w.f?GF:GM,ps=POSE[i];const J=body(C,G,{...ps,noHead:1,noBelt:1,noCol:1,noHem:1,noCuff:1,noHands:1,c:{skin:w.skin,top:DARK,sleeve:w.skin,pants:DARK,boots:INK,glove:DARK,...o.c}});const h=head(C,J,G,{...w,...o.face,noHair:1,hyaw:ps.hyaw,hroll:ps.hroll});return{C,w,G,ps,J,h}}

// ===== H : la magie est dans les cheveux
const MANE=[
 (L)=>[[[[-.5,.7,-.1],[-.6,2.0,-1.0],[1.2,3.2,-2.4],[4.2,2.8,-3.4],[6.6,3.6,-3.8]],.072],[[[0,.8,-.1],[.4,2.1,-1.1],[2.4,2.6,-2.6],[5.0,1.5,-3.4],[7.4,1.9,-3.6]],.078],[[[.5,.6,-.3],[1.3,1.3,-1.2],[3.0,1.2,-2.5],[5.0,-.1,-3.2],[7.0,-.1,-3.3]],.074],[[[.2,.2,-.7],[1.0,.2,-1.6],[2.6,-.6,-2.6],[4.2,-2.0,-3.0],[6.0,-2.4,-3.0]],.07],[[[-.6,.3,-.5],[-1.2,1.1,-1.4],[-.6,2.6,-2.6],[1.8,4.0,-3.6],[3.6,5.0,-3.9]],.066],[[[-.2,-.2,-.7],[0,-.9,-1.5],[1.4,-2.0,-2.3],[2.8,-3.6,-2.6],[4.2,-4.2,-2.4]],.075]].map(([a,r])=>[a.map(p=>L(...p)),r]),
 null,
 // deux mèches en torsade qui montent comme une fumée
 (L)=>[0,1].map(k=>[[...Array(15)].map((_,i)=>{const t=i/14,a=k*Math.PI+t*9.4,q=.35+1.15*Math.sin(Math.PI*Math.min(1,t*.85+.1));return L(Math.cos(a)*q+1.5*t*t,.7+5.6*t,-.45+Math.sin(a)*q-1.6*t)}),.074,{n:46,split:.66,prof:t=>.75+.35*Math.sin(t*Math.PI)-.85*t*t*t}]),
 (L)=>[1,-1].flatMap(S=>[...[0,1,2].map(k=>{const g=1-.17*k;return[[[S*.5,.6,-.3],[S*(1.6+.12*k),.5+2.2*g,-.7-.2*k],[S*(2.3+1.5*g),.5+1.8*g,-1.0-.2*k],[S*(2.3+2.1*g),.4-.3*g,-1.0-.2*k],[S*(2.3+.7*g),.4-1.9*g,-.8-.2*k],[S*(1.6-.5*k),-.6-.9*k,-.6-.3*k]].map(p=>L(...p)),.05,{split:.82,n:28,prof:t=>.5+.55*Math.sin(t*Math.PI)-.4*t*t}]}),[[[S*1.9,-.5,-.7],[S*2.2,-2.2,-1.0],[S*3.4,-4.2,-1.3],[S*3.0,-6.6,-1.5]].map(p=>L(...p)),.082,{split:.45}]])];
const H=i=>P=>{const{C,G,ps,J,h,w}=base(P,i,{c:{glove:INK}}),{L}=h,c=J.hd;
 const gr=(x,y,z)=>['P',mix(.55,1.05,sst(-.9,.9,(y-c.y)/h.R))];scalp(C,h,'P',FR[[0,1,4,3][i]],gr);
 if(i===1){// tresse géante en fouet
  const p=pts([[0,.6,-.7],[-1.6,2.0,-1.6],[-3.8,1.2,-2.0],[-4.6,-2.0,-1.8],[-3.2,-5.4,-1.2],[-.4,-7.0,-1.0],[2.8,-6.2,-1.0],[4.6,-3.6,-1.0]].map(q=>L(...q)),60),o=[];for(let k=0;k<52;k++){const d=p[k+1].clone().sub(p[k]).normalize(),s=V(0,0,1).cross(d).normalize(),r=.085*mix(1,.62,k/52);o.push(cap(p[k].clone().addScaledVector(s,(k%2?1:-1)*r*.62),p[k+1].clone().addScaledVector(d,r*.5),r*.62,r*.42))}
  C.sdf(o,'P',{k:.008,cell:.0105,paint:(x,y,z)=>['P',mix(.55,1.05,sst(.08,.4,Math.hypot(x-c.x,y-c.y,z-c.z)))]});for(const k of[16,34])C.geo(new T.TorusGeometry(.088-.0007*k,.015,8,24),'PL',{...gl,mat:new T.Matrix4().makeRotationFromQuaternion(new T.Quaternion().setFromUnitVectors(V(0,0,1),p[k+1].clone().sub(p[k]).normalize())).setPosition(p[k])});
  const e=p[51],d=p[58].clone().sub(e);C.geo(blade([[-.03,.02,.02],[.06,.075,.035],[.2,.05,.025,.02],[.42,.002,.002,.06]]),'PL',{...gl,mat:align(e,d)});for(let k=0;k<4;k++)spark(C,p[60].clone().addScaledVector(d,.6+.3*k),.026-.004*k,d)}
 else mane(C,J,MANE[i](L));
 bodice(C,G,J,BONE,w.f?0:.055);pants(C,G,J,PLUM,1.05);wrapBelt(C,G,J,INK);choker(C,G,J);
 const f=tail(C,G,J,i%2?-1.1:-.2,i%2?.3:1.2,.62,BONE,{fl:.14,w:.5});tail(C,G,J,i%2?1.6:-2.7,i%2?2.7:-1.6,.5,'P',{fl:.16,w:.8});
 hands(C,J,G,w.skin,w.skin,ps.open);sabre(C,J.hR,V(...ps.sw),{c:.16,l:1.08});if(ps.open)cast(C,J.hL.clone().addScaledVector(J.hL.clone().sub(J.eL).normalize(),.16),.8);return C};

// ===== I : la magie est dans le vêtement, la doublure s'ouvre sur un ciel
const SKY='#1b1740';
function lined(C,f,nu,nv,{trimE=.035,flip=0,stars=26,seed=3,con=1,out='P'}={}){const W=nu+1,N=W*(nv+1);let i=0;C.geo(sheet(f,nu,nv,.016),out,{paint:()=>{const k=i++,side=(k<N)!==!!flip,j=k%N,u=(j%W)/nu,v=Math.floor(j/W)/nv;if(v>1-trimE||u<trimE*.6||u>1-trimE*.6)return[BONE];return side?[out]:[v>.55?'P2':SKY,v>.55?mix(1,1.5,(v-.55)/.45):1]}});
 const s0=flip?1:-1,e=.01,at=(u,v)=>{const a=f(Math.min(1,u+e),v).sub(f(Math.max(0,u-e),v)),b=f(u,Math.min(1,v+e)).sub(f(u,Math.max(0,v-e)));return f(u,v).addScaledVector(a.cross(b).normalize(),s0*.022)};let sd=seed;const r=()=>(sd=(sd*16807)%2147483647)/2147483647;r();let pr=null;
 for(let k=0;k<stars;k++){const u=.06+.88*r(),v=.12+.8*r(),p=at(u,v),z=.008+.014*r()*r();C.geo(new T.OctahedronGeometry(z,0),'PL',{...gl,noLine:1,mat:new T.Matrix4().setPosition(p)});if(con&&pr&&p.distanceTo(pr)<.34)C.geo(new T.CapsuleGeometry(.0035,p.distanceTo(pr),2,5),'PL',{...gl,noLine:1,mat:align(p.clone().lerp(pr,.5),pr.clone().sub(p))});pr=p}}
const cloakF=(G,J,o)=>(u,v)=>{const a=mix(o.a0,o.a1,u),r=.15*Math.sqrt(G.b)+.06+o.fl*Math.pow(v,1.25)*(1+.05*Math.sin(a*8)),y=J.sh.y+.06-Math.pow(v,.96)*o.len;return V(J.sh.x*(1-v)+Math.sin(a)*r*(1+.2*(1-v))+o.wx*v*v,y+(o.lift||0)*v*v*Math.max(0,Math.sin(a+(o.la||0))),J.sh.z*(1-v)-.01+Math.cos(a)*r*.9-o.wz*v*v+.02*Math.sin(u*26+v*3)*v)};
const I=i=>P=>{const{C,G,ps,J,h,w}=base(P,i,{c:{sleeve:DARK,skin:WHO[i].skin}}),{E,L,R}=h,hc=['#2c2233','#f1ebe4','#d9d2e6','#33222e'][i];
 scalp(C,h,hc,FR[[2,3,0,1][i]]);
 if(i===0)C.sdf([0,1,2,3].flatMap(k=>strand([[ -.45+.3*k,.2,-.7],[-.5+.35*k,-.8,-1.1],[-.5+.5*k,-2.2,-1.2]].map(p=>L(...p)),.055).root.concat(strand([[ -.45+.3*k,.2,-.7],[-.5+.35*k,-.8,-1.1],[-.5+.5*k,-2.2,-1.2]].map(p=>L(...p)),.055).tip)),hc,{k:.012,cell:.0095});
 bodice(C,G,J,BONE,w.f?0:.05);wrapBelt(C,G,J,INK,.07);C.geo(new T.OctahedronGeometry(.04,0).scale(1,1.2,.5).translate(0,G.hy+.07,.132*G.b+.035),'PL',gl);
 for(const[k,f]of[[J.kL,J.fL],[J.kR,J.fR]]){const a=V(f.x,f.y+.1,f.z-.02),t=k.clone().lerp(a,.12);C.sdf(cap(t,a,.092*G.r,.08*G.r),BONE,{cell:.011})}
 if(i===0){lined(C,cloakF(G,J,{a0:.78,a1:5.5,fl:.6,len:1.28,wx:.28,wz:.3,lift:.22,la:0}),80,34,{flip:1,stars:44,seed:5});collar(C,G,J,'P',.2,.1,.7)}
 if(i===1){for(const S of[1,-1]){const e=S>0?J.eL:J.eR,q=S>0?J.hL:J.hR,d=q.clone().sub(e),y=d.clone().normalize(),x=V(1,0,0).addScaledVector(y,-y.x).normalize(),z=x.clone().cross(y);lined(C,(u,v)=>{const a=-u*6.283*S,r=mix(.055,.27,Math.pow(v,1.2)),dn=Math.max(0,-(x.y*Math.cos(a)+z.y*Math.sin(a)));return e.clone().addScaledVector(d,v*.98-.1).addScaledVector(x,Math.cos(a)*r).addScaledVector(z,Math.sin(a)*r).add(V(S*.05*v,-dn*.34*v*v,-.05*v))},44,18,{stars:20,seed:8+S,trimE:.06,flip:S<0})}
  lined(C,(u,v)=>{const a=mix(.5,5.78,u),r=.15*G.b+.015+.42*Math.pow(v,1.2)*(1+.05*Math.sin(a*8));return V(Math.sin(a)*r-.12*v*v,G.hy+.12-v*.78,Math.cos(a)*r*.95-.2*v*v)},70,24,{flip:1,stars:30,seed:21});collar(C,G,J,'P',.1,.05,.5)}
 if(i===2){lined(C,cloakF(G,J,{a0:1.0,a1:5.28,fl:.46,len:1.36,wx:-.35,wz:.55}),70,40,{flip:1,stars:40,seed:13});
  C.sdf([E([0,.16,-.3],1.16,1.2,1.1),cap(L(0,.8,-.8),L(.2,.9,-1.9),.5*R,.1*R),ell(V(J.sh.x,G.sh+.04,J.sh.z-.02),.2,.1,.15)],'P',{k:.06,cell:.011,cut:[E([0,-.12,.8],.84,1.02,1.02),cap(V(J.sh.x,G.sh+.02,J.sh.z+.12),V(J.sh.x,G.sh-.2,J.sh.z+.2),.1)],paint:(x,y,z)=>{const p=V(x,y,z).sub(L(0,-.12,.8));const q=Math.hypot(p.x/.84,p.y/1.02,p.z/1.02)/R;return q<1.1&&z>c0(J)?[BONE]:['P']}})}
 if(i===3){const M=new T.Matrix4().makeRotationFromQuaternion(eul(-.14,0,-.2)).setPosition(L(0,.62,-.1)),br=(u,v)=>{const a=-u*6.283,r=mix(.1,.35,v)*(1+.05*Math.sin(a*2+1));return V(Math.cos(a)*r,.02+.05*Math.sin(a*2)*v*v-.03*v,Math.sin(a)*r).applyMatrix4(M)};lined(C,br,72,16,{flip:1,stars:22,seed:31,con:1,trimE:.07});
  C.sdf([cap(V(0,.02,0),V(0,.1,0),.118,.1)],'P',{cell:.011,k:0});new Set(C.g.children.slice(-2).map(m=>m.geometry)).forEach(g=>g.applyMatrix4(M));C.geo(new T.TorusGeometry(.118,.016,8,32).rotateX(Math.PI/2).translate(0,.05,0),'PL',{...gl,mat:M});
  lined(C,cloakF(G,J,{a0:.2,a1:4.1,fl:.42,len:.86,wx:.3,wz:.28,lift:.2}),60,28,{flip:1,stars:30,seed:17});collar(C,G,J,'P',.09,.05,.45)}
 hands(C,J,G,w.skin,w.skin,ps.open);sabre(C,J.hR,V(...ps.sw),{c:0,l:1.2,w:.024});if(ps.open)cast(C,J.hL.clone().addScaledVector(J.hL.clone().sub(J.eL).normalize(),.16),.8);return C};
const c0=J=>J.hd.z+.02;

// ===== K : la magie est dans le corps, à moitié esprits
const K=i=>P=>{const{C,G,ps,J,h,w}=base(P,i,{c:{glove:'P',boots:'P',pants:PLUM,...(WHO[i].f?{}:{top:WHO[i].skin})}}),{L,R}=h,hc=['#1f1a2c','#efe9f2','#3a2436','#ded6ea'][i];
 scalp(C,h,hc,FR[[4,1,0,2][i]]);const bk=[[-.5,.2,-.5],[-.2,.3,-.7],[.2,.3,-.7],[.5,.2,-.5]].flatMap(([x,y,z],k)=>{const l=w.f?3.6:1.5,s=strand([[x,y,z],[x*1.7,y-l*.35,z-.7],[x*2.2+.5,y-l,z-.7-.2*k]].map(p=>L(...p)),.062);return[...s.root,...s.tip]});C.sdf(bk,hc,{k:.012,cell:.0095});
 // cornes : quatre dessins, la pointe s'allume
 const horn=(a,r,sp=.5)=>{const s=strand(a.map(p=>L(...p)),r,{n:26,split:sp,prof:t=>(1-t*.93)*(1+.09*Math.sin(t*60))});C.sdf(s.root,'P',{k:.006,cell:.0085,paint:(x,y,z)=>['P',mix(.45,1.05,sst(.1,.32,V(x,y,z).distanceTo(J.hd)))]});C.sdf(s.tip,'PL',{k:.006,cell:.0085,...gl});return s};
 for(const S of[1,-1]){if(i===0)horn([[S*.6,.75,.1],[S*1.5,1.5,-.5],[S*2.4,.8,-.9],[S*2.3,-.4,-.4],[S*1.6,-.5,.5],[S*1.7,.3,.9]],.062,.55);
  if(i===1)horn([[S*.45,.85,.1],[S*.9,2.0,-.5],[S*1.5,3.2,-1.4],[S*1.5,4.6,-1.7]],.046);
  if(i===2){horn([[S*.5,.8,.1],[S*1.3,1.9,-.2],[S*2.6,2.4,-.6],[S*3.1,4.0,-.7]],.05);horn([[S*1.2,1.8,-.2],[S*1.2,2.8,-.1],[S*1.6,3.6,0]],.034,.3);horn([[S*2.3,2.3,-.5],[S*3.2,2.2,-.4],[S*3.9,2.8,-.2]],.032,.3)}
  if(i===3)horn([[S*.6,.7,.0],[S*2.0,.9,-.3],[S*3.0,2.2,-.7],[S*2.2,3.8,-1.0],[S*.9,4.3,-1.1]],.056)}
 // queue
 const sx=[-1,-1,1,1][i],t=strand([V(0,G.hy+.02,-.1),V(sx*.22,G.hy-.16,-.34),V(sx*.6,G.hy-.42,-.46),V(sx*.92,G.hy-.1,-.42),V(sx*.86,G.hy+.34,-.36)],.062,{n:30,split:.62,prof:t=>mix(1,.5,t)*(t>.7?1+1.4*Math.sin((t-.7)/.3*Math.PI):1)*(t>.95?.6:1)});C.sdf(t.root,'P',{k:.012,cell:.0105});C.sdf(t.tip,'PL',{k:.012,cell:.0105,...gl});for(let k=1;k<5;k++)spark(C,t.end.clone().add(V(.03*Math.sin(k*3),.06*k,0)),.028-.004*k);
 // marques de lumière sur les membres
 const band=(a,b,t,r)=>C.geo(new T.TorusGeometry(r,.007,6,24),'PL',{...gl,noLine:1,mat:new T.Matrix4().makeRotationFromQuaternion(new T.Quaternion().setFromUnitVectors(V(0,0,1),b.clone().sub(a).normalize())).setPosition(a.clone().lerp(b,t))});
 for(const[s,e,q]of[[J.sL,J.eL,J.hL],[J.sR,J.eR,J.hR]]){band(s,e,.5,.062*G.r);band(s,e,.64,.06*G.r);band(e,q,.62,.054*G.r)}for(const[k,f]of[[J.kL,J.fL],[J.kR,J.fR]]){const a=V(f.x,f.y+.1,f.z-.02);band(k,a,.45,.07*G.r);band(k,a,.6,.066*G.r)}
 // drapé d'une épaule à la hanche, pans longs
 if(w.f)bodice(C,G,J,BONE,0);else{C.sdf([squash(cap(V(0,G.hy+.06,0),V(J.sh.x*.8,mix(G.hy,G.sh,.72),J.sh.z*.9),.143*G.b,.176*G.b),V(0,G.hy,0),1.11,1,.85),cap(J.sL.clone().lerp(J.sh,.2),J.sR.clone().lerp(J.sh,.2),.072*G.b+.01)],w.skin,{k:.08,cell:.011})}
 cloth(C,(u,v)=>{const a=mix(-1.45,2.9,v),q=.205*G.b+.012;return V(J.sh.x*.8+Math.sin(a)*q*1.12,mix(J.sh.y+.08,G.hy+.16,sst(0,1,v))-u*.15,J.sh.z*.8+Math.cos(a)*q*.96)},10,34,w.f?'P':BONE,{sides:'lr',edge:.1,trimc:w.f?BONE:'P'});
 pants(C,G,J,PLUM,.95);wrapBelt(C,G,J,INK,.065);tail(C,G,J,-.55,.35,.66,BONE,{fl:.12,w:.4,trimc:'P'});tail(C,G,J,1.0,2.1,.6,BONE,{fl:.2,w:.8});tail(C,G,J,-2.2,-1.1,.6,BONE,{fl:.2,w:.8});
 hands(C,J,G,'P','P',ps.open);sabre(C,J.hR,V(...ps.sw),{c:.3,l:.95,w:.06,pr:t=>.6+.9*Math.sin(t*2.6)});if(ps.open)cast(C,J.hL.clone().addScaledVector(J.hL.clone().sub(J.eL).normalize(),.16),.8);return C};
const four=f=>[0,1,2,3].map(f);export const DIRS3={H:four(H),I:four(I),K:four(K)};
