// Les 12 persos (3 directions x 4 gabarits). Chaque fabrique reçoit (couleur du joueur, gabarit) : donner le même gabarit aux 4 = variante à gabarit unique.
import {T,V,mix,sst,eul,cap,ell,box,ring,skirt,squash,sheet,blade,tube,ik,align,Char} from './kit.js';
// hy hanche, sh épaule, hd centre de tête, w demi-largeur d'épaules, hw demi-bassin, r épaisseur des membres, b corps, R tête
export const GAB=[
 {hy:.95,sh:1.5,hd:1.74,w:.32,hw:.15,r:1.5,b:1.5,R:.132},
 {hy:1.17,sh:1.72,hd:1.965,w:.19,hw:.09,r:.86,b:.86,R:.126},
 {hy:.98,sh:1.48,hd:1.71,w:.225,hw:.1,r:1,b:1,R:.128},
 {hy:.76,sh:1.15,hd:1.36,w:.165,hw:.08,r:.82,b:.82,R:.119}];
const INK='#2a1c26',SK=['#b9785a','#e6b48c','#8a5238','#d79a72'];
// corps : o = {lean, twist, hl, hr, fl, fr (mains et pieds, en unités du gabarit moyen), couleurs, options}
export function body(C,G,o){const s=G.sh/1.48,b=G.b,r=G.r,q=(a)=>V(a[0]*s+Math.sign(a[0])*(G.w-.225*s)*(a[3]??1),a[1]*s,a[2]*s);
 const ln=o.lean||[0,0],hip=V(0,G.hy,0),sh=V(ln[0]*s,G.sh,ln[1]*s),hd=V(sh.x*1.15+(o.hx||0)*s,G.hd,sh.z*1.1+.035*s+(o.hz||0)*s);
 const J={s,hip,sh,hd,sL:V(sh.x+G.w,G.sh-.03*s,sh.z+(o.tw||0)*.1),sR:V(sh.x-G.w,G.sh-.03*s,sh.z-(o.tw||0)*.1),hL:q(o.hl||[.34,.86,.1]),hR:q(o.hr||[-.36,.86,.12]),fL:q(o.fl||[.17,0,.1]),fR:q(o.fr||[-.17,0,-.08])};
 const up=(G.sh-G.hy)*.6+.02*s,la=up*1.02,lf=up*.95,ll=G.hy*.485;
 const c={top:'#8c7a68',pants:'#4b3e42',boots:'#5a3b2c',glove:'#5a3b2c',skin:SK[2],belt:'#3b2a28',...o.c};
 // torse
 if(!o.noTorso){const ch=V(sh.x*.9,mix(G.hy,G.sh,.72),sh.z*.9),wa=V(sh.x*.4,mix(G.hy,G.sh,.28),sh.z*.4);
 C.sdf([squash(cap(hip,wa,.135*b,.118*b),hip,1.08,1,.82),squash(cap(wa,ch,.118*b,.165*b),ch,1.12,1,.82),cap(J.sL.clone().lerp(sh,.25),J.sR.clone().lerp(sh,.25),.066*b+.01),cap(V(sh.x,G.sh,sh.z),hd,.058*b,.05*b)],c.top,{k:.1})}
 if(!o.noNeck)C.sdf(cap(V(sh.x,G.sh-.01,sh.z),V(hd.x,hd.y-.02,hd.z-.015),.055*Math.sqrt(b),.05*Math.sqrt(b)),c.skin);
 if(!o.noHem)C.sdf(skirt(V(0,G.hy+.05*s,0),.2*s,.145*b,.2*b+.02,.88,.012),c.top,{k:0,cell:.012});if(!o.noCol)C.sdf(ring(V(sh.x,G.sh+.052*s,sh.z),.085*Math.sqrt(b)+.012,.08*Math.sqrt(b)+.012,.014,.022*s),c.col||c.belt,{k:0});if(!o.noBelt)C.sdf(ring(V(0,G.hy+.045*s,0),.155*b,.125*b,.014,.028*s),c.belt,{k:0});
 // jambes
 for(const[S,f,h]of[[1,J.fL,o.noLegL],[-1,J.fR,o.noLegR]]){const a=V(S*G.hw,G.hy-.02,0),an=V(f.x,.1*s+f.y,f.z-.02*s);if(h)continue;const kn=ik(a,an,ll,ll*.98,V(S*.28,0,1)),sn=kn.clone().lerp(an,.35);
  J[S>0?'kL':'kR']=kn;
  C.sdf([cap(a,kn,.094*r,.066*r),cap(kn,sn,.068*r,.062*r)],c.pants,{k:.05});
  const yaw=Math.atan2(S*.35,1),fw=V(Math.sin(yaw),0,Math.cos(yaw)),m=Math.sqrt(r);
  C.sdf([cap(kn.clone().lerp(an,.22),an,.076*r,.052*r),ell(V(f.x,f.y+.052*m,f.z).addScaledVector(fw,.035*s),.058*m,.052*m,.118*m,eul(0,yaw,0)),cap(V(f.x,f.y+.04,f.z).addScaledVector(fw,-.05*s),an,.045*m,.05*r)],c.boots,{k:.05,cut:[box(V(f.x,f.y-.1,f.z),.4,.1,.4,0)]});
  if(!o.noCuff)C.sdf(ring(kn.clone().lerp(an,.24),.078*r,.078*r,.012,.02),c.cuff||c.belt,{k:0})}
 // bras
 for(const[S,n,h]of[[1,J.sL,J.hL],[-1,J.sR,J.hR]]){if(S>0?o.noArmL:o.noArmR)continue;const e=ik(n,h,la,lf,V(S*.8,-.35,-.75));J[S>0?'eL':'eR']=e;
  C.sdf([cap(n,e,.066*r,.05*r),cap(e,e.clone().lerp(h,.45),.05*r,.046*r)],c.sleeve||c.top,{k:.04});
  C.sdf([cap(e.clone().lerp(h,.35),h.clone().lerp(e,.12),.056*r,.04*r)],c.glove);
  if(o.noHands)continue;const m=Math.sqrt(r)*1.16,d=h.clone().sub(e).normalize();C.sdf([ell(h,.044*m,.05*m,.05*m),cap(h.clone().add(V(-S*.03*m,.015,.03*m)),h.clone().add(V(-S*.035*m,-.01,.055*m)),.017*m,.014*m),cap(h,h.clone().addScaledVector(d,.04*m),.04*m,.032*m)],o.c?.hand||c.skin,{k:.02,cell:.01})}
 // tête
 if(!o.noHead){const R=G.R,Q=eul(o.hp||.05,o.hyaw||0,o.hroll||0),L=(x,y,z)=>V(x*R,y*R,z*R).applyQuaternion(Q).add(hd),E=(p,a,b,c,e)=>ell(L(...p),a*R,b*R,c*R,e?Q.clone().multiply(e):Q);J.L=L;J.Q=Q;J.R=R;
  const jw=o.jaw||.5;C.sdf([E([0,.18,-.12],.74,.86,.86),E([0,-.35,.16],jw+.1,.6,.62),cap(L(-jw*.5,-.72,.38),L(jw*.5,-.72,.38),.17*R,.17*R),cap(L(0,.1,.74),L(0,-.26,.94),.07*R,.12*R),E([.74,-.1,-.08],.12,.24,.16),E([-.74,-.1,-.08],.12,.24,.16),cap(L(-.4,.2,.66),L(.4,.2,.66),.13*R)],c.skin,{k:.026,cell:.0075});
  for(const S of[1,-1]){C.sdf(E([S*.31,-.02,.735],.2,.105,.07,eul(0,S*.32,S*.16)),'#f3e9da',{cell:.005,noLine:1});C.sdf(E([S*.29,-.02,.775],.088,.108,.05),o.c?.eye||INK,{cell:.005,noLine:1});
   C.sdf(cap(L(S*.14,.13,.82),L(S*.5,.24+(o.brow||0),.66),.068*R,.04*R),o.c?.hair||INK,{cell:.006,noLine:1});C.sdf(cap(L(S*.15,.055,.79),L(S*.5,.075,.64),.034*R),INK,{cell:.005,noLine:1})}
  C.sdf(cap(L(-.17,-.52,.77),L(.19,-.5+(o.smirk||0),.75),.022*R),'#4a2426',{cell:.005,noLine:1})}
 return J}
function sword(C,h,dir,len,{w=.05,up=V(0,0,1),guard='#6b4a33',grip='#3b2a28',col='#e9eef2',sec,gd=true}={}){const M=align(h,dir,up);
 C.geo(blade(sec||[[.1,w*.9,.014],[len*.35,w*.82,.014],[len*.82,w,.013],[len,.002,.002]]),col,{mat:M});
 C.geo(new T.CylinderGeometry(.017,.02,.27,8).translate(0,-.03,0),grip,{mat:M});if(gd)C.geo(new T.BoxGeometry(w*3.6,.035,.05).translate(0,.1,0),guard,{mat:M});C.geo(new T.SphereGeometry(.032,10,8).translate(0,-.17,0),guard,{mat:M})}
export const trim=(t,a,b,c,e=.028)=>((Math.abs(t.x)>a-e)+(Math.abs(t.y)>b-e)+(Math.abs(t.z)>c-e))>1;
const CREAM='#f1dfba',WOOD='#7c4f30',WOOD2='#5b3722',STONE='#a08c78';

// ============ DIRECTION A : ils portent un morceau de l'arène ============
const chev=(u,v,p)=>{const a=((u/p)%1+1)%1,z=Math.abs(a-.5)*2,t=(((v/p)*1.15+z*.8)%1+1)%1;return t<.64};
function A0(P,G){const C=new Char(P),J=body(C,G,{lean:[0,.1],hl:[.4,.98,.3],hr:[-.4,1.0,.28],fl:[.24,0,.18],fr:[-.24,0,-.12],hp:.18,jaw:.62,brow:-.1,hz:.05,c:{skin:SK[0],top:'#6d5a50',pants:'#50434a',hair:'#3a2420',glove:'#4a3029'}});const s=J.s;
 hairShort(C,J,'#3a2420');beard(C,J,'#3a2420');
 // pan de mur à chevrons, sanglé au dos, plus haut et plus large que lui
 const w=.62*Math.max(1,G.w/.26),h=.74*s,c=V(0,G.sh+.02,J.sh.z-.36*s),Q=eul(-.12,0,.05),iq=Q.clone().invert(),lp=(x,y,z)=>V(x,y,z).sub(c).applyQuaternion(iq);
 C.sdf(box(c,w,h,.13*s,.025,Q),'P',{cell:.0095,cut:[box(V(w*.95,c.y+h*.95,c.z),.2*s,.17*s,.5,0,eul(0,0,.12)),box(V(w*.55,c.y+h*1.02,c.z),.2*s,.1*s,.5,0,eul(0,0,-.06)),box(V(-w*1.02,c.y+h*.35,c.z),.09*s,.13*s,.5,0,eul(0,0,.1)),box(V(-w*.95,c.y-h,c.z),.22*s,.16*s,.5,0,eul(0,0,.2))],paint:(x,y,z)=>{const p=lp(x,y,z);const ed=Math.abs(p.z)<.13*s-.015&&Math.max(Math.abs(p.x)-w,Math.abs(p.y)-h)<-.03;if(ed)return[STONE];if(w-Math.abs(p.x)<.05||h-Math.abs(p.y)<.05)return[CREAM];return chev(p.x,p.y,.3)?['P']:['#efd9c0']}});
 for(const S of[1,-1])C.geo(tube([V(S*.2*s*G.b,G.sh-.42*s,J.sh.z-.12),V(S*.2*G.b,G.sh-.2*s,J.sh.z+.17*G.b),V(S*.2*G.b,G.sh+.06*s,J.sh.z+.06),V(S*.22,G.sh+.08*s,J.sh.z-.22*s)],.028),WOOD2);
 loin(C,G,J,'P');sword(C,J.hR,V(-.25,-.5,.85),1.15*s,{w:.085,up:V(1,0,0)});return C}
function hairShort(C,J,c){const{L,R}=J;C.sdf([ell(L(0,.36,-.24),.8*R,.74*R,.82*R),ell(L(0,.05,-.5),.72*R,.6*R,.5*R)],c,{k:.02,cell:.009,cut:[ell(L(0,-.12,.72),.66*R,.74*R,.5*R)]})}
function beard(C,J,c,l=.9){const{L,R}=J;C.sdf([cap(L(-.5,-.5,.24),L(.5,-.5,.24),.2*R),ell(L(0,-.72,.5),.5*R,.34*R,.36*R),cap(L(0,-.8,.5),L(0,-.8-l*.6,.5),.34*R,.12*R)],c,{k:.03,cell:.009,cut:[ell(L(0,-.42,.86),.3*R,.14*R,.3*R)]})}
function loin(C,G,J,c,l=.42,w=.13){const b=G.b;C.geo(sheet((u,v)=>V((u-.5)*w*2*b*(1-.15*v),G.hy+.06-v*l*J.s,.2*b+.045+.1*v+.018*Math.sin(u*7+v*3)*v),14,12),c);C.geo(sheet((u,v)=>V((.5-u)*w*2.3*b,G.hy+.06-v*(l+.08)*J.s,-.118*b-.03-.13*v+.02*Math.sin(u*7)*v),14,12),c)}
function A1(P,G){const C=new Char(P),J=body(C,G,{lean:[.02,.02],tw:.4,hl:[.2,.98,.22],hr:[-.4,1.05,.12],fl:[.1,0,.16],fr:[-.13,0,-.14],hyaw:-.15,c:{skin:SK[1],top:'#d8c8ae',sleeve:'#5d5566',pants:'#4a4354',boots:'#4a3a3c',hair:'#efe3cc'}});const s=J.s,{L,R}=J;
 // cheveux clairs tirés, longue natte
 C.sdf([ell(L(0,.34,-.2),.82*R,.8*R,.86*R)],'#efe3cc',{cell:.009,cut:[ell(L(0,-.16,.74),.64*R,.74*R,.5*R)]});C.sdf([0,1,2,3,4,5].map(i=>ell(L(.1*Math.sin(i),-.2-i*.75,-1.05-.1*i),.26*R,.46*R,.26*R)),'#efe3cc',{k:.02,cell:.01});
 // manteau étroit fendu, couleur joueur
 C.sdf([skirt(V(0,G.hy+.08,0),.66*s,.16*G.b,.33*s,.95)],'P',{k:0,cut:[box(V(0,G.hy-.45*s,.3),.13*s,.56*s,.45,0)],cell:.012});
 C.sdf([squash(cap(V(0,G.hy+.05,0),V(J.sh.x*.8,mix(G.hy,G.sh,.7),J.sh.z),.142*G.b,.18*G.b),V(0,G.hy,0),1.1,1,.86)],'P',{k:.04,cut:[box(V(0,G.sh,.3),.05,.5*s,.2,0)]});
 // demi-arche : claveaux qui partent du dos et passent au-dessus de la tête
 const cx=.14*s,cy=G.sh-.18*s,rr=.74*s,n=7;for(let i=0;i<n;i++){const a=mix(1.62,-.5,1-(i+.5)/n)+Math.PI/2+.42,wd=mix(.2,.12,i/n)*s,p=V(cx+Math.cos(a)*rr*.86,cy+Math.sin(a)*rr,J.sh.z-.24*s+.03*i*s);if(i===n-1)p.y-=.05*s;
  const m=i%2,Q=eul(0,0,a-Math.PI/2+(i===n-1?.22:0)),iq=Q.clone().invert();C.sdf(box(p,.135*s,wd*.75,.1*s,.016,Q),m?'P':STONE,{k:0,cell:.009,paint:(x,y,z)=>{const t=V(x,y,z).sub(p).applyQuaternion(iq);return trim(t,.135*s,wd*.75,.1*s)?[CREAM]:m?['P']:[STONE]}})}
 C.geo(tube([V(-.15*s,G.sh-.35*s,.1),V(.02,G.sh-.1*s,J.sh.z+.17*s),V(.16*s,G.sh+.05*s,J.sh.z+.06),V(.2*s,G.sh,-.2*s)],.02),WOOD2);
 sword(C,J.hR,V(-.3,-.86,.4),1.25*s,{w:.032,up:V(1,0,0)});return C}
function A2(P,G){const C=new Char(P),J=body(C,G,{lean:[-.02,.05],tw:.6,hl:[.5,1.02,.26],hr:[-.36,.95,.2],fl:[.2,0,.2],fr:[-.2,0,-.16],hyaw:-.3,brow:.03,smirk:.06,c:{skin:SK[2],top:'#e0d0b4',pants:'#5b4a44',hair:'#221820',glove:'#6b4a33'}});const s=J.s,{L,R}=J;
 // tresses courtes
 C.sdf([ell(L(0,.4,-.2),.82*R,.76*R,.84*R),...[-.7,-.35,0,.35,.7].map(x=>cap(L(x*1.05,.1,-.75+Math.abs(x)*.5),L(x*1.35,-1.05,-.85+Math.abs(x)*.4),.2*R,.13*R))],'#221820',{k:.012,cell:.009,cut:[ell(L(0,-.1,.76),.66*R,.72*R,.5*R)]});
 // escalier : des marches qui descendent de l'épaule gauche à la main
 for(let i=0;i<5;i++){const x=J.sh.x+.17*s+(G.w-.225)+i*.15*s,y=G.sh+.16*s-i*.14*s,hx=.115*s,hh=.14*s,hz=mix(.33,.2,i/4)*s,c=V(x+.05*s,y-hh*.5,J.sh.z+.02+i*.035*s),Q=eul(0,-.12*i,0),iq=Q.clone().invert();
  C.sdf(box(c,hx,hh,hz,.014,Q),'P',{k:0,cell:.009,paint:(a,b,d)=>{const t=V(a,b,d).sub(c).applyQuaternion(iq);const top=t.y>hh-.05;return top?(trim(t,hx,hh,hz,.03)||t.y<hh-.014?[CREAM]:['P']):['P']}})}
 C.geo(tube([V(-.17*s,G.sh-.36*s,.1*s),V(-.02,G.sh-.17*s,J.sh.z+.17*s),V(.14*s,G.sh+.02*s,J.sh.z+.13*s)],.026),WOOD2);
 sash(C,G,J,'P');loin(C,G,J,'P',.5,.12);sword(C,J.hR,V(-.45,.25,.85),.98*s,{w:.06,up:V(0,1,0)});return C}
function sash(C,G,J,c){C.sdf([ring(V(0,G.hy+.05*J.s,0),.162*G.b,.134*G.b,.02,.05*J.s)],c,{k:0});}
function A3(P,G){const C=new Char(P),J=body(C,G,{lean:[0,.12],hl:[.3,.72,.34],hr:[-.36,.84,.2],fl:[.2,0,.26],fr:[-.18,0,-.22],hp:.02,hz:.02,brow:-.04,c:{skin:SK[3],top:'#6b5848',pants:'#4f4540',hair:'#b4502a',glove:'#4a3029'}});const s=J.s,{L,R}=J;
 C.sdf([ell(L(0,.3,-.2),.84*R,.84*R,.86*R),cap(L(-.6,.2,.4),L(-.8,-.7,.3),.2*R,.08*R),cap(L(.6,.2,.4),L(.8,-.7,.3),.2*R,.08*R)],'#b4502a',{k:.02,cell:.009,cut:[ell(L(0,-.12,.8),.6*R,.7*R,.5*R)]});
 // la cloche du début de manche, portée en capuchon ; une brèche laisse voir le visage
 const b=V(J.hd.x,J.hd.y-.015,J.hd.z-.015),k=G.R/.108,pr=[[.005,.33],[.1,.32],[.155,.26],[.175,.15],[.19,.02],[.225,-.1],[.3,-.23],[.315,-.27],[.285,-.27],[.205,-.12],[.165,.03],[.14,.17],[.005,.24]];
 const M=new T.Matrix4().makeRotationFromQuaternion(eul(-.2,0,.06)).setPosition(b);const pd=[];for(let i=0;i<pr.length-1;i++)for(let j=0;j<8;j++)pd.push(new T.Vector2(mix(pr[i][0],pr[i+1][0],j/8)*k,mix(pr[i][1],pr[i+1][1],j/8)*k));const g=new T.LatheGeometry(pd,90,.4,Math.PI*2-.8);
 C.geo(g.toNonIndexed(),'P',{mat:M,paint:(x,y,z)=>{const t=V(x,y,z).sub(b).applyQuaternion(eul(-.2,0,.06).invert()).y/k;return t<-.215?[CREAM]:(t>.1&&t<.135)?[CREAM]:t>.3?['#c9a25e']:['P']}});
 C.geo(new T.TorusGeometry(.075*k,.024*k,8,20).translate(0,.385*k,0),WOOD2,{mat:M});
 loin(C,G,J,'P',.4,.12);sash(C,G,J,'P');
 sword(C,J.hR,V(-.5,-.1,-.85),.82*s,{w:.06});return C}

// ============ DIRECTION B : l'armure rembourrée ============
const LIN='#e3d2b4',BR='#7a4a2e';
const tuft=(u,v,s)=>{const a=Math.abs(Math.sin(Math.PI*(u+v)/s)),b=Math.abs(Math.sin(Math.PI*(u-v)/s));return Math.pow(a*b,.34)};
const btn=(C,ps,c='#f1dfba',r=.016)=>ps.forEach(p=>C.geo(new T.SphereGeometry(r,8,6).translate(p.x,p.y,p.z),c));
function frange(C,f,n,l,c=LIN){for(let i=0;i<n;i++){const p=f(i/(n-1));C.geo(new T.ConeGeometry(.013,l,5).translate(p.x,p.y-l/2,p.z),c,{noLine:i%2})}}
function plastron(C,G,J,c,A=.022){const s=J.s,wa=V(J.sh.x*.4,mix(G.hy,G.sh,.16),J.sh.z*.4),ch=V(J.sh.x*.9,mix(G.hy,G.sh,.7),J.sh.z*.9),S=.17*s,Rr=.17*G.b;
 const f=(x,y,z)=>tuft(Math.atan2(x,z)*Rr,y-ch.y,S);C.sdf([squash(cap(wa,ch,.15*G.b,.19*G.b),ch,1.12,1,.88)],c,{k:.08,cell:.011,disp:(x,y,z)=>A*f(x,y,z),cut:[box(V(0,G.sh+.17*s,0),.6,.14*s,.6,.01)],paint:(x,y,z)=>[c,mix(.5,1.04,sst(.2,.8,f(x,y,z)))]})}
function B0(P,G){const C=new Char(P),J=body(C,G,{lean:[0,.08],hl:[.42,.84,.2],hr:[-.44,.9,.26],fl:[.25,0,.16],fr:[-.25,0,-.1],hp:.12,jaw:.64,brow:-.12,hz:.04,c:{skin:SK[0],top:'#5b4438',pants:'#54423f',boots:WOOD2,glove:BR,hair:'#d9cbb8'}});const s=J.s;
 beard(C,J,'#d9cbb8',1.5);plastron(C,G,J,LIN,.026);
 // deux accoudoirs roulés en épaulières : boudins avant-arrière, flancs en bois tourné
 for(const S of[1,-1]){const a=V(J.sh.x+S*(G.w+.14*s),G.sh+.11*s,J.sh.z-.36*s),b=V(a.x+S*.03,a.y-.03*s,J.sh.z+.34*s),R=.215*s,d=b.clone().sub(a),L=d.length();d.normalize();
  const f=(x,y,z)=>tuft(Math.atan2(y-a.y,x-a.x)*R,z,.2*s);
  C.sdf([cap(a,b,R),box(V(a.x-S*.05*s,a.y-.2*s,J.sh.z),.1*s,.17*s,.33*s,.05)],'P',{k:.06,cell:.0135,disp:(x,y,z)=>.03*f(x,y,z),cut:[box(V(a.x,a.y,b.z+.2*s),.5,.6,.1*s,0),box(V(a.x,a.y,a.z-.2*s),.5,.6,.1*s,0)],paint:(x,y,z)=>['P',mix(.48,1.05,sst(.2,.8,f(x,y,z)))]});
  const z=b.z+.125*s;C.geo(new T.CylinderGeometry(R*1.1,R*1.1,.06,32).rotateX(Math.PI/2).translate(b.x,b.y,z),WOOD);
  const sp=[];for(let i=0;i<40;i++){const t=i/39,an=-S*t*Math.PI*4+(S>0?Math.PI:0),q=R*.88*(1-t*.86);sp.push(V(b.x+Math.cos(an)*q,b.y+Math.sin(an)*q,z+.034))}C.geo(tube(sp,.016,120),'#e0b06e',{noLine:1});
  frange(C,t=>V(a.x-S*.05*s+S*.1*s,a.y-.36*s,mix(J.sh.z-.28*s,J.sh.z+.3*s,t)),13,.11*s)}
 loin(C,G,J,'P',.44,.15);
 sword(C,J.hR,V(-.2,-.62,.75),1.15*s,{up:V(1,0,0),guard:WOOD,sec:[[.1,.07,.016],[.5*s,.085,.016],[.98*s,.12,.015],[1.15*s,.05,.004]]});return C}
function B1(P,G){const C=new Char(P),J=body(C,G,{lean:[.02,0],tw:-.4,hl:[.3,.98,.16],hr:[-.22,1.02,.24],fl:[.12,0,.14],fr:[-.1,0,-.12],hyaw:.14,hp:-.02,brow:.05,c:{skin:SK[1],top:'#75637a',pants:'#463a48',boots:'#33282e',glove:'#33282e',hair:'#30202c'}});const s=J.s,{L,R}=J;
 C.sdf([ell(L(0,.36,-.2),.88*R,.82*R,.9*R),cap(L(.66,.1,.1),L(.72,-.85,.2),.26*R,.12*R),cap(L(-.66,.1,.1),L(-.72,-.85,.2),.26*R,.12*R),ell(L(0,-.2,-.5),.8*R,.8*R,.5*R)],'#30202c',{k:.02,cell:.009,cut:[ell(L(.1,-.22,.82),.6*R,.74*R,.5*R)]});
 // dossier à oreilles : la coque capitonnée monte derrière la tête et l'encadre
 const w=.33*s,y0=G.sh-.24*s,y1=G.hd+.36*s,zc=J.sh.z;const wing=(u,v)=>{const a=(u-.5)*2,ab=Math.abs(a),top=y1-.1*s*ab*ab*1.8+.05*s*Math.cos(a*Math.PI),y=mix(y0+.1*ab,top,v),wd=w*(mix(.72,1.12,sst(0,.6,v))),ear=sst(.55,1,ab);return V(a*wd*(1-.1*ear),y,zc-.23*s+ear*ear*(.3+.14*Math.sin(v*Math.PI))*s-.1*v*s)};
 C.geo(sheet(wing,60,60,.075*s),'P');
 const N=[];const inn=(u,v)=>{const p=wing(u,v),e=.004,a=wing(Math.min(1,u+e),v).sub(wing(Math.max(0,u-e),v)),b=wing(u,Math.min(1,v+e)).sub(wing(u,Math.max(0,v-e))),n=a.cross(b).normalize();const t=tuft(u*1.0,v*1.25,.27),ed=Math.min(sst(.02,.1,u),sst(.98,.9,u),sst(.02,.07,v),sst(.99,.93,v));return p.addScaledVector(n,(.045+.035*t*ed)*s)};
 const G2=sheet((u,v)=>inn(.06+u*.88,.04+v*.92),90,90,.02);const W=91;let vi=0;const cnt=G2.attributes.position.count/2;C.geo(G2,LIN,{paint:()=>{const i=vi++%cnt,u=.06+(i%W)/90*.88,v=.04+Math.floor(i/W)/90*.92;return[LIN,mix(.52,1.02,sst(.2,.8,tuft(u,v*1.25,.27)))]}});
 // passepoil bois sur le haut
 {const pp=[];for(let i=0;i<=40;i++){const p=wing(i/40,1);p.y+=.02*s;pp.push(p)}C.geo(tube(pp,.034*s,90),WOOD);for(const i of[0,40])C.geo(new T.SphereGeometry(.055*s,12,10).translate(pp[i].x,pp[i].y,pp[i].z),WOOD)}
 plastron(C,G,J,'P',.016);
 C.sdf([skirt(V(0,G.hy+.07,0),.78*s,.16*G.b,.35*s,.95)],'P',{k:0,cut:[box(V(0,G.hy-.5*s,.32),.13*s,.62*s,.45,0)],cell:.012});
 frange(C,t=>{const a=mix(.42,Math.PI*2-.42,t)+Math.PI/2,r=.35*s;return V(Math.cos(a)*r*(1+.05*Math.sin(a*9)),G.hy+.07-.77*s,Math.sin(a)*r*.95)},34,.1*s);
 sword(C,J.hL,V(.42,-.8,.45),1.3*s,{w:.03,up:V(1,0,0),guard:WOOD});return C}
function B2(P,G){const C=new Char(P),J=body(C,G,{lean:[0,.04],tw:.5,hl:[.34,.82,.16],hr:[-.3,1.0,.34],fl:[.18,0,.18],fr:[-.18,0,-.16],hp:.1,c:{skin:SK[2],top:'#7b6558',pants:'#4e4148',boots:'#40302e',glove:LIN,hair:'#221820'}});const s=J.s,h=J.hd;
 hairShort(C,J,'#221820');
 // abat-jour à franges en couvre-chef : le sort s'allume dessous
 const k=s,M=new T.Matrix4().makeRotationFromQuaternion(eul(.1,0,-.07)).setPosition(h.x,h.y+.15*k,h.z),n=14,Pp=[],pf=(i,t)=>{const a=i/n*Math.PI*2;const r=mix(.15,.54,Math.pow(t,1.25))*k;return V(Math.cos(a)*r,(.31-.33*t)*k,Math.sin(a)*r)};
 const g=sheet((u,v)=>{const a=u*Math.PI*2,r=mix(.17,.45,Math.pow(v,1.15))*k*(1-.055*Math.abs(Math.sin(a*n/2))*(.35+v));return V(Math.cos(-a)*r,(.4-.4*v)*k,Math.sin(-a)*r)},168,16,.016);
 const W=169,cnt=g.attributes.position.count/2;let vi=0;C.geo(g,'P',{mat:M,paint:()=>{const j=vi++,i=j%cnt,u=(i%W)/168,v=Math.floor(i/W)/16,rib=Math.abs(Math.sin(u*Math.PI*n));if(v>.93||v<.06)return[LIN];return['P',mix(.62,1.03,sst(.0,.3,rib))]}});
 for(let i=0;i<44;i++){const a=i/44*Math.PI*2,q=V(Math.cos(a)*.44*k,-.05*k,Math.sin(a)*.44*k).applyMatrix4(M);C.geo(new T.ConeGeometry(.015*k,.12*k,5).rotateX(Math.PI).translate(q.x,q.y,q.z),i%4?LIN:'P',{noLine:i%2})}
 C.geo(new T.CylinderGeometry(.17*k,.17*k,.02,24).translate(0,.4*k,0),WOOD,{mat:M});C.geo(new T.SphereGeometry(.05*k,12,10).translate(0,.47*k,0),WOOD,{mat:M});
 C.geo(new T.CylinderGeometry(.35*k,.35*k,.01,28).translate(0,.075*k,0),'#ffe6a6',{mat:M,glow:1,noLine:1});
 plastron(C,G,J,LIN,.018);
 // plaid porté en travers, pan long derrière
 C.geo(sheet((u,v)=>{const a=mix(-.6,Math.PI*1.35,v),rx=(.2*G.b+.03),rz=(.185*G.b+.02);return V(J.sh.x+Math.cos(a)*rx*-1*Math.cos(0),G.sh-.02*s-sst(0,1,v)*.36*s-u*.17*s,J.sh.z*.8+Math.sin(a)*rz+.02*u)},10,50,.02),'P');
 C.geo(sheet((u,v)=>V(J.sh.x+(u-.5)*.34*s*(1+.25*v)-.02,G.sh+.02-v*.95*s,J.sh.z-.18*G.b-.04-.24*v*s+.02*Math.sin(u*9)),18,20,.02),'P');
 sash(C,G,J,'P');loin(C,G,J,'P',.3,.11);
 sword(C,J.hR,V(-.35,.1,.95),1.02*s,{up:V(0,1,0),guard:WOOD,sec:[[.1,.04,.014],[.4*s,.05,.014,.02],[.8*s,.055,.012,-.01],[1.02*s,.002,.002,-.07]]});return C}
function B3(P,G){const C=new Char(P),J=body(C,G,{lean:[0,.2],hl:[.32,.66,.36],hr:[-.38,.78,.26],fl:[.2,0,.3],fr:[-.2,0,-.28],hp:.02,hz:.06,brow:-.05,smirk:.08,c:{skin:SK[3],top:'#85705c',pants:'#4f4444',boots:'#40302e',glove:LIN,hair:'#e8793a'}});const s=J.s,{L,R}=J;
 C.sdf([ell(L(0,.32,-.2),.84*R,.8*R,.86*R),cap(L(-.3,.8,.2),L(-.75,1.25,.5),.3*R,.06*R),cap(L(.1,.9,.1),L(-.15,1.6,.35),.32*R,.06*R),cap(L(.45,.75,-.1),L(.75,1.4,.05),.3*R,.06*R),cap(L(0,.6,-.6),L(.2,1.1,-1.2),.32*R,.06*R)],'#e8793a',{k:.02,cell:.009,cut:[ell(L(0,-.12,.8),.64*R,.7*R,.5*R)]});
 // pouf éventré porté en carapace, ressorts sortis
 const c=V(0,G.sh-.06*s,J.sh.z-.36*s),Rr=.4*s,Q=eul(-.72,0,0),iq=Q.clone().invert(),f=(x,y,z)=>{const t=V(x,y,z).sub(c).applyQuaternion(iq),r=Math.hypot(t.x,t.z),a=Math.atan2(t.z,t.x);return t.y>.02&&r<Rr*.84?tuft(t.x,t.z,.23*s):Math.pow(Math.abs(Math.sin(a*7)),.4)};
 C.sdf(squash(ell(c,Rr,Rr*.62,Rr,Q),c,1,1,1),'P',{k:0,cell:.0125,disp:(x,y,z)=>.032*f(x,y,z),paint:(x,y,z)=>['P',mix(.45,1.05,sst(.15,.75,f(x,y,z)))]});
 C.geo(new T.TorusGeometry(Rr*1.0,.026*s,8,60).rotateX(Math.PI/2),LIN,{mat:new T.Matrix4().makeRotationFromQuaternion(Q).setPosition(c)});
 for(const[x,z,l,r,tx,tz]of[[-.15,.04,.42,.075,-.3,.1],[.16,.1,.34,.07,.35,.15],[.02,-.16,.5,.085,.05,-.35]]){const p=[],nn=70;for(let i=0;i<=nn;i++){const t=i/nn,a=t*Math.PI*2*5;p.push(V(x*s+Math.cos(a)*r*s+tx*t*t*l*s,(.17+t*l)*s,z*s+Math.sin(a)*r*s+tz*t*t*l*s).applyQuaternion(Q).add(c))}C.geo(tube(p,.0155*s,160),'#cfd3d6')}
 for(const S of[1,-1])C.geo(tube([V(S*.13*s,G.sh-.3*s,0),V(S*.15*s,G.sh-.12*s,J.sh.z+.15*s),V(S*.14*s,G.sh+.06*s,J.sh.z+.02),V(S*.15*s,G.sh+.02*s,J.sh.z-.2*s)],.024*s),LIN);
 sash(C,G,J,'P');loin(C,G,J,'P',.36,.12);sword(C,J.hR,V(-.55,.1,-.8),.8*s,{w:.055,guard:WOOD});return C}

// ============ DIRECTION C : le vide leur a pris un morceau ============
const gl={glow:1};
function shard(C,p,d,l,w,o=gl){const g=new T.OctahedronGeometry(1,0).scale(w,l/2,w*.62);C.geo(g,'P',{...o,mat:align(p,d)})}
const RN=(s=>()=>(s=(s*16807)%2147483647)/2147483647);
function C0(P,G){const C=new Char(P),J=body(C,G,{lean:[.03,.14],noArmR:1,hl:[.36,.95,.28],hr:[-.5,.4,.4],fl:[.26,0,.2],fr:[-.24,0,-.16],hp:.16,hyaw:-.1,jaw:.62,brow:-.1,hz:.05,c:{skin:SK[0],top:'#d9c6a6',sleeve:SK[0],pants:'#4a3c46',boots:'#3c2c30',glove:'#4a3029',hair:'#2d1f28'}});const s=J.s;
 hairShort(C,J,'#2d1f28');beard(C,J,'#2d1f28',.5);
 // bras pris par le vide : un bras de lumière deux fois trop grand, en éclats disjoints, poing au sol
 const a=J.sR.clone().add(V(-.12*s,.08*s,0)),el=V(a.x-.34*s,G.sh-.3*s,J.sh.z+.02),h=V(a.x-.3*s,.31*s,J.sh.z+.42*s);
 const ch=(p,x,y,z,q)=>C.geo(new T.IcosahedronGeometry(1,0).applyMatrix4(new T.Matrix4().compose(V(0,0,0),eul(.5,.3,.2),V(1,1,1))).scale(x*s,y*s,z*s),'P',{glow:1,mat:new T.Matrix4().makeRotationFromQuaternion(q||eul()).setPosition(p)});
 const aq=(u,v)=>new T.Quaternion().setFromUnitVectors(V(0,1,0),v.clone().sub(u).normalize());
 ch(a.clone().add(V(0,.03*s,0)),.235,.2,.22);ch(a.clone().lerp(el,.6),.18,.25,.19,aq(a,el));ch(el.clone().lerp(h,.1),.2,.18,.2);ch(el.clone().lerp(h,.5),.245,.36,.245,aq(el,h));ch(h,.25,.22,.24);
 for(const i of[-1.5,-.5,.5,1.5]){ch(h.clone().add(V(i*.1*s,-.02*s,.18*s)),.062,.1,.075,eul(.5,0,0));ch(h.clone().add(V(i*.1*s,-.16*s,.18*s)),.055,.085,.06,eul(-.3,0,0))}ch(h.clone().add(V(.22*s,-.04*s,.08*s)),.065,.13,.075,eul(.4,0,.3));
 const r=RN(5);for(let i=0;i<9;i++){const t=i/9,p=(t<.4?a.clone().lerp(el,t/.4):el.clone().lerp(h,(t-.4)/.6)).add(V(-.1-.2*r(),.1+.18*r(),-.22+.3*r()).multiplyScalar(s));shard(C,p,V(-.6,.8,-.3+r()),(.12+.14*r())*s,.035*s)}
 loin(C,G,J,'P',.5,.16);sash(C,G,J,'#3b2a28');strap(C,G,J);
 sword(C,J.hL,V(.35,.45,.8),1.1*s,{w:.09,up:V(0,1,0)});return C}
function strap(C,G,J,c=WOOD2){const b=G.b,s=J.s;C.geo(tube([V(.16*b,G.hy+.12*s,.1*b),V(.02,mix(G.hy,G.sh,.55),J.sh.z*.7+.17*b),V(-.16*b,G.sh+.0,J.sh.z+.1*b),V(-.2*b,G.sh+.02,J.sh.z-.05)],.024),c)}
function C1(P,G){const C=new Char(P),J=body(C,G,{lean:[.02,.04],tw:.3,noLegL:1,noLegR:1,hl:[.34,1.0,.02],hr:[-.36,1.02,.18],hyaw:.1,hp:.1,brow:.04,c:{skin:SK[1],top:'#6c5e7e',sleeve:'#6c5e7e',glove:'#2f2534',hair:'#f0e6d8'}});const s=J.s,{L,R}=J;
 // cheveux clairs relevés
 C.sdf([ell(L(0,.4,-.2),.86*R,.8*R,.86*R),ell(L(0,1.15,-.75),.5*R,.5*R,.5*R),cap(L(-.55,.4,.5),L(-.85,-.9,.45),.16*R,.05*R)],'#f0e6d8',{k:.025,cell:.009,cut:[ell(L(.05,-.14,.8),.62*R,.72*R,.5*R)]});
 // cuisses coupées net, puis deux longues lames-échasses
 for(const[S,z]of[[1,.12],[-1,-.1]]){const a=V(S*G.hw,G.hy-.02,0),k=V(S*(G.hw+.05*s),G.hy-.26*s,z*.9+.05*s),f=V(S*(G.hw+.16*s),.005,z*2.1*s);C.sdf(cap(a,k,.096*G.r,.082*G.r),'#352a3c');C.sdf(ring(k,.088*G.r,.088*G.r,.014,.022),CREAM,{k:0});
  const st=k.clone().add(V(0,-.07*s,0)),len=st.distanceTo(f),d=f.clone().sub(st);C.geo(blade([[0,.02,.02,0],[.1*s,.16*s,.045,-.02],[len*.45,.12*s,.04,-.11*s],[len*.78,.07*s,.028,-.05*s],[len,.004,.004,0]]),'P',{...gl,mat:align(st,d,V(S*.8,0,.35))});
  shard(C,st.clone().add(V(S*.1*s,-.02,-.1*s)),V(S*.3,1,-.6),.2*s,.03*s)}
 // longue veste à pans ouverts
 for(const S of[1,-1])C.geo(sheet((u,v)=>{const a=S*mix(.55,3.0,u),r=(.16*G.b+.03)+v*.24*s;return V(Math.sin(a)*r,G.hy+.08-v*(.5+.16*u)*s,Math.cos(a)*r*.85-.1*v*u*s)},24,16,.018),'P');
 C.sdf([squash(cap(V(0,G.hy+.07,0),V(J.sh.x*.8,mix(G.hy,G.sh,.72),J.sh.z),.14*G.b,.178*G.b),V(0,G.hy,0),1.1,1,.86)],'P',{k:.04,cut:[box(V(0,G.sh,.3),.06,.32*s,.2,0)]});
 C.sdf(ring(V(J.sh.x,G.sh+.06*s,J.sh.z+.01),.1*s,.095*s,.014,.06*s),'P',{k:0});
 sword(C,J.hR,V(-.42,-.8,.35),1.2*s,{w:.03,up:V(1,0,0)});return C}
function C2(P,G){// coupé en deux en diagonale : le haut flotte, décalé, au-dessus des hanches
 const C=new Char(P),s=G.sh/1.48,up=.3*s,G2={...G,hy:G.hy+up,sh:G.sh+up,hd:G.hd+up};
 const J=body(C,G2,{lean:[.09,.06],tw:.5,noLegL:1,noLegR:1,noTorso:1,noBelt:1,noHem:1,noCol:1,hl:[.46,1.18,.22],hr:[-.3,1.12,.3],hyaw:-.1,smirk:.05,c:{skin:SK[2],top:'#71647c',hair:'#e9dcc8',glove:'#332838'}});J.s=s;const{L,R}=J;
 const n=V(.42,1,.1).normalize(),cy=G.hy+.2*s,ql=new T.Quaternion().setFromUnitVectors(V(0,1,0),n);
 const tor=(y,g,x)=>[squash(cap(V(x,y+.02,0),V(x+.02,y+.16*s,0),.14*g.b,.125*g.b),V(x,y,0),1.1,1,.84),squash(cap(V(x+.02,y+.16*s,0),V(x+.04,y+(g.sh-g.hy)*.72,.04),.125*g.b,.172*g.b),V(x,y,0),1.1,1,.84)];
 const half=(p,S)=>box(p.clone().addScaledVector(n,S*.5),.7,.5,.7,0,ql);
 C.sdf(tor(G.hy,G,0),'#71647c',{k:.06,cut:[half(V(0,cy,0),1)]});
 C.sdf([...tor(G2.hy,G2,J.sh.x*.5),cap(J.sL.clone().lerp(J.sh,.25),J.sR.clone().lerp(J.sh,.25),.07*G.b)],'P',{k:.08,cut:[half(V(.05,cy+up,0),-1)]});
 // les deux tranches et les éclats entre elles
 for(const[p,S]of[[V(0,cy,0),1],[V(.05,cy+up,0),-1]])C.geo(new T.CylinderGeometry(.158*G.b,.158*G.b,.018,28).scale(1.12,1,.86),'P',{...gl,mat:new T.Matrix4().makeRotationFromQuaternion(ql).setPosition(p)});
 const r=RN(9);for(let i=0;i<10;i++){const a=i/10*Math.PI*2,ra=(.06+.16*r())*G.b;shard(C,V(.025+Math.cos(a)*ra,cy+up*(.35+.35*r())-Math.cos(a)*ra*.42,Math.sin(a)*ra),V(.4*r()-.2,1,.3*r()),(.09+.08*r())*s,.026*s)}
 // jambes sur le bas resté au sol
 const G3=G;const D=body(C,{...G3},{noHead:1,noNeck:1,noCol:1,noHem:1,noTorso:1,noArmL:1,noArmR:1,fl:[.2,0,.2],fr:[-.2,0,-.18],c:{pants:'#43384a',boots:'#3a2a30',skin:'#43384a'}});
 loin(C,G,{s},'P',.56,.16);
 // demi-cape qui suit le haut
 C.geo(sheet((u,v)=>{const a=mix(-1.9,1.35,u),r=(.2+.34*v)*s*Math.sqrt(G.b);return V(J.sh.x-Math.sin(a+.1)*r*1.05,G2.sh+.045*s-Math.pow(v,1.15)*(.33+.05*Math.cos(a))*s,J.sh.z-Math.cos(a)*r*.95-.12*v*s+.018*Math.sin(u*22)*v)},50,24,.02),'P');
 C.sdf(ring(V(J.sh.x,G2.sh+.05*s,J.sh.z),.125*s,.115*s,.026,.035*s),'P2',{k:0});
 C.sdf([ell(L(0,.38,-.2),.86*R,.8*R,.88*R),cap(L(-.2,.95,.3),L(.75,.75,.65),.28*R,.08*R),ell(L(0,-.1,-.55),.74*R,.7*R,.45*R)],'#e9dcc8',{k:.02,cell:.009,cut:[ell(L(0,-.14,.8),.62*R,.72*R,.5*R)]});
 sword(C,J.hL,V(.75,.35,.5),1.02*s,{w:.055,up:V(0,1,0)});return C}
function C3(P,G){const C=new Char(P),J=body(C,G,{lean:[0,.3],hl:[.3,.74,.46],hr:[-.34,.6,.3],fl:[.16,0,.4],fr:[-.16,.06,-.42],hp:-.06,hz:.06,brow:-.06,c:{skin:SK[3],top:'#6f6072',pants:'#43384a',boots:'#33282e',glove:'#33282e',hair:'#33202a'}});const s=J.s,{L,R}=J;
 // capuche courte, visage dégagé
 C.sdf([ell(L(0,.2,-.28),1.06*R,1.1*R,1.04*R),cap(L(0,.6,-.6),L(0,.95,-1.9),.6*R,.1*R),ell(V(J.sh.x,G.sh+.02*s,J.sh.z),.17*s,.1*s,.15*s)],'P',{k:.05,cell:.01,cut:[ell(L(0,-.1,.86),.72*R,.88*R,.95*R)]});
 C.sdf([ell(L(0,.5,.3),.66*R,.4*R,.5*R)],'#33202a',{cell:.009,cut:[ell(L(0,-.2,.8),.62*R,.72*R,.5*R)]});
 // le dos part en morceaux : traîne d'éclats qui s'étire derrière la course
 const r=RN(31),o=V(0,G.sh-.1*s,J.sh.z-.12*s);for(let i=0;i<46;i++){const t=Math.pow(i/46,.8),an=r()*Math.PI*2,ra=(.05+.24*Math.sin(Math.PI*Math.min(1,t*1.25+.12)))*s*Math.sqrt(r());const p=V(o.x+Math.cos(an)*ra*1.15,o.y+Math.sin(an)*ra*.8-.1*t*s+.28*t*t*s,o.z-t*1.15*s);shard(C,p,V((r()-.5)*.5,.12+(r()-.5)*.5,-1),mix(.34,.13,t)*s*(.8+.5*r()),mix(.085,.028,t)*s)}
 C.sdf([squash(cap(V(0,G.hy+.06,0),V(0,mix(G.hy,G.sh,.72),J.sh.z*.8),.14*G.b,.175*G.b),V(0,G.hy,0),1.1,1,.88)],'P',{k:.04});
 strap(C,G,J);loin(C,G,J,'P',.3,.12);sword(C,J.hR,V(-.4,.12,-.9),.84*s,{w:.05});return C}
export const DIRS={A:[A0,A1,A2,A3],B:[B0,B1,B2,B3],C:[C0,C1,C2,C3]};
