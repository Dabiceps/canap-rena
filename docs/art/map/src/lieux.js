// Les 4 maps v2. monde.html?d=dragon|barrage|rue|main&m=avant|apres|blocs
import {T,V,S,d,AP,RAW,rnd,rr,pick,L,cl,C,mixc,n3,light,mat,basic,lum,add,get,type,set,box,each,top,boom,fall,surface,cubes,stone,debris,tube,ramp,bg,water,shoot} from './monde.js';
import {mesh as sdf,cap,ell} from './kit.js';import {DIRS3} from './trois.js';
const A={
dragon:{vide:'#8FB7A8',vide2:'#DCE8C8',cle:'#FFE6B4',ki:3.3,ciel:'#C9D6EE',sol:'#9A8A72',hi:1.65,az:-30,el:48,yaw:30,dist:44,at:[.6,-1,.9]},
barrage:{vide:'#4E7F6E',vide2:'#B9D3A0',cle:'#FFEBC2',ki:3.2,ciel:'#BCD3EE',sol:'#8D8A78',hi:1.7,az:10,el:50,yaw:45,dist:43,at:[-1.6,-1,-1.6]},
rue:{vide:'#141C3A',vide2:'#34406E',cle:'#A9BCFF',ki:1.75,ciel:'#7C86C8',sol:'#5A4668',hi:1.75,az:-40,el:52,yaw:14,dist:42,at:[0,0,0]},
main:{vide:'#5A5E9C',vide2:'#F3C9BC',cle:'#FFDDB0',ki:3.1,ciel:'#CDBDE8',sol:'#A0707A',hi:1.7,az:-12,el:46,yaw:45,dist:41,at:[-1.6,-1.4,-1.6]}}[d];
light(A);
const buf=(P,J,u)=>{const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('uv',new T.Float32BufferAttribute(u||P.slice(0,P.length/3*2),2));g.setIndex(J);return g};
const strip=n=>{const J=[];for(let i=0;i<n;i++){const a=i*2;J.push(a,a+1,a+3,a,a+3,a+2)}return J};
let PP,RY,after,deco;

if(d==='dragon'){// une prairie pleine : on creuse l'arène. Un squelette dort dessous, ses côtes tracent un couloir.
 const terre=mat('#9C7F5F',{pat:3,ea:.12}),herbe=mat('#8E9E58',{pat:4,ea:0,amt:.5}),sol=mat('#D2BE9C',{ea:.1,amt:.4}),roche=mat('#8F7C6C',{pat:3,ea:.25,amt:.5}),os=mat('#F1E6CB',{ea:.2,amt:.34}),osD=mat('#CDB994',{amt:.4});
 const tT=type({m:terre,top:herbe,raw:'#8E9E58'}),tS=type({m:terre,top:sol,raw:'#D2BE9C'}),tR=type({m:roche,top:sol,raw:'#A89880'});
 const PT=new T.CatmullRomCurve3([[-13,4],[-9,-1],[-4,-3.2],[1,-1],[4.5,3],[9,4],[12.5,.5]].map(p=>V(p[0],0,p[1]))).getSpacedPoints(90);
 const dist=(X,Z)=>{let b=99;for(const p of PT)b=Math.min(b,Math.hypot(p.x-X,p.z-Z));return b},bord=(X,Z)=>Math.hypot(X/17,Z/11.2)+(n3(X*.16+4,1,Z*.16)-.5)*.5;
 const pock=[[-8,6,2.6],[6.5,-5.5,2.8],[-2.5,4.6,2.1],[12,-5,1.8],[-12.5,-4,2]];
 each((x,z,X,Z)=>{const e=bord(X,Z);if(e>1){const y=-2-Math.ceil((e-1)*17+n3(X*.3,2,Z*.3)*1.6);if(y>-12)box(x,x,-12,y,z,z,tT);return}box(x,x,-12,-2,z,z,tR);set(x,-1,z,tS);
  if(dist(X,Z)<2.3||pock.some(p=>Math.hypot(X-p[0],Z-p[1])<p[2])||e>.93-n3(X*.4,9,Z*.4)*.12)return;box(x,x,0,e<.62&&n3(X*.22+8,3,Z*.22)>.5?1:0,z,z,tT)});
 after=[[-5.5,1,3.2,2.6],[-10,.8,-3.6,2.2],[2.6,.8,-4.4,2.7],[3.6,.8,6.6,2.4],[9.5,.8,-1.8,2.3],[-3,-1.2,-7,2.3],[7,-1,7.2,1.9],[-13,-1,1.5,2]];
 PP=[[-8.6,-.3],[3.8,-5.3],[6.3,4.6],[-2.3,4.9]];RY=[.9,-.4,-.9,.5];
 deco=()=>{for(let i=14;i<78;i+=5){const p=PT[i],t=PT[i+1].clone().sub(PT[i-1]).normalize(),s=V(-t.z,0,t.x),h=1.5+2.2*Math.sin((i-6)/84*Math.PI);
   for(const e of[-1,1]){const a=(u,y)=>p.clone().addScaledVector(s,e*u).add(V(0,y,0)).addScaledVector(t,-y*.16),pts=[a(1.9,-.6),a(2.65,.5),a(2.75,h*.62),a(2.1,h*.95),a(1.35,h*1.06)],c=new T.CatmullRomCurve3(pts),g=tube(pts,.2,26),P=g.attributes.position;
    for(let r=0;r<=26;r++){const o=c.getPointAt(r/26),f=1.25-.95*Math.pow(r/26,1.6);for(let j=0;j<10;j++){const q=r*10+j;P.setXYZ(q,o.x+(P.getX(q)-o.x)*f,o.y+(P.getY(q)-o.y)*f,o.z+(P.getZ(q)-o.z)*f)}}add(g,os)}
   add(new T.SphereGeometry(.42,14,10).scale(1.25,.42,.8),osD,[p.x,.02,p.z]).rotation.y=-Math.atan2(t.z,t.x)}
  const k=[ell(V(0,.9,0),1.5,1.15,1.3),cap(V(1,.75,0),V(3.4,.35,0),.85,.5),ell(V(3.5,.5,0),.62,.42,.62)],cut=[];for(const e of[-1,1]){k.push(cap(V(-.4,1.7,.8*e),V(-1.9,2.5,1.7*e),.3,.22),cap(V(-1.9,2.5,1.7*e),V(-2.9,2.3,2.7*e),.22,.05),cap(V(.5,1.65,.75*e),V(1.6,1.3,.75*e),.22,.14));cut.push(ell(V(1,1.05,1.05*e),.52,.4,.5),ell(V(3.7,.8,.3*e),.2,.16,.14))}
  const o=add(sdf(k,{k:.35,cell:.07,cut}),os,[12.4,-.15,1.9]);o.rotation.y=.75;for(let i=0;i<5;i++)for(const e of[-1,1]){const c=new T.Mesh(new T.ConeGeometry(.11,.5,8),os);c.position.set(1.7+i*.42,-.02,e*(.82-i*.075));c.rotation.x=Math.PI;o.add(c)}
  if(!RAW)for(let i=0;i<150;i++){const X=rr(-16,16),Z=rr(-11,11),y=top(X,Z);if(y<1||get(Math.floor(X),y-1,Math.floor(Z))!==tT)continue;for(let k=0;k<3;k++)add(new T.ConeGeometry(.05,rr(.3,.55),4),herbe,[X+rr(-.2,.2),y+.18,Z+rr(-.2,.2)],[rr(-.3,.3),0,rr(-.3,.3)]);if(i%5===0)add(new T.OctahedronGeometry(.1),basic(pick(['#F4EEDD','#C6A6DE'])),[X,y+.4,Z])}
  bg('float h=fb(vec3(wp.xz*.035,1.));float st=n3(vec3(wp.xz*.5,3.));col=mix(a*.62,a*.85,smoothstep(.3,.5,h+(st-.5)*.12));col=mix(col,mix(a,b,.45),smoothstep(.5,.53,h+(st-.5)*.12));col=mix(col,mix(a,b,.8),smoothstep(.62,.66,h+(st-.5)*.12));float r=abs(n3(vec3(wp.xz*.022,9.))-.5);col=mix(col,vec3(.75,.88,.84),1.-smoothstep(.008,.013,r));',A,500,-11.2)}}

else if(d==='barrage'){// un arc en gradins. En haut, un lac entier retenu par de la brique.
 const br=mat('#B79F86',{pat:1,ea:.3}),dal=mat('#D3C6A8',{pat:2,ea:.4}),brF=mat('#7E8C86',{pat:1,ea:.35}),cr=mat('#E4D6B4',{pat:2,ea:.4}),mou=mat('#7D8F5E',{pat:4,ea:.1,amt:.5}),cla=mat('#F0E3C4',{ea:.5,amt:.2,em:.08}),tui=mat('#3F6F78',{pat:1,ea:.5}),roc=mat('#8C8B80',{pat:3,ea:.2,amt:.5});
 const tB=type({m:br,top:dal,hard:true,raw:'#CDBE9E'}),tC=type({m:brF,top:cr,hard:true,raw:'#9FA79A'}),tM=type({m:br,top:mou,hard:true,raw:'#7D8F5E'}),tP=type({m:brF,top:cla,hard:true,raw:'#E4D6B4'});
 const Q=Math.PI*.75,at=(r,t)=>[9+r*Math.cos(t-Q),9+r*Math.sin(t-Q)],pol=(X,Z)=>{let t=Math.atan2(Z-9,X-9)+Q;if(t>Math.PI)t-=2*Math.PI;return[Math.hypot(X-9,Z-9),t]},AX=.785;
 each((x,z,X,Z)=>{const[r,t]=pol(X,Z),a=Math.abs(t);if(a>1.08||r>21.4)return;const l=r>18.4?3:r>15?1:r>10-(a>.7?1.2:0)?0:-1;if(l<0)return;box(x,x,-8,l-1,z,z,l===3?tC:tB);
  if(r>20.4)set(x,3,z,tP);if(l===1&&r<16&&Math.abs(a-AX)>.16&&((Math.floor(t*9)%3)+3)%3===0)set(x,1,z,tP);if(l===0&&r>11&&[-.5,.02,.5].some(q=>Math.abs(t-q)*r<.62))box(x,x,0,r>13?1:0,z,z,tB);if(l===0&&n3(X*.5,1,Z*.5)>.74)set(x,-1,z,tM)});
 for(const[t,r]of[[-.3,11.7],[.27,12.1],[.95,11.6],[-.95,12]]){const[X,Z]=at(r,t),x=Math.floor(X),z=Math.floor(Z);box(x,x+1,0,0,z,z,tP)}
 for(const t of[-.5,.5]){const[X,Z]=at(19.9,t),x=Math.floor(X)-1,z=Math.floor(Z)-1;box(x,x+2,3,5,z,z+2,tC)}
 const b=(r,t,y,R)=>{const[X,Z]=at(r,t);return[X,y,Z,R]};after=[b(19.6,.05,1.8,3.1),b(15.6,.07,.2,2),b(12.6,-.5,.4,2.1),b(10.2,-.3,-.6,2),b(12.4,.5,.6,2),b(10.4,.93,-.6,2.1)];
 PP=[at(13.6,-.3),at(16.8,-.36),at(13.4,.3),at(16.7,.55)];RY=[.7,1.2,-.2,.2];
 deco=()=>{for(const s of[-1,1]){const dir=s<0?1:3;let[X,Z]=at(14.5,s*AX);ramp(X,0,Z,3,dir,cla,br);[X,Z]=at(16.7,s*AX);ramp(X,1,Z,2,dir,cla,brF,2.6,2)}
  if(!RAW)for(const t of[-.5,.5]){const[X,Z]=at(19.9,t),x=Math.floor(X)+.5,z=Math.floor(Z)+.5;add(new T.ConeGeometry(2.75,1.9,4,1).rotateY(Math.PI/4),tui,[x,6.9,z]);add(new T.SphereGeometry(.2,10,8),cla,[x,7.95,z])}
  {const P=[];for(let i=0;i<=70;i++)for(const R of[21.1,75]){const t=L(-1.5,1.5,i/70),[X,Z]=at(AP&&R<30&&Math.abs(t-.05)<.2?18.9:R,t);P.push(X,2.55,Z)}add(buf(P,strip(70)),water(false),null,null,false)}
  for(const s of[-1,1])for(let i=0;i<46;i++){const r=rr(9,40),[X,Z]=at(r,s*rr(1.16,1.75));add(stone(rr(1.6,4)),i%3?mou:roc,[X,rr(-3,r>20?2.2:0),Z],[0,rr(0,6),0])}
  const cas=(t,pts,w)=>{const P=[],u=[],n=60,cv=new T.CatmullRomCurve3(pts.map(([r,y])=>{const[X,Z]=at(r,t);return V(X,y,Z)}),false,'catmullrom',.25);const sd=V(-Math.sin(t-Q),0,Math.cos(t-Q));for(let i=0;i<=n;i++){const p=cv.getPoint(i/n),k=w*(1+.25*Math.sin(i*.32)*(i/n))*(1+.5*i/n+1.1*Math.max(0,1-i/9))/2;for(const e of[-1,1]){P.push(p.x+sd.x*e*k,p.y,p.z+sd.z*e*k);u.push(e/2+.5,i/n*3)}}add(buf(P,strip(n),u),water(true),null,null,false)};
  if(AP)cas(.05,[[22.5,2.5],[20.6,2.35],[18.6,1.5],[17.4,1.2],[15.8,1.1],[14.6,.4],[13.2,.16],[11,.14],[9.6,.1],[8.7,-1],[8.2,-7],[7.8,-20]],3.2);
  bg('float g=n3(vec3(wp.xz*.05,2.));vec2 u=wp.xz*.09+g*1.4;vec2 c=floor(u);float id=h3(vec3(c,1.));vec2 f=fract(u);float e=min(min(f.x,1.-f.x),min(f.y,1.-f.y));col=mix(a*.8,mix(a,b,.75),id);col*=.9+.2*step(.5,fract((id>.5?u.x:u.y)*6.))*step(.3,id);col=mix(a*.55,col,smoothstep(.03,.07,e));float r=abs(wp.x-wp.z+sin((wp.x+wp.z)*.06)*9.)-3.5;col=mix(vec3(.12,.42,.44),col,smoothstep(0.,.5,r));col=mix(col,b*.95,(1.-smoothstep(.0,.35,abs(r)))*.7);',A,400,-24)}}

else if(d==='rue'){// deux rues qui serpentent à flanc de colline. Entre elles, des maisons qu'on traverse en les cassant.
 const pav=mat('#B3A6B4',{pat:2,ea:.35}),mur=mat('#7F7390',{pat:1,ea:.3}),pla=mat('#D9C6B0',{ea:.25,amt:.35}),pla2=mat('#B9A9B8',{ea:.25,amt:.35}),bois=mat('#8A5E4C',{pat:5,ea:.3}),cla=mat('#EBDCC0',{ea:.5,amt:.2,em:.12}),toits=['#3E5A74','#5A4A78','#4A6470'].map(c=>mat(c,{pat:1,ea:.5,edge:'#9FB0D8'})),feu=lum('#FFD489'),feu2=lum('#FF9E5A');
 const tP=type({m:mur,top:pav,hard:true,raw:'#B3A6B4'}),tA=type({m:pla,top:bois,hard:true,raw:'#D9C6B0',p:pla}),tB=type({m:pla2,top:bois,hard:true,raw:'#B9A9B8'}),tF=type({m:mur,top:bois,hard:true,raw:'#8A5E4C'}),tK=type({m:bois,top:bois,hard:true,raw:'#8A5E4C'});
 const m=x=>Math.round(2.1*Math.sin((x+3)/5.2)),h=x=>x<-8?0:x<-2?1:x<6?2:3,XA=-16,XB=15,Hs=[];
 for(let x=XA;x<=XB;x++){const b=m(x),y=h(x);box(x,x,-9,y-1,b-9,b-1,tP);box(x,x,-9,y-3,b,b+7,tP)}
 for(const x of[-10,-9,4,5])box(x,x,h(x)-2,h(x)-2,m(x),m(x)+1,tP);
 const house=(x0,x1,z0,y,ht,t,rf)=>{const z1=z0+3;box(x0,x1,y,y+ht-1,z0,z1,(x,_,z)=>x===x0||x===x1||z===z0||z===z1?t:0);box(x0,x1,y-1,y-1,z0,z1,tF);Hs.push({x0,x1,z0,z1,y,ht,t,rf})};
 house(-15,-11,m(-13)-9,0,3,tA,0);house(-8,-4,m(-6)-9,1,3,tB,1);house(-2,2,m(0)-9,2,3,tA,2);house(3,5,m(4)-9,2,4,tB,0);house(8,12,m(10)-9,3,3,tA,1);
 house(-15,-11,m(-13),-2,2,tB,2);house(-8,-4,m(-6),-1,2,tA,0);house(-1,3,m(1),0,2,tB,1);house(8,12,m(10),1,2,tA,2);
 for(const[x,o,w]of[[-5,-2,1],[2,-2,1],[10,-2,2],[-13,-2,1],[-1,5,2],[8,6,1],[-5,6,1],[12,5,2],[-14,6,1]])box(x,x+w-1,h(x)-(o>0?2:0),h(x)-(o>0?2:0),m(x)+o,m(x)+o,tK);
 after=[[-6,0,m(-6)+2.5,2.5],[1.5,1.4,m(1)-.4,2.1],[10,1.8,m(10)+1.6,2.3],[0,3.4,m(0)-6,2],[-13,.8,m(-13)-6.2,1.8],[-11.6,-1.6,m(-12)+6.6,1.7],[4.6,-.3,m(4)+7,1.9]];
 PP=[[-6.3,m(-6)+5.4],[3.4,m(3)-3.4],[-11.2,m(-11)-3.2],[6.6,m(6)+4.6]];RY=[.4,-.5,.5,-.3];
 deco=()=>{for(let i=XA;i<XB;i++)if(h(i+1)>h(i)){ramp(i+.2,h(i),m(i)-3,3.6,0,cla,mur,1.6);ramp(i+.2,h(i)-2,m(i)+6,3,0,cla,mur,1.6)}
  for(const x of[-9,5]){const b=m(x),y=h(x-1);ramp(x,y-2,b+2.5,2,3,cla,mur);ramp(x,y-1,b+1,2,3,cla,mur,2)}
  if(!RAW)for(const o of Hs){const D=o.z1-o.z0+2.1,zc=(o.z0+o.z1+1)/2,Y=o.y+o.ht,rh=o.ht>2?1.5:1.05,sh=a=>new T.Shape(a.map(p=>new T.Vector2(...p)));
   for(let x=o.x0;x<=o.x1;x++){let n=0;for(let z=o.z0;z<=o.z1;z++)if(get(x,Y-1,z))n++;const edge=x===o.x0||x===o.x1;if(n<(edge?3:2))continue;add(new T.ExtrudeGeometry(sh([[-D/2,-.06],[0,rh],[D/2,-.06],[D/2,.16],[0,rh+.24],[-D/2,.16]]),{depth:1+(edge?.35:0),bevelEnabled:false}).rotateY(Math.PI/2),toits[o.rf],[x-(x===o.x0?.35:0),Y,zc]);if(edge)add(new T.ExtrudeGeometry(sh([[-D/2+.6,0],[0,rh-.1],[D/2-.6,0]]),{depth:.5,bevelEnabled:false}).rotateY(Math.PI/2),o.t===tA?pla:pla2,[x+.25,Y,zc])}
   const win=(x,y,z,ry)=>{const g=new T.Group();g.position.set(x,y,z);g.rotation.y=ry;S.add(g);for(const[w,k,e,mm]of[[.72,.82,0,bois],[.56,.66,.03,feu],[.05,.66,.06,bois],[.56,.05,.06,bois]]){const b=new T.Mesh(new T.BoxGeometry(w,k,.06),mm);b.position.z=e;g.add(b)}};
   for(let x=o.x0+1;x<o.x1;x++)if(get(x,Y-1,o.z1)&&(x-o.x0)%2)win(x+.5,Y-.5,o.z1+1.06,0);for(let z=o.z0+1;z<o.z1;z++)if(get(o.x1,Y-1,z)&&(z-o.z0)%2)win(o.x1+1.06,Y-.5,z+.5,Math.PI/2)}
  const lamp=(x,y,z,k,r)=>{const l=new T.PointLight('#FFB469',RAW?0:k,r,1.6);l.position.set(x,y,z);S.add(l)};
  for(const x of[-12,-6,0,6.5,11]){const i=Math.round(x),b=m(i),y=h(i)+3.3,a=V(x-.6,y,b-5.2),c=V(x+.7,y-1.1,b+.4),at=t=>a.clone().lerp(c,t).add(V(0,-.5*Math.sin(t*Math.PI),0));add(tube([0,.25,.5,.75,1].map(at),.018,20),bois,null,null,false);for(const t of[.22,.5,.78]){const p=at(t);add(new T.SphereGeometry(.2,12,10).scale(1,1.2,1),t===.5?feu2:feu,[p.x,p.y-.26,p.z],null,false)}lamp(x,y-1.5,b-2.4,26,9)}
  for(const x of[-13,-7,0,7,13]){const b=m(x),y=h(x)-2;add(new T.CylinderGeometry(.06,.08,1.5,8),bois,[x,y+.75,b+7.4]);add(new T.BoxGeometry(.36,.42,.36),feu,[x,y+1.65,b+7.4],null,false);add(new T.ConeGeometry(.36,.26,4).rotateY(.785),toits[0],[x,y+2,b+7.4]);lamp(x,y+1.7,b+6.6,15,7)}
  for(let i=0;i<190;i++){const X=rr(-46,46),Z=rr(-44,34);if(Z>-13&&Z<13&&Math.abs(X)<19)continue;const y=Z<0?L(-4,2,cl(-Z/40))-Math.max(0,Math.abs(X)-20)*.12:-9-Z*.28,w=rr(2,3.6),l=rr(2.4,4),k=rr(2,4);add(new T.BoxGeometry(w,k+8,l),pla2,[X,y+k/2-4,Z],null,false);add(new T.ExtrudeGeometry(new T.Shape([[-l/2-.4,0],[0,1.5],[l/2+.4,0]].map(p=>new T.Vector2(...p))),{depth:w+.5,bevelEnabled:false}).rotateY(Math.PI/2),toits[i%3],[X-w/2-.25,y+k,Z],null,false);if(i%2)add(new T.PlaneGeometry(.5,.6),basic('#E0A865'),[X+rr(-.5,.5),y+k-.8,Z+l/2+.03],null,false)}
  bg('col=a*.6;',A,400,-26)}}

else{// la paume d'un colosse en argile crue, au-dessus des nuages
 const ar=mat('#CBBBA9',{ea:.15,amt:.5}),arT=mat('#DCCDB8',{ea:.1,amt:.42}),cr=mat('#8B6A78',{pat:3,ea:.15,amt:.5}),sol=mat('#A98694',{ea:.1,amt:.4}),lie=mat('#6E7B58',{pat:4,amt:.5}),pli=mat('#A58D82',{amt:.3}),ja=mat('#2E5560',{ea:.7,edge:'#BFE3D6',amt:.3}),po=[mat('#9A6A4C',{ea:.3,amt:.5}),mat('#5F6E86',{ea:.3,amt:.4})],jl=lum('#CFF3E4');
 const tA=type({m:ar,top:arT,raw:'#DCCDB8'}),tC=type({m:cr,top:sol,raw:'#8B6A78'}),k2=Math.SQRT1_2;
 // repère de la main : u vers la droite de l'écran, v vers le haut ; doigts [u, v, angle, longueur, rayon]
 const at=(u,v)=>[k2*(u-v),-k2*(u+v)],F=[[-4.9,3,-.3,7.2,1.35],[-1.9,4.4,-.08,9.6,1.5],[1.4,4.5,.08,9.2,1.5],[4.5,3.2,.27,7.6,1.4],[4.2,-2.6,1.02,7.4,1.65]],tip=(i,p)=>{const[a,b,t,l]=F[i];return at(a+Math.sin(t)*l*p,b+Math.cos(t)*l*p)};
 each((x,z,X,Z)=>{const u=k2*(X-Z),v=-k2*(X+Z);let e=1,lv=0,dp=0;const pa=(Math.hypot(u/6.5,(v+.6)/6)-1)*5.6;if(pa<0){e=pa;dp=Math.min(5,1.4+Math.sqrt(-pa)*2)}
  else for(const[a,b,t,l,r0]of F){const s=Math.sin(t),c=Math.cos(t),p=cl((u-a)*s+(v-b)*c,0,l),D=Math.hypot(u-a-s*p,v-b-c*p),r=r0*(1-.12*p/l);if(D<r&&D-r<e){e=D-r;lv=p/l>.62?1:0;dp=1.2+Math.sqrt(r*r-D*D)*1.25}}
  if(dp){const b=lv-1-Math.round(dp);box(x,x,b,lv-1,z,z,(_,y)=>y<lv-2&&y>b&&e<-.9?tC:tA);if(Math.hypot((u-3.1)/2,(v+2.8)/1.9)<1)set(x,0,z,tA)}
  if(Math.hypot(u/4.4,(v+6.2)/2.7)<1)box(x,x,-11,-2-Math.round(Math.max(0,-v-5.4)*1.1),z,z,tA)});
 const b=([X,Z],y,r)=>[X,y,Z,r];after=[b(tip(1,.62),-.6,2.5),b(tip(3,.55),-.4,2.3),b(at(-2.6,-.4),-.4,2.4),b(at(3.4,-3.2),.2,1.9),b(at(-5.6,-2),-.5,1.8),b(at(.8,-5.4),-.6,1.5)];
 PP=[at(-1.2,-3.6),tip(2,.42),tip(0,.4),at(2.4,1)];RY=[.7,.4,1.3,-.1];
 deco=()=>{const ln=(pts,r)=>{const c=new T.CatmullRomCurve3(pts.map(([u,v])=>{const p=at(u,v);return V(p[0],0,p[1])}));for(let i=0;i<46;i++){const p=c.getPoint(i/45),y=top(p.x,p.z);if(y<-.5||y>1.4)continue;const a=add(new T.SphereGeometry(r*(1.1-Math.abs(i/45-.5)),8,5).scale(2.1,.16,1),pli,[p.x,y+.02,p.z]),t=c.getTangent(i/45);a.castShadow=false;a.rotation.y=-Math.atan2(t.z,t.x)}};
  if(!RAW){ln([[4.8,.6],[2,1.9],[-1.5,1.6],[-4.6,2.6]],.16);ln([[4.6,-.2],[1.6,.2],[-2,-.8],[-5.2,-1.4]],.15);ln([[4.2,-.7],[1.4,-1.6],[.4,-3.6],[.9,-5.6]],.17);F.forEach(([a,b,t,l,r],i)=>{for(const p of[.12,.58]){if(i===4&&p<.2)continue;const s=Math.sin(t),c=Math.cos(t),u=a+s*l*p,v=b+c*l*p;ln([[u-c*r*.8,v+s*r*.8],[u,v-.12],[u+c*r*.8,v-s*r*.8]],.12)}})}
  for(const[i,p]of[[2,.2],[0,.18],[4,.5]]){const[X,Z]=tip(i,p),t=F[i][2],r=F[i][4],D=at(Math.sin(t),Math.cos(t)),o=add(new T.TorusGeometry(r*1.08,.34,12,44).scale(1,1.12,1.5),ja,[X,-.85,Z]);o.rotation.y=Math.atan2(D[0],D[1]);for(const k of[-.5,0,.5]){const g=new T.Mesh(new T.OctahedronGeometry(.17),jl);g.position.set(Math.sin(k)*r*1.3,Math.cos(k)*r*1.34,0);o.add(g)}}
  for(const[u,v,s,k]of[[-3.7,1.2,1.1,0],[-3,.7,.8,1],[-4.3,.3,.7,1],[1.6,-1.6,1.15,1],[2.4,-1.2,.8,0],[-.6,2.9,.9,0],[-4,-3.6,1.1,0],[-3.2,-4,.75,1],[4.3,1.6,.9,1],[3.9,2.5,.75,0]]){const[X,Z]=at(u,v),y=top(X,Z);if(y>-.5)add(new T.LatheGeometry([[0,0],[.26,0],[.44,.25],[.48,.5],[.36,.78],[.2,.9],[.27,1],[.2,1.02]].map(p=>new T.Vector2(p[0]*s,p[1]*s)),18),po[k],[X,y-.03,Z])}
  if(AP)for(let i=0;i<26;i++){const[X,Z]=tip(i%2?1:3,rr(.5,1.15));add(stone(rr(.3,.95)),i%3?ar:cr,[X+rr(-2,2),rr(-9,-2.5),Z+rr(-2,2)],[rr(0,3),rr(0,3),0])}
  if(!RAW)for(let i=0;i<60;i++){const[X,Z]=at(rr(-7,7),rr(-7,14)),y=top(X,Z);if(y<-1||y>1||n3(X*.5,1,Z*.5)<.56)continue;add(new T.SphereGeometry(rr(.15,.4),10,6).scale(1.4,.14,1),lie,[X,y,Z])}
  // nuages peints en couches, à bords ronds
  bg('for(int l=0;l<5;l++){float L=float(l),sc=.085+.02*L;vec2 u=wp.xz*sc*1.5+L*7.3;u+=(n3(vec3(u*2.5,L))-.5)*.35;vec2 g=floor(u),f=fract(u);float m=-1.,sh=0.;for(int j=-1;j<2;j++)for(int i=-1;i<2;i++){vec2 o=vec2(float(i),float(j));vec3 id=vec3(g+o,L);if(n3(vec3((g+o)*.45,L*3.))<.36+.05*L)continue;vec2 c=o+.5+.35*(vec2(h3(id),h3(id+5.))*2.-1.);float r=.45+.3*h3(id+9.);float d=r-length(f-c);if(d>m){m=d;sh=dot(normalize(f-c+.001),normalize(vec2(-.2,-1.)))*length(f-c)/r;}}vec3 c=mix(a,b,.12+.2*L);c=mix(c*vec3(.93,.91,.97),c,smoothstep(-.9,.5,sh));c+=.05*smoothstep(.1,.8,sh);col=mix(col,c,smoothstep(0.,.02,m));}',A,400,-24)}}

if(AP){after.forEach(a=>boom(...a));if(d==='main')fall()}
if(RAW)cubes();else{surface(false);surface(true)}
deco();if(AP)debris();shoot(A,DIRS3.K,PP,RY);
