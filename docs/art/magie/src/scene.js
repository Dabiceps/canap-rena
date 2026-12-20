// Rendu de la magie. m = clip (un exemple) | el (3 éléments, même joueur) | combat (4 sorts en même temps)
// d = A|B|C, x = proj|expl|trail|sword|dash, o = 0 soleil et ombre, 1 tout à l'ombre ; window.shot(t) rend l'instant t (0 à 1) et renvoie un JPEG
import {T,V,U} from './kit.js';import {hero} from './heros.js';import {Fx,VOID} from './outils.js';import {PAL,JOUEURS as COL} from './palettes.js';
import {vif} from './vif.js';import {entaille} from './entaille.js';import {meute} from './meute.js';
const q=new URLSearchParams(location.search),W=+q.get('w')||960,H=+q.get('h')||600,d=q.get('d')||'A',m=q.get('m')||'clip',x=q.get('x')||'proj',D={A:vif,B:entaille,C:meute}[d],P=PAL[q.get('p')||d];
const R=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true});R.setSize(W,H);R.shadowMap.enabled=true;R.shadowMap.type=T.PCFSoftShadowMap;document.body.append(R.domElement);U.res.value.set(W,H);
const S=new T.Scene();S.background=new T.Color('#2E7286');let sd=77;const rnd=()=>(sd=(sd*16807)%2147483647)/2147483647,rr=(a,b)=>a+(b-a)*rnd();
const key=new T.DirectionalLight('#FFE2AE',3.3);key.castShadow=true;key.shadow.mapSize.set(2048,2048);key.shadow.bias=-.0006;key.shadow.normalBias=.03;key.shadow.radius=2.5;Object.assign(key.shadow.camera,{left:-11,right:11,top:11,bottom:-11,far:60});key.position.set(-10,23,17);S.add(key,key.target,new T.HemisphereLight('#b9b7cf','#8f8b9c',1.95));
// sol peint, valeurs de la map A (la plus claire des trois)
const sz=2048,cv=document.createElement('canvas');cv.width=cv.height=sz;{const g=cv.getContext('2d'),u=sz/14;g.fillStyle='#C3BEB1';g.fillRect(0,0,sz,sz);for(let r=0;r<14;r++){let X=-rnd()*u;while(X<sz){const w=rr(.8,1.9)*u;g.fillStyle=`hsl(43,13%,${72+rr(-2.5,2.5)}%)`;g.fillRect(X,r*u,w,u);g.strokeStyle='#8E8A86';g.globalAlpha=.6;g.lineWidth=3;g.strokeRect(X,r*u,w,u);g.globalAlpha=1;X+=w}}for(let i=0;i<900;i++){g.strokeStyle=rnd()<.5?'#E6D8B6':'#6A6590';g.globalAlpha=rr(.02,.08);g.lineWidth=rr(6,30);const X=rnd()*sz,Y=rnd()*sz;g.beginPath();g.moveTo(X,Y);g.lineTo(X+rr(-180,180),Y+rr(-40,40));g.stroke()}}
const tx=new T.CanvasTexture(cv);tx.colorSpace=T.SRGBColorSpace;tx.anisotropy=8;const fl=new T.Mesh(new T.BoxGeometry(14,.6,14),[0,0,1,0,0,0].map(k=>new T.MeshLambertMaterial(k?{map:tx}:{color:'#6C6584'})));fl.position.y=-.3;fl.receiveShadow=true;S.add(fl);
const cam=new T.PerspectiveCamera(28,W/H,.5,200),look=(t,p,r,y=45)=>{p*=Math.PI/180;y*=Math.PI/180;cam.position.set(t.x+Math.sin(y)*Math.cos(p)*r,t.y+Math.sin(p)*r,t.z+Math.cos(y)*Math.cos(p)*r);cam.lookAt(t);cam.updateMatrixWorld()};
const acts=[];function who(i,pos,ry,ex,el){const h=hero(i,i,-1)(COL[i]);h.g.position.copy(pos);h.g.rotation.y=ry;const F=new Fx(COL[i],P);F.g.position.copy(pos);F.g.rotation.y=ry;const r=new T.Mesh(new T.RingGeometry(.6,.7,48),new T.MeshBasicMaterial({color:COL[i]}));r.rotation.x=-Math.PI/2;r.position.copy(pos).y=.008;S.add(h.g,F.g,r);acts.push({h,F,r,pos,ry,ex,el})}
const shade=(X,Z,w,l,ry)=>{const b=new T.Mesh(new T.BoxGeometry(w,.1,l),new T.MeshBasicMaterial({colorWrite:false,depthWrite:false})),h=9;b.position.set(X-10/23*h,h,Z+17/23*h);b.rotation.y=ry;b.castShadow=true;S.add(b)};
const A=115*Math.PI/180,fw=(a,l)=>V(Math.sin(a)*l,0,Math.cos(a)*l),EX={proj:[1,'fire'],expl:[0,'ice'],trail:[3,'fire'],sword:[2,'shock'],dash:[0,'shock']};
if(m==='clip'){U.px.value=1.7;const[i,el]=EX[x],mid=x==='sword'?.5:2.15;who(i,fw(A,-mid),A,x,el);if(x==='proj'||x==='expl')who((i+2)%4,fw(A,(x==='proj'?4.75:5.6)-mid),A+Math.PI,null);look(V(0,.75,0),48,x==='sword'?9.5:12.6)}
else if(m==='el'){U.px.value=1.5;['fire','ice','shock'].forEach((e,k)=>who(1,V(1,0,1).multiplyScalar((k-1)*(x==='expl'?3.3:2.5)).add(fw(A,-2.1)),A,x,e));look(V(.2,.5,.2),52,x==='expl'?24:20)}
else{U.px.value=1.4;if(+q.get('o'))shade(0,0,30,30,0);else shade(3.6,3.6,18,10.2,Math.PI/4);
 who(0,V(-4.6,0,-1.9),1.15,'proj','fire');who(1,V(3.6,0,-4.6),-.75,'expl','ice');who(2,V(4.6,0,1.4),-1.9,'sword','shock');who(3,V(-3.4,0,4.6),1.75,'trail','fire');look(V(.1,0,.1),50,23.5)}
for(const a of acts)a.F.cam=cam.position.clone().sub(a.pos).applyAxisAngle(V(0,1,0),-a.ry).normalize();
function draw(t){for(const a of acts){const{h,F}=a;F.begin(t);let s=1,sx=1,z=0,y=1;if(a.ex){const r=D[a.ex](F,t,a.el);if(r){s=r.s;sx=r.sx??1;z=r.z}y=1-(t<.18?Math.sin(t/.18*Math.PI)*.1:0);if(a.ex==='sword')h.g.rotation.y=a.ry+(t<.22?-1.1*t/.22:t<.42?-1.1+2.2*(t-.22)/.2:1.1*Math.max(0,1-(t-.42)/.4));h.g.position.copy(a.pos).add(fw(a.ry,z));a.r.position.copy(h.g.position).y=.008}
  else{const k=x==='proj'&&t>.48&&t<.8?Math.sin((t-.48)/.32*Math.PI):0;h.g.position.copy(a.pos).add(fw(A,k*.35))}
  h.g.visible=s>.03;h.g.scale.set(sx*(1+(1-y)*.6),Math.max(.03,s*y),1+(1-y)*.6)}
 VOID.uniforms.s.value=W/960*(m==='combat'?.9:1);R.render(S,cam)}
window.shot=(t,gray)=>{draw(t);if(!gray)return R.domElement.toDataURL('image/jpeg',.94);const c=document.createElement('canvas');c.width=W;c.height=H;const g=c.getContext('2d');g.filter='grayscale(1)';g.drawImage(R.domElement,0,0);return c.toDataURL('image/jpeg',.94)};
draw(+q.get('t')||.36);window.done=1;
