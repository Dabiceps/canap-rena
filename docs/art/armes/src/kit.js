// Boîte à outils : volumes par champs de distance (SDF) maillés en code, matériau toon, contour en coque inversée.
import * as T from 'three';
export const V=(x,y,z)=>new T.Vector3(x,y,z);
export const mix=(a,b,t)=>a+(b-a)*t, sst=(a,b,x)=>{x=Math.min(1,Math.max(0,(x-a)/(b-a)));return x*x*(3-2*x)};
const bb=(...ps)=>{const b=new T.Box3();ps.forEach(([p,r])=>{b.expandByPoint(V(p.x-r,p.y-r,p.z-r));b.expandByPoint(V(p.x+r,p.y+r,p.z+r))});return b};
export const eul=(x=0,y=0,z=0)=>new T.Quaternion().setFromEuler(new T.Euler(x,y,z));
// --- primitives : {d(x,y,z), b:Box3}
export const cap=(a,b,ra,rb=ra)=>{const dx=b.x-a.x,dy=b.y-a.y,dz=b.z-a.z,l=dx*dx+dy*dy+dz*dz||1e-9;
 return{b:bb([a,ra],[b,rb]),d:(x,y,z)=>{const t=Math.min(1,Math.max(0,((x-a.x)*dx+(y-a.y)*dy+(z-a.z)*dz)/l));return Math.hypot(x-a.x-dx*t,y-a.y-dy*t,z-a.z-dz*t)-(ra+(rb-ra)*t)}}};
const loc=(c,q)=>{if(!q)return(x,y,z)=>[x-c.x,y-c.y,z-c.z];const m=new T.Matrix4().makeRotationFromQuaternion(q.clone().invert()).elements;
 return(x,y,z)=>{x-=c.x;y-=c.y;z-=c.z;return[m[0]*x+m[4]*y+m[8]*z,m[1]*x+m[5]*y+m[9]*z,m[2]*x+m[6]*y+m[10]*z]}};
export const ell=(c,rx,ry,rz,q)=>{const L=loc(c,q);return{b:bb([c,Math.max(rx,ry,rz)]),d:(x,y,z)=>{const p=L(x,y,z),a=p[0]/rx,b=p[1]/ry,e=p[2]/rz,k0=Math.hypot(a,b,e),k1=Math.hypot(a/rx,b/ry,e/rz);return k1<1e-6?-Math.min(rx,ry,rz):k0*(k0-1)/k1}}};
export const box=(c,hx,hy,hz,r=.02,q)=>{const L=loc(c,q);return{b:bb([c,Math.hypot(hx,hy,hz)+r]),d:(x,y,z)=>{const p=L(x,y,z),a=Math.abs(p[0])-hx+r,b=Math.abs(p[1])-hy+r,e=Math.abs(p[2])-hz+r;return Math.hypot(Math.max(a,0),Math.max(b,0),Math.max(e,0))+Math.min(Math.max(a,b,e),0)-r}}};
// anneau elliptique (ceinture, col) : rx, rz rayons ; w épaisseur ; h demi-hauteur
export const ring=(c,rx,rz,w,h,q)=>{const L=loc(c,q),m=Math.min(rx,rz);return{b:bb([c,Math.max(rx,rz,h)+w]),d:(x,y,z)=>{const p=L(x,y,z),e=(Math.hypot(p[0]/rx,p[2]/rz)-1)*m,a=Math.abs(e)-w,b=Math.abs(p[1])-h;return Math.hypot(Math.max(a,0),Math.max(b,0))+Math.min(Math.max(a,b),0)-.006}}};
// jupe / cône creux aplati
export const skirt=(c,h,r0,r1,fl,w=.018)=>({b:bb([c,Math.max(h,r1)+.05]),d:(x,y,z)=>{const t=(c.y-y)/h,tt=Math.min(1,Math.max(0,t)),r=mix(r0,r1,Math.pow(tt,.8)),a=Math.atan2(z-c.z,x-c.x),rr=r*(1+.05*tt*Math.sin(a*9)),e=Math.abs(Math.hypot(x-c.x,(z-c.z)/fl)-rr)*.8-w;return Math.max(e,-t*h,(t-1)*h)}});
export const squash=(p,c,sx,sy,sz)=>{const m=Math.min(sx,sy,sz),b=new T.Box3();[[p.b.min.x,p.b.min.y,p.b.min.z],[p.b.max.x,p.b.max.y,p.b.max.z]].forEach(q=>b.expandByPoint(V((q[0]-c.x)*sx+c.x,(q[1]-c.y)*sy+c.y,(q[2]-c.z)*sz+c.z)));return{b,d:(x,y,z)=>p.d((x-c.x)/sx+c.x,(y-c.y)/sy+c.y,(z-c.z)/sz+c.z)*m}};
export const field=(ps,k)=>(x,y,z)=>{let d=1e9;for(const p of ps){const e=p.d(x,y,z);if(Math.abs(e-d)<k){const h=k-Math.abs(d-e);d=Math.min(d,e)-h*h/(4*k)}else d=Math.min(d,e)}return d};
// --- maillage surface nets
export function mesh(ps,{k=.03,cut=[],cell=.014,disp}={}){
 const b=new T.Box3();ps.forEach(p=>b.union(p.b));b.expandByScalar(cell*3+(disp?.05:0));
 const f=(x,y,z)=>{let d=1e9;for(const p of ps){const e=p.d(x,y,z);if(k>0&&Math.abs(e-d)<k){const h=k-Math.abs(d-e);d=Math.min(d,e)-h*h/(4*k)}else d=Math.min(d,e)}for(const c of cut)d=Math.max(d,-c.d(x,y,z));if(disp&&Math.abs(d)<.1)d-=disp(x,y,z);return d};
 const s=b.getSize(V(0,0,0)),nx=Math.ceil(s.x/cell)+1,ny=Math.ceil(s.y/cell)+1,nz=Math.ceil(s.z/cell)+1,g=new Float32Array(nx*ny*nz),o=b.min;
 let i=0;for(let z=0;z<nz;z++)for(let y=0;y<ny;y++)for(let x=0;x<nx;x++)g[i++]=f(o.x+x*cell,o.y+y*cell,o.z+z*cell);
 const id=new Int32Array(nx*ny*nz).fill(-1),pos=[],ix=[],S=[1,nx,nx*ny],I=(x,y,z)=>x+nx*(y+ny*z);
 for(let z=0;z<nz-1;z++)for(let y=0;y<ny-1;y++)for(let x=0;x<nx-1;x++){const q=I(x,y,z);let n=0,a=0,c=0,e=0;
  const val=[];let neg=0;for(let j=0;j<8;j++){const w=g[q+(j&1)+(j>>1&1)*S[1]+(j>>2)*S[2]];val.push(w);if(w<0)neg++}
  if(!neg||neg===8)continue;
  for(let j=0;j<8;j++)for(let ax=0;ax<3;ax++){if(j>>ax&1)continue;const m=j|1<<ax,A=val[j],B=val[m];if(A<0===B<0)continue;const t=A/(A-B);a+=(j&1)+(ax===0?t:0);c+=(j>>1&1)+(ax===1?t:0);e+=(j>>2)+(ax===2?t:0);n++}
  id[q]=pos.length/3;pos.push(o.x+(x+a/n)*cell,o.y+(y+c/n)*cell,o.z+(z+e/n)*cell)}
 for(let z=1;z<nz-1;z++)for(let y=1;y<ny-1;y++)for(let x=1;x<nx-1;x++){const q=I(x,y,z),A=g[q]<0;
  for(let ax=0;ax<3;ax++){if(A===g[q+S[ax]]<0)continue;const u=S[(ax+1)%3],w=S[(ax+2)%3],r=[id[q],id[q-u],id[q-u-w],id[q-w]];if(r.includes(-1))continue;
   if(A)ix.push(r[0],r[1],r[2],r[0],r[2],r[3]);else ix.push(r[0],r[2],r[1],r[0],r[3],r[2])}}
 const n=new Float32Array(pos.length),h=cell*.7;for(let j=0;j<pos.length;j+=3){const x=pos[j],y=pos[j+1],z=pos[j+2],a=f(x+h,y,z)-f(x-h,y,z),c=f(x,y+h,z)-f(x,y-h,z),e=f(x,y,z+h)-f(x,y,z-h),l=Math.hypot(a,c,e)||1;n[j]=a/l;n[j+1]=c/l;n[j+2]=e/l}
 const G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(pos,3));G.setAttribute('normal',new T.BufferAttribute(n,3));G.setIndex(ix);return G}
// --- nappe épaisse f(u,v)->V
export function sheet(f,nu,nv,th=.012){const P=[],ix=[],W=nu+1,N=W*(nv+1),pt=[],nm=[];
 for(let j=0;j<=nv;j++)for(let i=0;i<=nu;i++){const u=i/nu,v=j/nv,e=.004,p=f(u,v);const a=f(Math.min(1,u+e),v).sub(f(Math.max(0,u-e),v)),b=f(u,Math.min(1,v+e)).sub(f(u,Math.max(0,v-e)));pt.push(p);nm.push(a.cross(b).normalize())}
 for(const s of[1,-1])pt.forEach((p,i)=>{const q=p.clone().addScaledVector(nm[i],s*th/2);P.push(q.x,q.y,q.z)});
 for(let j=0;j<nv;j++)for(let i=0;i<nu;i++){const a=j*W+i,b=a+1,c=a+W,d=c+1;ix.push(a,b,d,a,d,c,a+N,d+N,b+N,a+N,c+N,d+N)}
 const edge=(a,b)=>ix.push(a,a+N,b+N,a,b+N,b);for(let i=0;i<nu;i++){edge(i,i+1);edge(nv*W+i+1,nv*W+i)}for(let j=0;j<nv;j++){edge((j+1)*W,j*W);edge(j*W+nu,(j+1)*W+nu)}
 let G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(P,3));G.setIndex(ix);G.computeVertexNormals();return G}
// --- lame à section losange : sections [y, demi-largeur, demi-épaisseur, décalage x]
export function blade(sec){const P=[];const c=([y,w,t,o=0])=>[[o+w,y,0],[o,y,t],[o-w,y,0],[o,y,-t]];
 for(let i=0;i<sec.length-1;i++){const a=c(sec[i]),b=c(sec[i+1]);for(let j=0;j<4;j++){const k=(j+1)%4;P.push(...a[j],...a[k],...b[k],...a[j],...b[k],...b[j])}}
 const q=c(sec[0]);P.push(...q[0],...q[2],...q[1],...q[0],...q[3],...q[2]);
 const G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(P,3));G.computeVertexNormals();return G}
export const tube=(pts,r,n=80)=>new T.TubeGeometry(new T.CatmullRomCurve3(pts),n,r,8,false);
// --- matériaux
const gm=(()=>{const d=new Uint8Array([78,78,96,170,190,255,255,255].flatMap(x=>[x,x,x,255])),t=new T.DataTexture(d,8,1);t.minFilter=t.magFilter=T.LinearFilter;t.needsUpdate=true;return t})();
export const U={res:{value:new T.Vector2(1920,1080)},px:{value:2.6}};
// sp : laque (reflets durs) ; flat : pas de dégradé vertical (armes en repère local)
export function toon({sp=0,flat=0}={}){const m=new T.MeshToonMaterial({vertexColors:true,gradientMap:gm,side:T.DoubleSide});
 m.onBeforeCompile=s=>{s.vertexShader='varying vec3 wP;\n'+s.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n wP=position;');
  s.fragmentShader='varying vec3 wP;float h3(vec3 p){return fract(sin(dot(p,vec3(12.99,78.23,37.7)))*43758.5);}float n3(vec3 p){vec3 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(mix(h3(i),h3(i+vec3(1,0,0)),f.x),mix(h3(i+vec3(0,1,0)),h3(i+vec3(1,1,0)),f.x),f.y),mix(mix(h3(i+vec3(0,0,1)),h3(i+vec3(1,0,1)),f.x),mix(h3(i+vec3(0,1,1)),h3(i+vec3(1,1,1)),f.x),f.y),f.z);}\n'+
  s.fragmentShader.replace('#include <color_fragment>','#include <color_fragment>\n float br=n3(wP*vec3(26.,7.,26.))*.6+n3(wP*vec3(60.,16.,60.))*.4; diffuseColor.rgb*='+(flat?'1.':'mix(.72,1.06,smoothstep(0.,1.5,wP.y))')+'*'+(sp?'1.':'(.91+.17*smoothstep(.35,.65,br))')+';')
  .replace('#include <opaque_fragment>','float rim=pow(1.-abs(dot(normalize(vViewPosition),normal)),3.);outgoingLight+=step(.42,rim)*vec3(.30,.25,.24)*(normal.y*.5+.5)*(.4+diffuseColor.rgb);'+(sp?'vec3 Vd=normalize(vViewPosition),Hd=normalize(Vd+directionalLights[0].direction),Rf=reflect(-Vd,normal);outgoingLight+=vec3(1.,.96,.9)*.75*step(.35,pow(max(dot(normal,Hd),0.),70.))+mix(vec3(.5,.5,.8),diffuseColor.rgb*1.6,.5)*.32*smoothstep(.42,.46,Rf.y)*(1.-smoothstep(.66,.7,Rf.y));':'')+'\n#include <opaque_fragment>')};return m}
export const glow=()=>new T.ShaderMaterial({vertexColors:true,side:T.DoubleSide,vertexShader:'varying vec3 c,n,v;void main(){c=color;n=normalMatrix*normal;vec4 p=modelViewMatrix*vec4(position,1.);v=-p.xyz;gl_Position=projectionMatrix*p;}',fragmentShader:'varying vec3 c,n,v;void main(){vec3 m=normalize(n);if(dot(m,v)<0.)m=-m;float t=m.y*.55-m.x*.4+m.z*.45;vec3 k=c*mix(.6,1.04,smoothstep(.08,.14,t));k=mix(k,mix(c,vec3(1.,.95,.84),.5),smoothstep(.66,.72,t));gl_FragColor=vec4(k,1.);\n#include <colorspace_fragment>\n}'});
export const line=()=>new T.ShaderMaterial({side:T.BackSide,uniforms:U,vertexShader:'attribute vec3 on;attribute vec3 lc;uniform vec2 res;uniform float px;varying vec3 c;void main(){c=lc;vec4 p=projectionMatrix*modelViewMatrix*vec4(position,1.);vec3 n=normalize(normalMatrix*on);p.xy+=normalize(n.xy+1e-5)*px*2./res*p.w*min(1.,length(n.xy)*2.);p.z+=.0004*p.w;gl_Position=p;}',fragmentShader:'varying vec3 c;void main(){gl_FragColor=vec4(c,1.);\n#include <colorspace_fragment>\n}'});
// --- perso : liste de pièces
export class Char{
 constructor(player){this.g=new T.Group();this.P=player;this.m=toon();this.l=line();this.gl=glow()}
 get ms(){return this._ms||(this._ms=toon({sp:1,flat:1}))}
 col(c){return c==='PL'?'#'+new T.Color(this.P).lerp(new T.Color('#fff6e0'),.1).getHexString():c==='P'?this.P:c==='P2'?'#'+new T.Color(this.P).multiplyScalar(.5).lerp(new T.Color('#2b1f3a'),.15).getHexString():c}
 // c couleur ('P' = joueur) ; paint(x,y,z)->[couleur, facteur] facultatif
 geo(G,c,{paint,glow:gl,noLine,mat,sp}={}){if(mat)G.applyMatrix4(mat);const p=G.attributes.position,n=p.count,C=new Float32Array(n*3),L=new Float32Array(n*3),M=new Float32Array(n*3),on=new Float32Array(n*3),N=G.attributes.normal,H={};
  const key=i=>Math.round(p.getX(i)*2e3)+','+Math.round(p.getY(i)*2e3)+','+Math.round(p.getZ(i)*2e3);
  for(let i=0;i<n;i++){const k=key(i),h=H[k]||(H[k]=[0,0,0]);h[0]+=N.getX(i);h[1]+=N.getY(i);h[2]+=N.getZ(i)}
  const cc={};for(let i=0;i<n;i++){let a=c,f=1;if(paint){const r=paint(p.getX(i),p.getY(i),p.getZ(i));if(r){a=r[0]??c;f=r[1]??1}}
   const t=cc[a]||(cc[a]=new T.Color(this.col(a)));C[i*3]=t.r*f;C[i*3+1]=t.g*f;C[i*3+2]=t.b*f;const pl=a==='P'||a==='P2'||a==='PL'?1:0;M[i*3]=pl;M[i*3+1]=1;
   const k=t.clone().multiplyScalar(gl?.28:.13).lerp(new T.Color('#1a1024'),gl?.1:.45);L.set([k.r,k.g,k.b],i*3);const h=H[key(i)],l=Math.hypot(...h)||1;on.set(h.map(x=>x/l),i*3)}
  G.setAttribute('color',new T.BufferAttribute(C,3));G.setAttribute('lc',new T.BufferAttribute(L,3));G.setAttribute('on',new T.BufferAttribute(on,3));G.setAttribute('mk',new T.BufferAttribute(M,3));
  const o=new T.Mesh(G,gl?this.gl:sp?this.ms:this.m);o.castShadow=true;o.receiveShadow=!gl;o.userData.body=1;this.g.add(o);if(!noLine){const q=new T.Mesh(G,this.l);q.userData.line=1;this.g.add(q)}return o}
 sdf(ps,c,o={}){return this.geo(mesh(Array.isArray(ps)?ps:[ps],o),c,o)}
}
export const ik=(a,b,l1,l2,pole)=>{const d=b.clone().sub(a),L=Math.min(d.length(),(l1+l2)*.999);d.normalize();const x=(L*L+l1*l1-l2*l2)/(2*L),h=Math.sqrt(Math.max(0,l1*l1-x*x)),p=pole.clone().addScaledVector(d,-pole.dot(d)).normalize();return a.clone().addScaledVector(d,x).addScaledVector(p,h)};
export const align=(o,dir,up=V(0,0,1))=>{const y=dir.clone().normalize(),x=y.clone().cross(up).normalize(),z=x.clone().cross(y);return new T.Matrix4().makeBasis(x,y,z).setPosition(o)};
export {T};
