// Planches de la map. p = piste des persos v3 (H, I, K). d = direction (A tour qui tombe, B souche, C cour des marées) ; m = jeu | chute | matieres ; g=1 niveaux de gris
import {T,V,U} from './kit.js';import {DIRS3} from './trois.js';import {PAL} from './palettes.js';
const q=new URLSearchParams(location.search),W=+q.get('w')||1920,H=+q.get('h')||1080,d=q.get('d')||'A',mode=q.get('m')||'jeu',K=PAL[d],COL=['#D8403A','#2F7FE0','#F2B91E','#2FB58A'];
const R=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true});R.setSize(W,H);R.shadowMap.enabled=true;R.shadowMap.type=T.PCFSoftShadowMap;U.res.value.set(W,H);
const S=new T.Scene();S.background=new T.Color(K.vide);
let sd=77;const rnd=()=>(sd=(sd*16807)%2147483647)/2147483647,rr=(a,b)=>a+(b-a)*rnd(),pick=a=>a[Math.floor(rnd()*a.length)];
const C=c=>new T.Color(c),mixc=(a,b,t)=>'#'+C(a).lerp(C(b),t).getHexString();
// --- lumière
const key=new T.DirectionalLight(K.cle,3.3);key.castShadow=true;key.shadow.mapSize.set(4096,4096);key.shadow.bias=-.0006;key.shadow.normalBias=.03;key.shadow.radius=2.5;
Object.assign(key.shadow.camera,{left:-15,right:15,top:15,bottom:-15,far:70});const az={A:-32,B:-28,C:-35}[d]*Math.PI/180,el={A:50,B:46,C:44}[d]*Math.PI/180;
key.position.set(Math.sin(az)*Math.cos(el)*34,Math.sin(el)*34,Math.cos(az)*Math.cos(el)*34);
S.add(key,key.target,new T.HemisphereLight(mixc(K.ombre,'#ffffff',.45),mixc(K.ombre,K.sol,.4),{A:1.95,B:1.7,C:1.85}[d]));
// --- bruit en coordonnées monde
const h3=(x,y,z)=>{const s=Math.sin(x*12.99+y*78.23+z*37.7)*43758.5;return s-Math.floor(s)},L=(a,b,t)=>a+(b-a)*t;
const n3=(x,y,z)=>{const i=Math.floor(x),j=Math.floor(y),k=Math.floor(z);let f=x-i,g=y-j,h=z-k;f=f*f*(3-2*f);g=g*g*(3-2*g);h=h*h*(3-2*h);return L(L(L(h3(i,j,k),h3(i+1,j,k),f),L(h3(i,j+1,k),h3(i+1,j+1,k),f),g),L(L(h3(i,j,k+1),h3(i+1,j,k+1),f),L(h3(i,j+1,k+1),h3(i+1,j+1,k+1),f),g),h)};
// --- matière peinte : coups de pinceau en coordonnées monde, arêtes éclaircies, jamais calée sur les blocs
const GL='varying vec3 wp,wn;float h3(vec3 p){return fract(sin(dot(p,vec3(12.99,78.23,37.7)))*43758.5);}float n3(vec3 p){vec3 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(mix(h3(i),h3(i+vec3(1,0,0)),f.x),mix(h3(i+vec3(0,1,0)),h3(i+vec3(1,1,0)),f.x),f.y),mix(mix(h3(i+vec3(0,0,1)),h3(i+vec3(1,0,1)),f.x),mix(h3(i+vec3(0,1,1)),h3(i+vec3(1,1,1)),f.x),f.y),f.z);}\n';
function paint(c,{edge='#fff3da',ea=.55,st=[3,9,3],amt=.3,map=null,warm=.5,em=0,vc=false}={}){const m=new T.MeshLambertMaterial({color:map?'#ffffff':c,map,side:T.DoubleSide,vertexColors:vc});const E=C(edge);
 m.onBeforeCompile=s=>{s.vertexShader='varying vec3 wp,wn;\n'+s.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n wp=(modelMatrix*vec4(position,1.)).xyz;wn=mat3(modelMatrix)*normal;');
 s.fragmentShader=GL+s.fragmentShader.replace('#include <color_fragment>',`#include <color_fragment>
 float b1=n3(wp*vec3(${st.map(x=>x.toFixed(2))})+n3(wp*1.7)*2.),b2=n3(wp.zyx*vec3(${st.map(x=>(x*2.6).toFixed(2))})+7.),b3=n3(wp*.55+3.);
 float b=smoothstep(.3,.7,b1)*.5+smoothstep(.35,.65,b2)*.25+b3*.5-.6;diffuseColor.rgb*=1.+b*${amt.toFixed(3)};diffuseColor.rgb=mix(diffuseColor.rgb,diffuseColor.rgb*vec3(1.08,.98,.86),smoothstep(.45,.7,b3)*${warm.toFixed(2)});
 vec3 an=abs(normalize(wn));float ed=smoothstep(.06,.24,1.-max(an.x,max(an.y,an.z)))*step(.3,n3(wp*5.)*.6+.35);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(${E.r.toFixed(3)},${E.g.toFixed(3)},${E.b.toFixed(3)}),ed*${ea.toFixed(2)});`)
 .replace('#include <opaque_fragment>',`outgoingLight+=diffuseColor.rgb*${em.toFixed(2)};\n#include <opaque_fragment>`)};m.customProgramCacheKey=()=>[c,edge,ea,st,amt,warm,em,!!map,vc].join();return m}
const lum=(c)=>{const m=new T.MeshBasicMaterial({color:c});m.userData.glow=1;return m};
const add=(g,m,p,r,sh=true)=>{const o=new T.Mesh(g,m);if(p)o.position.set(...p);if(r)o.rotation.set(...r);o.castShadow=o.receiveShadow=sh;S.add(o);return o};
// bloc usé : arêtes arrondies, faces légèrement bosselées
function rock(w,h,dp,{r=.06,a=.05,f=1.6,o=[0,0,0],seg=.28}={}){const n=[w,h,dp].map(s=>Math.max(3,Math.round(s/seg)+2)),g=new T.BoxGeometry(w,h,dp,...n),p=g.attributes.position,N=g.attributes.normal,s=[w/2,h/2,dp/2];
 for(let i=0;i<p.count;i++){const c=[p.getX(i),p.getY(i),p.getZ(i)],dd=[0,0,0];for(let k=0;k<3;k++){const t=Math.round((c[k]/s[k]/2+.5)*n[k]);c[k]=t===0?-s[k]:t===n[k]?s[k]:t===1?-s[k]+r:t===n[k]-1?s[k]-r:L(-s[k]+r,s[k]-r,(t-1)/(n[k]-2));const q=Math.max(-s[k]+r,Math.min(s[k]-r,c[k]));dd[k]=c[k]-q;c[k]=q}
  const l=Math.hypot(...dd)||1,e=dd.map(x=>x/l),b=(n3((c[0]+o[0])*f+9,(c[1]+o[1])*f+9,(c[2]+o[2])*f+9)-.5)*a*2;p.setXYZ(i,c[0]+e[0]*(r+b),c[1]+e[1]*(r+b),c[2]+e[2]*(r+b));N.setXYZ(i,...e)}return g}
// --- sol peint d'un seul tenant (14 x 14 m)
const PX=256,sz=14*PX;function canvas(w,h=w){const c=document.createElement('canvas');c.width=w;c.height=h;return[c,c.getContext('2d')]}
const tex=c=>{const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;return t};
function shade(c,l){const k=C(c),h={};k.getHSL(h,T.SRGBColorSpace);k.setHSL(h.h,h.s,Math.max(0,Math.min(1,h.l+l)),T.SRGBColorSpace);return '#'+k.getHexString()}
const wob=(g,x0,y0,x1,y1,j=3)=>{const n=Math.max(2,Math.ceil(Math.hypot(x1-x0,y1-y0)/50));g.moveTo(x0,y0);for(let i=1;i<=n;i++)g.lineTo(L(x0,x1,i/n)+rr(-j,j),L(y0,y1,i/n)+rr(-j,j))};
function floorTex(){const[c,g]=canvas(sz);g.fillStyle=K.sol;g.fillRect(0,0,sz,sz);const cx=sz/2;
 if(d==='A'||d==='C'){// dalles posées en anneaux carrés : le joint entre deux rangs est la ligne de chute
  for(let r=0;r<7;r++){const a=r*PX,b=sz-a,n=b-a;for(let s=0;s<4;s++){let x=a;while(x<b-PX*(s%2?1:0)-1){let w=d==='A'?rr(.7,1.9)*PX:rr(.42,.62)*PX;const end=b-PX*(1);if(x+w>end-PX*.35)w=end-x;if(w<=2)break;
    const rows=d==='C'?2:1;for(let k=0;k<rows;k++){g.save();g.translate(cx,cx);g.rotate(s*Math.PI/2);g.translate(-cx,-cx);g.fillStyle=shade(K.sol,rr(-.035,.03)+(d==='C'&&r%2?-.025:0));g.fillRect(x,a+k*PX/rows,w,PX/rows);g.strokeStyle=K.joint;g.globalAlpha=.6;g.lineWidth=d==='A'?5:4;g.beginPath();wob(g,x,a+k*PX/rows,x+w,a+k*PX/rows,2);wob(g,x+w,a+k*PX/rows,x+w,a+(k+1)*PX/rows,2);g.stroke();g.restore()}x+=w}}
   g.strokeStyle=shade(K.joint,-.06);g.globalAlpha=.8;g.lineWidth=9;g.beginPath();wob(g,a,a,b,a);wob(g,b,a,b,b);wob(g,b,b,a,b);wob(g,a,b,a,a);g.stroke();g.globalAlpha=1}
  if(d==='C'){// traces de marée et flaques
   for(let i=0;i<9;i++){const x=rr(.15,.85)*sz,y=rr(.15,.85)*sz,R0=rr(60,170);g.fillStyle=mixc(K.sol,K.vide2,.5);g.globalAlpha=.34;g.beginPath();for(let a=0;a<6.3;a+=.2){const r=R0*(.75+n3(Math.cos(a)*1.4+i*7,Math.sin(a)*1.4,3)*.6);g.lineTo(x+Math.cos(a)*r*1.4,y+Math.sin(a)*r*.8)}g.fill();g.globalAlpha=.5;g.strokeStyle='#f3e6df';g.lineWidth=5;g.stroke()}g.globalAlpha=1}
 }else{// cernes : carrés arrondis qui ondulent ; un cerne fort par mètre
  for(let x=0;x<sz;x+=0)break;const N=66;for(let i=N;i>0;i--){const t=i/N*7,strong=Math.abs(t-Math.round(t))<.054&&t>.5,m=t/7*cx;g.beginPath();for(let a=0;a<=361;a+=2){const u=a*Math.PI/180,cu=Math.cos(u),su=Math.sin(u),pw=10,rad=m/Math.pow(Math.pow(Math.abs(cu),pw)+Math.pow(Math.abs(su),pw),1/pw)+(n3(cu*2.4+5,su*2.4+5,t*.35)-.5)*(strong?16:46);g.lineTo(cx+cu*rad,cx+su*rad)}
   g.fillStyle=shade(K.sol,(n3(i*.9,2,2)-.5)*.07+(t<1.2?-.03:0));g.globalAlpha=.8;g.fill();g.strokeStyle=K.joint;g.globalAlpha=strong?.75:.28;g.lineWidth=strong?11:rr(2,6);g.stroke()}
  g.globalAlpha=.65;g.strokeStyle=shade(K.joint,-.12);for(let i=0;i<15;i++){let a=rr(0,6.28),r=rr(.35,.8)*cx,x=cx+Math.cos(a)*r,y=cx+Math.sin(a)*r;const n=Math.round(rr(3,8));for(let k=0;k<n;k++){g.lineWidth=(1-k/n)*11+1;g.beginPath();g.moveTo(x,y);a+=rr(-.22,.22);x-=Math.cos(a)*60;y-=Math.sin(a)*60;g.lineTo(x,y);g.stroke()}}g.globalAlpha=1}
 for(let i=0;i<1500;i++){const x=rnd()*sz,y=rnd()*sz,l=rr(60,330),a=d==='B'?Math.atan2(y-cx,x-cx)+1.57:rr(-.25,.25)+(rnd()<.5?1.57:0);g.strokeStyle=rnd()<.5?K.rampe:K.ombre;g.globalAlpha=rr(.02,.085);g.lineWidth=rr(8,46);g.lineCap='round';g.beginPath();g.moveTo(x,y);g.lineTo(x+Math.cos(a)*l,y+Math.sin(a)*l);g.stroke()}
 return tex(c)}
const ft=floorTex(),mF=paint(K.sol,{map:ft,amt:.12,warm:.35,ea:.5,edge:K.rampe});
const uvW=(g,ox,oz,w=0)=>{const p=g.attributes.position,u=g.attributes.uv;for(let i=0;i<p.count;i++)u.setXY(i,(p.getX(i)+ox+7)/14,1-(p.getZ(i)+oz+7)/14);return g};
const flat=(w,h,x,y,z)=>{const g=new T.PlaneGeometry(w,h).rotateX(-Math.PI/2);return add(uvW(g,x,z),mF,[x,y,z])};
// --- matières
const BARK={st:[6,1.1,6],amt:.75,warm:.6};
const mW=paint(K.mur,{edge:d==='C'?K.vide2:mixc(K.murTop,'#f3e6cf',.45),ea:.75,amt:d==='C'?.5:.45,...(d==='B'?BARK:{})}),mWt=paint(K.murTop,{edge:K.chev,ea:.6,amt:.3});
const mD=paint(K.des,{edge:K.desB,ea:d==='B'?.25:.95,amt:.42,st:d==='B'?[7,1.5,7]:[4,6,4]}),mEnd=paint(mixc(K.des,K.desB,.6),{ea:0,amt:.3}),mDd=paint(shade(K.des,-.2),{ea:0,amt:.3}),mR=paint(K.rampe,{edge:'#fffaf0',ea:.6,amt:.22,em:.1}),mRs=paint(mixc(K.rampe,K.joint,.6),{ea:.2,amt:.2});
const mB=paint(K.bord,{edge:K.sol,ea:.6,amt:.4,...(d==='B'?{...BARK,edge:'#7d5c55',ea:.35}:{})}),mBt=paint(shade(K.bord,-.1),{ea:0,amt:.8,st:[5,.5,5]}),mBd=paint(shade(K.bord,d==='B'?-.05:-.12),{ea:.2,amt:.5,...(d==='B'?BARK:{})});
const mC=lum(mixc(K.chev,K.mur,.2)),mCo=lum(K.desB),mX=lum(K.danger),mK=new T.MeshBasicMaterial({color:'#251820'});
const stick=(a,b,r,m,par=S,dep=r*2)=>{const v=b.clone().sub(a),o=new T.Mesh(new T.BoxGeometry(r*2,v.length()+r,dep),m);o.position.copy(a).lerp(b,.5);o.quaternion.setFromUnitVectors(V(0,1,0),v.normalize());par.add(o);return o};
// chevrons le long d'un mur : ils courent sur toute la longueur, sans suivre les blocs
function chevrons(g,len,z,s){const n=Math.max(1,Math.round(len/.78)),D=.022;for(let i=0;i<n;i++){const x=(i+.5)/n*len-len/2,w=.23,l=(a,b,r)=>stick(a,b,r,mC,g,D);if(d==='B'){// saignées en V et goutte de latex
   for(const y of[.27,.03]){l(V(x-w,y,z*s),V(x,y-.17,z*s),.026);l(V(x+w,y,z*s),V(x,y-.17,z*s),.026)}l(V(x,-.15,z*s),V(x,-.15-rr(.08,.2),z*s),.03)}
  else if(d==='C'){const h=(len-.24)/n/2,X=(i+.5-n/2)*h*2;for(const y of[.17,-.19])for(const k of[-1,1])l(V(X+k*h,y-.1,z*s),V(X,y+.1,z*s),.032)}
  else{l(V(x-.13,.26,z*s),V(x+.13,0,z*s),.036);l(V(x+.13,0,z*s),V(x-.13,-.26,z*s),.036)}}}
function wall(x,z,len,ry,par=S){const g=new T.Group();g.position.set(x,.5,z);g.rotation.y=ry;par.add(g);const put=(geo,m,p,r)=>{const o=new T.Mesh(geo,m);o.position.set(...p);if(r)o.rotation.set(...r);o.castShadow=o.receiveShadow=true;g.add(o)};
 if(d==='B'){put(rock(len,.94,.86,{r:.14,a:.035,f:2.2,o:[x,0,z],seg:.14}),mW,[0,-.03,0]);put(rock(len-.16,.16,.5,{r:.06,a:.05,o:[x,3,z]}),mWt,[0,.45,0]);for(let i=0;i<len*2;i++)put(rock(.1,rr(.5,.9),.1,{r:.04,a:.03,o:[i,0,0]}),mW,[rr(-.48,.48)*len,-.05,(i%2?1:-1)*.41],[0,0,rr(-.08,.08)])}
 else{let p=-len/2;while(p<len/2-.01){let w=rr(.9,1.7);if(len/2-p-w<.7)w=len/2-p;put(rock(w-.02,.82,.84,{r:.05,a:.03,o:[x+p,0,z]}),mW,[p+w/2,-.09,0]);p+=w}
  put(rock(len+.06,.17,.98,{r:.05,a:.03,o:[x,1,z]}),mWt,[0,.41,0])}
 chevrons(g,len,d==='B'?.475:.432,1);chevrons(g,len,d==='B'?.475:.432,-1);
 // le même signe sur le dessus : le rebond se lit aussi de haut et depuis l'autre côté du mur
 {const n=Math.max(1,Math.round(len/.78)),y=d==='B'?.575:.515;for(let i=0;i<n;i++){const x=(i+.5)/n*len-len/2;if(d==='C'){const h=(len-.24)/n/2,X=(i+.5-n/2)*h*2;stick(V(X-h,y,-.1),V(X,y,.1),.032,mC,g);stick(V(X,y,.1),V(X+h,y,-.1),.032,mC,g)}else{const k=d==='B'?.16:.22,w=d==='B'?.1:.12;stick(V(x-w,y,k),V(x+w,y,0),.032,mC,g);stick(V(x+w,y,0),V(x-w,y,-k),.032,mC,g)}}}
 return g}
// fissures posées sur les faces d'un destructible
function cracks(g,s,m,n,r=.016,top=0){for(let k=0;k<n;k++){const f=top?1+k%2:k%3;let u=rr(-.3,.3),v=rnd()<.5?-.47:.47,a0=v<0?1.57:-1.57;const P=()=>f===0?V(u,s,v):f===1?V(u,v,s):V(s,u,v);let a=P();const N=5;for(let j=0;j<N;j++){const t=a0+rr(-.75,.75),l=rr(.08,.17);u=Math.max(-.47,Math.min(.47,u+Math.cos(t)*l));v=Math.max(-.47,Math.min(.47,v+Math.sin(t)*l));const b=P();stick(a,b,r*(1-j/N*.75),m,g);a=b}}}
const mV=paint('#ffffff',{vc:true,ea:0,amt:.22,warm:.1});
function lump(R,sd0){const g=new T.SphereGeometry(R,44,30),p=g.attributes.position,c=[],A=C(shade(K.des,-.1)),B=C(K.des),E=C(K.desB);for(let i=0;i<p.count;i++){const x=p.getX(i),y=p.getY(i),z=p.getZ(i),w=n3(x*4+sd0,y*4,z*4)*1.6,k=Math.abs(n3(x*7.5+sd0+w,y*7.5+w,z*7.5+5)-.5)*2,t=Math.min(1,k/.42),e=1+(t-.6)*.09;p.setXYZ(i,x*e,y*e,z*e);const q=A.clone().lerp(B,Math.min(1,t*1.7)).lerp(E,Math.max(0,t-.5)*.95);c.push(q.r,q.g,q.b)}g.setAttribute('color',new T.Float32BufferAttribute(c,3));g.computeVertexNormals();return g}
// destructible : st 0 intact, 1 touché, 2 cassé
function destr(x,z,st=0,y=0){const g=new T.Group();g.position.set(x,y+.5,z);S.add(g);const put=(geo,m,p=[0,0,0],r)=>{const o=new T.Mesh(geo,m);o.position.set(...p);if(r)o.rotation.set(...r);o.castShadow=o.receiveShadow=true;g.add(o);return o};
 if(st===2){const up=d==='A';for(let i=0;i<13;i++){const a=rr(0,6.28),R=rr(.15,1.15),s=rr(.12,.36),hy=up?rr(-.35,1.5):-.5+s*.4;put(d==='C'?lump(s*.62,i+x):rock(s*1.3,s,s,{r:.04,a:.09,o:[i,x,z]}),d==='C'?mV:i%3?mD:mDd,[Math.cos(a)*R,hy,Math.sin(a)*R],[rr(-1,1),rr(0,3),rr(-1,1)])}
  const c=new T.Mesh(new T.CircleGeometry(.62,9),new T.MeshBasicMaterial({color:K.ombre,transparent:true,opacity:.55}));c.rotation.x=-Math.PI/2;c.position.y=-.488;g.add(c);return g}
 if(d==='A'){// cheminée de briques : assises décalées
  for(let r=0;r<4;r++)for(let k=0;k<2;k++){if(st&&r===3&&k===1)continue;const a=r%2;put(rock(a?.47:.96,.235,a?.96:.47,{r:.035,a:.025,o:[x+k,r,z],seg:.3}),mD,[a?(k-.5)*.49:rr(-.01,.01),-.375+r*.25,a?0:(k-.5)*.49])}put(rock(.9,.9,.9,{}),mDd)}
 else if(d==='B'){// bois mort : bûches sèches empilées, bouts clairs
  const tr=(Math.round(x+z)&1);for(let r=0;r<3;r++)for(let k=0;k<3-(r===1?1:0);k++){if(st&&r===2&&k!==1)continue;const R=.165+rr(-.015,.02),l=rr(.9,1.02),px=(k-(r===1?.5:1))*.335,py=-.335+r*.3,q=new T.Group();q.position.set(tr?0:px,py,tr?px:0);q.rotation.set(0,tr?Math.PI/2:0,0);g.add(q);const o=new T.Mesh(new T.CylinderGeometry(R,R*1.04,l,9,3,true).rotateX(Math.PI/2),mD);o.castShadow=o.receiveShadow=true;q.add(o);for(const e of[-1,1]){const c=new T.Mesh(new T.CircleGeometry(R,9),mEnd);c.position.z=e*l/2;if(e<0)c.rotation.y=Math.PI;c.receiveShadow=true;q.add(c);stick(V(-R*.5,rr(-.05,.05),e*(l/2+.004)),V(R*.4,rr(-.05,.05),e*(l/2+.004)),.008,mK,q)}}
  for(const e of[-.3,.3])put(tr?rock(.07,.97,.04,{r:.02,a:.01}):rock(.04,.97,.07,{r:.02,a:.01}),mDd,tr?[e,-.02,.5]:[.5,-.02,e])}
 else{// corail cerveau : boules serrées, sillons sombres ; touché, il s'ouvre sur un cœur allumé
  const P=[[-.24,-.2,.24,.32],[.25,-.2,.22,.31],[-.22,-.2,-.25,.31],[.24,-.2,-.24,.33],[0,.12,.02,.4],[-.27,.2,-.2,.24],[.27,.18,.22,.25]];P.forEach(([a,b,c,R],i)=>{if(st&&(i===4||i===6))return;put(lump(R*1.06,i+x*3+z),mV,[a,b,c],[0,rr(0,6),0])});
  if(st)for(let i=0;i<7;i++){const c=new T.Mesh(new T.OctahedronGeometry(rr(.06,.12),0),mCo);c.position.set(rr(-.14,.16),rr(.0,.14),rr(-.1,.18));c.rotation.set(rr(0,3),rr(0,3),0);g.add(c)}}
 if(d!=='C'){if(st)cracks(g,.492,mCo,6,.022,1);else if(d==='A')cracks(g,.492,mK,4,.014)}return g}
// rampe : pente claire, nez de marche, joues foncées ; jamais de chevron (réservé au rebond)
function ramp(x,z,ry,w=2,y=0){const g=new T.Group();g.position.set(x,y,z);g.rotation.y=ry;S.add(g);const s=new T.Shape([[-.5,0],[.5,0],[-.5,1]].map(p=>new T.Vector2(...p)));const a=new T.Mesh(new T.ExtrudeGeometry(s,{depth:w-.02,bevelEnabled:false}).translate(0,0,-w/2+.01).rotateY(-Math.PI/2),mRs);a.castShadow=a.receiveShadow=true;g.add(a);
 for(let i=0;i<5;i++){const t=(i+.5)/5,b=new T.Mesh(rock(w-.02,.05,.2,{r:.02,a:.01}),mR);b.position.set(0,1-t+.03,-.5+t);b.rotation.x=Math.PI/4;b.receiveShadow=b.castShadow=true;g.add(b)}
 for(const k of[-1,1]){const b=new T.Mesh(rock(.13,.13,1.46,{r:.03,a:.01}),mR);b.position.set(k*(w/2-.06),.55,0);b.rotation.x=Math.PI/4;b.castShadow=b.receiveShadow=true;g.add(b)}return g}
// tertre central : 4 x 4, hauteur 1
function mound(){flat(4,4,0,1,0);for(let s=0;s<4;s++){const a=s*Math.PI/2,g=new T.Group();g.rotation.y=a;S.add(g);let p=-2;while(p<1.99){let w=Math.min(rr(.8,1.4),2-p);if(2-p-w<.5)w=2-p;const o=new T.Mesh(rock(w-.02,.94,.3,{r:.06,a:.05,o:[p,s*5,2],...(d==='B'?{seg:.15,a:.1}:{})}),mB);o.position.set(p+w/2,.47,1.87);o.castShadow=o.receiveShadow=true;g.add(o);p+=w}
  const b=new T.Mesh(rock(4.08,.1,.2,{r:.035,a:.02,o:[0,s,0]}),mR);b.position.set(0,.97,1.95);b.castShadow=b.receiveShadow=true;g.add(b);
  const m=ramp(0,0,0);S.remove(m);m.position.set(0,0,2.56);g.add(m)}}
// --- bord : H demi-taille du plateau encore solide
function edges(H){for(let s=0;s<4;s++){const g=new T.Group();g.rotation.y=s*Math.PI/2;S.add(g);const put=(geo,m,x,y,z,r)=>{const o=new T.Mesh(geo,m);o.position.set(x,y,z);if(r)o.rotation.set(...r);o.castShadow=o.receiveShadow=true;g.add(o);return o};
  if(d==='A'){let p=-H;while(p<H-.01){let w=Math.min(rr(.7,1.5),H-p);if(H-p-w<.5)w=H-p;put(rock(w-.03,.34,.4,{r:.05,a:.02,o:[p,s,0]}),mR,p+w/2,-.14,H-.14);p+=w}
   for(let y=0;y<3;y++){let p=-H;while(p<H-.01){let w=Math.min(rr(.9,2.1),H-p);if(H-p-w<.6)w=H-p;put(rock(w-.03,.97,.5,{r:.05,a:.06,o:[p,y*3+s*9,0]}),rnd()<.2?mBd:mB,p+w/2,-.83-y,H-.3);p+=w}}
   put(rock(2*H+.1,.2,.5,{r:.05,a:.04,o:[0,s,4]}),mWt,0,-1.35,H-.13);
   for(let x=-H+1.6;x<H-1;x+=2.15){const sh=new T.Shape();sh.moveTo(-.38,0);sh.lineTo(-.38,1);sh.absarc(0,1,.38,Math.PI,0,true);sh.lineTo(.38,0);const w=new T.Mesh(new T.ShapeGeometry(sh),mK);w.position.set(x,-3.2,H-.035+.03);g.add(w);const f=new T.Mesh(new T.TorusGeometry(.43,.07,6,16,Math.PI),mR);f.position.set(x,-2.2,H-.02);g.add(f);for(const k of[-1,1])put(rock(.14,1.02,.16,{r:.03,a:.01}),mR,x+k*.43,-2.7,H-.02)}
   for(let x=-H+.5;x<H;x+=rr(.7,1.3)){const l=rr(1.2,5)*(1-.3*Math.abs(x)/H);put(rock(rr(.9,1.5),l,rr(.9,1.6),{r:.09,a:.2,o:[x,s*3,7]}),rnd()<.4?mBd:mB,x,-3.4-l/2,H-.9-rr(0,.8))}}
  else if(d==='B'){for(let x=-H-.05;x<=H+.05;x+=.4){const k=rr(.4,.62),h=8;put(rock(k,h,.6,{r:.14,a:.16,f:1.3,o:[x,s*13,0],seg:.3}),rnd()<.35?mBd:mB,x,-h/2+rr(-.1,.03)-(H<7?.75:0),H+rr(0,.12),[.09,0,rr(-.015,.015)])}
   for(let x=-H+1;x<H;x+=rr(2.2,3.6)){const l=rr(1.6,3.4);put(new T.CylinderGeometry(.25,.95,6,14,4),mBt,x,-6.2,H+1.1,[-.28,0,0]);for(let k=0;k<3;k++){const c=put(new T.CylinderGeometry(rr(.28,.5),.12,.14,14),mWt,x+rr(-.7,.7),-1.2-rr(0,2.4),H+.42)}}}
  else{let W2=H;for(let y=0;y<4;y++){let p=-W2;while(p<W2-.01){let w=Math.min(rr(.8,1.6),W2-p);if(W2-p-w<.5)w=W2-p;put(rock(w-.03,.42,y?.9:.4,{r:.05,a:y?.05:.02,o:[p,y*3+s*9,0]}),y===0?mR:y<2?mB:mBd,p+w/2,(y?-.215:-.18)-y*.42,y?W2-.4:W2-.16);p+=w}W2+=.45}}}}
const pieces=[];// morceau de sol qui s'en va
const slab=(x,z,o)=>{const g=new T.Group();g.position.set(x+o.dx,o.y,z+o.dz);g.rotation.set(o.rx,o.ry,o.rz);S.add(g);const a=new T.Mesh(uvW(rock(.97*(o.k||1),.34,.97*(o.k2||1),{r:.05,a:o.k?.13:.04,f:2.3,o:[x,0,z],seg:.16}),x,z),mF);a.position.y=-.17;const b=new T.Mesh(rock(.74*(o.k||1.1),.55,.7*(o.k2||1.1),{r:.12,a:.24,f:2,o:[x,2,z],seg:.14}),mB);b.position.y=-.55;for(const m of[a,b]){m.castShadow=m.receiveShadow=true;g.add(m)}return g};
function ring1(){// prochain anneau : il tremble, ses joints s'allument
 const h=6;for(let i=0;i<14;i++)for(let j=0;j<14;j++){const r=Math.min(i,j,13-i,13-j),x=i-6.5,z=j-6.5;if(r===1)slab(x,z,{dx:rr(-.03,.03),dz:rr(-.03,.03),y:rr(-.09,.06),rx:rr(-.05,.05),ry:rr(-.04,.04),rz:rr(-.05,.05)});
  if(r===0){if(rnd()<.2)continue;const nx=Math.abs(x)>6?Math.sign(x):0,nz=Math.abs(z)>6?Math.sign(z):0,t=rr(.25,1);
   if(d==='A')slab(x,z,{k:rr(.65,1.25),k2:rr(.65,1.25),dx:nx*t*1.5+rr(-.2,.2),dz:nz*t*1.5+rr(-.2,.2),y:t*2.3-.2,rx:rr(-.7,.7),ry:rr(-.4,.4),rz:rr(-.7,.7)});
   else if(d==='B')slab(x,z,{k:rr(.65,1.25),k2:rr(.65,1.25),dx:nx*(.35+t*.9),dz:nz*(.35+t*.9),y:-t*t*3.6-.15,rx:nz*(.3+t*.7),ry:rr(-.3,.3),rz:-nx*(.3+t*.7)});
   else slab(x,z,{k:rr(.65,1.25),k2:rr(.65,1.25),dx:nx*t*.5,dz:nz*t*.5,y:-.35-t*.75,rx:nz*t*.45,ry:rr(-.15,.15),rz:-nx*t*.45})}}
 for(const e of[5,6])for(let s=0;s<4;s++){const g=new T.Group();g.rotation.y=s*Math.PI/2;S.add(g);let p=V(-e,.03,e);const n=Math.round(e*3.4);for(let i=1;i<=n;i++){const b=V(L(-e,e,i/n),.03,e+(i<n?rr(-.045,.045):0));stick(p,b,e===5?.036:.02,mX,g);p=b}}}
// --- le vide
const bgM=(frag,u={})=>new T.ShaderMaterial({uniforms:{a:{value:C(K.vide)},b:{value:C(K.vide2)},...u},vertexShader:'varying vec3 wp;void main(){vec4 p=modelMatrix*vec4(position,1.);wp=p.xyz;gl_Position=projectionMatrix*viewMatrix*p;}',fragmentShader:GL.replace('varying vec3 wp,wn;','varying vec3 wp;uniform vec3 a,b;uniform float H;')+'float fb(vec3 p){return n3(p)*.5+n3(p*2.1+3.)*.28+n3(p*4.3+7.)*.22;}void main(){'+frag+'\n#include <colorspace_fragment>\n}'});
function vide(H){if(d==='A'){// on tombe : les nuages filent en rayons depuis le point de chute
  const p=add(new T.PlaneGeometry(400,400),bgM(`vec2 c=wp.xz-vec2(-14.,-14.);float r=length(c),an=atan(c.y,c.x);vec2 dr=c/r;float cl=fb(vec3(dr*5.+2.,r*.035));float st=fb(vec3(dr*26.,r*.012));float k=smoothstep(.44,.6,cl+(st-.5)*.55);float k2=smoothstep(.56,.74,cl+(st-.5)*.4);vec3 col=mix(a*.72,a,smoothstep(5.,60.,r));col=mix(col,mix(a,b,.55),k);col=mix(col,b,k2*.85);gl_FragColor=vec4(col,1.);`),[0,-45,0],[-Math.PI/2,0,0],false);
  const ms=new T.MeshBasicMaterial({color:'#e9f3ea',transparent:true,opacity:.3,depthWrite:false});for(let i=0;i<46;i++){const a=rr(0,6.28),R=rr(11,24);add(new T.BoxGeometry(.035,rr(3,9),.035),ms,[Math.cos(a)*R,rr(-14,1),Math.sin(a)*R],null,false)}
  for(let i=0;i<34;i++){const a=rr(0,6.28),R=rr(10.5,19),s=rr(.2,1.1);add(rock(s*rr(1,1.8),s,s,{r:.07,a:.16,o:[i,0,0]}),pick([mB,mBd,mW,mBd,mB,mDd]),[Math.cos(a)*R,rr(-9,-.5),Math.sin(a)*R],[rr(0,3),rr(0,3),rr(0,3)])}
  // étendards aspirés vers le haut
  for(const[x,z]of[[-H+.1,-H+.1],[H-.1,-H+.1],[-H+.1,H-.1]]){add(new T.CylinderGeometry(.06,.08,1.7,8),mBd,[x,.8,z]);const n=26,P=[],I=[],U2=[];for(let i=0;i<=n;i++)for(const k of[0,1]){const t=i/n;P.push(x+Math.sin(t*7)*.22*t+k*.62*(1-t*.35),1.55+t*2.6-(k?.15:0),z+Math.cos(t*6+k)*.2*t);U2.push(k,t)}for(let i=0;i<n;i++){const a=i*2;I.push(a,a+1,a+3,a,a+3,a+2)}const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('uv',new T.Float32BufferAttribute(U2,2));g.setIndex(I);g.computeVertexNormals();add(g,paint(K.murTop,{amt:.3,ea:0}))}}
 else if(d==='B'){add(new T.PlaneGeometry(300,300),bgM('gl_FragColor=vec4(a*.6,1.);'),[0,-16,0],[-Math.PI/2,0,0],false);const g=new T.SphereGeometry(1,22,16);{const p=g.attributes.position;for(let i=0;i<p.count;i++){const x=p.getX(i),y=p.getY(i),z=p.getZ(i),k=.8+n3(x*3+5,y*3+5,z*3+5)*.5;p.setXYZ(i,x*k,y*k*.75,z*k)}g.computeVertexNormals()}
  const m=[0,.25,.55].map(t=>paint(mixc(K.vide,K.vide2,t),{ea:0,amt:1.15,warm:.15,st:[3.2,3.2,3.2]}));const N=420;m.forEach((mm,k)=>{const I=new T.InstancedMesh(g,mm,N);const M=new T.Matrix4();for(let i=0;i<N;i++){let x,z;do{x=rr(-46,30);z=rr(-46,30)}while(Math.max(Math.abs(x),Math.abs(z))<H+2.6);const s=rr(1.2,3);M.compose(V(x,-11-k*.1+s*.5+rr(-1.5,1.5),z),new T.Quaternion().setFromEuler(new T.Euler(0,rr(0,6),0)),V(s,s,s));I.setMatrixAt(i,M)}I.castShadow=false;I.receiveShadow=true;S.add(I)});
  for(const[x,z,r]of[[-19,-9,1.5],[-8,-21,1.9],[-24,-22,2.4],[14,-17,1.2],[-18,13,1.1]])add(new T.CylinderGeometry(r*.8,r*1.5,34,22,8),mBt,[x,-2,z]);
  const mo=lum('#CFE8B8');for(let i=0;i<60;i++){const a=rr(0,6.28),R=rr(9,20);add(new T.OctahedronGeometry(rr(.03,.075)),mo,[Math.cos(a)*R,rr(-7,1.5),Math.sin(a)*R],null,false)}}
 else{add(new T.PlaneGeometry(300,300),bgM(`vec2 p=abs(wp.xz);float e=max(p.x,p.y)-H;float w=n3(vec3(wp.xz*.55,1.))*1.3+n3(vec3(wp.xz*1.9,4.))*.4;
  vec3 col=mix(mix(a,b,.62),a,smoothstep(0.,4.6,e+w));vec2 s=wp.xz*.42+vec2(n3(vec3(wp.xz*.5,8.)),n3(vec3(wp.xz*.5,12.)))*1.5;float l=abs(n3(vec3(s*vec2(1.,1.7),2.))-.5);float far=smoothstep(26.,4.,e);col=mix(col,b,(1.-smoothstep(.006,.02,l))*.38*far);float l2=abs(n3(vec3(s.yx*2.1,6.))-.5);col=mix(col,mix(a,b,.5),(1.-smoothstep(.02,.06,l2))*.28);
  float f=e-.1-w*.3;float foam=1.-smoothstep(.05,.1,abs(f)-.09*n3(vec3(wp.xz*5.,1.)));foam=max(foam,(1.-smoothstep(.015,.05,abs(f-.5-n3(vec3(wp.xz*1.2,9.))*.25)))*.45*step(.45,n3(vec3(wp.xz*.8,3.))));col=mix(col,vec3(.9,.96,.92),foam);gl_FragColor=vec4(col*.9,e<-.1?.55:.93);`,{H:{value:H+.45}}),[0,-.62,0],[-Math.PI/2,0,0],false).material.transparent=true;
  // le palais noyé : des toits et des colonnes qui dépassent
  for(const[x,z,n,r]of[[-13,-4,4,0],[-3,-14,5,1],[12,-9,3,1],[-11,10,3,0]])for(let i=0;i<n;i++){const X=x+(r?i*2.1:0),Z=z+(r?0:i*2.1),h=rr(.5,2.6);add(new T.CylinderGeometry(.42,.48,h+1.5,14,3),mB,[X,h/2-1.4,Z]);add(rock(1.15,.28,1.15,{r:.05,a:.04,o:[i,x,z]}),h>1.7?mR:mB,[X,h-.55,Z]);}
  for(const[x,z,s,a]of[[-19,-16,3.4,.4],[13,3,2,.9],[4,-21,2.8,.2],[2,14,1.9,.7]]){const g=new T.ConeGeometry(s,s*.8,4,4);add(g,mW,[x,-.5,z],[rr(-.1,.1),a,rr(-.1,.1)]);add(rock(.2,s*.3,.2),mR,[x,s*.4-.4,z])}}}
// --- persos
const heroes=(P,ry)=>{const cs=DIRS3[q.get('p')||'K'].map((f,i)=>{const c=f(COL[i]);S.add(c.g);c.g.position.set(...P[i]);c.g.rotation.y=ry[i];const r=new T.Mesh(new T.RingGeometry(.6,.71,48),new T.MeshBasicMaterial({color:COL[i]}));r.rotation.x=-Math.PI/2;r.position.set(P[i][0],P[i][1]+.018,P[i][2]);S.add(r);return c});return cs};
const cam=new T.PerspectiveCamera(28,W/H,.5,400),look=(t,pitch,dist,yaw)=>{const p=pitch*Math.PI/180,y=yaw*Math.PI/180;cam.position.set(t.x+Math.sin(y)*Math.cos(p)*dist,t.y+Math.sin(p)*dist,t.z+Math.cos(y)*Math.cos(p)*dist);cam.lookAt(t)};
const COV=[[-3.5,-3.5],[-3.5,-2.5],[3.5,3.5],[3.5,2.5],[3.5,-3.5],[2.5,-3.5],[-3.5,3.5],[-2.5,3.5]];let cs;
if(mode==='jeu'||mode==='zoom'){U.px.value=mode==='zoom'?1.9:1.3;flat(14,14,0,0,0);edges(7);vide(7);mound();COV.forEach(([x,z])=>destr(x,z,0));for(const s of[-1,1]){wall(0,s*6.5,6,0);wall(s*6.5,0,6,Math.PI/2)}
 cs=heroes([[1.2,0,4.9],[4.9,0,-1.4],[-.6,1,-.5],[-5.1,0,1.6]],[.4,-.3,.9,1.2]);
 if(mode==='zoom')look(V(1.2,.4,1.4),50,17,45);else look(V(0,-.8,0),50,29.5,45)}
else if(mode==='chute'){U.px.value=1.3;flat(10,10,0,0,0);edges(5);vide(d==='C'?5.2:5);mound();ring1();COV.forEach(([x,z],i)=>destr(x,z,[2,1,0,2,2,2,1,0][i]));
 for(const[x,z,ry]of[[-1,-6.5,0],[-6.5,1,Math.PI/2]]){const w=wall(x,z,3,ry);if(d==='A'){w.position.x+=x<-5?-1.6:0;w.position.z+=x<-5?0:-1.6;w.position.y=2.1;w.rotation.z=.35;w.rotation.x=.3}else{w.position.x+=x<-5?-1.1:0;w.position.z+=x<-5?0:-1.1;w.position.y=d==='B'?-1.6:-.65;w.rotation.x=x<-5?0:-.5;w.rotation.z=x<-5?.2:.15}}
 cs=heroes([[1.3,0,4.2],[4.6,0,-.9],[-.6,1,-.5],[-4.3,0,1.3]],[.4,-.3,.9,1.2]);look(V(0,-.6,0),50,25,45)}
else{// matières : même rangée au soleil (derrière) et à l'ombre (devant)
 U.px.value=2;flat(14,14,0,0,0);edges(7);vide(7);for(const z of[-2.6,1.9]){wall(-4.3,z,3,0);destr(-1.6,z,0);destr(.1,z,1);destr(1.9,z,2);add(rock(2,.94,1,{r:.06,a:.05,o:[4.6,0,z]}),mB,[4.5,.43,z-.55]);{const b=uvW(new T.PlaneGeometry(2,1).rotateX(-Math.PI/2),4.5,z-.55);add(b,mF,[4.5,.955,z-.55])}ramp(4.5,z+.45,0)}
 const sh=new T.Mesh(new T.BoxGeometry(16,.1,5.4),new T.MeshBasicMaterial({colorWrite:false,depthWrite:false}));const hgt=9;sh.position.set(Math.sin(az)/Math.tan(el)*hgt,hgt,2.9+Math.cos(az)/Math.tan(el)*hgt);sh.castShadow=true;S.add(sh);
 cs=heroes([[-2.75,0,-.75],[.9,0,3.7],[-2.75,0,3.7],[-.7,0,-.75]],[.5,-.2,.4,-.3]);look(V(.1,.3,.7),46,17.2,0)}
R.render(S,cam);
const o=document.createElement('canvas');o.width=W;o.height=H;const g=o.getContext('2d');g.drawImage(R.domElement,0,0);
// halo : seulement la magie (persos, chevrons, joints qui vont tomber)
const bk=new T.MeshBasicMaterial({color:0,side:T.DoubleSide});S.background=C('#000');S.traverse(m=>{if(m.userData.line)m.visible=false;else if(m.isMesh){if(m.material.transparent&&m.material.colorWrite)m.visible=false;else if(m.material.colorWrite&&!cs.some(c=>c.gl===m.material)&&m.material!==mX)m.material=m.material===mC?new T.MeshBasicMaterial({color:C(K.chev).multiplyScalar(.1)}):bk}});R.render(S,cam);
g.globalCompositeOperation='lighter';for(const[b,a]of[[4,.5],[12,.45],[28,.35]]){g.filter=`blur(${b*(mode==='matieres'?1:.7)}px)`;g.globalAlpha=a;g.drawImage(R.domElement,0,0)}
let out=o;if(q.get('g')==='1'){const[c2,g2]=canvas(W,H);g2.filter='grayscale(1)';g2.drawImage(o,0,0);out=c2}
document.body.append(out);window.done=1;
