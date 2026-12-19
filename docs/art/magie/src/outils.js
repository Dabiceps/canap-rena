// Briques communes aux 3 directions : boyau, pointes d'élément, zigzag, taches au sol.
import {T,V,mix,sst,cap,ell,Char} from './kit.js';
export const TR='#1B1528',cl=(x,a=0,b=1)=>Math.min(b,Math.max(a,x)),ph=(t,a,b)=>cl((t-a)/(b-a)),out=x=>1-(1-x)**3,TAU=Math.PI*2;
export const rn=s=>{const x=Math.sin(s*127.1+11.7)*43758.5453;return x-Math.floor(x)};
export const pol=(a,r,y=0,o=V(0,0,0))=>V(o.x+Math.sin(a)*r,o.y+y,o.z+Math.cos(a)*r);
const basic={};const mb=(c,o)=>basic[c+o]||(basic[c+o]=new T.MeshBasicMaterial({color:c,side:T.DoubleSide,polygonOffset:true,polygonOffsetFactor:-o*2,polygonOffsetUnits:-o*4}));
// le noir étoilé derrière le décor : fixe à l'écran, donc la coupure a l'air d'une fenêtre
export const VOID=new T.ShaderMaterial({side:T.DoubleSide,polygonOffset:true,polygonOffsetFactor:-8,polygonOffsetUnits:-16,uniforms:{s:{value:1}},vertexShader:'void main(){gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
 fragmentShader:'uniform float s;float h(vec2 p){return fract(sin(dot(p,vec2(12.99,78.23)))*43758.5);}float n(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}void main(){vec2 p=gl_FragCoord.xy/s;float k=n(p/34.)*.65+n(p/13.)*.35;vec3 c=mix(vec3(.012,.006,.03),vec3(.06,.022,.15),step(.56,k));c=mix(c,vec3(.13,.045,.27),step(.69,k));vec2 q=p/10.,i=floor(q);float r=h(i);vec2 o=vec2(h(i+3.),h(i+7.))*.6+.2;vec2 d=abs(fract(q)-o);if(r>.72&&d.x+d.y<.06+.14*h(i+11.))c=vec3(.98,.94,1.);gl_FragColor=vec4(c,1.);\n#include <colorspace_fragment>\n}'});
export class Fx extends Char{
 constructor(col,pal){super(col);this.pal=pal;this.keep=new Set();this.heads={}}
 begin(t){this.t=t;this.f=Math.floor(t*24+.01);for(const o of[...this.g.children]){if(this.keep.has(o)){o.visible=false;continue}this.g.remove(o);o.geometry?.dispose()}}
 // boyau : points, rayon(s), couleur(s)
 sweep(P,rf,c,{n=26,m=8,fl=1,up=V(0,1,0),lin=0,closed=0,flat=0,noLine=0}={}){const L=P.length-1,cv=lin?null:new T.CatmullRomCurve3(P,!!closed,'catmullrom',.5),at=s=>{if(cv)return cv.getPoint(cl(s));const x=cl(s)*L,i=Math.min(L-1,Math.floor(x));return P[i].clone().lerp(P[i+1],x-i)};
  const pos=[],ix=[];for(let i=0;i<=n;i++){const s=i/n,p=at(s),tg=at(Math.min(1,s+.01)).sub(at(Math.max(0,s-.01))).normalize();let sd=up.clone().cross(tg);if(sd.lengthSq()<.02)sd=V(1,0,.01).cross(tg);sd.normalize();const nm=tg.clone().cross(sd),r=Math.max(.0015,rf(s));
   for(let j=0;j<m;j++){const a=j/m*TAU,q=p.clone().addScaledVector(sd,Math.cos(a)*r*fl).addScaledVector(nm,Math.sin(a)*r);pos.push(q.x,q.y,q.z)}}
  for(let i=0;i<n;i++)for(let j=0;j<m;j++){const k=(j+1)%m,a=i*m+j,b=i*m+k;ix.push(a,b,a+m,b,b+m,a+m)}
  let G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(pos,3));G.setIndex(ix);if(flat)G=G.toNonIndexed();G.computeVertexNormals();
  let k=0;const f=typeof c==='function'?()=>{const v=flat?ix[k]:k;k++;return[c(Math.floor(v/m)/n),1]}:null;return this.geo(G,f?'P':c,{glow:1,paint:f,noLine})}
 zig(a,b,amp,r,c,sd=0,k=6,o={}){const P=[],d=b.clone().sub(a);for(let i=0;i<=k;i++){const s=i/k,e=i&&i<k?amp:0,w=sd*7+i*3+Math.floor(this.f/2)*13;P.push(a.clone().addScaledVector(d,s).add(V((rn(w)-.5)*2*e+(i%2?e:-e)*.6,(rn(w+1)-.5)*1.6*e,(rn(w+2)-.5)*2*e)))}return this.sweep(P,s=>r*(1.15-s*.8)*(s>.98?.1:1),c,{lin:1,n:k*3,m:5,flat:1,...o})}
 // pointe d'élément : p base, d direction, l longueur, r rayon ; base = couleur du pied
 tip(el,p,d,l,r,i=0,base='P',thr=.5){const ac=this.pal[el]||'PL',k=i*5+1;if(l<.03)return;d=d.clone().normalize();
  if(el==='fire'){const q=Math.floor(this.f/2),w=j=>(rn(k+j+q*3)-.5)*l*.34;this.sweep([p,p.clone().addScaledVector(d,l*.4).add(V(w(1),0,w(2))),p.clone().addScaledVector(d,l*.75).add(V(w(3),l*.16,w(4))),p.clone().addScaledVector(d,l*(.92+.16*rn(k+q))).add(V(w(5)*1.5,l*.32,w(6)*1.5))],s=>r*(s<.3?.75+s*.9:1.02*(1-(s-.3)/.7)**.85),s=>s>thr?ac:base,{n:16,m:7})}
  else if(el==='ice')this.sweep([p,p.clone().addScaledVector(d,l)],s=>r*(s<.62?.8+s*.35:1.02*(1-s)/.38),s=>s>thr?ac:base,{lin:1,n:12,m:5,flat:1});
  else if(el==='shock')this.zig(p,p.clone().addScaledVector(d,l),l*.13,r*.42,s=>s>thr*.4?ac:base,i,5);
  else this.sweep([p,p.clone().addScaledVector(d,l*.5),p.clone().addScaledVector(d,l)],s=>r*(s<.6?1-s*.9:.46+.5*Math.sin((s-.6)/.4*Math.PI)),base,{n:16,m:8})}
 drop(p,r,st=1){this.geo(new T.IcosahedronGeometry(1,2).scale(r,r*st,r).translate(p.x,p.y,p.z),'P',{glow:1})}
 flat(G,c,o,y){const m=new T.Mesh(G,c==='VOID'?VOID:mb(this.col(c),o));m.position.y=y??.012+o*.004;m.renderOrder=o;this.g.add(m)}
 // tache radiale au sol ; couches [marge, couleur]
 blot(o,rf,L,n=96){L.forEach(([e,c],k)=>{const P=[o.x,0,o.z],I=[];for(let i=0;i<=n;i++){const a=i/n*TAU,r=Math.max(0,rf(a)+e),q=pol(a,r,0,o);P.push(q.x,0,q.z);if(i)I.push(0,i,i+1)}const G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(P,3));G.setIndex(I);this.flat(G,c,k+1)})}
 // bande au sol le long d'un chemin
 band(at,wf,L,n=60){L.forEach(([e,c],k)=>{const P=[],I=[];for(let i=0;i<=n;i++){const s=i/n,p=at(s),q=at(Math.min(1,s+.01)).sub(at(Math.max(0,s-.01))).normalize(),w0=wf(s),w=w0>0?Math.max(0,w0+e*Math.min(1,Math.sin(s*Math.PI)*6)):0;P.push(p.x+q.z*w,0,p.z-q.x*w,p.x-q.z*w,0,p.z+q.x*w);if(i){const a=i*2;I.push(a-2,a-1,a,a-1,a+1,a)}}const G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(P,3));G.setIndex(I);this.flat(G,c,k+1)})}
 liq(ps,o={}){if(ps.length)return this.sdf(ps,'P',{k:.2,cell:.05,glow:1,...o})}
 ring(o,r,w,c='P',open=0){const n=64;for(let k=0;k<(open?9:1);k++){const a=open?k/9*TAU:0,l=open?TAU/9*(1-open):TAU;if(l<.02||r<.02)continue;for(const[e,cc,z]of[[.035,TR,3],[0,c,4]])this.flat(new T.RingGeometry(Math.max(.01,r-w/2-e),r+w/2+e,n,1,a-e*(open?1:0),l+e*2*(open?1:0)).rotateX(-Math.PI/2).translate(o.x,0,o.z),cc,z)}}
}
export{T,V,mix,sst,cap,ell};
