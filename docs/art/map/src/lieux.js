// Les 4 maps v2. monde.html?d=dragon|barrage|rue|main&m=avant|apres|blocs
import {T,V,S,d,AP,RAW,rnd,rr,pick,L,cl,C,mixc,n3,light,mat,basic,lum,add,get,type,set,box,each,top,boom,fall,surface,cubes,stone,debris,findRamps,putRamps,sorts,SORTS,relief,tube,ramp,bg,water,shoot} from './monde.js';
import {mesh as sdf,cap,ell} from './kit.js';import {DIRS3} from './trois.js';
const A={
dragon:{lv:[0,2],vide:'#8FB7A8',vide2:'#DCE8C8',cle:'#FFE6B4',ki:3.3,ciel:'#C9D6EE',sol:'#9A8A72',hi:1.65,az:-30,el:48,yaw:30,dist:57,at:[.6,-1,1.2],pr:[-3,0]},
barrage:{lv:[0,3],vide:'#4E7F6E',vide2:'#B9D3A0',cle:'#FFEBC2',ki:3.2,ciel:'#BCD3EE',sol:'#8D8A78',hi:1.7,az:10,el:50,yaw:45,dist:60,at:[-2.2,-1,-2.2],pr:[-2.6,-2.6]},
rue:{lv:[-2,3.5,.55],vide:'#141C3A',vide2:'#34406E',cle:'#A9BCFF',ki:1.75,ciel:'#7C86C8',sol:'#5A4668',hi:1.75,az:-40,el:52,yaw:14,dist:52,at:[-1.5,0,0],pr:[-3,2]},
main:{lv:[-.6,1.3],vide:'#5A5E9C',vide2:'#F3C9BC',cle:'#FFDDB0',ki:3.1,ciel:'#CDBDE8',sol:'#A0707A',hi:1.7,az:-12,el:46,yaw:45,dist:67,at:[-2.8,-1.4,-2.8],pr:[0,0]},
ruche:{lv:[-.6,2],vide:'#12302E',vide2:'#2C5A4C',cle:'#FFD9B0',ki:3,ciel:'#B9C4F0',sol:'#6A5A7A',hi:1.75,az:-25,el:54,yaw:30,dist:58,at:[0,-1.6,1],pr:[2,-2]},
epave:{lv:[-3,2],vide:'#C9694F',vide2:'#F0B48A',cle:'#FFEBC8',ki:3.2,ciel:'#C4D0F0',sol:'#B4765E',hi:1.65,az:-20,el:52,yaw:24,dist:62,at:[1.4,-.5,-.4],pr:[-3,0]},
carriere:{lv:[0,6],vide:'#8A5B3A',vide2:'#D99A52',cle:'#FFE9C8',ki:3.2,ciel:'#C2D2F2',sol:'#7E7A82',hi:1.7,az:-10,el:56,yaw:45,dist:61,at:[-.6,2.6,-.6],pr:[2,2]}}[d];let CN=0;
light(A);
const buf=(P,J,u)=>{const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('uv',new T.Float32BufferAttribute(u||P.slice(0,P.length/3*2),2));g.setIndex(J);return g};
const strip=n=>{const J=[];for(let i=0;i<n;i++){const a=i*2;J.push(a,a+1,a+3,a,a+3,a+2)}return J};
let PP,RY,SP,after,deco;

if(d==='dragon'){// une prairie pleine : on creuse l'arène. Un squelette dort dessous, ses côtes tracent un couloir.
 const terre=mat('#9C7F5F',{pat:3,ea:.12}),herbe=mat('#BECB74',{pat:4,ea:0,amt:.5}),sol=mat('#B79C7C',{ea:.1,amt:.4}),roche=mat('#8F7C6C',{pat:3,ea:.25,amt:.5}),os=mat('#F1E6CB',{ea:.2,amt:.34}),osD=mat('#CDB994',{amt:.4}),osC=mat('#F3E8CE',{re:false,ea:.4,amt:.2,em:.06});
 const tT=type({m:terre,top:herbe,raw:'#BECB74'}),tS=type({m:terre,top:sol,raw:'#B79C7C'}),tR=type({m:roche,top:sol,raw:'#A89880'});
 const PT=new T.CatmullRomCurve3([[-13,4],[-9,-1],[-4,-3.2],[1,-1],[4.5,3],[9,4],[12.5,.5]].map(p=>V(p[0]*1.28,0,p[1]*1.28))).getSpacedPoints(90);
 const dist=(X,Z)=>{let b=99;for(const p of PT)b=Math.min(b,Math.hypot(p.x-X,p.z-Z));return b},bord=(X,Z)=>Math.hypot(X/21.5,Z/14.5)+(n3(X*.16+4,1,Z*.16)-.5)*.5;
 const pock=[[-10,8,3.6],[8.3,-7,3.8],[-3,6,3],[15.5,-6.5,2.6],[-16,-5,2.8],[0,-10,2.6],[5.5,10,2.8]];
 each((x,z,X,Z)=>{const e=bord(X,Z);if(e>1){const y=-2-Math.ceil((e-1)*17+n3(X*.3,2,Z*.3)*1.6);if(y>-12)box(x,x,-12,y,z,z,tT);return}box(x,x,-12,-2,z,z,tR);set(x,-1,z,tS);
  CN++;if(dist(X,Z)<3.2||pock.some(p=>Math.hypot(X-p[0],Z-p[1])<p[2])||e>.93-n3(X*.4,9,Z*.4)*.12)return;box(x,x,0,e<.62&&n3(X*.22+8,3,Z*.22)>.5?1:0,z,z,tT)});
 const RA=findRamps(7,3,8);
 after=[[-7,1,4,3.4],[-12.8,.8,-4.6,3],[3.3,.8,-5.6,3.4],[4.6,.8,8.4,3.2],[12,.8,-2.3,3],[-5,-1.2,-9.4,2.8],[9,-1,9.4,2.6],[-17,-1,2,2.6],[17,.4,-3,2.4],[-6,.6,10,2.8]];
 PP=[[-10,-.2],[3.6,-7.6],[7.6,5.6],[-3.2,6]];RY=[.9,-.4,-.9,.5];SP=[[-6,-3.4],[2.4,1.4],[8.6,-6.8],[-9.6,7.4],[12,3.4]];
 deco=()=>{putRamps(RA,osC,terre);for(let i=14;i<78;i+=5){const p=PT[i],t=PT[i+1].clone().sub(PT[i-1]).normalize(),s=V(-t.z,0,t.x),h=2+2.6*Math.sin((i-6)/84*Math.PI);
   for(const e of[-1,1]){const a=(u,y)=>p.clone().addScaledVector(s,e*u*1.36).add(V(0,y,0)).addScaledVector(t,-y*.16),pts=[a(1.9,-.6),a(2.65,.5),a(2.75,h*.62),a(2.1,h*.95),a(1.35,h*1.06)],c=new T.CatmullRomCurve3(pts),g=tube(pts,.25,26),P=g.attributes.position;
    for(let r=0;r<=26;r++){const o=c.getPointAt(r/26),f=1.25-.95*Math.pow(r/26,1.6);for(let j=0;j<10;j++){const q=r*10+j;P.setXYZ(q,o.x+(P.getX(q)-o.x)*f,o.y+(P.getY(q)-o.y)*f,o.z+(P.getZ(q)-o.z)*f)}}add(g,os)}
   add(new T.SphereGeometry(.42,14,10).scale(1.25,.42,.8),osD,[p.x,.02,p.z]).rotation.y=-Math.atan2(t.z,t.x)}
  const k=[ell(V(0,.9,0),1.5,1.15,1.3),cap(V(1,.75,0),V(3.4,.35,0),.85,.5),ell(V(3.5,.5,0),.62,.42,.62)],cut=[];for(const e of[-1,1]){k.push(cap(V(-.4,1.7,.8*e),V(-1.9,2.5,1.7*e),.3,.22),cap(V(-1.9,2.5,1.7*e),V(-2.9,2.3,2.7*e),.22,.05),cap(V(.5,1.65,.75*e),V(1.6,1.3,.75*e),.22,.14));cut.push(ell(V(1,1.05,1.05*e),.52,.4,.5),ell(V(3.7,.8,.3*e),.2,.16,.14))}
  const o=add(sdf(k,{k:.35,cell:.07,cut}),os,[15.6,-.15,2.4]);o.scale.setScalar(1.35);o.rotation.y=.75;for(let i=0;i<5;i++)for(const e of[-1,1]){const c=new T.Mesh(new T.ConeGeometry(.11,.5,8),os);c.position.set(1.7+i*.42,-.02,e*(.82-i*.075));c.rotation.x=Math.PI;o.add(c)}
  if(!RAW)for(let i=0;i<230;i++){const X=rr(-20,20),Z=rr(-14,14),y=top(X,Z);if(y<1||get(Math.floor(X),y-1,Math.floor(Z))!==tT)continue;for(let k=0;k<3;k++)add(new T.ConeGeometry(.05,rr(.3,.55),4),herbe,[X+rr(-.2,.2),y+.18,Z+rr(-.2,.2)],[rr(-.3,.3),0,rr(-.3,.3)]);if(i%5===0)add(new T.OctahedronGeometry(.1),basic(pick(['#F4EEDD','#C6A6DE'])),[X,y+.4,Z])}
  bg('float h=fb(vec3(wp.xz*.035,1.));float st=n3(vec3(wp.xz*.5,3.));col=mix(a*.62,a*.85,smoothstep(.3,.5,h+(st-.5)*.12));col=mix(col,mix(a,b,.45),smoothstep(.5,.53,h+(st-.5)*.12));col=mix(col,mix(a,b,.8),smoothstep(.62,.66,h+(st-.5)*.12));float r=abs(n3(vec3(wp.xz*.022,9.))-.5);col=mix(col,vec3(.75,.88,.84),1.-smoothstep(.008,.013,r));',A,500,-11.2)}}

else if(d==='barrage'){// un arc en gradins. En haut, un lac entier retenu par de la brique.
 const br=mat('#B79F86',{pat:1,ea:.3}),dal=mat('#D3C6A8',{pat:2,ea:.4}),brF=mat('#7E8C86',{pat:1,ea:.35}),cr=mat('#E4D6B4',{pat:2,ea:.4}),mou=mat('#7D8F5E',{pat:4,ea:.1,amt:.5}),cla=mat('#F0E3C4',{re:false,ea:.5,amt:.2,em:.08}),tui=mat('#3F6F78',{pat:1,ea:.5}),roc=mat('#8C8B80',{pat:3,ea:.2,amt:.5});
 const tB=type({m:br,top:dal,hard:true,raw:'#CDBE9E'}),tC=type({m:brF,top:cr,hard:true,raw:'#9FA79A'}),tM=type({m:br,top:mou,hard:true,raw:'#7D8F5E'}),tP=type({m:brF,top:cla,hard:true,raw:'#E4D6B4'});
 const Q=Math.PI*.75,at=(r,t)=>[13+r*Math.cos(t-Q),13+r*Math.sin(t-Q)],pol=(X,Z)=>{let t=Math.atan2(Z-13,X-13)+Q;if(t>Math.PI)t-=2*Math.PI;return[Math.hypot(X-13,Z-13),t]},AX=.785;
 each((x,z,X,Z)=>{const[r,t]=pol(X,Z),a=Math.abs(t);if(a>1.06||r>30.4)return;const l=r>26.4?3:r>22?1:r>12.4-(a>.7?1.6:0)?0:-1;if(l<0)return;CN++;box(x,x,-8,l-1,z,z,l===3?tC:tB);
  if(r>29.4)set(x,3,z,tP);if(l===1&&r<23&&Math.abs(a-AX)>.14&&((Math.floor(t*11)%4)+4)%4===0)set(x,1,z,tP);if(l===0&&r>15.5&&r<21&&[-.52,.02,.52].some(q=>Math.abs(t-q)*r<.62))box(x,x,0,r>18.6?1:0,z,z,tB);if(l===0&&n3(X*.4,1,Z*.4)>.76)set(x,-1,z,tM)});
 for(const[t,r]of[[-.27,15],[.27,15.4],[.95,15.4],[-.93,16.4],[-.68,14.4],[.7,18],[-.3,19.4]]){const[X,Z]=at(r,t),x=Math.floor(X),z=Math.floor(Z);box(x,x+1,0,0,z,z,tP)}
 for(const t of[-.5,.5]){const[X,Z]=at(28.2,t),x=Math.floor(X)-1,z=Math.floor(Z)-1;box(x,x+2,3,5,z,z+2,tC)}
 const b=(r,t,y,R)=>{const[X,Z]=at(r,t);return[X,y,Z,R]};after=[b(28,.05,1.8,3.7),b(22.6,.06,.2,2.8),b(18.4,-.52,.4,2.6),b(13,-.3,-.6,2.8),b(17.4,.5,.6,2.6),b(13.4,.9,-.6,2.8),b(24,-.95,.6,2.4)];
 PP=[at(18.6,-.28),at(24,-.34),at(18,.28),at(24,.5)];RY=[.7,1.2,-.2,.2];SP=[at(16.6,-.2),at(18.4,.36),at(24.2,-.1),at(17,-.78),at(16,.8)];
 deco=()=>{for(const s of[-1,1]){const dir=s<0?1:3;let[X,Z]=at(21.5,s*AX);ramp(X,0,Z,4,dir,cla,br);[X,Z]=at(24.7,s*AX);ramp(X,1,Z,3,dir,cla,brF,2.6,2)}
  if(!RAW)for(const t of[-.5,.5]){const[X,Z]=at(28.2,t),x=Math.floor(X)+.5,z=Math.floor(Z)+.5;add(new T.ConeGeometry(2.75,1.9,4,1).rotateY(Math.PI/4),tui,[x,6.9,z]);add(new T.SphereGeometry(.2,10,8),cla,[x,7.95,z])}
  {const P=[];for(let i=0;i<=70;i++)for(const R of[30.1,95]){const t=L(-1.5,1.5,i/70),[X,Z]=at(AP&&R<40&&Math.abs(t-.05)<.17?26.9:R,t);P.push(X,2.55,Z)}add(buf(P,strip(70)),water(false),null,null,false)}
  for(const s of[-1,1])for(let i=0;i<46;i++){const r=rr(12,50),[X,Z]=at(r,s*rr(1.16,1.75));add(stone(rr(1.6,4)),i%3?mou:roc,[X,rr(-3,r>29?2.2:0),Z],[0,rr(0,6),0])}
  const cas=(t,pts,w)=>{const P=[],u=[],n=60,cv=new T.CatmullRomCurve3(pts.map(([r,y])=>{const[X,Z]=at(r,t);return V(X,y,Z)}),false,'catmullrom',.25);const sd=V(-Math.sin(t-Q),0,Math.cos(t-Q));for(let i=0;i<=n;i++){const p=cv.getPoint(i/n),k=w*(1+.25*Math.sin(i*.32)*(i/n))*(1+.5*i/n+1.1*Math.max(0,1-i/9))/2;for(const e of[-1,1]){P.push(p.x+sd.x*e*k,p.y,p.z+sd.z*e*k);u.push(e/2+.5,i/n*3)}}add(buf(P,strip(n),u),water(true),null,null,false)};
  if(AP)cas(.05,[[32,2.5],[29,2.35],[26.8,1.5],[25,1.2],[22.8,1.1],[21.4,.4],[19.6,.16],[16,.14],[13,.1],[11.6,-1],[11,-7],[10.4,-20]],4.4);
  bg('float g=n3(vec3(wp.xz*.05,2.));vec2 u=wp.xz*.09+g*1.4;vec2 c=floor(u);float id=h3(vec3(c,1.));vec2 f=fract(u);float e=min(min(f.x,1.-f.x),min(f.y,1.-f.y));col=mix(a*.8,mix(a,b,.75),id);col*=.9+.2*step(.5,fract((id>.5?u.x:u.y)*6.))*step(.3,id);col=mix(a*.55,col,smoothstep(.03,.07,e));float r=abs(wp.x-wp.z+sin((wp.x+wp.z)*.06)*9.)-3.5;col=mix(vec3(.12,.42,.44),col,smoothstep(0.,.5,r));col=mix(col,b*.95,(1.-smoothstep(.0,.35,abs(r)))*.7);',A,400,-24)}}

else if(d==='rue'){// deux rues qui serpentent à flanc de colline. Entre elles, des maisons qu'on traverse en les cassant.
 const pav=mat('#B3A6B4',{pat:2,ea:.35}),mur=mat('#7F7390',{pat:1,ea:.3}),pla=mat('#D9C6B0',{ea:.25,amt:.35}),pla2=mat('#B9A9B8',{ea:.25,amt:.35}),bois=mat('#8A5E4C',{pat:6,ea:.3}),cla=mat('#EBDCC0',{re:false,ea:.5,amt:.2,em:.12}),toits=['#3E5A74','#5A4A78','#4A6470'].map(c=>mat(c,{pat:1,ea:.5,edge:'#9FB0D8',re:false})),feu=lum('#FFD489'),feu2=lum('#FF9E5A');
 const tP=type({m:mur,top:pav,hard:true,raw:'#B3A6B4'}),tA=type({m:pla,top:bois,hard:true,raw:'#D9C6B0',p:pla}),tB=type({m:pla2,top:bois,hard:true,raw:'#B9A9B8'}),tF=type({m:mur,top:bois,hard:true,raw:'#8A5E4C'}),tK=type({m:bois,top:bois,hard:true,raw:'#8A5E4C'});
 const m=x=>Math.round(2.1*Math.sin((x+3)/5.2)),h=x=>x<-11?0:x<-2?1:x<7?2:3,XA=-20,XB=16,Hs=[];
 for(let x=XA;x<=XB;x++){const b=m(x),y=h(x);CN+=22;box(x,x,-9,y-1,b-11,b-1,tP);box(x,x,-9,y-3,b,b+10,tP)}
 for(const x of[-13,-12,-4,-3,5,6])box(x,x,h(x)-2,h(x)-2,m(x),m(x)+1,tP);
 const house=(x0,x1,z0,y,ht,t,rf)=>{const z1=z0+3;box(x0,x1,y,y+ht-1,z0,z1,(x,_,z)=>x===x0||x===x1||z===z0||z===z1?t:0);box(x0,x1,y-1,y-1,z0,z1,tF);Hs.push({x0,x1,z0,z1,y,ht,t,rf})};
 for(const[a,b,k,t,f]of[[-19,-14,3,tA,0],[-10,-5,3,tB,1],[-1,3,4,tA,2],[4,6,3,tB,0],[8,14,3,tA,1]])house(a,b,m((a+b)>>1)-11,h(a),k,t,f);
 for(const[a,b,t,f]of[[-19,-14,tB,2],[-10,-5,tA,0],[-1,4,tB,1],[8,14,tA,2]])house(a,b,m((a+b)>>1),h(a)-2,2,t,f);
 for(const[x,o,w]of[[-7,-2,1],[1,-2,1],[11,-2,2],[-17,-2,1],[-18,9,2],[-9,9,1],[1,9,2],[10,9,1],[14,7,1],[-6,7,1]])box(x,x+w-1,h(x)-(o>0?2:0),h(x)-(o>0?2:0),m(x)+o,m(x)+o,tK);
 after=[[-7.5,0,m(-8)+2.5,2.8],[1.5,1.4,m(1)-.4,2.4],[11.5,1.8,m(11)+1.6,2.8],[0,3.4,m(0)-8,2.2],[-16,.8,m(-16)-8.2,2.1],[-15,-1.6,m(-15)+8.6,2],[4.6,-.3,m(4)+9.6,2.2],[11,3.6,m(11)-8,2]];
 PP=[[-7.6,m(-8)+7.4],[3.6,m(3)-4.4],[-14.6,m(-15)-4.2],[8.4,m(8)+7]];RY=[.4,-.5,.5,-.3];SP=[[-8,m(-8)-4.2],[2.4,m(2)-4],[-15,m(-15)+7.2],[1.6,m(1)+7.2],[12,m(12)+7.4]];
 const br=mat('#3F7F72',{ea:.9,edge:'#CFE9C8',amt:.5}),cloche=(x,y,z)=>{add(new T.LatheGeometry([[.98,0],[1,.12],[.86,.2],[.74,.7],[.66,1.15],[.45,1.45],[0,1.55]].map(p=>new T.Vector2(...p)),28),br,[x,y,z]);for(const k of[.42,1.02])add(new T.TorusGeometry(k<.5?.83:.71,.05,8,32),br,[x,y+k,z],[Math.PI/2,0,0]);add(new T.TorusGeometry(.2,.07,8,18),br,[x,y+1.68,z])};
 deco=()=>{for(let i=XA;i<XB;i++)if(h(i+1)>h(i)){ramp(i+.2,h(i),m(i)-3.4,4.4,0,cla,mur,1.6);ramp(i+.2,h(i)-2,m(i)+7.4,4.4,0,cla,mur,1.6)}
  for(const[x,y,z]of[[-11.4,1,m(-11)-5.2],[12.4,3,m(12)-4.6],[-1,0,m(-1)+5.8],[-19,-2,m(-19)+5.6]])cloche(x,y,z);
  for(const x of[-12,-3,6]){const b=m(x),y=h(x-1);ramp(x,y-2,b+2.5,2,3,cla,mur);ramp(x,y-1,b+1,2,3,cla,mur,2)}
  if(!RAW)for(const o of Hs){const D=o.z1-o.z0+2.1,zc=(o.z0+o.z1+1)/2,Y=o.y+o.ht,rh=o.ht>2?1.5:1.05,sh=a=>new T.Shape(a.map(p=>new T.Vector2(...p)));
   for(let x=o.x0;x<=o.x1;x++){let n=0;for(let z=o.z0;z<=o.z1;z++)if(get(x,Y-1,z))n++;const edge=x===o.x0||x===o.x1;if(n<(edge?3:2))continue;add(new T.ExtrudeGeometry(sh([[-D/2,-.06],[0,rh],[D/2,-.06],[D/2,.16],[0,rh+.24],[-D/2,.16]]),{depth:1+(edge?.35:0),bevelEnabled:false}).rotateY(Math.PI/2),toits[o.rf],[x-(x===o.x0?.35:0),Y,zc]);if(edge)add(new T.ExtrudeGeometry(sh([[-D/2+.6,0],[0,rh-.1],[D/2-.6,0]]),{depth:.5,bevelEnabled:false}).rotateY(Math.PI/2),o.t===tA?pla:pla2,[x+.25,Y,zc])}
   const win=(x,y,z,ry)=>{const g=new T.Group();g.position.set(x,y,z);g.rotation.y=ry;S.add(g);for(const[w,k,e,mm]of[[.72,.82,0,bois],[.56,.66,.03,feu],[.05,.66,.06,bois],[.56,.05,.06,bois]]){const b=new T.Mesh(new T.BoxGeometry(w,k,.06),mm);b.position.z=e;g.add(b)}};
   for(let x=o.x0+1;x<o.x1;x++)if(get(x,Y-1,o.z1)&&(x-o.x0)%2)win(x+.5,Y-.5,o.z1+1.06,0);for(let z=o.z0+1;z<o.z1;z++)if(get(o.x1,Y-1,z)&&(z-o.z0)%2)win(o.x1+1.06,Y-.5,z+.5,Math.PI/2)}
  const lamp=(x,y,z,k,r)=>{const l=new T.PointLight('#FFB469',RAW?0:k,r,1.6);l.position.set(x,y,z);S.add(l)};
  for(const x of[-16.5,-8.5,0,8.5,13]){const i=Math.round(x),b=m(i),y=h(i)+3.3,a=V(x-.6,y,b-7.2),c=V(x+.7,y-1.1,b+.4),at=t=>a.clone().lerp(c,t).add(V(0,-.5*Math.sin(t*Math.PI),0));add(tube([0,.25,.5,.75,1].map(at),.018,20),bois,null,null,false);for(const t of[.22,.5,.78]){const p=at(t);add(new T.SphereGeometry(.2,12,10).scale(1,1.2,1),t===.5?feu2:feu,[p.x,p.y-.26,p.z],null,false)}lamp(x,y-1.5,b-2.4,26,9)}
  for(const x of[-18,-10,-1,8,15]){const b=m(x)+3,y=h(x)-2;add(new T.CylinderGeometry(.06,.08,1.5,8),bois,[x,y+.75,b+7.4]);add(new T.BoxGeometry(.36,.42,.36),feu,[x,y+1.65,b+7.4],null,false);add(new T.ConeGeometry(.36,.26,4).rotateY(.785),toits[0],[x,y+2,b+7.4]);lamp(x,y+1.7,b+6.6,15,7)}
  for(let i=0;i<270;i++){const X=rr(-56,56),Z=rr(-52,40);if(Z>-16&&Z<16&&Math.abs(X)<23)continue;const y=Z<0?L(-4,2,cl(-Z/40))-Math.max(0,Math.abs(X)-23)*.12:-9-Z*.28,w=rr(2,3.6),l=rr(2.4,4),k=rr(2,4);add(new T.BoxGeometry(w,k+8,l),pla2,[X,y+k/2-4,Z],null,false);add(new T.ExtrudeGeometry(new T.Shape([[-l/2-.4,0],[0,1.5],[l/2+.4,0]].map(p=>new T.Vector2(...p))),{depth:w+.5,bevelEnabled:false}).rotateY(Math.PI/2),toits[i%3],[X-w/2-.25,y+k,Z],null,false);if(i%2)add(new T.PlaneGeometry(.5,.6),basic('#E0A865'),[X+rr(-.5,.5),y+k-.8,Z+l/2+.03],null,false)}
  bg('col=a*.6;',A,400,-26)}}

else if(d==='ruche'){// une ruche coupée en deux : des chambres fermées, on fait ses propres portes dans la cire
 const cire=mat('#DD9C86',{pat:5,ea:.35}),cireT=mat('#F0C3A6',{ea:.3,amt:.35}),sol=mat('#8F7590',{pat:5,ea:.1,amt:.3}),laq=mat('#33243F',{ea:.9,edge:'#C9B8F0',amt:.3}),ecorce=mat('#3A4A3C',{pat:3,ea:.2,amt:.6});
 const tM=type({m:cire,top:cireT,hard:true,raw:'#DD9C86'}),tS=type({m:cire,top:sol,hard:true,raw:'#8F7590'}),a=4.5,ce=(q,r)=>[q*1.732*a,(2*r+q)*a];
 const H=[[0,0],[-1,0],[-1,1],[0,-1],[0,1],[1,-1],[1,0],[2,-1],[2,-2],[-2,1],[-2,2],[1,-2],[-1,2]].map(h=>ce(...h)),hd=(x,z)=>Math.max(Math.abs(z),Math.abs(x)*.866+Math.abs(z)*.5);
 each((x,z,X,Z)=>{let b=99,i=0;H.forEach(([u,v],k)=>{const e=hd(X-u,Z-v);if(e<b){b=e;i=k}});if(b>a+.6)return;CN++;box(x,x,-7+Math.round(n3(X*.3,1,Z*.3)*4),-1,z,z,tS);
  if(b>a-.75)box(x,x,0,b>a?(n3(X*.35,5,Z*.35)>.5?1:0):n3(X*.22,2,Z*.22)>.62?0:1,z,z,tM)});
 const por=(i,j,r=1.7)=>{const X=(H[i][0]+H[j][0])/2,Z=(H[i][1]+H[j][1])/2;each((x,z,u,v)=>{if(Math.hypot(u-X,v-Z)<r)box(x,x,0,2,z,z,0)})};
 for(const[i,j]of[[0,1],[0,6],[3,5],[2,4],[7,8],[9,10],[2,12],[11,3]])por(i,j);
 const miel=[[0,1.9],[7,2.1],[12,1.9]];for(const[i,r]of miel)each((x,z,X,Z)=>{if(Math.hypot(X-H[i][0],Z-H[i][1])<r)set(x,-1,z,0)});
 for(const[i,u,v]of[[1,-1,1],[1,1,-1.6],[2,1,0],[3,-1.4,.6],[4,1.6,.4],[5,0,0],[6,.6,1],[8,-1,0],[9,0,-1],[10,1,.6],[11,.4,1]]){const x=Math.floor(H[i][0]+u),z=Math.floor(H[i][1]+v);box(x,x+1,0,0,z,z,tM)}
 const mid=(i,j,r)=>[(H[i][0]+H[j][0])/2,.8,(H[i][1]+H[j][1])/2,r];after=[mid(0,3,2.4),mid(0,2,2.3),mid(5,7,2.5),mid(1,9,2.4),mid(4,6,2.3),mid(8,11,2.3),mid(10,12,2.2),[H[6][0]+2,-1.4,H[6][1]+3,2.5],[H[9][0]-3,-1.2,H[9][1]-2,2.5],mid(1,2,1.9)];
 PP=[[H[1][0]+.6,H[1][1]+.6],[H[3][0]+1,H[3][1]+1.6],[H[2][0]-1.4,H[2][1]+1.4],[H[7][0]-2.4,H[7][1]+1.6]];RY=[.9,-.4,.6,-.6];SP=[H[0],H[1],H[5],H[4],H[8]];
 deco=()=>{const me=water(false);me.fragmentShader=me.fragmentShader.replace('vec3(.02,.2,.25),vec3(.05,.34,.38)','vec3(.1,.5,.52),vec3(.2,.68,.64)').replace('vec3(.3,.66,.64)','vec3(.75,.98,.9)');for(const[i,r]of miel)add(new T.CircleGeometry(r+.9,40),me,[H[i][0],-.3,H[i][1]],[-Math.PI/2,0,0],false);
  for(const[i,u,v]of[[0,-2.6,1.6],[6,-2,-1.4],[2,-1.6,-1.8],[8,1.6,1.4],[10,-1.6,-1.6],[12,2.6,.6],[5,1.8,-1.6]]){const x=H[i][0]+u,z=H[i][1]+v;if(top(x,z)<0)continue;add(new T.CylinderGeometry(.78,.9,1.25,6),laq,[x,.62,z],[0,.5,0]);add(new T.SphereGeometry(.74,18,8,0,6.3,0,1.57).scale(1,.4,1),laq,[x,1.24,z])}
  // gouttes de miel sur la tranche, et l'intérieur de l'arbre
  for(let i=0;i<34;i++){const t=rr(0,6.3),r=rr(27,44);add(stone(rr(3,6.5)),ecorce,[Math.cos(t)*r,rr(-13,-7),Math.sin(t)*r],[0,rr(0,6),0])}
  for(let i=0;i<46;i++){const X=rr(-30,30),Z=rr(-28,28),y=rr(-6,2);if(top(X,Z)>-50)continue;add(new T.SphereGeometry(rr(.05,.12),8,6),lum('#9FF0DC'),[X,y,Z],null,false)}
  bg('float r=length(wp.xz);float g=n3(vec3(atan(wp.z,wp.x)*9.,r*.12,1.))*.6+n3(vec3(wp.xz*.25,4.))*.4;float l=sin(r*.75+g*7.);col=mix(a*.7,b,smoothstep(.1,.7,g)*.55);col*=.86+.18*smoothstep(-.1,.1,l);',A,400,-15)}}

else if(d==='epave'){// un navire échoué dans les dunes : deux étages empilés, le pont cède et on tombe dans la cale
 const pont=mat('#BE9C78',{pat:6,ea:.3}),flanc=mat('#33606A',{pat:6,ea:.35,edge:'#D6E6D0'}),plat=mat('#E9D8B4',{pat:6,ea:.5,amt:.25}),cale=mat('#8C6B5C',{pat:6,ea:.2}),cou=mat('#8A5A44',{pat:6,ea:.3}),cla=mat('#F0E3C4',{re:false,ea:.5,amt:.2,em:.08}),cui=mat('#4E9C8C',{ea:.8,edge:'#E2F2D8',amt:.6}),voile=mat('#EADFC8',{ea:.1,amt:.35}),sable=mat('#D98765',{ea:.1,amt:.35,st:[1.2,5,1.2]}),corde=mat('#6E5040',{amt:.3});
 const tP=type({m:cou,top:pont,hard:true,raw:'#BE9C78'}),tF=type({m:flanc,top:plat,hard:true,raw:'#33606A'}),tC=type({m:flanc,top:cale,hard:true,raw:'#8C6B5C'}),tK=type({m:cou,top:cou,hard:true,raw:'#8A5A44'});
 const lar=X=>X<-23.5||X>26.5?0:X<0?9.2*Math.pow(1-Math.pow(-X/27,4),.5):9.2*(1-Math.pow(X/26.5,2.3)),pl=X=>X<-15?2:X>15?1:0,tro=(X,Z)=>(X>-11&&X<-2&&Math.abs(Z)<3.6)||(X>4&&X<11&&Math.abs(Z)<2.8);
 each((x,z,X,Z)=>{const w=lar(X),e=w-Math.abs(Z);if(e<0||w<.8)return;CN++;const y=pl(X),bord=e<1||X<-22.5||(X>22&&e<1.3);box(x,x,-9+Math.round(Math.max(0,3-e)*1.2),-4,z,z,tC);if(bord){box(x,x,-9+Math.round(Math.max(0,3-e)*1.2),y-((((x%6)+6)%6)<2&&Math.abs(X)<14?1:0),z,z,tF);return}
  if(y)box(x,x,-3,y-1,z,z,tP);else if(!tro(X,Z))set(x,-1,z,tP)});
 for(const[x,z,k]of[[-8,-2,1],[-4,2,1],[8,1,1]])box(x,x+k,-3,-3,z,z,tK);for(const[x,z,k]of[[-13,-5,2],[-13,5,1],[1,-4,1],[1,4,2],[12,-4,1],[-1,6,2],[-19,0,2],[18,1,1],[5,-6,2],[5,5,1]]){const y=pl(x);box(x,x+k-1,y,y,z,z,tK)}
 after=[[-14,-.5,-3,2.6],[0,-.5,-3.5,3],[0,-.5,3.6,2.6],[12.8,-.5,2,2.4],[-6,.2,8,2.7],[8,.2,-7,2.6],[-19,1.4,3,2.5],[19,.6,-1,2.2],[-9,-.5,-5.4,2.2]];
 PP=[[-12.6,1.8],[2.4,-3.4],[-18.4,-3],[13,-1.2]];RY=[.6,-.3,.8,-.5];SP=[[-13,0],[1,0],[-6.5,-5.6],[8,5],[-18.6,0]];
 deco=()=>{for(const z of[-4.6,4.6]){ramp(-14,0,z,3,1,cla,cou,2,1);ramp(-15.2,1,z,3,1,cla,cou,.6,.0001)}ramp(14.1,0,0,4,0,cla,cou,2,1);
  for(const z of[-4.6,4.6])for(let i=0;i<1;i++)ramp(-13.6,0,z,3.1,1,cla,cou,3,2);
  ramp(-4.6,-3,-2.1,2.4,0,cla,cou,5,3);ramp(6.6,-3,1.4,2.4,1,cla,cou,5,3);
  // mâts brisés, voile tombée, cabestans de cuivre
  for(const[x,z,h,r]of[[-12.2,0,6.5,.55],[2,0,3.2,.5]]){const y=top(x,z);if(y<-1)continue;add(new T.CylinderGeometry(r*.8,r,h,16),cou,[x,y+h/2,z]);for(const k of[.3,.9])add(new T.TorusGeometry(r*1.02,.09,8,24),cui,[x,y+k,z],[Math.PI/2,0,0]);add(new T.ConeGeometry(r*.75,.9,6),cou,[x+.1,y+h+.2,z],[.2,0,.3])}
  add(new T.CylinderGeometry(.3,.5,13,14),cou,[9,1.5,-8.6],[0,.35,1.42]);add(new T.CylinderGeometry(.22,.5,9,14),cou,[28.4,2.6,0],[0,0,-1.2]);
  {const g=new T.PlaneGeometry(9,6,30,20),P=g.attributes.position;for(let i=0;i<P.count;i++){const u=P.getX(i),v=P.getY(i);P.setXYZ(i,u+Math.sin(v)*.3,(v<0?v*.55:v*.8)+.4*Math.sin(u*1.7),Math.sin(u*1.3+v)*.28+(v<-.6?(v+.6)*.9:0))}g.computeVertexNormals();add(g,voile,[7.6,1.9,-9.4],[-Math.PI/2,0,.2])}
  for(const[x,z]of[[-9.6,-6.6],[3.2,6],[12.8,4.6],[-1.6,-6.2],[-18.6,4.6],[18,-2]]){const y=top(x,z);if(y<-1||y>2)continue;add(new T.CylinderGeometry(.5,.72,.95,18),cui,[x,y+.47,z]);add(new T.CylinderGeometry(.78,.78,.3,18),cui,[x,y+1.05,z]);add(new T.SphereGeometry(.4,14,8).scale(1,.5,1),cui,[x,y+1.2,z])}
  for(let i=0;i<44;i++){const t=rr(0,6.3),k=rr(1.04,1.5),X=Math.cos(t)*27*k,Z=Math.sin(t)*11.5*k;add(new T.SphereGeometry(rr(3,6.5),22,14).scale(1.9,.42,1),sable,[X,-8.2+rr(0,1),Z],[0,rr(-.3,.3),0])}
  bg('float w=n3(vec3(wp.xz*.05,1.))*9.;float l=wp.z*.28+wp.x*.06+w;float f=fract(l*.35);col=mix(a,b,smoothstep(0.,.75,f));col=mix(col,a*.82,smoothstep(.86,.9,f));col*=.96+.08*step(.5,fract(l*3.+n3(vec3(wp.xz*.4,2.))));',A,400,-7.6)}}

else if(d==='carriere'){// une carrière d'ardoise en spirale : une seule route qui tourne, on casse les corniches pour couper
 const ard=mat('#6E8098',{pat:3,ea:.4,edge:'#DCE8F2',amt:.4}),ardT=mat('#9FB0C2',{pat:2,ea:.5,edge:'#EAF2F8'}),cri=mat('#C2559C',{ea:.8,edge:'#FFD9F0',amt:.5,em:.18}),cla=mat('#F0E3C4',{re:false,ea:.5,amt:.2,em:.08}),he=mat('#B98A48',{pat:4,ea:.1,amt:.5}),terre=mat('#7D5B48',{pat:3,ea:.2}),tr=mat('#5E4438',{amt:.4}),bo=mat('#9C7250',{pat:6,ea:.3}),fe=['#D9772F','#E5A23A','#B8502E'].map(c=>mat(c,{ea:.1,amt:.6}));
 const tA=type({m:ard,top:ardT,hard:true,raw:'#8FA2B6',jit:1}),tV=type({m:cri,top:cri,hard:true,raw:'#C2559C',jit:1}),tH=type({m:terre,top:he,raw:'#B98A48'}),tK=type({m:bo,top:bo,hard:true,raw:'#9C7250'});
 const R0=5,WR=5.2,RX=17.4,lev=(X,Z)=>{const r=Math.hypot(X,Z),f=((Math.atan2(Z,X)/6.28318)%1+1)%1,k=Math.floor((r-R0)/WR-f)+1;if(k<=0)return 0;return 3*(k-1)+1+(f>=.25?1:0)+(f>=.5?1:0)};
 each((x,z,X,Z)=>{const r=Math.hypot(X,Z),b=RX+(n3(X*.2,1,Z*.2)-.5)*1.6;if(r>32)return;const l=lev(X,Z);if(r<b){CN++;box(x,x,-12,l-1,z,z,(a,y,c)=>n3(a*.33+5,y*.7,c*.33)>.74&&y<l-1?tV:tA);return}const y=lev(X/r*RX*.99,Z/r*RX*.99)-1-Math.ceil((r-b)*1.1+n3(X*.3,4,Z*.3)*1.5);if(y>-12)box(x,x,-12,y,z,z,tH)});
 const p=(r,f)=>[r*Math.cos(f*6.28318),r*Math.sin(f*6.28318)];
 for(const[r,f,w]of[[7.2,.12,1],[9,.38,2],[10,.62,1],[12.4,.1,2],[13.6,.36,1],[15,.64,2],[11.4,.86,1],[14,.9,2],[2,.3,2],[3,.75,1]]){const[X,Z]=p(r,f),x=Math.floor(X),z=Math.floor(Z),y=top(X,Z);for(let i=0;i<w;i++)if(top(x+i,z)===y)set(x+i,y,z,tK)}
 const b=(r,f,y,R)=>{const[X,Z]=p(r,f);return[X,y,Z,R]};after=[b(10.6,.18,1.6,2.7),b(12,.45,4.4,2.8),b(8.4,.62,1.8,2.5),b(15.4,.07,3.6,2.5),b(15.4,.8,5.4,2.7),b(1.6,.5,-.8,2.2),b(11,.95,2,2.5),b(16,.32,4.6,2.3)];
 PP=[p(2.6,.95),p(9.2,.3),p(13.6,.56),p(12.6,.17)];RY=[.7,.2,1.1,-.4];SP=[p(1.4,.1),p(9.4,.4),p(8.8,.16),p(14.4,.6),p(13.6,.95)];
 deco=()=>{const go=(x,z,dir,w)=>{};
  for(let k=0;k<3;k++)for(const f of[0,.25,.5]){const r=R0+WR*(k+f)+WR/2-.1;if(r>RX-1)continue;const y=3*k+[0,1,2][[0,.25,.5].indexOf(f)],[X,Z]=p(r,f),dir=[2,1,3][[0,.25,.5].indexOf(f)],o=[[0,-1],[1,0],[0,1]][[0,.25,.5].indexOf(f)];const x=f===.25?1:X,z=f===.25?Z:f===0?-1:1;if(top(x+o[0]*.5,z+o[1]*.5)!==y||top(x-o[0]*1.6,z-o[1]*1.6)!==y+1)continue;ramp(x,y,z,3.6,dir,cla,ard,2)}
  for(const[r,f,s]of[[4.1,.45,1],[6.8,.9,.9],[11.2,.3,1.1],[13.2,.7,1],[9.9,.02,.9],[15.6,.2,1],[15.8,.5,1.1]]){const[X,Z]=p(r,f),y=top(X,Z);for(const[u,v,h,e]of[[0,0,1.7,.1],[.45,.2,1.1,-.35],[-.4,.25,1.2,.4],[.1,-.45,.9,.2]]){const g=new T.CylinderGeometry(.26*s,.34*s,h*s,6),c=new T.ConeGeometry(.26*s,.4*s,6).translate(0,h*s/2+.2*s,0);for(const q of[g,c])add(q,cri,[X+u*s,y+h*s/2-.1,Z+v*s],[e*.6,u*3,-e])}}
  if(!RAW)for(let i=0;i<120;i++){const t=rr(0,6.3),r=rr(19.5,32),X=Math.cos(t)*r,Z=Math.sin(t)*r,y=top(X,Z);if(y<-11||X+Z>11)continue;const h=rr(1.4,2.4),m=pick(fe);add(new T.CylinderGeometry(.13,.2,h,8),tr,[X,y+h/2,Z]);for(let j=0;j<3;j++)add(stone(rr(.8,1.4)),m,[X+rr(-.6,.6),y+h+rr(0,.9),Z+rr(-.6,.6)])}
  bg('float f=fb(vec3(wp.xz*.12,1.));float g=n3(vec3(wp.xz*.9,4.));float k=f+(g-.5)*.25;col=mix(a*.7,a,smoothstep(.36,.4,k));col=mix(col,mix(a,b,.5),smoothstep(.47,.5,k));col=mix(col,b,smoothstep(.6,.63,k));float r=abs(n3(vec3(wp.xz*.02,9.))-.5);col=mix(col,vec3(.42,.55,.66),1.-smoothstep(.012,.016,r));',A,400,-11.3)}}

else{// la paume d'un colosse en argile crue, au-dessus des nuages
 const ar=mat('#CBBBA9',{ea:.15,amt:.5}),arT=mat('#DCCDB8',{ea:.1,amt:.42}),cr=mat('#8B6A78',{pat:3,ea:.15,amt:.5}),sol=mat('#A98694',{ea:.1,amt:.4}),lie=mat('#6E7B58',{pat:4,amt:.5}),pli=mat('#A58D82',{amt:.3}),ja=mat('#2E5560',{ea:.7,edge:'#BFE3D6',amt:.3}),po=[mat('#9A6A4C',{ea:.3,amt:.5}),mat('#5F6E86',{ea:.3,amt:.4})],jl=lum('#CFF3E4'),lie2=mat('#EFE3CC',{re:false,ea:.4,amt:.2});
 const tA=type({m:ar,top:arT,raw:'#DCCDB8'}),tC=type({m:cr,top:sol,raw:'#8B6A78'}),k2=Math.SQRT1_2;
 // repère de la main : u vers la droite de l'écran, v vers le haut ; doigts [u, v, angle, longueur, rayon]
 const KE=1.2,at=(u,v)=>[k2*KE*(u-v),-k2*KE*(u+v)],K=1.42,F=[[-4.9,3,-.3,7.2,1.45],[-1.8,4.4,-.08,9.6,1.6],[1.5,4.5,.08,9.2,1.6],[4.6,3.2,.27,7.6,1.5],[4.2,-2.6,1.02,7.4,1.7]].map(f=>f.map((v,i)=>i===2?v:v*K)),tip=(i,p)=>{const[a,b,t,l]=F[i];return at(a+Math.sin(t)*l*p,b+Math.cos(t)*l*p)};
 each((x,z,X,Z)=>{const u=k2*(X-Z)/KE,v=-k2*(X+Z)/KE;let e=1,lv=0,dp=0;const pa=(Math.hypot(u/9.3,(v+.8)/8.6)-1)*8;if(pa<0){e=pa;dp=Math.min(5,1.4+Math.sqrt(-pa)*2)}
  else for(const[a,b,t,l,r0]of F){const s=Math.sin(t),c=Math.cos(t),p=cl((u-a)*s+(v-b)*c,0,l),D=Math.hypot(u-a-s*p,v-b-c*p),r=r0*(1-.12*p/l);if(D<r&&D-r<e){e=D-r;lv=p/l>.62?1:0;dp=1.2+Math.sqrt(r*r-D*D)*1.25}}
  if(dp){CN++;const b=lv-1-Math.round(dp);box(x,x,b,lv-1,z,z,(_,y)=>y<lv-2&&y>b&&e<-.9?tC:tA);if(Math.hypot((u-4.6)/3,(v+4)/2.7)<1||Math.hypot((u+5.2)/1.9,(v+3.4)/3)<1||[[-5.6,3.6],[-1.2,4.7],[3.2,4.6]].some(([a,b])=>Math.hypot((u-a)/1.7,(v-b)/1.1)<1))set(x,0,z,tA)}
  if(Math.hypot(u/6.2,(v+8.8)/3.8)<1)box(x,x,-11,-2-Math.round(Math.max(0,-v-7.8)*1.1),z,z,tA)});
 const RA=findRamps(9,2,6),b=([X,Z],y,r)=>[X,y,Z,r];after=[b(tip(1,.6),-.6,3.4),b(tip(3,.5),-.4,3.1),b(at(-3.4,.2),-.4,3.2),b(at(4.8,-4.6),.2,2.6),b(at(-8,-2),-.5,2.5),b(at(1.2,-7.6),-.6,2.2)];
 PP=[at(-1.4,-5),tip(2,.4),tip(0,.42),at(3.2,1.2)];RY=[.7,.4,1.3,-.1];SP=[at(.4,.6),at(-4.6,.4),at(-.6,-6),tip(1,.3),at(6,0)];
 deco=()=>{putRamps(RA,lie2,ar);const ln=(pts,r,Z0=K)=>{const c=new T.CatmullRomCurve3(pts.map(([u,v])=>{const p=at(u*Z0,v*Z0);return V(p[0],0,p[1])}));for(let i=0;i<46;i++){const p=c.getPoint(i/45),y=top(p.x,p.z);if(y<-.5||y>1.4)continue;const a=add(new T.SphereGeometry(r*(1.1-Math.abs(i/45-.5)),8,5).scale(2.1,.16,1),pli,[p.x,y+.02,p.z]),t=c.getTangent(i/45);a.castShadow=false;a.rotation.y=-Math.atan2(t.z,t.x)}};
  if(!RAW){ln([[4.8,.6],[2,1.9],[-1.5,1.6],[-4.6,2.6]],.16);ln([[4.6,-.2],[1.6,.2],[-2,-.8],[-5.2,-1.4]],.15);ln([[4.2,-.7],[1.4,-1.6],[.4,-3.6],[.9,-5.6]],.17);F.forEach(([a,b,t,l,r],i)=>{for(const p of[.12,.58]){if(i===4&&p<.2)continue;const s=Math.sin(t),c=Math.cos(t),u=a+s*l*p,v=b+c*l*p;ln([[u-c*r*.8,v+s*r*.8],[u,v-.12],[u+c*r*.8,v-s*r*.8]],.14,1)}})}
  for(const[i,p]of[[2,.2],[0,.18],[4,.5]]){const[X,Z]=tip(i,p),t=F[i][2],r=F[i][4]*KE,D=at(Math.sin(t),Math.cos(t)),o=add(new T.TorusGeometry(r*1.06,.42,12,44).scale(1,1.12,1.5),ja,[X,-1.3,Z]);o.rotation.y=Math.atan2(D[0],D[1]);for(const k of[-.5,0,.5]){const g=new T.Mesh(new T.OctahedronGeometry(.17),jl);g.position.set(Math.sin(k)*r*1.3,Math.cos(k)*r*1.34,0);o.add(g)}}
  for(const[u,v,s,k]of[[-3.7,1.2,1.1,0],[-3,.7,.8,1],[-4.3,.3,.7,1],[1.6,-1.6,1.15,1],[2.4,-1.2,.8,0],[-.6,2.9,.9,0],[-4,-3.6,1.1,0],[-3.2,-4,.75,1],[4.3,1.6,.9,1],[3.9,2.5,.75,0],[.2,.6,1.2,0],[.9,.1,.8,1],[-1.6,-2.6,1,1]]){const[X,Z]=at(u*K,v*K),y=top(X,Z);if(y>-.5)add(new T.LatheGeometry([[0,0],[.26,0],[.44,.25],[.48,.5],[.36,.78],[.2,.9],[.27,1],[.2,1.02]].map(p=>new T.Vector2(p[0]*s,p[1]*s)),18),po[k],[X,y-.03,Z])}
  if(AP)for(let i=0;i<26;i++){const[X,Z]=tip(i%2?1:3,rr(.5,1.15));add(stone(rr(.3,.95)),i%3?ar:cr,[X+rr(-2,2),rr(-9,-2.5),Z+rr(-2,2)],[rr(0,3),rr(0,3),0])}
  if(!RAW)for(let i=0;i<60;i++){const[X,Z]=at(rr(-10,10),rr(-10,20)),y=top(X,Z);if(y<-1||y>1||n3(X*.5,1,Z*.5)<.56)continue;add(new T.SphereGeometry(rr(.15,.4),10,6).scale(1.4,.14,1),lie,[X,y,Z])}
  // nuages peints en couches, à bords ronds
  bg('for(int l=0;l<5;l++){float L=float(l),sc=.085+.02*L;vec2 u=wp.xz*sc*1.5+L*7.3;u+=(n3(vec3(u*2.5,L))-.5)*.35;vec2 g=floor(u),f=fract(u);float m=-1.,sh=0.;for(int j=-1;j<2;j++)for(int i=-1;i<2;i++){vec2 o=vec2(float(i),float(j));vec3 id=vec3(g+o,L);if(n3(vec3((g+o)*.45,L*3.))<.36+.05*L)continue;vec2 c=o+.5+.35*(vec2(h3(id),h3(id+5.))*2.-1.);float r=.45+.3*h3(id+9.);float d=r-length(f-c);if(d>m){m=d;sh=dot(normalize(f-c+.001),normalize(vec2(-.2,-1.)))*length(f-c)/r;}}vec3 c=mix(a,b,.12+.2*L);c=mix(c*vec3(.93,.91,.97),c,smoothstep(-.9,.5,sh));c+=.05*smoothstep(.1,.8,sh);col=mix(col,c,smoothstep(0.,.02,m));}',A,400,-24)}}

if(AP){after.forEach(a=>boom(...a));fall()}
relief(A.lv);
if(RAW)cubes();else{surface(false);surface(true)}
A.n=CN;deco();if(AP)debris();if(SORTS)sorts(SP);shoot(A,DIRS3.K,PP,RY);
