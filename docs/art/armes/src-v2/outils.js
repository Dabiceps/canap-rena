// Outils de modelage des armes. Repère local : main à l'origine, +y vers la pointe, x la largeur, z l'épaisseur.
import {T,V,mix,eul,cap,ell,sheet} from './kit.js';
export const NIGHT='#34304a',INK='#221b33',CREAM='#f3e6cf',IVORY='#f1ece2',LAQ='#2a2342',PI=Math.PI,gl={glow:1,noLine:1};
export const bz=(...p)=>t=>{let q=p.map(a=>a.clone());while(q.length>1)q=q.slice(1).map((b,i)=>q[i].clone().lerp(b,t));return q[0]};
export const M=(p,q,s=1)=>new T.Matrix4().compose(p,q||eul(),V(s,s,s));
// normales lissées sous l'angle donné, arêtes franches au-dessus
export function crease(G,a=.76){G=G.index?G.toNonIndexed():G;const p=G.attributes.position,n=p.count,F=[],H={},k=i=>Math.round(p.getX(i)*4e3)+','+Math.round(p.getY(i)*4e3)+','+Math.round(p.getZ(i)*4e3);
 for(let i=0;i<n;i+=3){const A=V(0,0,0).fromBufferAttribute(p,i),B=V(0,0,0).fromBufferAttribute(p,i+1).sub(A),D=V(0,0,0).fromBufferAttribute(p,i+2).sub(A),N=B.cross(D);F.push(N);for(let j=0;j<3;j++)(H[k(i+j)]||(H[k(i+j)]=[])).push(N)}
 const o=new Float32Array(n*3);for(let i=0;i<n;i++){const f=F[i/3|0],fl=f.length()||1,s=V(0,0,0);for(const g of H[k(i)])if(g.dot(f)>=a*fl*g.length())s.add(g);s.normalize();o.set([s.x,s.y,s.z],i*3)}G.setAttribute('normal',new T.BufferAttribute(o,3));return G}
const SEC={round:Array.from({length:16},(_,i)=>[Math.cos(i/8*PI),Math.sin(i/8*PI)]),dia:[[1,0],[0,1],[-1,0],[0,-1]],hex:[[1,0],[.5,1],[-.5,1],[-1,0],[-.5,-1],[.5,-1]],bar:[[1,.6],[.75,1],[-.75,1],[-1,.6],[-1,-.6],[-.75,-1],[.75,-1],[1,-.6]]};
// balayage d'une section le long d'une courbe ; w(t), h(t) demi-largeur et demi-épaisseur ; paint(t,facette)->couleur
export function sweep(C,P,w,h,c,{n=70,sec='round',N=V(0,0,1),paint,t0=0,t1=1,...o}={}){const S=SEC[sec],m=S.length,R=[],f=x=>typeof x==='function'?x:()=>x;w=f(w);h=f(h);const NN=f(N),tt=i=>mix(t0,t1,i/n);
 for(let i=0;i<=n;i++){const t=tt(i),p=P(t),d=P(Math.min(1,t+.004)).sub(P(Math.max(0,t-.004))).normalize(),s=d.clone().cross(NN(t)).normalize(),q=s.clone().cross(d),a=w(t);R.push(S.map(([x,y])=>p.clone().addScaledVector(s,x*a).addScaledVector(q,y*h(t))))}
 const X=[],K=[],put=(k,t,...v)=>v.forEach(q=>{X.push(q.x,q.y,q.z);K.push([t,k])});
 for(let i=0;i<n;i++)for(let j=0;j<m;j++){const k=(j+1)%m,a=R[i][j],b=R[i][k],e=R[i+1][j],g=R[i+1][k];put(j,tt(i+.5),a,b,g,a,g,e)}
 for(const i of[0,n])for(let j=1;j<m-1;j++){const a=R[i][0],b=R[i][j],e=R[i][j+1];i?put(-1,t1,a,b,e):put(-1,t0,a,e,b)}
 const G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(X,3));let q=0;return C.geo(crease(G,sec==='round'?.3:.76),c,{...o,paint:paint&&(()=>{const[t,k]=K[q++];return[paint(t,k)]})})}
const shp=p=>new T.Shape(p.map(a=>new T.Vector2(a[0],a[1])));
const area=p=>p.reduce((s,a,i)=>{const b=p[(i+1)%p.length];return s+a[0]*b[1]-b[0]*a[1]},0);
export const inset=(p,d)=>{const s=Math.sign(area(p)),n=p.length;return p.map((a,i)=>{const b=p[(i+n-1)%n],c=p[(i+1)%n],u=[a[0]-b[0],a[1]-b[1]],v=[c[0]-a[0],c[1]-a[1]],lu=Math.hypot(...u)||1,lv=Math.hypot(...v)||1,n1=[-u[1]/lu,u[0]/lu],n2=[-v[1]/lv,v[0]/lv],k=Math.max(.35,1+n1[0]*n2[0]+n1[1]*n2[1]);return[a[0]+s*d*(n1[0]+n2[0])/k,a[1]+s*d*(n1[1]+n2[1])/k]})};
// plaque découpée à arêtes biseautées
export function plate(C,out,holes,c,{d=.04,b=.012,mat,...o}={}){const s=shp(b?inset(out,b):out);holes.forEach(h=>s.holes.push(new T.Path((b?inset(h,-b):h).map(a=>new T.Vector2(a[0],a[1])))));const G=new T.ExtrudeGeometry(s,{depth:Math.max(.001,d-2*b),bevelEnabled:!!b,bevelSize:b,bevelThickness:b,bevelSegments:1,curveSegments:1});G.translate(0,0,-d/2+b);return C.geo(crease(G),c,{mat,...o})}
export const film=(C,p,o={})=>plate(C,p,[],'PL',{...o,d:.014,b:0,...gl});
export const ellp=(cx,cy,a,b,n=40,t0=0,t1=2*PI)=>Array.from({length:n},(_,i)=>{const t=mix(t0,t1,i/(t1-t0>6.2?n:n-1));return[cx+Math.cos(t)*a,cy+Math.sin(t)*b]});
export const smooth=(p,n=90)=>new T.CatmullRomCurve3(p.map(a=>V(a[0],a[1],0)),true,'centripetal').getPoints(n).slice(0,-1).map(a=>[a.x,a.y]);
export const grip=(C,a,b,r=.021,c=INK,band=CREAM)=>sweep(C,bz(V(0,a,0),V(0,b,0)),r,r,c,{n:26,paint:t=>Math.floor(t*26)%5===2?band:c});
export const bolt=(C,y0,y1,z=0)=>{sweep(C,bz(V(0,y0,z),V(0,y1,z)),t=>t>.84?.034*(1-t)/.16+.001:.011,t=>t>.84?.02*(1-t)/.16+.001:.011,'PL',{...gl,n:40,sec:'dia'});for(const S of[1,-1])sweep(C,bz(V(0,y0+.1,z),V(S*.05,y0-.03,z)),.008,.014,'PL',{...gl,n:4,sec:'dia'})};
export const cord=(C,a,m,b,on)=>{for(const[p,q]of[[a,m],[m,b]])sweep(C,bz(p,q),on?.0075:.0045,on?.0075:.0045,on?'PL':CREAM,{n:4,glow:on,noLine:1})};
// bande de tissu : endroit à la couleur du joueur, liseré crème, revers éteint (nuit) ou allumé
export function band(C,f,nu,nv,on,{th=.016,tr=.1,ends='',lit=1,flip=0,out='P',both}={}){const W=nu+1,N=W*(nv+1);let i=0;C.geo(sheet(f,nu,nv,th),out,{paint:()=>{const s=(i/N|0)%2,j=i++%N,u=(j%W)/nu,v=(j/W|0)/nv;if(u<tr||u>1-tr||ends.includes('e')&&v>.955||ends.includes('s')&&v<.045)return[CREAM];return[(s^flip)&&!both?NIGHT:out]}});
 if(on&&lit){const g=(u,v)=>{const a=mix(tr*1.15,1-tr*1.15,u),e=.004,p=f(a,v),du=f(Math.min(1,a+e),v).sub(f(Math.max(0,a-e),v)),dv=f(a,Math.min(1,v+e)).sub(f(a,Math.max(0,v-e)));return p.addScaledVector(du.cross(dv).normalize(),(flip?1:-1)*(th/2+.006))};C.geo(sheet(g,nu,nv,.003),'PL',gl)}}
export const streamer=(C,a,d,len,w,on,ph=0)=>band(C,(u,v)=>{const x=(u-.5)*2*w*(1-.55*v);return a.clone().addScaledVector(d,v*len).add(V(x*.8+Math.sin(v*7+ph)*.05*v,-.1*v*v*len,Math.sin(v*6+ph)*.07*v+x*.6))},8,34,on,{ends:'e',tr:.14,lit:0,both:1});
export const knot=(C,p,s,c='P')=>C.sdf([ell(p,s*1.1,s*.8,s*.85),ell(p.clone().add(V(s*.35,s*.1,s*.25)),s*.7,s*.6,s*.6)],c,{k:.01,cell:.007});
export {T,V,mix,eul,cap,ell,sheet};
