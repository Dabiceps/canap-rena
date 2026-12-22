// Planches des armes v2. m = grille, carte, mains, iso, sil ; d = D, E ou F
import {T,V,U,align} from './kit.js';
import {ARMES,forge} from './acier.js';
import {fig} from './base.js';
const q=new URLSearchParams(location.search),W=+q.get('w')||1920,H=+q.get('h')||1080,mode=q.get('m')||'grille',dir=q.get('d')||'D',PC=['#D8403A','#2F7FE0','#F2B91E','#2FB58A'],EN=['feu','glace','foudre'];
const R=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true});R.setPixelRatio(1);R.setSize(W,H);R.shadowMap.enabled=true;R.shadowMap.type=T.PCFSoftShadowMap;U.res.value.set(W,H);
const S=new T.Scene();S.background=new T.Color('#14131F');const key=new T.DirectionalLight('#FFE3B8',3.5);key.castShadow=true;key.shadow.mapSize.set(4096,4096);key.shadow.bias=-.0006;key.shadow.normalBias=.02;key.shadow.radius=2;
S.add(key,key.target,new T.HemisphereLight('#A9A2E0','#8a5f58',1.5));
const rnd=(s=>()=>(s=(s*16807)%2147483647)/2147483647)(77);
function floorTex(){const c=document.createElement('canvas');c.width=c.height=2048;const g=c.getContext('2d');
 for(let r=0;r<16;r++){let x=-rnd()*400;while(x<2048){const w=280+rnd()*340;g.fillStyle=`hsl(${30+rnd()*8},${24+rnd()*8}%,${57+rnd()*8}%)`;g.fillRect(x,r*128,w,128);g.strokeStyle='rgba(84,66,58,.5)';g.lineWidth=3;g.strokeRect(x,r*128,w,128);x+=w}}
 for(let i=0;i<900;i++){const x=rnd()*2048,y=rnd()*2048,l=80+rnd()*300;g.strokeStyle=rnd()<.5?`rgba(236,210,170,${.05+rnd()*.12})`:`rgba(96,80,74,${.04+rnd()*.09})`;g.lineWidth=6+rnd()*34;g.lineCap='round';g.beginPath();g.moveTo(x,y);g.quadraticCurveTo(x+l/2,y+rnd()*30-15,x+l,y+rnd()*20-10);g.stroke()}
 const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;t.wrapS=t.wrapT=T.RepeatWrapping;return t}
const cs=[],ortho=mode==='grille'||mode==='sil',cam=ortho?new T.OrthographicCamera(-1,1,1,-1,.1,60):new T.PerspectiveCamera(28,W/H,.1,200);
const look=(t,pitch,dist,yaw=0)=>{const p=pitch*Math.PI/180,y=yaw*Math.PI/180;cam.position.set(t.x+Math.sin(y)*Math.cos(p)*dist,t.y+Math.sin(p)*dist,t.z+Math.cos(y)*Math.cos(p)*dist);cam.lookAt(t)};
const light=(t,a=-38,e=46,d=14,s=6)=>{a*=Math.PI/180;e*=Math.PI/180;key.target.position.copy(t);key.position.set(t.x+Math.sin(a)*Math.cos(e)*d,t.y+Math.sin(e)*d,t.z+Math.cos(a)*Math.cos(e)*d);Object.assign(key.shadow.camera,{left:-s,right:s,top:s,bottom:-s,far:40})};
const ground=(w,h)=>{const ft=floorTex();ft.repeat.set(w/8,h/8);const f=new T.Mesh(new T.PlaneGeometry(w,h),new T.MeshLambertMaterial({map:ft}));f.rotation.x=-Math.PI/2;f.receiveShadow=true;S.add(f)};
function show(d,i,P,el,x,y,yaw,tilt=0){const w=ARMES[d][i],o=new T.Group(),c=forge(d,i,P,el);cs.push(c);if(w.rot)c.g.rotation.z=-Math.PI/2;else c.g.rotation.z=-tilt;o.add(c.g);const b=new T.Box3().setFromObject(o),g=new T.Group();o.position.copy(b.getCenter(V(0,0,0))).negate();g.add(o);g.rotation.set(.1,yaw,0);g.position.set(x,y,0);S.add(g);const s=b.getSize(V(0,0,0));if(mode==='grille')g.scale.setScalar(Math.min(1.35,2.06/s.y,1.16/s.x));return{g,s}}
// poses : dir pointe, up normale du plat ; deux = main gauche sur la poignée à cette distance
const POSE=[
 {lean:[0,.02],tw:.4,hl:[.42,1.0,-.06],hr:[-.42,1.12,.34],fl:[.2,0,.2],fr:[-.2,0,-.16],dir:[-.28,.92,.22],up:[.35,-.1,.95]},
 {lean:[0,.03],tw:.3,hr:[-.26,1.0,.36],deux:.2,fl:[.24,0,.14],fr:[-.24,0,-.12],dir:[-.55,.82,.12],up:[.15,.0,1]},
 {lean:[0,.03],tw:-.3,hl:[.42,1.1,.1],hr:[-.36,1.22,.36],fl:[.2,0,.2],fr:[-.2,0,-.16],dir:[-.15,.95,.3],up:[.4,-.2,.9]},
 {lean:[.02,.04],tw:-.4,hr:[-.34,.95,.06],hl:[.1,1.08,.42],fl:[.24,0,.26],fr:[-.22,0,-.22],thrust:1},
 {lean:[-.01,0],tw:-.5,aim:[.62,.03,.78],hl:[.46,1.36,.44],hr:[.1,1.36,.14],fl:[.22,0,.2],fr:[-.2,0,-.18],hyaw:.45},
 {lean:[0,.03],tw:.2,hr:[-.1,1.1,.32],hl:[.06,1.06,.52],fl:[.2,0,.2],fr:[-.2,0,-.16],dir:[.18,-.02,1],up:[0,1,.05]},
 {lean:[0,.01],tw:.2,hl:[.36,1.02,.34],hr:[-.46,1.34,.28],fl:[.16,0,.16],fr:[-.16,0,-.1],dir:[.1,1,-.3],up:[-.1,.3,1],gauche:1}];
if(dir==='G'){POSE[6]={lean:[0,.03],tw:.3,hl:[.42,1.05,.1],hr:[-.5,1.12,.26],fl:[.22,0,.2],fr:[-.22,0,-.16],dir:[.1,.97,.2],up:[-.35,.1,-.93]}}
function armed(d,i,who,el){const p={...POSE[i]},nd=p.dir&&V(...p.dir).normalize();if(p.deux){const h=V(...p.hr).addScaledVector(nd,-p.deux);p.hl=[h.x,h.y,h.z]}
 p.arme=(C,J)=>{const add=(h,y,z)=>{const c=forge(d,i,C.P,el);c.g.matrixAutoUpdate=false;c.g.matrix.copy(align(h,y,z));C.g.add(c.g);cs.push(c)};
  // le centre du poing est un peu au-delà du poignet
  const fist=(h,e)=>h.clone().addScaledVector(h.clone().sub(e).normalize(),.035);const a=fist(J.hR,J.eR),b=fist(J.hL,J.eL);
  if(p.aim){const n=V(...p.aim).normalize();add(b,n,V(n.z,.25,-n.x))}else if(p.thrust){const n=b.clone().sub(a).normalize();add(a.clone().lerp(b,.5),n,V(0,1,0).lerp(V(-n.z,0,n.x),.4))}else add(p.gauche?b:a,nd,V(...p.up))};
 const C=fig('N',who,p)(PC[who]);cs.push(C);return C}
const text=[];let out;const bgc='#5b5570';
if(mode==='grille'){S.background=new T.Color(bgc);const vh=4.5,vw=vh*W/H;Object.assign(cam,{left:-vw/2,right:vw/2,top:vh/2,bottom:-vh/2});cam.updateProjectionMatrix();cam.position.set(0,0,20);cam.lookAt(0,0,0);light(V(0,0,0),-40,40,14,6);U.px.value=2.2;
 ARMES[dir].forEach((w,i)=>{const x=(i-3)*1.14;show(dir,i,PC[i%4],0,x,1.2,.35);show(dir,i,PC[i%4],EN[i%3],x,-1.05,.35);text.push([w.n,(x/vw+.5)*W,H-14])})}
else if(mode==='carte'){S.background=new T.Color(bgc);const i=+q.get('i'),tl=i<4?.5:0,a=show(dir,i,PC[i%4],0,0,0,.25,tl),b=show(dir,i,PC[i%4],EN[i%3],0,0,.25,tl),s=a.s,t=b.s,h=Math.max(s.y,t.y),gap=i<4?Math.max(.42,h*.42):(s.x+t.x)/2+.08;a.g.position.x=-gap/2;b.g.position.x=gap/2;light(V(0,0,0),-40,40,14,3);U.px.value=2.4;look(V(i<4?0:(t.x-s.x)/4,0,0),6,Math.max(h*1.1,(gap+(s.x+t.x)/2+.08)/(W/H))/2/Math.tan(14*Math.PI/180)+.2)}
else if(mode==='mains'){S.background=new T.Color(bgc);const ry=[.1,.25,-.2,-.1],px=dir==='G'?[-2.55,-.85,.5,2.45]:q.get('s')==='2'?[-2.3,-.95,.75,2.0]:[-1.9,-.45,.95,2.3],set=q.get('s')==='2'?[2,4,5,6]:[0,1,3,6];(q.get('s')==='2'?[0,1,2,3]:[0,1,2,3]).forEach(k=>{const c=armed(dir,set[k],k,q.get('s')==='2'?EN[k%3]:0);c.g.position.x=px[k];c.g.rotation.y=ry[k];S.add(c.g)});ground(7.6,3.4);look(V(-.1,1.12,0),14,8);light(V(0,1,0),-30,48)}
else if(mode==='iso'){U.px.value=1.9;ground(14,14);const bm=new T.MeshLambertMaterial({color:'#7d7488'});for(const[x,z]of[[-3.2,-1.2],[-3.2,-.2],[.2,-3.4],[1.2,-3.4]]){const b=new T.Mesh(new T.BoxGeometry(1,1,1),bm);b.position.set(x,.5,z);b.castShadow=b.receiveShadow=true;S.add(b)}
 const pos=[[2.5,2.6],[2.6,-1.7],[-1.1,-.9],[-1.2,2.9]],ry=[-.5,-1.0,.9,1.5];(dir==='G'?[1,2,6,3]:[1,0,4,3]).forEach((w,j)=>{const c=armed(dir,w,j,j%2?0:EN[j]);c.g.position.set(pos[j][0],0,pos[j][1]);c.g.rotation.y=ry[j]+.4;S.add(c.g);const r=new T.Mesh(new T.RingGeometry(.62,.7,48),new T.MeshBasicMaterial({color:PC[j]}));r.rotation.x=-Math.PI/2;r.position.set(pos[j][0],.012,pos[j][1]);S.add(r)});look(V(.6,.4,.7),50,15,45);light(V(0,0,0),-20,48,18,9)}
if(mode==='sil'){out=document.createElement('canvas');out.width=W;out.height=H;const g=out.getContext('2d');g.fillStyle='#efe9df';g.fillRect(0,0,W,H);g.globalCompositeOperation='multiply';const bk=new T.MeshBasicMaterial({color:'#17131f',side:T.DoubleSide});S.background=new T.Color('#fff');Object.assign(cam,{left:-1.3,right:1.3,top:1.3,bottom:-1.3});cam.updateProjectionMatrix();cam.position.set(0,0,20);cam.lookAt(0,0,0);
 for(const[y,px,lean]of[[90,72,1],[H*.6,176,0]])for(let i=0;i<7;i++){const a=show(dir,i,PC[0],'feu',0,0,.3);if(lean)a.g.rotation.set(-.9,.5,-.6);a.g.traverse(o=>{if(o.userData.body)o.material=bk;else if(o.userData.line)o.visible=false});const n=Math.round(2.6*px);R.setSize(n,n);R.render(S,cam);g.drawImage(R.domElement,Math.round(W/14*(2*i+1)-n/2),Math.round(y-n/2));S.remove(a.g)}}
else{R.render(S,cam);out=document.createElement('canvas');out.width=W;out.height=H;const g=out.getContext('2d');g.drawImage(R.domElement,0,0);
 const bk=new T.MeshBasicMaterial({color:0,side:T.DoubleSide}),gs=new Set(cs.map(c=>c.gl));S.background=new T.Color(0);S.traverse(m=>{if(m.userData.line)m.visible=false;else if(m.isMesh&&!gs.has(m.material))m.material=bk});R.render(S,cam);g.globalCompositeOperation='lighter';const z=mode==='iso'?.6:.8;for(const[b,a]of[[5,.45],[18,.5]]){g.filter=`blur(${b*z}px)`;g.globalAlpha=a;g.drawImage(R.domElement,0,0)}
 g.filter='none';g.globalAlpha=1;g.globalCompositeOperation='source-over';g.font='600 22px Arial';g.textAlign='center';g.fillStyle='#f4efe6';for(const[t,x,y]of text)g.fillText(t,x,y)}
document.body.append(out);window.done=1;
