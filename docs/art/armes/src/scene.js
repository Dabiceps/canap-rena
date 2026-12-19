// Planches des armes. m = grille (repos et attaque), carte (une arme), mains, iso (vue de jeu), sil (aplats noirs) ; d = A, B ou C
import {T,V,U,align,toon,Char} from './kit.js';
import {A} from './etoffe.js';
import {B} from './creux.js';
import {D} from './carapaces.js';
import {mannequin,spell} from './heros.js';
const FAM={A,B,C:D};
const arme=(d,i,P,on)=>{const C=new Char(P);C.m=toon({flat:1});FAM[d][i].f(C,on);return C};
const q=new URLSearchParams(location.search),W=+q.get('w')||1920,H=+q.get('h')||1080,mode=q.get('m')||'grille',dir=q.get('d')||'A',PC=['#D8403A','#2F7FE0','#F2B91E','#2FB58A'];
const R=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true});R.setPixelRatio(1);R.setSize(W,H);R.shadowMap.enabled=true;R.shadowMap.type=T.PCFSoftShadowMap;U.res.value.set(W,H);
const S=new T.Scene();S.background=new T.Color('#14131F');const key=new T.DirectionalLight('#FFE3B8',3.5);key.castShadow=true;key.shadow.mapSize.set(4096,4096);key.shadow.bias=-.0006;key.shadow.normalBias=.02;key.shadow.radius=2;
S.add(key,key.target,new T.HemisphereLight('#A9A2E0','#8a5f58',1.5));
const rnd=(s=>()=>(s=(s*16807)%2147483647)/2147483647)(77);
function floorTex(){const c=document.createElement('canvas');c.width=c.height=2048;const g=c.getContext('2d');g.fillStyle='#b79f80';g.fillRect(0,0,2048,2048);
 for(let r=0;r<16;r++){let x=-rnd()*400;while(x<2048){const w=280+rnd()*340;g.fillStyle=`hsl(${30+rnd()*8},${24+rnd()*8}%,${57+rnd()*8}%)`;g.fillRect(x,r*128,w,128);g.strokeStyle='rgba(84,66,58,.5)';g.lineWidth=3;g.strokeRect(x,r*128,w,128);x+=w}}
 for(let i=0;i<900;i++){const x=rnd()*2048,y=rnd()*2048,l=80+rnd()*300;g.strokeStyle=rnd()<.5?`rgba(236,210,170,${.05+rnd()*.12})`:`rgba(96,80,74,${.04+rnd()*.09})`;g.lineWidth=6+rnd()*34;g.lineCap='round';g.beginPath();g.moveTo(x,y);g.quadraticCurveTo(x+l/2,y+rnd()*30-15,x+l,y+rnd()*20-10);g.stroke()}
 const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;t.wrapS=t.wrapT=T.RepeatWrapping;return t}
const cs=[],ortho=mode==='grille'||mode==='sil',cam=ortho?new T.OrthographicCamera(-1,1,1,-1,.1,60):new T.PerspectiveCamera(28,W/H,.1,200);
const look=(t,pitch,dist,yaw=0)=>{const p=pitch*Math.PI/180,y=yaw*Math.PI/180;cam.position.set(t.x+Math.sin(y)*Math.cos(p)*dist,t.y+Math.sin(p)*dist,t.z+Math.cos(y)*Math.cos(p)*dist);cam.lookAt(t)};
const light=(t,a=-38,e=46,d=14,s=6)=>{a*=Math.PI/180;e*=Math.PI/180;key.target.position.copy(t);key.position.set(t.x+Math.sin(a)*Math.cos(e)*d,t.y+Math.sin(e)*d,t.z+Math.cos(a)*Math.cos(e)*d);Object.assign(key.shadow.camera,{left:-s,right:s,top:s,bottom:-s,far:40})};
const ground=(w,h)=>{const ft=floorTex();ft.repeat.set(w/8,h/8);const f=new T.Mesh(new T.PlaneGeometry(w,h),new T.MeshLambertMaterial({map:ft}));f.rotation.x=-Math.PI/2;f.receiveShadow=true;S.add(f)};
// une arme de présentation : droite, centrée en (x,y)
function show(d,i,P,on,x,y,yaw){const w=FAM[d][i],o=new T.Group(),n=w.pair?2:1;for(let k=0;k<n;k++){const c=arme(d,i,P,on);cs.push(c);if(w.pair){c.g.position.set(k?.14:-.14,k?.38:-.38,0);c.g.scale.setScalar(1.15)}if(w.rot)c.g.rotation.z=-Math.PI/2;o.add(c.g)}const b=new T.Box3().setFromObject(o),g=new T.Group();o.position.copy(b.getCenter(V(0,0,0))).negate();g.add(o);g.rotation.set(.1,yaw,0);g.position.set(x,y,0);S.add(g);const s=b.getSize(V(0,0,0));if(mode==='grille')g.scale.setScalar(Math.min(1,2.06/s.y,1.22/s.x));return{g,s}}
const POSE=[
 {lean:[-.02,.06],tw:.5,hr:[-.44,1.12,.36],hl:[.42,1.05,-.1],fl:[.2,0,.24],fr:[-.2,0,-.2],dir:[-.3,.9,.3],up:[.4,-.1,.9]},
 {lean:[0,.05],tw:.3,hr:[-.2,1.06,.36],hl:[-.07,.92,.38],fl:[.24,0,.14],fr:[-.24,0,-.1],dir:[-.62,.76,.1],up:[.1,.1,1]},
 {lean:[-.02,0],tw:-.5,aim:[.62,.03,.78],hl:[.44,1.36,.46],hr:[.12,1.36,.1],fl:[.22,0,.2],fr:[-.18,0,-.18],hyaw:.5},
 {lean:[0,.06],tw:.2,hr:[-.08,1.12,.3],hl:[.04,1.06,.5],fl:[.2,0,.2],fr:[-.2,0,-.16],dir:[.18,-.04,1],up:[0,1,.1]},
 {lean:[0,.02],tw:.2,hl:[.36,1.08,.32],hr:[-.46,1.36,.3],fl:[.14,0,.16],fr:[-.16,0,-.1],dir:[.12,1,-.3],up:[.1,.3,1],cast:1},
 {lean:[.04,.08],tw:-.4,hr:[-.3,.98,.08],hl:[.1,1.1,.4],fl:[.24,0,.28],fr:[-.22,0,-.24],thrust:1},
 {A:{lean:[-.02,.04],tw:.3,hr:[-.36,1.5,.1],hl:[-.16,1.22,.32],fl:[.22,0,.18],fr:[-.22,0,-.14],dir:[-.5,.8,-.25],up:[.2,.3,1]},B:{lean:[0,.05],tw:.5,hr:[-.5,1.2,.34],hl:[.4,1.15,.2],fl:[.22,0,.22],fr:[-.2,0,-.18],dir:[-.2,1,.1],up:[-.35,-.1,1]},C:{lean:[0,.08],tw:.3,hl:[.32,1.3,.42],hr:[-.34,1.1,.34],fl:[.22,0,.22],fr:[-.22,0,-.16],fists:1}}];
function armed(d,i,who,out,P,on=1){const ps=POSE[i][d]||POSE[i],{C,J}=mannequin(who,out,ps,P);cs.push(C);const add=(h,y,z)=>{const c=arme(d,i,P,on);c.g.matrixAutoUpdate=false;c.g.matrix.copy(align(h,y,z));C.g.add(c.g);cs.push(c)};
 if(ps.aim){const a=V(...ps.aim).normalize();add(J.hL,a,V(a.z,.25,-a.x))}
 else if(ps.thrust){const a=J.hL.clone().sub(J.hR).normalize();add(J.hR.clone().lerp(J.hL,.5),a,V(0,1,0).lerp(V(-a.z,0,a.x),.45))}
 else if(ps.fists)for(const[h,e,s]of[[J.hL,J.eL,1],[J.hR,J.eR,-1]]){const a=h.clone().sub(e).normalize();add(h.clone().addScaledVector(a,.03),a,V(s*.45,.8,.45))}
 else if(ps.cast){add(J.hL,V(...ps.dir),V(...ps.up));if(on)spell(C,J.hR.clone().add(V(-.03,.2,.05)))}
 else add(J.hR,V(...ps.dir),V(...ps.up));return C}
const text=[];let out;
if(mode==='grille'){S.background=new T.Color('#57506e');const vh=4.5,vw=vh*W/H;Object.assign(cam,{left:-vw/2,right:vw/2,top:vh/2,bottom:-vh/2});cam.updateProjectionMatrix();cam.position.set(0,0,20);cam.lookAt(0,0,0);light(V(0,0,0),-40,40,14,6);U.px.value=2.2;
 FAM[dir].forEach((w,i)=>{const x=(i-3)*1.14;show(dir,i,PC[i%4],0,x,1.2,.45);show(dir,i,PC[i%4],1,x,-1.05,.45);text.push([w.n,(x/vw+.5)*W,H-14])})}
else if(mode==='carte'){S.background=new T.Color('#57506e');const i=+q.get('i'),a=show(dir,i,PC[i%4],0,0,0,.5),b=show(dir,i,PC[i%4],1,0,0,.5),s=a.s,t=b.s,h=Math.max(s.y,t.y),gap=(s.x+t.x)/2+.12;a.g.position.x=-gap/2;b.g.position.x=gap/2;light(V(0,0,0),-40,40,14,3);U.px.value=2.4;look(V((t.x-s.x)/4,0,0),8,Math.max(h*1.12,(gap+(s.x+t.x)/2+.1)/(W/H))/2/Math.tan(14*Math.PI/180)+.3)}
else if(mode==='mains'){S.background=new T.Color('#57506e');const ry=[.15,.35,-.25,-.1];[0,3,2,6].forEach((w,k)=>{const c=armed(dir,w,[1,2,3,0][k],[1,2,3,0][k],PC[k]);c.g.position.x=[-2.35,-.72,.75,2.3][k];c.g.rotation.y=ry[k];S.add(c.g)});ground(7.4,3.2);look(V(-.1,1.08,0),16,8.9);light(V(0,1,0),-30,48)}
else if(mode==='iso'){U.px.value=1.9;if(q.get('sol'))q.get('sol').split(',').forEach((c,k)=>{const f=new T.Mesh(new T.PlaneGeometry(20,40),new T.MeshBasicMaterial({color:'#'+c}));f.rotation.set(-Math.PI/2,0,Math.PI/4);f.position.set((k?1:-1)*7.07+.6,0,(k?-1:1)*7.07+.7);S.add(f)});else ground(14,14);const bm=new T.MeshLambertMaterial({color:'#7d7488'});for(const[x,z]of[[-3.2,-1.2],[-3.2,-.2],[.2,-3.4],[1.2,-3.4]]){const b=new T.Mesh(new T.BoxGeometry(1,1,1),bm);b.position.set(x,.5,z);b.castShadow=b.receiveShadow=true;S.add(b)}
 const pos=[[2.5,2.6],[2.6,-1.7],[-1.1,-.9],[-1.2,2.9]],ry=[-.5,-1.2,.9,1.5];[1,2,4,5].forEach((w,j)=>{const c=armed(dir,w,j,j,PC[j]);c.g.position.set(pos[j][0],0,pos[j][1]);c.g.rotation.y=ry[j]+.4;S.add(c.g);const r=new T.Mesh(new T.RingGeometry(.62,.7,48),new T.MeshBasicMaterial({color:PC[j]}));r.rotation.x=-Math.PI/2;r.position.set(pos[j][0],.012,pos[j][1]);S.add(r)});look(V(.6,.4,.7),50,15,45);light(V(0,0,0),-20,48,18,9)}
if(mode==='sil'){// aplats noirs : en haut à l'échelle de la vue de jeu (1 m = 72 px) et couchées, dessous en grand
 out=document.createElement('canvas');out.width=W;out.height=H;const g=out.getContext('2d');g.fillStyle='#efe9df';g.fillRect(0,0,W,H);g.globalCompositeOperation='multiply';const bk=new T.MeshBasicMaterial({color:'#17131f',side:T.DoubleSide});S.background=new T.Color('#fff');Object.assign(cam,{left:-1.3,right:1.3,top:1.3,bottom:-1.3});cam.updateProjectionMatrix();cam.position.set(0,0,20);cam.lookAt(0,0,0);
 for(const[y,px,lean]of[[90,72,1],[H*.62,190,0]])for(let i=0;i<7;i++){const a=show(dir,i,PC[0],1,0,0,.35);if(lean)a.g.rotation.set(-.9,.5,-.6);a.g.traverse(o=>{if(o.userData.body)o.material=bk;else if(o.userData.line)o.visible=false});const n=Math.round(2.6*px);R.setSize(n,n);R.render(S,cam);g.drawImage(R.domElement,Math.round(W/14*(2*i+1)-n/2),Math.round(y-n/2));S.remove(a.g)}}
else{R.render(S,cam);out=document.createElement('canvas');out.width=W;out.height=H;const g=out.getContext('2d');g.drawImage(R.domElement,0,0);
 // halo : passe des seules pièces lumineuses, floutée et ajoutée
 const bk=new T.MeshBasicMaterial({color:0,side:T.DoubleSide}),gs=new Set(cs.map(c=>c.gl));S.background=new T.Color(0);S.traverse(m=>{if(m.userData.line)m.visible=false;else if(m.isMesh&&!gs.has(m.material))m.material=bk});R.render(S,cam);g.globalCompositeOperation='lighter';const z=mode==='iso'?.6:.8;for(const[b,a]of[[4,.3],[12,.22]]){g.filter=`blur(${b*z}px)`;g.globalAlpha=a;g.drawImage(R.domElement,0,0)}
 g.filter='none';g.globalAlpha=1;g.globalCompositeOperation='source-over';g.font='600 22px Arial';g.textAlign='center';g.fillStyle='#f4efe6';for(const[t,x,y]of text)g.fillText(t,x,y)}
document.body.append(out);window.done=1;
