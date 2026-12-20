// Les matières de la magie v2. Chaque élément a SA couleur et SA texture, quel que soit le joueur.
// Technique : volumes toon déformés par du bruit, animés à 12 images/s, et qui se rongent au lieu de devenir transparents.
import {T,V} from '../src/kit.js';
export const cl=(x,a=0,b=1)=>Math.min(b,Math.max(a,x)),ph=(t,a,b)=>cl((t-a)/(b-a)),out=(x,n=3)=>1-(1-cl(x))**n,mix=(a,b,t)=>a+(b-a)*t,TAU=Math.PI*2;
export const rn=s=>{const x=Math.sin(s*127.1+11.7)*43758.5453;return x-Math.floor(x)};
// coeur, chaud, moyen, sombre, profond ; le nombre = intensité (au-dessus de 1, ça éclaire)
export const PAL={
fire:{nom:'Feu',c:[['#FFF1B8',1.75],['#FFB72E',1.3],['#FF6A14',1.08],['#CF2F1C',1],['#4A1D2C',1]],light:'#FF6A18'},
ice:{nom:'Glace',c:[['#FFFFFF',1.35],['#CDF5FF',1.05],['#78D2F4',1],['#3A8FDB',1],['#274C9C',1]],light:'#3C9CFF'},
shock:{nom:'Foudre',c:[['#FFFFFF',2.1],['#E3C4FF',1.5],['#A050FF',1.25],['#5A2BD0',1],['#26155C',1]],light:'#7A2CFF'},
air:{nom:'Magie pure',c:[['#FFFFFF',1.4],['#D2FFDC',1.1],['#5FE0AE',1],['#1E9C88',1],['#1B5D6C',1]],light:'#1FD68E'}};
export const G={tq:{value:0},res:{value:new T.Vector2(960,600)}};
const NOISE=`float h3(vec3 p){p=fract(p*.3183099+.1);p*=17.;return fract(p.x*p.y*p.z*(p.x+p.y+p.z));}
float n3(vec3 x){vec3 i=floor(x),f=fract(x);f=f*f*(3.-2.*f);return mix(mix(mix(h3(i),h3(i+vec3(1,0,0)),f.x),mix(h3(i+vec3(0,1,0)),h3(i+vec3(1,1,0)),f.x),f.y),mix(mix(h3(i+vec3(0,0,1)),h3(i+vec3(1,0,1)),f.x),mix(h3(i+vec3(0,1,1)),h3(i+vec3(1,1,1)),f.x),f.y),f.z);}
float fb(vec3 p){return n3(p)*.55+n3(p*2.03+3.1)*.29+n3(p*4.1+7.7)*.16;}
`,RAMP=`uniform vec3 c0,c1,c2,c3,c4;uniform float tq;
vec3 ramp(float x){float w=.018;vec3 c=c4;c=mix(c,c3,smoothstep(.2-w,.2+w,x));c=mix(c,c2,smoothstep(.45-w,.45+w,x));c=mix(c,c1,smoothstep(.72-w,.72+w,x));return mix(c,c0,smoothstep(1.1-w,1.1+w,x));}
`,END='\n#include <colorspace_fragment>\n';
const uni=el=>{const u={tq:G.tq,res:G.res};PAL[el].c.forEach(([h,k],i)=>u['c'+i]={value:new T.Color(h).multiplyScalar(k)});return u};
const cache={};const mat=(k,el,f)=>cache[k+el]||(cache[k+el]=f());
// --- volumes : boules qui bouillonnent, langues quand stretch > 0
const ICO=new T.IcosahedronGeometry(1,9);
const vol=(el,mist)=>mat('v'+mist,el,()=>new T.ShaderMaterial({uniforms:uni(el),transparent:mist,depthWrite:!mist,vertexShader:NOISE+`uniform float tq;attribute vec4 iP;attribute vec4 iA;attribute vec3 iD;varying vec3 vN,vO;varying vec4 vA;varying vec4 vC;varying float vK;float vD;
 vec3 ps(vec3 u){vec3 w=u*1.25+iA.z*7.3+vec3(0.,-tq*1.7,tq*.5);float b1=abs(n3(w*1.15)-.5)*2.,b2=abs(n3(w*2.3+3.)-.5)*2.;vD=sqrt(b1)*.68+sqrt(b2)*.32;float d=mix(vD*.95-.5,n3(w)*.72+n3(w*2.1+3.)*.28-.5,smoothstep(.25,.6,iA.w));float k=max(dot(u,iD),0.);vec3 q=u*(1.+d*.95);vec3 al=iD*dot(q,iD),pe=q-al;pe*=mix(1.,1.-.8*k,min(iA.w,1.));al+=iD*k*k*iA.w;vec3 wb=vec3(n3(vec3(k*1.6-tq*2.2,iA.z*3.,1.)),.5,n3(vec3(k*1.6-tq*2.2,iA.z*3.,7.)))-.5;return al+pe+wb*k*k*min(iA.w,1.6)*1.5;}
 void main(){vec3 u=normalize(position),a=normalize(abs(u.y)<.9?cross(u,vec3(0,1,0)):cross(u,vec3(1,0,0))),b=cross(u,a);vec3 p=ps(u);vK=mix(vD,.6,smoothstep(.25,.6,iA.w));vec3 n=cross(ps(normalize(u+a*.09))-p,ps(normalize(u+b*.09))-p);if(dot(n,u)<0.)n=-n;vN=normalize(normalMatrix*n);vO=p;vA=iA;vec4 m=modelViewMatrix*vec4(iP.xyz+p*iP.w,1.);vC=projectionMatrix*modelViewMatrix*vec4(iP.xyz,1.);gl_Position=projectionMatrix*m;}`,
 fragmentShader:NOISE+RAMP+`uniform vec2 res;varying vec3 vN,vO;varying vec4 vA;varying vec4 vC;varying float vK;
 void main(){vec3 n=normalize(vN);float f=n.z,L=dot(n,normalize(vec3(-.45,.8,.35)));vec2 sc=(gl_FragCoord.xy-(vC.xy/vC.w*.5+.5)*res)/res.y;
  float e=fb(vec3(sc*17.,vA.z*9.));if(e<vA.x*.86+.02)discard;vec3 qn=vO*vec3(2.3,.85,2.3)+vA.z*5.+vec3(0.,-tq*2.6,0.);float nz=fb(qn+vec3(n3(qn*1.3+9.),0.,n3(qn*1.3+4.))*1.1),br=n3(vec3(sc*vec2(60.,22.),vA.z*3.+floor(tq*6.)));
  float x=vA.y*.95+(f-.62)*.5+(nz-.5)*mix(.28,.75,smoothstep(.25,.6,vA.w))+(br-.5)*.10;${mist?'x+=L*.22;':'x+=min(0.,L)*.14;'}vec3 c=ramp(x);
  ${mist?'':'float sm=smoothstep(.42,.2,vA.y);float l2=L*.8+(vK-.55)*1.1;vec3 s=c4*(l2>.5?2.3:l2>.12?1.5:.85);c=mix(c,s,sm);if(vK<.36&&vA.y>.12)c=vK<.2+.1*vA.y?c1:c2;'}
  if(e<vA.x*.86+.09&&vA.y>.25)c=mix(c,c1,.85);
  gl_FragColor=vec4(c,${mist?'clamp(.62*smoothstep(0.,.5,f+.12)*(1.-vA.x*.6),0.,1.)':'1.'});${END}}`}));
// --- rubans : 0 éclair, 1 tranche de lame, 2 filet de vent
const rib=el=>mat('r',el,()=>new T.ShaderMaterial({uniforms:uni(el),side:T.DoubleSide,vertexShader:'attribute vec4 a;attribute vec2 b;varying vec4 q;varying vec2 k;void main(){q=a;k=b;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
 fragmentShader:NOISE+RAMP+`varying vec4 q;varying vec2 k;void main(){float u=q.x,v=q.y,age=q.z,sd=q.w,w=abs(v);vec3 c;
 if(k.x<.5){c=w<.36?c0:w<.66?c1:c2;if(fb(vec3(u*9.,v*1.4,sd*7.+tq))<age*.9)discard;}
 else if(k.x<1.5){float n=fb(vec3(u*k.y*1.1-tq*2.4,v*2.1,sd*5.)),n2=fb(vec3(u*k.y*3.2-tq*4.,v*4.5,sd*3.+4.));float x=.34+(v*.5+.5)*.66+(n-.5)*.95+(n2-.5)*.4-(1.-u)*.28-age*1.05;x*=1.-smoothstep(.86,1.,w)*.25;if(x<.2)discard;c=ramp(x);}
 else if(k.x>2.5){float A=u*6.2832;vec3 Q=vec3(cos(A)*2.6,sin(A)*2.6,sd*4.);float n=fb(Q+vec3(0.,0.,tq*1.5)),n2=fb(vec3(Q.xy*3.2,v*.8+sd));float o=v*.5+.5;float x=.1+o*1.05+(n-.5)*.7+(n2-.5)*.75-age*1.25;if(x<.36)discard;c=ramp(x*.95+.1);}
 else{float n=fb(vec3(u*k.y*.8-tq*2.2,v*3.2,sd*5.));float x=.42+(1.-w)*.62+(n-.5)*1.2-age*1.1-(1.-u)*.3;if(x<.24||n<.28+.2*w)discard;c=ramp(x);}
 gl_FragColor=vec4(c,1.);${END}}`}));
const horn=el=>mat('h',el,()=>new T.ShaderMaterial({uniforms:uni(el),side:T.DoubleSide,vertexShader:'attribute vec4 a;attribute vec2 b;varying vec4 q;varying vec2 k;varying vec3 n;void main(){q=a;k=b;n=normalMatrix*normal;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
 fragmentShader:NOISE+RAMP+`varying vec4 q;varying vec2 k;varying vec3 n;void main(){float u=q.x,f=abs(normalize(n).z),A=q.y*6.2832;vec3 Q=vec3(cos(A)*.8,u*k.y*.9-tq*2.6,sin(A)*.8)+q.w*7.;float no=fb(Q+vec3(n3(Q*1.4+3.))*.8);
 float er=fb(vec3(cos(A)*1.1,u*k.y*1.7-tq*1.5,sin(A)*1.1)+q.w*3.);if(er<q.z*1.05-.12+smoothstep(.75,1.,u)*.12)discard;float x=k.x+(f-.6)*.55+(no-.5)*.8-u*.42;vec3 c=ramp(max(x,.22));if(er<q.z*1.05-.03)c=c1;gl_FragColor=vec4(c,1.);${END}}`}));
// --- cristaux à facettes peintes
const cry=el=>mat('c',el,()=>new T.ShaderMaterial({uniforms:uni(el),side:T.DoubleSide,vertexShader:'attribute vec4 a;varying vec4 q;varying vec3 n,p;void main(){q=a;n=normalMatrix*normal;p=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
 fragmentShader:NOISE+RAMP+`varying vec4 q;varying vec3 n,p;void main(){vec3 m=normalize(n);if(m.z<0.)m=-m;float L=dot(m,normalize(vec3(-.55,.75,.35)));float st=n3(vec3(q.y*3.+q.w*9.,q.x*2.2+q.y*1.5,q.w*4.)),x=.16+q.x*.42+L*.36+(st-.5)*.42;float ed=min(q.y,1.-q.y);if(ed<.075&&q.x>.06)x+=.34;if(abs(fract(q.x*1.3+q.y*.55+q.w*3.)-.5)<.035)x+=.3;if(fb(p*5.+q.w*3.)<q.z*.95)discard;gl_FragColor=vec4(ramp(x)*(q.x>.55?1.12:1.),1.);${END}}`}));
// --- sol : brûlé, givré, foudroyé, balayé. a = (u, v, bande?, graine), b = (âge, force)
const DEC={fire:`float cr=abs(fb(vec3(P*1.5,S))-.5);c=mix(c4*.42,c4*.75,step(.5,fb(vec3(P*2.4,S+3.))));al=.88;float g=(1.-A)*1.1-A*.4;if(cr<.018+.03*g)c=mix(c3,c1,step(cr,.006+.018*g))*(.5+.8*(1.-A));if(x<.085*(1.-A))c=x<.045?c1:c2;`,
 ice:`float cr=abs(fb(vec3(P*1.9,S))-.5),c2r=abs(n3(vec3(P*5.2+fb(vec3(P*3.,1.))*1.5,S+2.))-.5);c=mix(mix(c2,c3,.45),c2,step(.47,fb(vec3(P*1.3,S+5.))));al=.86;if(cr<.016)c=c0;else if(c2r<.035)c=mix(c,c0,.55);if(x<.05)c=c0;else if(x<.13)c=c1;`,
 shock:`float cr=abs(fb(vec3(P*1.25,S+floor(tq*8.)*.6*(1.-step(.5,A))))-.5);c=c4;al=.62*smoothstep(0.,.22,x);if(cr<.028*(1.-A)){c=cr<.011?c0:c2;al=1.;}if(x<.06&&A<.5){c=c2;al=1.;}`,
 air:`float sw=fract(length(P-O)*1.5+atan(P.y-O.y,P.x-O.x)/6.2832*2.-tq*1.2+fb(vec3(P,S))*.6);c=c3;al=.34;if(sw<.2){c=c2;al=.9;}if(sw<.07)c=c0;if(x<.11){c=x<.05?c1:c3;al=.95;}`};
const dec=el=>mat('d',el,()=>new T.ShaderMaterial({uniforms:uni(el),side:T.DoubleSide,transparent:true,depthWrite:false,polygonOffset:true,polygonOffsetFactor:-3,polygonOffsetUnits:-6,vertexShader:'attribute vec4 a;attribute vec4 b;varying vec4 q,r;varying vec2 P;void main(){q=a;r=b;P=position.xz;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
 fragmentShader:NOISE+RAMP+`varying vec4 q,r;varying vec2 P;void main(){float S=q.w,A=r.x;vec2 O=r.zw;float d=q.z<.5?1.-length(q.xy):min(1.-abs(q.y),min(q.x,1.-q.x)*r.y);if(q.z>.5){float e=min(q.x,1.-q.x)*r.y;d=e<1.?1.-length(vec2(1.-e,q.y)):1.-abs(q.y);}float x=d+(fb(vec3(P*1.9,S))-.5)*(q.z<.5?.34:.6)-.02;if(x<0.)discard;if(fb(vec3(P*3.1,S+8.))<(A-.35)*1.45)discard;vec3 c;float al=1.;${DEC[el]}gl_FragColor=vec4(c,al);${END}}`}));
// --- un lanceur : on empile des formes, puis flush() en fait des meshes
export class Fx{
 constructor(el){this.el=el;this.g=new T.Group()}
 begin(t){this.t=t;this.s=t*2;this.f=Math.floor(t*24+.01);this.k=Math.floor(this.f/2);for(const o of[...this.g.children]){this.g.remove(o);o.geometry.dispose()}this.V=[[],[]];this.R={p:[],a:[],b:[],i:[]};this.C={p:[],a:[]};this.H={p:[],n:[],a:[],b:[],i:[]};this.D={p:[],a:[],b:[],i:[]};this.light={p:V(0,1,0),i:0}}
 // âge 0 à 1 : il se ronge ; heat 0 à 1 : de la fumée au cœur
 puff(p,r,age,heat,seed,d=V(0,1,0),st=0,mist=0){if(age>=1||r<.01)return;this.V[mist].push([p,r,Math.max(0,age),heat,seed,d.lengthSq()?d.clone().normalize():V(0,1,0),st])}
 // ruban : P points, w(s) demi-largeur ; N normale fixe (sinon face caméra)
 ribbon(P,w,kind,{age=0,seed=0,N=null,n=0,off=0}={}){const R=this.R,o=R.p.length/3,m=P.length;let L=0;for(let i=1;i<m;i++)L+=P[i].distanceTo(P[i-1]);for(let i=0;i<m;i++){const tg=P[Math.min(m-1,i+1)].clone().sub(P[Math.max(0,i-1)]).normalize(),sd=tg.clone().cross(N||this.cam).normalize(),u=i/(m-1),h=w(u);for(const v of[-1,1]){const q=P[i].clone().addScaledVector(sd,v*h+off);R.p.push(q.x,q.y,q.z);R.a.push(u,v,age,seed);R.b.push(kind,n||L*2.2)}if(i){const k=o+i*2;R.i.push(k-2,k-1,k,k-1,k+1,k)}}}
 // langue pointue le long de P ; w(s) rayon, heat chaleur, age la ronge
 horn(P,w,heat,age,seed){if(age>=1)return;const H=this.H,o=H.p.length/3,m=P.length,k=8;let L=0;for(let i=1;i<m;i++)L+=P[i].distanceTo(P[i-1]);let x=V(0,1,0);for(let i=0;i<m;i++){const t=P[Math.min(m-1,i+1)].clone().sub(P[Math.max(0,i-1)]).normalize();x=x.clone().addScaledVector(t,-x.dot(t));if(x.lengthSq()<1e-4)x=V(1,0,0);x.normalize();const y=t.clone().cross(x),u=i/(m-1),r=w(u);for(let j=0;j<=k;j++){const a=j/k*TAU,n=x.clone().multiplyScalar(Math.cos(a)).addScaledVector(y,Math.sin(a)),p=P[i].clone().addScaledVector(n,r);H.p.push(p.x,p.y,p.z);H.n.push(n.x,n.y,n.z);H.a.push(u,j/k,age,seed);H.b.push(heat,L*1.6);if(i&&j){const c=o+i*(k+1)+j;H.i.push(c-k-2,c-k-1,c-1,c-k-1,c,c-1)}}}}
 // étoile d'impact face caméra : n pointes inégales, lisible en 2 images
 star(o,R,w,n,seed){const X=V(0,1,0).cross(this.cam).normalize(),Y=this.cam.clone().cross(X),c=o.clone().addScaledVector(this.cam,.6);for(let i=0;i<n;i++){const a=(i+.35*(rn(seed+i)-.5))/n*TAU+seed,l=R*(i%2?.45:.8+.5*rn(seed+i*3)),d=X.clone().multiplyScalar(Math.cos(a)).addScaledVector(Y,Math.sin(a));this.ribbon([c.clone().addScaledVector(d,-w*.3),c.clone().addScaledVector(d,l*.3),c.clone().addScaledVector(d,l)],u=>w*(1-u)**.8,0,{seed:i})}}
 // éclair : branches = nombre de fourches
 bolt(a,b,w,amp,seed,{br=0,age=0,n=9}={}){const s=seed*17+this.k*5.3,d=b.clone().sub(a),P=[];const x=V(0,1,0).cross(d).lengthSq()>.01?V(0,1,0).cross(d).normalize():V(1,0,0),y=d.clone().normalize().cross(x);for(let i=0;i<=n;i++){const u=i/n,e=i&&i<n?amp*Math.sin(Math.PI*u)**.4:0;P.push(a.clone().addScaledVector(d,u+(i&&i<n?(rn(s+i*3.1)-.5)*.6/n:0)).addScaledVector(x,(rn(s+i)-.5)*2*e).addScaledVector(y,(rn(s+i+40)-.5)*2*e))}
  for(let i=0;i<n;i++){const A=P[i],B=P[i+1],q=B.clone().sub(A).multiplyScalar(.04);this.ribbon([A.clone().sub(q),B.clone().add(q)],()=>w*(1-.45*i/n),0,{age,seed:seed+i})}
  for(let i=0;i<br;i++){const j=1+Math.floor(rn(s+i*7)*(n-2)),q=P[j],l=d.length()*(.18+.22*rn(s+i+9));const e=d.clone().normalize().multiplyScalar(.6).add(V(rn(s+i+1)-.5,rn(s+i+2)-.5,rn(s+i+3)-.5).multiplyScalar(2)).normalize().multiplyScalar(l);this.bolt(q,q.clone().add(e),w*.5,amp*.5,seed+i+3,{age,n:4})}return P}
 spark(p,v,w,l){const d=v.clone().normalize();this.ribbon([p.clone().addScaledVector(d,-l),p.clone().addScaledVector(d,-l*.3),p],u=>w*(u<.6?u/.6:1-(u-.6)/.4*.9),0,{})}
 shard(p,d,l,r,seed,age=0){if(l<.03)return;d=d.clone().normalize();const C=this.C,x=(Math.abs(d.y)<.95?V(0,1,0):V(1,0,0)).cross(d).normalize(),y=d.clone().cross(x),m=5,R=(j,s,k)=>{const a=(j%m)/m*TAU+seed*3,q=r*k*(.75+.5*rn(seed*9+j%m));return p.clone().addScaledVector(d,s*l).addScaledVector(x,Math.cos(a)*q).addScaledVector(y,Math.sin(a)*q*.8)};const s1=.62+.14*rn(seed+2);
  const tr=(A,B,E,a,b,c)=>{for(const[q,[u,v]]of[[A,a],[B,b],[E,c]]){C.p.push(q.x,q.y,q.z);C.a.push(u,v,age,seed)}},tip=p.clone().addScaledVector(d,l).addScaledVector(x,(rn(seed+5)-.5)*r*.6),bt=p.clone().addScaledVector(d,-l*.12);
  for(let j=0;j<m;j++){const a=R(j,0,.72),b=R(j+1,0,.72),c=R(j,s1-.1*rn(seed+j%m),1),e=R(j+1,s1-.1*rn(seed+(j+1)%m),1);tr(a,b,c,[0,0],[0,1],[s1,0]);tr(b,e,c,[0,1],[s1,1],[s1,0]);tr(c,e,tip,[s1,0],[s1,1],[1,.5]);tr(b,a,bt,[0,1],[0,0],[0,.5])}}
 disc(o,r,age,seed=1){if(r<.03||age>=1)return;const D=this.D,k=D.p.length/3;for(const[x,y]of[[-1,-1],[1,-1],[-1,1],[1,1]]){D.p.push(o.x+x*r*1.2,.02,o.z+y*r*1.2);D.a.push(x*1.2,y*1.2,0,seed);D.b.push(age,0,o.x,o.z)}D.i.push(k,k+1,k+2,k+1,k+3,k+2)}
 strip(P,w,age,seed=1){if(age>=1)return;const D=this.D,o=D.p.length/3,m=P.length;let L=0;for(let i=1;i<m;i++)L+=P[i].distanceTo(P[i-1]);if(L<.1)return;for(let i=0;i<m;i++){const g=P[Math.min(m-1,i+1)].clone().sub(P[Math.max(0,i-1)]).setY(0).normalize(),u=i/(m-1);for(const v of[-1,1]){D.p.push(P[i].x+g.z*w*v*1.2,.018,P[i].z-g.x*w*v*1.2);D.a.push(u,v*1.2,1,seed);D.b.push(age,L/w,0,0)}if(i){const k=o+i*2;D.i.push(k-2,k-1,k,k-1,k+1,k)}}}
 glow(p,i){this.light={p,i}}
 flush(){const at=(g,n,a,k)=>g.setAttribute(n,new T.Float32BufferAttribute(a,k)),put=(g,m,o)=>{const x=new T.Mesh(g,m);x.frustumCulled=false;x.renderOrder=o;this.g.add(x)};
  this.V.forEach((L,mi)=>{if(!L.length)return;if(mi)L.sort((a,b)=>a[0].dot(this.cam)-b[0].dot(this.cam));const g=new T.InstancedBufferGeometry();g.setAttribute('position',ICO.attributes.position);g.instanceCount=L.length;const I=(n,f,k)=>g.setAttribute(n,new T.InstancedBufferAttribute(new Float32Array(L.flatMap(f)),k));I('iP',v=>[v[0].x,v[0].y,v[0].z,v[1]],4);I('iA',v=>[v[2],v[3],v[4],v[6]],4);I('iD',v=>[v[5].x,v[5].y,v[5].z],3);put(g,vol(this.el,!!mi),mi?6:3)});
  const R=this.R;if(R.p.length){const g=new T.BufferGeometry();at(g,'position',R.p,3);at(g,'a',R.a,4);at(g,'b',R.b,2);g.setIndex(R.i);put(g,rib(this.el),4)}
  const H=this.H;if(H.p.length){const g=new T.BufferGeometry();at(g,'position',H.p,3);at(g,'normal',H.n,3);at(g,'a',H.a,4);at(g,'b',H.b,2);g.setIndex(H.i);put(g,horn(this.el),3)}
  const C=this.C;if(C.p.length){const g=new T.BufferGeometry();at(g,'position',C.p,3);at(g,'a',C.a,4);g.computeVertexNormals();put(g,cry(this.el),2)}
  const D=this.D;if(D.p.length){const g=new T.BufferGeometry();at(g,'position',D.p,3);at(g,'a',D.a,4);at(g,'b',D.b,4);g.setIndex(D.i);put(g,dec(this.el),1)}}
}
export {T,V};
