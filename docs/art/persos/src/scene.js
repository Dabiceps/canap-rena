import {T,V,U} from './kit.js';
import {DIRS as D1,GAB} from './persos.js';
import {DIRS2} from './heros.js';
import {DIRS3} from './trois.js';
import {DIRS4} from './base.js';
import {DIRS5} from './tenues.js';
const DIRS={...D1,...DIRS2,...DIRS3,...DIRS4,...DIRS5};
const q=new URLSearchParams(location.search),W=+q.get('w')||1920,H=+q.get('h')||1080,mode=q.get('m')||'groupe',dir=q.get('d')||'B',uniq=q.get('u')==='1',only=q.get('o');
const COL=q.get('c')!=null?Array(4).fill(['#D8403A','#2F7FE0','#F2B91E','#2FB58A'][+q.get('c')]):['#D8403A','#2F7FE0','#F2B91E','#2FB58A'];
const R=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true});R.setPixelRatio(1);R.setSize(W,H);R.shadowMap.enabled=true;R.shadowMap.type=T.PCFSoftShadowMap;document.body.append(R.domElement);U.res.value.set(W,H);
const S=new T.Scene();S.background=new T.Color('#14131F');
const key=new T.DirectionalLight('#FFE3B8',3.5);key.castShadow=true;key.shadow.mapSize.set(4096,4096);key.shadow.bias=-.0006;key.shadow.normalBias=.02;key.shadow.radius=2;
S.add(key,key.target,new T.HemisphereLight('#A9A2E0','#8a5f58',1.5));
const rnd=(s=>()=>(s=(s*16807)%2147483647)/2147483647)(77);
function floorTex(){const c=document.createElement('canvas');c.width=c.height=2048;const g=c.getContext('2d');g.fillStyle='#cf9f63';g.fillRect(0,0,2048,2048);
 for(let r=0;r<16;r++){let x=-rnd()*400;while(x<2048){const w=280+rnd()*340,l=58+rnd()*9;g.fillStyle=`hsl(${32+rnd()*5},${46+rnd()*8}%,${l}%)`;g.fillRect(x,r*128,w,128);g.strokeStyle='rgba(120,78,44,.55)';g.lineWidth=3;g.strokeRect(x,r*128,w,128);x+=w}}
 for(let i=0;i<900;i++){const x=rnd()*2048,y=rnd()*2048,l=80+rnd()*300;g.strokeStyle=rnd()<.5?`rgba(236,190,126,${.05+rnd()*.12})`:`rgba(120,96,62,${.04+rnd()*.09})`;g.lineWidth=6+rnd()*34;g.lineCap='round';g.beginPath();g.moveTo(x,y);g.quadraticCurveTo(x+l/2,y+rnd()*30-15,x+l,y+rnd()*20-10);g.stroke()}
 const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;t.wrapS=t.wrapT=T.RepeatWrapping;return t}
function blockTex(a,edge,kind){const c=document.createElement('canvas');c.width=c.height=256;const g=c.getContext('2d');g.fillStyle=a;g.fillRect(0,0,256,256);
 for(let i=0;i<60;i++){g.strokeStyle=rnd()<.5?'rgba(255,220,170,.06)':'rgba(30,16,30,.08)';g.lineWidth=8+rnd()*26;g.beginPath();const x=rnd()*256,y=rnd()*256;g.moveTo(x,y);g.lineTo(x+90,y+rnd()*24-12);g.stroke()}
 if(kind==='chev'){g.strokeStyle=edge;g.lineWidth=20;for(let y=-40;y<300;y+=64){g.beginPath();for(let x=0;x<=256;x+=64)g.lineTo(x,y+(x/64%2?44:0));g.stroke()}}
 else{if(kind==='crack'){g.strokeStyle='rgba(40,22,18,.8)';g.lineWidth=5;for(let k=0;k<7;k++){let x=rnd()*256,y=rnd()*256;g.beginPath();g.moveTo(x,y);for(let j=0;j<3;j++)g.lineTo(x+=rnd()*70-35,y+=rnd()*70-35);g.stroke()}}g.strokeStyle=edge;g.lineWidth=18;g.strokeRect(3,3,250,250)}
 const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;return new T.MeshLambertMaterial({map:t})}
const ft=floorTex();
function blk(x,y,z,m,s=1){const b=new T.Mesh(new T.BoxGeometry(s,s,s),m);b.position.set(x,y,z);b.castShadow=b.receiveShadow=true;S.add(b)}
const cs=DIRS[dir].map((f,i)=>{if(only!=null&&+only!==i)return null;const G=uniq?GAB[2]:GAB[i],c=f(COL[i],G);S.add(c.g);return c}).filter(Boolean);
const cam=new T.PerspectiveCamera(28,W/H,.1,200);
const look=(t,pitch,dist,yaw=0)=>{const p=pitch*Math.PI/180,y=yaw*Math.PI/180;cam.position.set(t.x+Math.sin(y)*Math.cos(p)*dist,t.y+Math.sin(p)*dist,t.z+Math.cos(y)*Math.cos(p)*dist);cam.lookAt(t)};
const light=(t,a=-38,e=46,d=14,s=6)=>{a*=Math.PI/180;e*=Math.PI/180;key.target.position.copy(t);key.position.set(t.x+Math.sin(a)*Math.cos(e)*d,t.y+Math.sin(e)*d,t.z+Math.cos(a)*Math.cos(e)*d);Object.assign(key.shadow.camera,{left:-s,right:s,top:s,bottom:-s,far:40})};
const ground=(w,h)=>{ft.repeat.set(w/8,h/8);const f=new T.Mesh(new T.PlaneGeometry(w,h),new T.MeshLambertMaterial({map:ft}));f.rotation.x=-Math.PI/2;f.receiveShadow=true;S.add(f);return f};
if(mode==='groupe'){S.background=new T.Color('#4d4862');const xs=uniq||dir>'C'?[-2.3,-.75,.75,2.3]:[-2.3,-.75,.8,2.25];cs.forEach((c,i)=>{c.g.position.set(only!=null?0:xs[i],0,0);c.g.rotation.y=(dir>'C'?[.34,.2,-.15,-.34]:dir==='C'?[.28,.15,.1,-1.05]:dir==='A'?[.28,.15,.12,-.35]:[.28,.1,-.12,-.5])[only??i]});
 ground(only!=null?3.4:7.2,only!=null?3.4:3).position.z=only!=null?0:-.35;{const m=new T.Mesh(new T.BoxGeometry(only!=null?3.6:7.4,.3,only!=null?3.6:3.2),new T.MeshLambertMaterial({color:'#8a6642'}));m.position.set(0,-.16,only!=null?0:-.35);S.add(m);const e=new T.Mesh(new T.BoxGeometry(only!=null?3.52:7.32,.02,only!=null?3.52:3.12),new T.MeshBasicMaterial({color:'#f1dfba'}));e.position.set(0,-.011,only!=null?0:-.35);S.add(e)}
 if(only!=null){U.px.value=3.2;look(V(0,1.02,0),18,5.9,+q.get('y')||0)}else look(V(0,.96,0),17,+q.get('dist')||7.9);light(V(0,1,0))}
else if(mode==='portrait'){S.background=new T.Color('#6a6388');U.px.value=2.4;U.res.value.set(W/cs.length,H);cs.forEach((c,i)=>c.g.position.set(i*6,0,0));light(V(9,1.6,0),-38,40,16,12)}
else if(mode==='iso'){U.px.value=1.9;ground(10,10);const e=blockTex('#8a6642','#f4e4c0'),c=blockTex('#8d7a70','#c9bdd8','chev'),k=blockTex('#b27a3c','#ffb25e','crack'),top=blockTex('#b39c80','#b9a58a');
 for(let i=-5;i<=5;i++)for(const s of[-5.5,5.5]){blk(i,-.5,s,e);blk(s,-.5,i,e)}blk(5.5,-.5,5.5,e);blk(-5.5,-.5,5.5,e);blk(5.5,-.5,-5.5,e);blk(-5.5,-.5,-5.5,e);
 for(let i=-2;i<=2;i++){blk(i,.5,-5.5,[c,c,top,c,c,c]);blk(-5.5,.5,i,[c,c,top,c,c,c])}
 for(const[x,z]of[[-3,-.5],[-3,.5],[.5,-3],[-.5,-3],[3,.5],[3,-.5]])blk(x,.5,z,k);
 const pos=[[2.4,2.8],[2.3,-2.1],[-1.4,-.6],[-.9,3]],ry=[-.2,.1,1.1,1.5];cs.forEach((c,i)=>{c.g.position.set(pos[i][0],0,pos[i][1]);c.g.rotation.y=ry[i]+.3;const r=new T.Mesh(new T.RingGeometry(.62,.7,48),new T.MeshBasicMaterial({color:COL[i]}));r.rotation.x=-Math.PI/2;r.position.set(pos[i][0],.012,pos[i][1]);S.add(r)});
 look(V(.3,.5,.4),50,+q.get('dist')||17,45);light(V(0,0,0),-20,48,18,9)}
else{// silhouettes et mesures en vue de jeu
 S.background=new T.Color('#fff')}
function pass(flag,W2,H2){const B=new T.ShaderMaterial({side:T.DoubleSide,vertexShader:'attribute vec3 mk;varying vec3 k;void main(){k=mk;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',fragmentShader:'varying vec3 k;void main(){gl_FragColor='+(flag?'vec4(step(.5,k.r),1.,0.,1.)':'vec4(.06,.05,.08,1.)')+';}'});const sv=[];S.traverse(o=>{if(o.userData.body){sv.push([o,o.material]);o.material=B}else if(o.userData.line)o.visible=false});return()=>{sv.forEach(([o,m])=>o.material=m);S.traverse(o=>{if(o.userData.line)o.visible=true})}}
if(mode==='sil'){R.setPixelRatio(1);const out=[];const cv=document.createElement('canvas');cv.width=W;cv.height=H;const g=cv.getContext('2d');g.fillStyle='#efe9df';g.fillRect(0,0,W,H);g.imageSmoothingEnabled=false;
 cs.forEach((c,i)=>{cs.forEach(d=>d.g.visible=d===c);c.g.position.set(0,0,0);c.g.rotation.y=[.5,.3,-.2,-.6][i];const bx=new T.Box3().setFromObject(c.g),ct=bx.getCenter(V(0,0,0));
  // cadrage : le perso tient en 64 px de haut à l'écran
  const dist=14;look(ct,50,dist,0);cam.aspect=1;cam.updateProjectionMatrix();cam.updateMatrixWorld();let mn=9,mx=-9,x0=9,x1=-9;const t=V(0,0,0);c.g.updateMatrixWorld(true);c.g.traverse(o=>{if(!o.userData.body)return;const p=o.geometry.attributes.position;for(let j=0;j<p.count;j+=3){t.fromBufferAttribute(p,j).applyMatrix4(o.matrixWorld).project(cam);mn=Math.min(mn,t.y);mx=Math.max(mx,t.y);x0=Math.min(x0,t.x);x1=Math.max(x1,t.x)}});
  const px=(mx-mn)/2,N=Math.round(64/px);const shot=(n)=>{R.setSize(n,n);R.render(S,cam);return{cx:(x0+x1)/4*n+n/2,cy:n/2-(mn+mx)/4*n}};
  S.background=new T.Color('#efe9df');let un=pass(0);let a=shot(N);g.drawImage(R.domElement,a.cx-48,a.cy-40,96,80,40+i*480+170,28,96,80);g.drawImage(R.domElement,a.cx-48,a.cy-40,96,80,20+i*480,130,480,400);un();
  S.background=new T.Color('#000');un=pass(1);const M=700;shot(M);const c2=document.createElement('canvas');c2.width=c2.height=M;const h=c2.getContext('2d');h.drawImage(R.domElement,0,0);const d=h.getImageData(0,0,M,M).data;let n=0,p=0;for(let j=0;j<d.length;j+=4)if(d[j+1]>128){n++;if(d[j]>128)p++}out.push(Math.round(p/n*100));un()});
 window.metrics=out;R.domElement.remove();document.body.append(cv)}
else{// portrait : un cadre par perso, côte à côte
 const draw=()=>{if(mode!=='portrait')return R.render(S,cam);const n=cs.length,w=W/n;R.setScissorTest(true);cs.forEach((c,i)=>{cs.forEach(d=>d.g.visible=d===c);R.setViewport(i*w,0,w,H);R.setScissor(i*w,0,w,H);cam.aspect=w/H;cam.fov=24;cam.updateProjectionMatrix();look(V(i*6,(c.headY??1.68)-.05,.02),4,+q.get('dist')||1.9,[14,-14,-12,14][only??i]);R.render(S,cam)})};draw();
 // halo de la magie : passe des seules pièces lumineuses, floutée et ajoutée par-dessus
 if(dir>'C'){const o=document.createElement('canvas');o.width=W;o.height=H;const g=o.getContext('2d');g.drawImage(R.domElement,0,0);const bk=new T.MeshBasicMaterial({color:0,side:T.DoubleSide}),sv=[],bg=S.background;S.background=new T.Color(0);
  S.traverse(m=>{if(m.userData.line)m.visible=false;else if(m.isMesh&&!cs.some(c=>c.gl===m.material)){sv.push([m,m.material]);m.material=bk}});draw();g.globalCompositeOperation='lighter';const z=mode==='iso'?.6:1;for(const[b,a]of[[5,.55],[16,.6],[40,.55]]){g.filter=`blur(${b*z}px)`;g.globalAlpha=a;g.drawImage(R.domElement,0,0)}R.domElement.remove();document.body.append(o)}}
window.done=1;
