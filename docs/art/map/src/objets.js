// Objets posés, règle "fabriqué" : pièces séparées, faces plates, chanfrein clair, aplats sans texture, contour foncé.
import * as T from 'three';
const C=c=>new T.Color(c),INK='#1E1730';
const gm=new T.DataTexture(new Uint8Array([105,105,105,255,190,190,190,255,255,255,255,255]),3,1);gm.minFilter=gm.magFilter=T.NearestFilter;gm.needsUpdate=true;
// les lanternes n'éclairent les objets qu'à 45 % : au-delà, le bois vire au jaune du joueur ou à l'orange des sorts
const toon=(c,em=0)=>{const m=new T.MeshToonMaterial({color:c,gradientMap:gm,vertexColors:true,emissive:c,emissiveIntensity:em,side:T.FrontSide}),k='getPointLightInfo( pointLight, geometryPosition, directLight );',src=T.ShaderChunk.lights_fragment_begin;if(!src.includes(k))throw Error('three : lumière à replafonner');
 m.onBeforeCompile=s=>{s.fragmentShader=s.fragmentShader.replace('#include <lights_fragment_begin>',src.replace(k,k+'directLight.color*=.45;'))};return m};
export const M={bois:toon('#7E5C52',.04),latte:toon('#A5806F',.04),fer:toon('#3B4468',.1),bronze:toon('#40717F',.08),bronzeC:toon('#8FB4BC',.1),pierre:toon('#8E86A6',.06),tuile:toon('#41658C',.08)};
export const feu=new T.MeshBasicMaterial({color:'#FFE3B5'}),feu2=new T.MeshBasicMaterial({color:'#F7B98A'});
const ink=new T.ShaderMaterial({side:T.BackSide,uniforms:{c:{value:C(INK)},r:{value:new T.Vector2(1920,1080)},w:{value:1.7}},vertexShader:'uniform vec2 r;uniform float w;void main(){vec4 p=projectionMatrix*modelViewMatrix*vec4(position,1.);vec3 n=normalize(normalMatrix*normal);vec2 d=normalize((projectionMatrix*vec4(n,0.)).xy+1e-5);p.xy+=d*w*2./r*p.w;gl_Position=p;}',fragmentShader:'uniform vec3 c;void main(){gl_FragColor=vec4(c,1.);\n#include <colorspace_fragment>\n}'});
// boîte à chanfrein : normales franches, chanfrein plus clair. hull : même forme soudée, pour un contour sans trou.
function geo(tris){const P=[],K=[],w=new Map(),hp=[],hi=[];for(const[a,b,c,k]of tris){for(const v of[a,b,c]){P.push(...v);K.push(k,k,k);const s=v.map(x=>x.toFixed(4)).join();if(!w.has(s)){w.set(s,hp.length/3);hp.push(...v)}hi.push(w.get(s))}}
 const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('color',new T.Float32BufferAttribute(K,3));g.computeVertexNormals();const h=new T.BufferGeometry();h.setAttribute('position',new T.Float32BufferAttribute(hp,3));h.setIndex(hi);h.computeVertexNormals();g.userData.hull=h;return g}
const ori=t=>{const[a,b,c]=t,u=b.map((x,i)=>x-a[i]),v=c.map((x,i)=>x-a[i]),n=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]],m=a.map((x,i)=>x+b[i]+c[i]);return n[0]*m[0]+n[1]*m[1]+n[2]*m[2]<0?[a,c,b,t[3]]:t};
export function bloc(x,y,z,c=.03){const h=[x/2,y/2,z/2],t=[],q=(a,b,d,e,k)=>t.push(ori([a,b,d,k]),ori([a,d,e,k]));const v=(s,ax)=>s.map((e,i)=>e*(i===ax?h[i]:h[i]-c));
 for(let a=0;a<3;a++){const b=(a+1)%3,d=(a+2)%3;for(const s of[-1,1]){const f=(i,j)=>{const p=[0,0,0];p[a]=s;p[b]=i;p[d]=j;return v(p,a)};q(f(-1,-1),f(1,-1),f(1,1),f(-1,1),1);
  for(const u of[-1,1]){const e=(k,ax)=>{const p=[0,0,0];p[a]=s;p[b]=u;p[d]=k;return v(p,ax)};q(e(-1,a),e(1,a),e(1,b),e(-1,b),1.55)}}}
 for(const i of[-1,1])for(const j of[-1,1])for(const k of[-1,1])t.push(ori([v([i,j,k],0),v([i,j,k],1),v([i,j,k],2),1.55]));return geo(t)}
// solide de révolution à arêtes franches : chaque segment du profil garde sa propre facette verticale. pts [rayon,hauteur,clarté]
export function tour(pts,n=32,rot=0){const t=[],p=(r,y,i)=>[r*Math.cos(i/n*6.28318+rot),y,-r*Math.sin(i/n*6.28318+rot)];for(let s=0;s<pts.length-1;s++){const[a,b,k=1]=pts[s],[c,d]=pts[s+1];for(let i=0;i<n;i++){const A=p(a,b,i),B=p(a,b,(i+1)%n),D=p(c,d,(i+1)%n),E=p(c,d,i);if(a>1e-4)t.push([A,B,D,k]);if(c>1e-4)t.push([A,D,E,k])}}
 const g=geo(t);if(n>12){const P=g.attributes.position,N=g.attributes.normal;let o=0;for(let s=0;s<pts.length-1;s++){const[a,b]=pts[s],[c,d]=pts[s+1],L=Math.hypot(d-b,a-c)||1,nr=(d-b)/L,ny=(a-c)/L,m=((a>1e-4)+(c>1e-4))*3*n;for(let i=0;i<m;i++,o++){const r=Math.hypot(P.getX(o),P.getZ(o))||1;N.setXYZ(o,P.getX(o)/r*nr,ny,P.getZ(o)/r*nr)}}}return g}
export function part(G,g,m,p=[0,0,0],r=[0,0,0],line=true){const o=new T.Mesh(g,m);o.position.set(...p);o.rotation.set(...r);const lit=m===feu||m===feu2;o.castShadow=o.receiveShadow=!lit;G.add(o);if(line){const h=new T.Mesh(g.userData.hull,ink);h.userData.line=true;h.position.copy(o.position);h.rotation.copy(o.rotation);G.add(h)}return o}
const grp=()=>new T.Group();
// caisse : emprise 1 m, dessinée à .94. Panneaux en retrait de 5 cm, cadre de 13 cm, couvercle à 3 lattes par mètre, coins en fer. La longue est la même caisse prolongée, jamais étirée.
export function caisse(L=1){const G=grp(),X=L-.06,Z=.94,H=.94;part(G,bloc(X-.12,H-.1,Z-.12,.01),M.bois,[0,H/2-.02,0],undefined,false);
 const xs=L>1?[-X/2+.065,0,X/2-.065]:[-X/2+.065,X/2-.065];
 for(const s of[-1,1]){for(const y of[.075,H-.2])part(G,bloc(X-.02,.13,.09,.025),M.latte,[0,y,s*(Z/2-.045)]);for(const x of xs)part(G,bloc(.15,H-.12,.1,.025),M.latte,[x,(H-.12)/2,s*(Z/2-.04)])}
 for(const s of[-1,1]){for(const y of[.075,H-.2])part(G,bloc(.09,.13,Z-.02,.025),M.latte,[s*(X/2-.045),y,0]);if(L>1)part(G,bloc(.08,.1,.36,.025),M.fer,[s*(X/2+.005),.47,0])}
 const n=L*3,e=(X+.04)/n;for(let i=0;i<n;i++)part(G,bloc(e-.02,.1,Z+.04,.025),M.latte,[-X/2-.02+e*(i+.5),H-.05,0]);
 for(const a of[-1,1])for(const b of[-1,1])part(G,bloc(.2,.2,.2,.03),M.fer,[a*(X/2-.07),H-.07,b*(Z/2-.07)]);if(L>1)for(const b of[-1,1])part(G,bloc(.24,.2,.2,.03),M.fer,[0,H-.07,b*(Z/2-.07)]);
 return G}
// cloche : emprise ronde de 2 m. Profil en marches nettes, deux bandes claires, couronne de 10 bossages, anse carrée.
export function cloche(){const G=grp();part(G,tour([[0,0],[.94,0,1.5],[.98,.05,1],[.98,.2,1.6],[.92,.25,1],[.84,.3,1],[.76,.62,1]]),M.bronze);
 part(G,tour([[.76,.62],[.83,.62,1.3],[.83,.75,1.5],[.74,.75]]),M.bronzeC);part(G,tour([[.74,.75,1],[.68,1.12,1]]),M.bronze);part(G,tour([[.68,1.12],[.75,1.12,1.3],[.75,1.24,1.5],[.64,1.24]]),M.bronzeC);
 part(G,tour([[.64,1.24,1],[.6,1.36,1.5],[.5,1.45,1.12],[0,1.5]]),M.bronze);for(let i=0;i<10;i++){const a=i/10*6.283;part(G,tour([[.075,0,1],[.075,.06,1.5],[.045,.09,1.3],[0,.09]],10),M.bronzeC,[Math.cos(a)*.71,.95,-Math.sin(a)*.71],[0,a,-1.45])}
 part(G,bloc(.14,.3,.16,.03),M.fer,[-.17,1.6,0]);part(G,bloc(.14,.3,.16,.03),M.fer,[.17,1.6,0]);part(G,bloc(.5,.14,.18,.035),M.fer,[0,1.78,0]);return G}
// tête de lanterne : cage de fer, 4 vitres claires en retrait, toit à 4 pans qui déborde. Sert au lampadaire et aux murs.
export function tete(s=1){const G=grp(),w=.46;part(G,bloc(w-.06,.46,w-.06,.02),feu,[0,.3,0],undefined,false);for(const a of[-1,1])for(const b of[-1,1])part(G,bloc(.07,.46,.07,.015),M.fer,[a*(w/2-.03),.3,b*(w/2-.03)]);
 part(G,bloc(w+.06,.08,w+.06,.02),M.fer,[0,.05,0]);part(G,tour([[.0,0],[.48,0,1.5],[.48,.06,1],[.12,.28,1.5],[.09,.31],[0,.31]],4,Math.PI/4),M.tuile,[0,.52,0]);part(G,bloc(.11,.12,.11,.025),M.fer,[0,.88,0]);G.scale.setScalar(s);return G}
export function lampadaire(){const G=grp();part(G,bloc(.46,.2,.46,.04),M.pierre,[0,.1,0]);part(G,bloc(.3,.16,.3,.03),M.pierre,[0,.27,0]);part(G,bloc(.13,1.3,.13,.025),M.fer,[0,.97,0]);part(G,bloc(.22,.08,.22,.02),M.fer,[0,1.4,0]);const t=tete();t.position.y=1.6;G.add(t);return G}
// lanterne de guirlande : papier à 8 pans, 2 cerclages, coiffes de fer. Origine en haut, au fil.
export function lanterne(f=feu){const G=grp();part(G,tour([[.12,-.62],[.29,-.46],[.29,-.28],[.12,-.12]],8,.39),f);for(const y of[-.37])part(G,tour([[.27,y-.025],[.315,y-.025],[.315,y+.025],[.27,y+.025]],8,.39),M.fer,undefined,undefined,false);for(const y of[-.64,-.13])part(G,tour([[0,y],[.11,y,1.4],[.11,y+.07,1.5],[0,y+.07]],8,.39),M.fer);part(G,bloc(.04,.1,.04,.01),M.fer,[0,-.03,0],undefined,false);return G}
