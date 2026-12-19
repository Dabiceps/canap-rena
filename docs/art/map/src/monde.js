// Moteur des planches v2 : une map = une vraie grille de blocs de 1 m. La casse enlève des blocs, puis on remaille.
// La surface est lissée et peinte en coordonnées monde, pour ne pas sentir les cubes. Les lieux sont dans lieux.js.
import {T,V,U} from './kit.js';
export {T,V};
export const q=new URLSearchParams(location.search),W=+q.get('w')||1920,H=+q.get('h')||1080,d=q.get('d')||'dragon',mode=q.get('m')||'avant',AP=mode==='apres',RAW=mode==='blocs';
export const COL=['#D8403A','#2F7FE0','#F2B91E','#2FB58A'];
let sd=91;
export const rnd=()=>(sd=(sd*16807)%2147483647)/2147483647,rr=(a,b)=>a+(b-a)*rnd(),pick=a=>a[Math.floor(rnd()*a.length)];
export const L=(a,b,t)=>a+(b-a)*t,cl=(x,a=0,b=1)=>Math.max(a,Math.min(b,x)),C=c=>new T.Color(c),mixc=(a,b,t)=>'#'+C(a).lerp(C(b),t).getHexString();
const h3=(x,y,z)=>{const s=Math.sin(x*12.99+y*78.23+z*37.7)*43758.5;return s-Math.floor(s)};
export const n3=(x,y,z)=>{const i=Math.floor(x),j=Math.floor(y),k=Math.floor(z);let f=x-i,g=y-j,h=z-k;f=f*f*(3-2*f);g=g*g*(3-2*g);h=h*h*(3-2*h);return L(L(L(h3(i,j,k),h3(i+1,j,k),f),L(h3(i,j+1,k),h3(i+1,j+1,k),f),g),L(L(h3(i,j,k+1),h3(i+1,j,k+1),f),L(h3(i,j+1,k+1),h3(i+1,j+1,k+1),f),g),h)};

// ---------- scène et lumière
export const S=new T.Scene();
const R=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true});R.setSize(W,H);R.shadowMap.enabled=true;R.shadowMap.type=T.PCFSoftShadowMap;U.res.value.set(W,H);U.px.value=1.2;
export function light(A){S.background=C(A.vide);const k=new T.DirectionalLight(A.cle,A.ki);k.castShadow=true;k.shadow.mapSize.set(4096,4096);k.shadow.bias=-.0007;k.shadow.normalBias=.04;k.shadow.radius=2.5;Object.assign(k.shadow.camera,{left:-31,right:31,top:31,bottom:-31,far:120});
 const a=A.az*Math.PI/180,e=A.el*Math.PI/180;k.position.set(Math.sin(a)*Math.cos(e)*60,Math.sin(e)*60,Math.cos(a)*Math.cos(e)*60);S.add(k,k.target,new T.HemisphereLight(A.ciel,A.sol,A.hi))}

// ---------- matière peinte. pat : 0 rien, 1 briques, 2 dalles irrégulières, 3 strates, 4 herbe, 5 alvéoles, 6 planches
const GL='varying vec3 wp,wn;float h3(vec3 p){return fract(sin(dot(p,vec3(12.99,78.23,37.7)))*43758.5);}float n3(vec3 p){vec3 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(mix(h3(i),h3(i+vec3(1,0,0)),f.x),mix(h3(i+vec3(0,1,0)),h3(i+vec3(1,1,0)),f.x),f.y),mix(mix(h3(i+vec3(0,0,1)),h3(i+vec3(1,0,1)),f.x),mix(h3(i+vec3(0,1,1)),h3(i+vec3(1,1,1)),f.x),f.y),f.z);}\n';
const UV='vec2 u=abs(n.y)>.6?wp.xz:(abs(n.x)>abs(n.z)?wp.zy:wp.xy);';
const PAT=['',
`{${UV}u+=(n3(wp*2.)-.5)*.07;float r=floor(u.y/.34);u.x+=r*.37+h3(vec3(r,1.,2.))*.4;vec2 c=vec2(u.x/.72,u.y/.34),f=fract(c);float id=h3(vec3(floor(c),3.));float e=min(min(f.x,1.-f.x)*.72,min(f.y,1.-f.y)*.34);k*=.84+.3*id;k*=mix(.68,1.,smoothstep(.012,.04,e));}`,
`if(n.y>.5){vec2 u=wp.xz*.82+(n3(wp*1.3)-.5)*.3;vec2 g=floor(u),f=fract(u);float a=9.,b=9.;float id=0.;for(int j=-1;j<2;j++)for(int i=-1;i<2;i++){vec2 o=vec2(float(i),float(j));vec2 p=o+.5+.42*(vec2(h3(vec3(g+o,1.)),h3(vec3(g+o,5.)))*2.-1.)-f;float l=dot(p,p);if(l<a){b=a;a=l;id=h3(vec3(g+o,9.));}else if(l<b)b=l;}float e=sqrt(b)-sqrt(a);k*=.9+.18*id;k*=mix(.74,1.,smoothstep(.03,.09,e));}`,
`{float y=wp.y*3.2+n3(wp*.8)*1.6;float b=n3(vec3(wp.x*.35,y,wp.z*.35));k*=.8+.42*smoothstep(.3,.7,b);k*=.94+.12*step(.5,fract(y*.5));}`,
`{float a=n3(wp*vec3(1.1,.2,1.1));float b=n3(vec3(wp.x*7.+n3(wp*2.)*3.,wp.y*2.,wp.z*3.));k*=.84+.3*smoothstep(.3,.7,a);k*=.9+.22*step(.58,b);}`,
`{${UV}u/=.62;vec2 R=vec2(1.,1.732),A=mod(u,R)-R*.5,B=mod(u-R*.5,R)-R*.5;vec2 g=dot(A,A)<dot(B,B)?A:B;vec2 id=u-g;vec2 q=abs(g);float e=.5-max(dot(q,normalize(R)),q.x);k*=.88+.22*h3(vec3(floor(id*3.+.5),2.));k*=mix(.72,1.,smoothstep(.03,.1,e));}`,
`{${UV}float r=floor(u.y/.3),f=fract(u.y/.3);k*=.84+.28*h3(vec3(r,floor(u.x/1.7+h3(vec3(r,2.,2.))),1.));k*=mix(.66,1.,smoothstep(.03,.1,min(f,1.-f)));}`];
// lecture de la hauteur, tirée de la grille : hm = hauteur de chaque case, lv = [bas, haut] de la map
const HM={hm:{value:null},lv:{value:new T.Vector4(0,3,1,0)}};
export function relief([a,b,f=1]){const t=new Float32Array(NX*NZ);for(let z=0;z<NZ;z++)for(let x=0;x<NX;x++)t[x+NX*z]=top(x+X0,z+Z0);const x=new T.DataTexture(t,NX,NZ,T.RedFormat,T.FloatType);x.needsUpdate=true;HM.hm.value=x;HM.lv.value.set(a,b,f,0)}
const RL=`{float lt=clamp((wp.y-lv.x)/(lv.y-lv.x),0.,1.);vec2 P=wp.xz+(vec2(n3(wp*2.2),n3(wp*2.2+9.))-.5)*.22;float own=H(wp.xz-n.xz*.3);
 if(n.y>.62){diffuseColor.rgb*=mix(vec3(1.),mix(vec3(.78,.77,.85),vec3(1.12,1.09,1.02),lt),lv.z);if(abs(own-wp.y)<.5){float ao=0.,lip=0.;for(int i=0;i<8;i++){float g=float(i)*.7854;vec2 o=vec2(cos(g),sin(g));ao+=step(wp.y+.6,H(P+o*.32))*.6+step(wp.y+.6,H(P+o*.75))*.4;lip=max(lip,step(H(P+o*.2),wp.y-.6));}
 diffuseColor.rgb*=1.-.42*min(ao/3.2,1.);diffuseColor.rgb=mix(diffuseColor.rgb,diffuseColor.rgb*1.25+vec3(.16,.15,.12),lip*.85);}}
 else if(n.y<.45){float ft=H(wp.xz+normalize(n.xz+1e-4)*.7);diffuseColor.rgb*=mix(vec3(1.),vec3(.6,.6,.7),lv.z)*(ft>-50.?mix(.62,1.,smoothstep(0.,1.1,wp.y-ft)):1.);}}`;
export function mat(c,{pat=0,edge='#fff3da',ea=.3,amt=.3,em=0,st=[3,7,3],re=true}={}){const m=new T.MeshLambertMaterial({color:c,side:T.DoubleSide}),E=C(edge);
 m.onBeforeCompile=s=>{if(re)Object.assign(s.uniforms,HM);s.vertexShader='varying vec3 wp,wn;\n'+s.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n wp=(modelMatrix*vec4(position,1.)).xyz;wn=mat3(modelMatrix)*normal;');
 s.fragmentShader=GL+`uniform sampler2D hm;uniform vec4 lv;float H(vec2 p){return texture2D(hm,(p-vec2(${X0}.,${Z0}.))/vec2(${NX}.,${NZ}.)).r;}\n`+s.fragmentShader.replace('#include <color_fragment>',`#include <color_fragment>
 vec3 n=normalize(wn);float k=1.;float b1=n3(wp*vec3(${st.map(x=>x.toFixed(2))})+n3(wp*1.7)*2.),b2=n3(wp.zyx*vec3(${st.map(x=>(x*2.6).toFixed(2))})+7.),b3=n3(wp*.4+3.);k+=(smoothstep(.3,.7,b1)*.5+smoothstep(.35,.65,b2)*.25+b3*.6-.68)*${amt.toFixed(2)};${PAT[pat]}
 diffuseColor.rgb*=k;diffuseColor.rgb*=mix(vec3(1.),vec3(1.07,.98,.88),smoothstep(.45,.7,b3)*.5);
 vec3 an=abs(n);float ed=smoothstep(.1,.28,1.-max(an.x,max(an.y,an.z)))*step(.35,n3(wp*4.)*.6+.35)*step(-.2,n.y);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(${E.r.toFixed(3)},${E.g.toFixed(3)},${E.b.toFixed(3)}),ed*${ea.toFixed(2)});${re?RL:''}`)
 .replace('#include <opaque_fragment>',`outgoingLight+=diffuseColor.rgb*${em.toFixed(2)};\n#include <opaque_fragment>`)};m.customProgramCacheKey=()=>[pat,edge,ea,amt,em,st,re].join();return m}
export const basic=(c,o)=>new T.MeshBasicMaterial({color:c,side:T.DoubleSide,...o});
const glows=new Set();export const lum=c=>{const m=basic(c);glows.add(m);return m};
export const add=(g,m,p,r,s=true)=>{const o=new T.Mesh(g,m);if(p)o.position.set(...p);if(r)o.rotation.set(...r);o.castShadow=o.receiveShadow=s;S.add(o);return o};

// ---------- la grille
const X0=-34,Y0=-12,Z0=-34,NX=68,NY=24,NZ=68,G=new Uint8Array(NX*NY*NZ),I=(x,y,z)=>(x-X0)+NX*((y-Y0)+NY*(z-Z0)),inn=(x,y,z)=>x>=X0&&x<X0+NX&&y>=Y0&&y<Y0+NY&&z>=Z0&&z<Z0+NZ;
export const get=(x,y,z)=>inn(x,y,z)?G[I(x,y,z)]:0,TY=[null],type=o=>TY.push(o)-1; // {m, top (matière du dessus), hard (bâti), fix (incassable), raw}
export const set=(x,y,z,t)=>{if(inn(x,y,z))G[I(x,y,z)]=t};
export const box=(x0,x1,y0,y1,z0,z1,t)=>{for(let y=y0;y<=y1;y++)for(let z=z0;z<=z1;z++)for(let x=x0;x<=x1;x++)set(x,y,z,typeof t==='function'?t(x,y,z):t)};
export const each=f=>{for(let z=Z0;z<Z0+NZ;z++)for(let x=X0;x<X0+NX;x++)f(x,z,x+.5,z+.5)};
export const top=(X,Z)=>{const x=Math.floor(X),z=Math.floor(Z);for(let y=Y0+NY-1;y>=Y0;y--)if(get(x,y,z))return y+1;return-99};
const holes=[];
export function boom(X,Y,Z,r){const out=[];for(let y=Math.floor(Y-r);y<=Y+r;y++)for(let z=Math.floor(Z-r);z<=Z+r;z++)for(let x=Math.floor(X-r);x<=X+r;x++){const t=get(x,y,z);if(!t||TY[t].fix)continue;if(Math.hypot(x+.5-X,y+.5-Y,z+.5-Z)<r+(h3(x,y,z)-.5)*.7){set(x,y,z,0);out.push([x+.5,y+.5,z+.5,t])}}holes.push({X,Y,Z,r,out})}

// seul le plus gros morceau tient ; tout ce qui n'y est plus relié tombe
export function fall(){const id=new Int32Array(G.length),size=[0];for(let s0=0;s0<G.length;s0++){if(!G[s0]||id[s0])continue;const k=size.length,st=[s0];size.push(0);id[s0]=k;while(st.length){const i=st.pop(),x=i%NX+X0,y=Math.floor(i/NX)%NY+Y0,z=Math.floor(i/NX/NY)+Z0;size[k]++;for(const[a,b,c]of[[1,0,0],[-1,0,0],[0,1,0],[0,-1,0],[0,0,1],[0,0,-1]]){if(!get(x+a,y+b,z+c))continue;const j=I(x+a,y+b,z+c);if(!id[j]){id[j]=k;st.push(j)}}}}
 const big=size.indexOf(Math.max(...size));let n=0;for(let i=0;i<G.length;i++)if(G[i]&&id[i]!==big){G[i]=0;n++}return n}

// ---------- maillage lissé (surface nets) : net pour le bâti, mou pour la terre et l'argile
export function surface(hard){const ok=t=>t>0&&!!TY[t].hard===hard;if(!G.some(ok))return;
 const n=hard?5:4,s=1/n,nx=NX*n+1,ny=NY*n+1,nz=NZ*n+1,K=hard?3.2:1.15,NA=hard?.16:.3,f=new Float32Array(nx*ny*nz),O=new Uint8Array(G.length);for(let i=0;i<G.length;i++)O[i]=ok(G[i])?1:0;
 const oc=(i,j,k)=>i<0||j<0||k<0||i>=NX||j>=NY||k>=NZ?0:O[i+NX*(j+NY*k)],w=t=>cl((t-.5)*K+.5);let p=0;
 for(let z=0;z<nz;z++){const c=z*s-.5,k=Math.floor(c),h=w(c-k);for(let y=0;y<ny;y++){const b=y*s-.5,j=Math.floor(b),g=w(b-j);for(let x=0;x<nx;x++){const a=x*s-.5,i=Math.floor(a);
  const v0=oc(i,j,k),v1=oc(i+1,j,k),v2=oc(i,j+1,k),v3=oc(i+1,j+1,k),v4=oc(i,j,k+1),v5=oc(i+1,j,k+1),v6=oc(i,j+1,k+1),v7=oc(i+1,j+1,k+1),sum=v0+v1+v2+v3+v4+v5+v6+v7;
  if(sum===0)f[p++]=.5;else if(sum===8)f[p++]=-.5;else{const u=w(a-i),r=L(L(L(v0,v1,u),L(v2,v3,u),g),L(L(v4,v5,u),L(v6,v7,u),g),h),X=x*s,Y=y*s,Z=z*s;f[p++]=.5-r+(n3(X*.9+3,Y*.9,Z*.9)-.5)*NA+(n3(X*2.3,Y*2.3+5,Z*2.3)-.5)*NA*.5}}}}
 const id=new Int32Array(nx*ny*nz).fill(-1),pos=[],ST=[1,nx,nx*ny],v=new Float32Array(8);
 for(let z=0;z<nz-1;z++)for(let y=0;y<ny-1;y++)for(let x=0;x<nx-1;x++){const c0=x+nx*(y+ny*z);let neg=0;for(let j=0;j<8;j++){v[j]=f[c0+(j&1)+(j>>1&1)*nx+(j>>2)*ST[2]];if(v[j]<0)neg++}if(!neg||neg===8)continue;let a=0,b=0,c=0,e=0;for(let j=0;j<8;j++)for(let ax=0;ax<3;ax++){if(j>>ax&1)continue;const A=v[j],B=v[j|1<<ax];if(A<0===B<0)continue;const t=A/(A-B);a+=(j&1)+(ax===0?t:0);b+=(j>>1&1)+(ax===1?t:0);c+=(j>>2)+(ax===2?t:0);e++}id[c0]=pos.length/3;pos.push(X0+(x+a/e)*s,Y0+(y+b/e)*s,Z0+(z+c/e)*s)}
 const ix=[],Q=[];for(let z=1;z<nz-1;z++)for(let y=1;y<ny-1;y++)for(let x=1;x<nx-1;x++){const c0=x+nx*(y+ny*z),A=f[c0]<0;for(let ax=0;ax<3;ax++){if(A===f[c0+ST[ax]]<0)continue;const u=ST[(ax+1)%3],o=ST[(ax+2)%3],r=[id[c0],id[c0-u],id[c0-u-o],id[c0-o]];if(r.includes(-1))continue;
  let cx=X0+(A?x:x+(ax===0))*s,cy=Y0+(A?y:y+(ax===1))*s,cz=Z0+(A?z:z+(ax===2))*s;if(!hard){const j=k=>(n3(cx*1.7+k,cy*1.7,cz*1.7)-.5)*1.1;cx+=j(0);cz+=j(40)}let best=9,t=0;for(let k=-1;k<2;k++)for(let j=-1;j<2;j++)for(let i=-1;i<2;i++){const a=Math.floor(cx)+i,b=Math.floor(cy)+j,c=Math.floor(cz)+k,g=get(a,b,c);if(!ok(g))continue;const D=Math.max(Math.abs(a+.5-cx),Math.abs(b+.5-cy),Math.abs(c+.5-cz));if(D<best-1e-4){best=D;t=g}}
  if(TY[t]?.jit){const j=k=>(n3(cx*1.3+k,cy*1.3,cz*1.3)-.5)*1.5,u=get(Math.floor(cx-.5*Math.sign(cx-Math.floor(cx)-.5)+j(0)),Math.floor(cy+j(20)),Math.floor(cz+j(40)));if(TY[u]?.jit)t=u}
  Q.push(t);if(A)ix.push(r[0],r[1],r[2],r[0],r[2],r[3]);else ix.push(r[0],r[2],r[1],r[0],r[3],r[2])}}
 const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(pos,3));g.setIndex(ix);g.computeVertexNormals();
 const N=g.attributes.normal,B=new Map(),def=TY.find(o=>o&&!!o.hard===hard);Q.forEach((t,i)=>{const o=t?TY[t]:def,up=(N.getY(ix[i*6])+N.getY(ix[i*6+1])+N.getY(ix[i*6+2]))/3,m=up>.62&&o.top?o.top:o.m;if(!B.has(m))B.set(m,[]);const a=B.get(m);for(let j=0;j<6;j++)a.push(ix[i*6+j])});
 for(const[m,a]of B){const h=new T.BufferGeometry();h.setAttribute('position',g.attributes.position);h.setAttribute('normal',N);h.setIndex(a);add(h,m)}}
// la même grille, sans habillage
export function cubes(){const B={};for(let i=0;i<G.length;i++)if(G[i]){const x=i%NX+X0,y=Math.floor(i/NX)%NY+Y0,z=Math.floor(i/NX/NY)+Z0;if([[1,0,0],[-1,0,0],[0,1,0],[0,-1,0],[0,0,1],[0,0,-1]].every(o=>get(x+o[0],y+o[1],z+o[2])))continue;(B[G[i]]||(B[G[i]]=[])).push([x+.5,y+.5,z+.5])}
 for(const t in B){const m=new T.InstancedMesh(new T.BoxGeometry(.95,.95,.95),new T.MeshLambertMaterial({color:TY[t].raw}),B[t].length);B[t].forEach((p,i)=>m.setMatrixAt(i,new T.Matrix4().setPosition(...p)));m.castShadow=m.receiveShadow=true;S.add(m)}}

// ---------- pièces communes
export function stone(s){const g=new T.SphereGeometry(s,9,7),p=g.attributes.position,k=rr(0,50);for(let i=0;i<p.count;i++){const x=p.getX(i),y=p.getY(i),z=p.getZ(i),e=.72+n3(x/s*1.2+k,y/s*1.2,z/s*1.2)*.6;p.setXYZ(i,x*e*1.15,y*e*.8,z*e)}g.computeVertexNormals();return g}
export function debris(){for(const h of holes)for(const[x,,z,t]of h.out){if(rnd()<.55)continue;const a=Math.atan2(z-h.Z,x-h.X)+rr(-.5,.5),r=h.r+rr(-.1,1.5),px=h.X+Math.cos(a)*r,pz=h.Z+Math.sin(a)*r,s=rr(.1,.3),y=top(px,pz);if(y<-5||y>h.Y+2)continue;add(stone(s),TY[t].m,[px,y+s*.5,pz],[rr(0,3),rr(0,3),0])}}
export const tube=(pts,r,n=40)=>new T.TubeGeometry(new T.CatmullRomCurve3(pts),n,r,9,false);
// rampe centrée en (x,z), posée à la hauteur y. dir = vers où ça monte : 0 +x, 1 -x, 2 +z, 3 -z
export function ramp(x,y,z,w,dir,m,m2,len=1,rise=1){const g=new T.Group();g.position.set(x,y,z);g.rotation.y=[-Math.PI/2,Math.PI/2,Math.PI,0][dir];S.add(g);const sh=new T.Shape([[-len/2,0],[len/2,0],[-len/2,rise]].map(p=>new T.Vector2(...p))),a=new T.Mesh(new T.ExtrudeGeometry(sh,{depth:w,bevelEnabled:false}).translate(0,0,-w/2).rotateY(-Math.PI/2),m2);a.castShadow=a.receiveShadow=true;g.add(a);
 const n=Math.round(4*Math.max(len,rise));for(let i=0;i<n;i++){const t=(i+.5)/n,b=new T.Mesh(new T.BoxGeometry(w-.04,.12,len/n*.68),m);b.position.set(0,(1-t)*rise+.03,(-.5+t)*len);b.castShadow=b.receiveShadow=true;g.add(b)}}
export const bg=(frag,A,size,y)=>{const m=new T.ShaderMaterial({uniforms:{a:{value:C(A.vide)},b:{value:C(A.vide2)}},vertexShader:'varying vec3 wp;void main(){vec4 p=modelMatrix*vec4(position,1.);wp=p.xyz;gl_Position=projectionMatrix*viewMatrix*p;}',fragmentShader:GL.replace('varying vec3 wp,wn;','varying vec3 wp;uniform vec3 a,b;')+'float fb(vec3 p){return n3(p)*.5+n3(p*2.1+3.)*.28+n3(p*4.3+7.)*.22;}void main(){vec3 col=a;'+frag+'gl_FragColor=vec4(col,1.);\n#include <colorspace_fragment>\n}'});return add(new T.PlaneGeometry(size,size),m,[0,y,0],[-Math.PI/2,0,0],false)};
export const water=flow=>new T.ShaderMaterial({side:T.DoubleSide,vertexShader:'varying vec3 wp;varying vec2 u;void main(){u=uv;vec4 p=modelMatrix*vec4(position,1.);wp=p.xyz;gl_Position=projectionMatrix*viewMatrix*p;}',fragmentShader:GL.replace('varying vec3 wp,wn;','varying vec3 wp;varying vec2 u;')+(flow?'void main(){float l=n3(vec3(u.x*9.+n3(vec3(u*vec2(4.,9.),2.))*1.2,u.y*5.,1.));vec3 c=mix(vec3(.03,.25,.3),vec3(.12,.48,.5),smoothstep(.35,.6,l));float e=min(u.x,1.-u.x);float f=step(e,.04+.08*n3(vec3(u.y*22.,u.x*3.,4.)))+step(.74,l);c=mix(c,vec3(.8,.93,.88),clamp(f,0.,1.)*.9);gl_FragColor=vec4(c,1.);':'void main(){vec2 s=wp.xz*.4+vec2(n3(vec3(wp.xz*.5,8.)),n3(vec3(wp.xz*.5,12.)))*1.5;float l=abs(n3(vec3(s*vec2(1.,1.7),2.))-.5);vec3 c=mix(vec3(.02,.2,.25),vec3(.05,.34,.38),n3(vec3(wp.xz*.16,1.)));c=mix(c,vec3(.3,.66,.64),(1.-smoothstep(.01,.035,l))*.5);gl_FragColor=vec4(c,1.);')+'\n#include <colorspace_fragment>\n}'});

// cherche où poser une rampe : w cases de front, 1 m de dénivelé, 2 cases plates devant
export function findRamps(n,w=3,D=7){const c=[];for(let z=Z0+4;z<Z0+NZ-4;z++)for(let x=X0+4;x<X0+NX-4;x++){const t=top(x,z);if(t<0)continue;[[1,0],[-1,0],[0,1],[0,-1]].forEach(([a,b],dir)=>{for(let j=0;j<w;j++){const X=x+Math.abs(b)*j,Z=z+Math.abs(a)*j;if(top(X,Z)!==t||top(X+a,Z+b)!==t+1||top(X+2*a,Z+2*b)!==t+1||top(X-a,Z-b)!==t||top(X-2*a,Z-2*b)!==t)return}c.push({x:x+.5+Math.abs(b)*(w-1)/2-a*.5,z:z+.5+Math.abs(a)*(w-1)/2-b*.5,y:t,dir,w,a,b})})}
 const o=[];for(let k=0;k<4000&&o.length<n&&c.length;k++){const p=pick(c);if(o.every(q=>Math.hypot(q.x-p.x,q.z-p.z)>D))o.push(p)}return o}
export const putRamps=(L,m,m2)=>{for(const p of L)if(top(p.x-p.a*.6,p.z-p.b*.6)===p.y&&top(p.x+p.a*1.5,p.z+p.b*1.5)===p.y+1)ramp(p.x,p.y,p.z,p.w-.1,p.dir,m,m2,2)};
export const SORTS=mode==='sorts';
// sorts géants : rayon 3 m, le double de l'explosion de base du GDD
export function sorts(P){for(const[X,Z]of P){const y=top(X,Z)+.2;for(const[a,b,m]of[[0,3,basic('#FF8A1F',{transparent:true,opacity:.5,depthWrite:false})],[2.82,3,basic('#FFF0C8')]]){const r=new T.Mesh(new T.RingGeometry(a,b,64),m);r.rotation.x=-Math.PI/2;r.position.set(X,y+a*.01,Z);S.add(r)}}}

// ---------- image finale
export function shoot(A,heroes,PP,RY){const cs=RAW?[]:heroes.map((f,i)=>{const c=f(COL[i]),[X,Z]=PP[i],y=top(X,Z);S.add(c.g);c.g.position.set(X,y,Z);c.g.rotation.y=RY[i];for(const[a,b,m,h]of[[.56,.75,basic('#1B1528'),.17],[.59,.72,basic(COL[i]),.185]]){const r=new T.Mesh(new T.RingGeometry(a,b,48),m);r.rotation.x=-Math.PI/2;r.position.set(X,y+h,Z);S.add(r)}return c});
 const cam=new T.PerspectiveCamera(28,W/H,1,500),p=50*Math.PI/180,y=(+q.get('yaw')||A.yaw)*Math.PI/180,D=(+q.get('dist')||A.dist)*(mode==='proche'?.6:1),t=mode==='proche'?V(A.pr[0],A.at[1],A.pr[1]):V(...A.at);cam.position.set(t.x+Math.sin(y)*Math.cos(p)*D,t.y+Math.sin(p)*D,t.z+Math.cos(y)*Math.cos(p)*D);cam.lookAt(t);cam.updateMatrixWorld();cam.matrixWorldInverse.copy(cam.matrixWorld).invert();
 {const a=document.createElement('p'),v=new T.Vector3(PP[0][0],top(...PP[0]),PP[0][1]),b=v.clone();b.y+=2;v.project(cam);b.project(cam);window.metrics={surface:A.n||0,perso_px:Math.round((b.y-v.y)/2*H)}}
 R.render(S,cam);let o=document.createElement('canvas');o.width=W;o.height=H;const g=o.getContext('2d');g.drawImage(R.domElement,0,0);
 const bk=new T.MeshBasicMaterial({color:0,side:T.DoubleSide});S.background=C('#000');S.traverse(m=>{if(m.userData.line)m.visible=false;else if(m.isMesh&&!glows.has(m.material)&&!cs.some(c=>c.gl===m.material))m.material=bk});R.render(S,cam);g.globalCompositeOperation='lighter';for(const[b,a]of[[3,.35],[10,.3]]){g.filter=`blur(${b}px)`;g.globalAlpha=a;g.drawImage(R.domElement,0,0)}
 if(q.get('g')==='1'){const n=document.createElement('canvas');n.width=W;n.height=H;const c=n.getContext('2d');c.filter='grayscale(1)';c.drawImage(o,0,0);o=n}
 R.domElement.remove();document.body.append(o);window.done=1}
