// Les six maps validées en planches (docs/art/map/src/lieux.js), en version jouable : node docs/level/src/maps.mjs [id] [-v]
// Règle commune : ce qui casse sous les pieds (terre, argile, corniche, pont) touche toujours un sol plus bas où l'on marche. Personne ne reste coincé.
import {Grille,finir,n3,cl} from './atelier.mjs';
const N4=[[1,0],[-1,0],[0,1],[0,-1]],voulu=process.argv.slice(2).filter(a=>a[0]!=='-'),MAPS={};

// buttes : les grosses se montent (rampe, coeur dur, bord cassable), les autres se creusent de part en part
function buttes(g,haut,{sol=0,look,dessus,w=3,mini=26,rampes=2,ecart=9}){
 // une petite poche de sol enfermée dans une butte se rebouche
 for(const P of g.morceaux(c=>c.k==='floor'&&!c.tas))if(P.length<14)for(const[x,z]of P)g.at(x,z).tas=true;
 for(const S of g.morceaux(c=>c.tas)){const h=([x,z])=>haut(x+.5,z+.5);let n=0;const pris=[],voisin=(x,z,l)=>N4.some(([a,b])=>(c=>c.k==='floor'&&c.l===l&&!c.tas)(g.at(x+a,z+b)));
  const T=new Set(S.map(String));
  if(S.length>=mini)for(;n<rampes;){const r=g.monte(S,sol,w,pris);if(!r||r.d<ecart)break;pris.push(r.p);g.rampe(r.x,r.z,r.dir,w,sol,1,2,dessus);n++}
  const tas=S.filter(([x,z])=>g.at(x,z).tas);
  for(const p of tas){const[x,z]=p,c=g.at(x,z);c.bord=voisin(x,z,sol)}
  // le coeur : ce qui touche une arrivée de rampe, de proche en proche, sans passer par un bloc haut
  const coeur=new Set();{const q=[];g.each((c,x,z)=>{if(c.fixe&&c.l===sol+1&&N4.some(([a,b])=>T.has((x+a)+','+(z+b))))q.push([x,z])});while(q.length){const[x,z]=q.pop();for(const[a,b]of N4){const k=(x+a)+','+(z+b),c=g.at(x+a,z+b);if(T.has(k)&&c.tas&&!c.bord&&!coeur.has(k)&&h([x+a,z+b])<2){coeur.add(k);q.push([x+a,z+b])}}}}
  for(const p of tas){const[x,z]=p,k=String(p),bord=g.at(x,z).bord;if(coeur.has(k))g.floor(x,z,sol+1,dessus);else g.wall(x,z,sol,n&&bord&&h(p)<2?1:h(p),look,{d:true}).creuse=true}
  // un bloc bas qui ne touche aucun sol ferait un trou une fois cassé : il rejoint le coeur dur, ou monte à 2 m (on ne marche plus dessus)
  for(let encore=n>0;encore;){encore=false;for(const[x,z]of tas){const c=g.at(x,z);if(c.k==='wall'&&c.h===1&&!voisin(x,z,sol)&&N4.some(([a,b])=>coeur.has((x+a)+','+(z+b)))){g.floor(x,z,sol+1,dessus);coeur.add(x+','+z);encore=true}}}
  for(const[x,z]of tas){const c=g.at(x,z);if(n&&c.k==='wall'&&c.h===1&&!voisin(x,z,sol))c.h=2}}}

MAPS.barrage=()=>{const g=new Grille(),CZ=21,pol=(X,Z)=>[Math.hypot(X,CZ-Z),Math.atan2(X,CZ-Z)],at=(r,t)=>[r*Math.sin(t),CZ-r*Math.cos(t)],T=1.06;
 const niv=(r,a)=>r>26.4?3:r>22?1:r>12.4-(a>.7?1.6:0)?0:-1;
 g.each((c,x,z,X,Z)=>{const[r,t]=pol(X,Z),a=Math.abs(t);if(a>T||r>30.4)return;const l=niv(r,a);if(l<0)return;g.floor(x,z,l,l===0&&n3(X*.4,1,Z*.4)>.76?'moss':l===3?'crown':'brick')});
 // escaliers : un grand au centre jusqu'à la digue, un de chaque côté
 const haut=[0,-1],pied=(x,l)=>{let z=CZ;while(!(g.at(x,z).k==='floor'&&g.at(x,z).l===l))z--;return z};
 g.rampe(-2,pied(0,1)+2,haut,4,0,1,2,'brick');g.rampe(-2,pied(0,3)+1,haut,4,1,2,4,'crown');
 for(const s of[-1,1]){const x=s<0?-18:15;g.rampe(x,pied(x+1,1)+1,haut,3,0,1,2,'brick')}
 for(const s of[-1,1]){const x=s<0?-22:19;g.rampe(x,pied(x+1,3)+2,haut,3,1,2,4,'crown')}
 // parapet côté lac, bord cassable de la terrasse, contreforts
 g.each((c,x,z,X,Z)=>{if(c.k!=='floor')return;const[r,t]=pol(X,Z);
  if(c.l===3&&r>29.4){g.wall(x,z,3,1,'crown');return}
  if(c.l===1&&!c.fixe&&N4.some(([a,b])=>(o=>o&&o.k==='floor'&&o.l===0)(g.at(x+a,z+b)))){g.wall(x,z,0,((Math.floor(t*11)%4)+4)%4===0&&Math.abs(t)>.2?2:1,'brick',{d:true}).creuse=true;return}
  if(c.l===0&&!c.fixe&&r>15.5&&r<20.6&&[-.46,.46].some(q=>Math.abs(t-q)*r<.75))g.wall(x,z,0,r>18.4?2:1,'brick',{d:true})});
 for(const s of[-1,1]){const[X,Z]=at(28.2,.5*s),x=Math.floor(X)-1,z=Math.floor(Z)-1;for(let i=0;i<3;i++)for(let j=0;j<3;j++)g.wall(x+i,z+j,3,3,'tower');g.thing('tower-roof',x+1.5,6,z+1.5)}
 for(const[r,t]of[[15,-.24],[16.6,.2],[14.6,.72],[14.2,-.72],[24.2,-.62],[24.2,.6],[18.6,-.8],[18.8,.85]]){const[X,Z]=at(r,t);g.pose(Math.floor(X),Math.floor(Z),1,1,1.3,'bollard',{bo:true})}
 for(const[r,t,w]of[[19.6,-.2,2],[18.6,.3,1],[16,-.95,2],[17,.98,1],[13.6,.05,2],[24.4,.3,1],[24,-.3,2],[28,.85,1],[28,-.83,2],[28,.2,1]]){const[X,Z]=at(r,t);g.pose(Math.floor(X),Math.floor(Z),w,1,1,'crate',{d:true})}
 // la digue cède par les deux bouts
 g.each((c,x,z,X,Z)=>{if(c.k==='.')return;const[,t]=pol(X,Z),a=Math.abs(t);c.zone=a>.7?(t<0?0:1):a>.46?(t<0?2:3):a>.27?(t<0?4:5):6});
 finir(g,{id:'barrage',nom:'Le barrage',vue:'dam',yaw:0,ordre:[0,1,2,3,4,5]})};

MAPS.dragon=()=>{const g=new Grille(),K=[[-13,4],[-9,-1],[-4,-3.2],[1,-1],[4.5,3],[9,4],[12.5,.5]].map(p=>[p[0]*1.28,p[1]*1.28]),PT=[];
 {const cr=(a,b,c,d,t)=>.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t),Q=[];for(let i=0;i<K.length-1;i++)for(let k=0;k<60;k++){const p=j=>K[cl(i+j,0,K.length-1)],t=k/60;Q.push([0,1].map(e=>cr(p(-1)[e],p(0)[e],p(1)[e],p(2)[e],t)))}Q.push(K.at(-1));let s=0;const A=[0];for(let i=1;i<Q.length;i++)A.push(s+=Math.hypot(Q[i][0]-Q[i-1][0],Q[i][1]-Q[i-1][1]));for(let i=0;i<=90;i++){const j=A.findIndex(a=>a>=s*i/90-1e-9);PT.push(Q[j])}}
 const dist=(X,Z)=>Math.min(...PT.map(p=>Math.hypot(p[0]-X,p[1]-Z))),bord=(X,Z)=>Math.hypot(X/21.5,Z/14.5)+(n3(X*.16+4,1,Z*.16)-.5)*.5;
 const pock=[[-10,8,3.6],[8.3,-7,3.8],[-3,6,3],[15.5,-6.5,2.6],[-16,-5,2.8],[0,-10,2.6],[5.5,10,2.8]],libre=(X,Z)=>dist(X,Z)<3.2||pock.some(p=>Math.hypot(X-p[0],Z-p[1])<p[2]);
 g.each((c,x,z,X,Z)=>{const e=bord(X,Z);if(e>1)return;g.floor(x,z,0,'soil').tas=!(libre(X,Z)||e>.93-n3(X*.4,9,Z*.4)*.12)});
 // le crâne et les côtes : os, incassables, ils renvoient les sorts
 {const d=[Math.cos(.75),-Math.sin(.75)],o=[15.2,3.2];g.each((c,x,z,X,Z)=>{if(c.k!=='floor'||c.l)return;const p=cl((X-o[0])*d[0]+(Z-o[1])*d[1],-.6,4);if(Math.hypot(X-o[0]-d[0]*p,Z-o[1]-d[1]*p)<(p<1.4?1.75:1.05))g.wall(x,z,0,2,'hidden',{bo:true}).sol='soil'});g.thing('skull',o[0],0,o[1],{dx:d[0],dz:d[1],size:1.35})}
 const cotes=[];for(let i=14;i<76;i+=10){const p=PT[i],a=PT[i-1],b=PT[i+1],n=Math.hypot(b[0]-a[0],b[1]-a[1]),s=[-(b[1]-a[1])/n,(b[0]-a[0])/n],h=2.4+2.4*Math.sin((i-6)/84*Math.PI);
  for(const e of[-1,1]){const x=Math.floor(p[0]+s[0]*e*3.05),z=Math.floor(p[1]+s[1]*e*3.05),c=g.at(x,z);if(c.k!=='floor')continue;g.wall(x,z,0,2,'hidden',{bo:true}).sol='soil';cotes.push([c,x+.5,z+.5,{dx:s[0]*e,dz:s[1]*e,size:h}])}}
 buttes(g,(X,Z)=>bord(X,Z)<.62&&n3(X*.22+8,3,Z*.22)>.6?2:1,{look:'earth',dessus:'grass',mini:22,rampes:2,ecart:8});
 for(const[c,X,Z,o]of cotes)if(c.look==='hidden')g.thing('rib',X,0,Z,o);
 g.each((c,x,z,X,Z)=>{if(c.k==='.')return;const e=Math.hypot(X/21.5,Z/14.5),f=X/21.5,v=Z/14.5;c.zone=f<-.66?0:f>.62?1:v<-.52?2:v>.5?3:f<-.3?4:f>.3?5:6});
 finir(g,{id:'dragon',nom:'Le dragon enterré',vue:'dragon',yaw:-30,annonce:3.5,ordre:[0,1,3,2,4,5]})};

MAPS.main=()=>{const g=new Grille(),KE=1.2,K=1.42,F=[[-4.9,3,-.3,7.2,1.45],[-1.8,4.4,-.08,9.6,1.6],[1.5,4.5,.08,9.2,1.6],[4.6,3.2,.27,7.6,1.5],[4.2,-2.6,1.02,7.4,1.7]].map(f=>f.map((v,i)=>i===2?v:v*K*KE)),O=4;
 // u vers la droite, v vers le haut de l'image : la main est dans l'axe de la caméra
 const at=(u,v)=>[u*KE,-v*KE+O],tip=(i,p)=>{const[a,b,t,l]=F[i];return[a+Math.sin(t)*l*p,-(b+Math.cos(t)*l*p)+O]};
 const M=[[4.6,-4,3,2.7],[-5.2,-3.4,1.9,3],[-5.6,3.6,1.7,1.1],[-1.2,4.7,1.7,1.1],[3.2,4.6,1.7,1.1]];
 g.each((c,x,z,X,Z)=>{const u=X,v=O-Z,pa=Math.hypot(u/(9.3*KE),(v+.8*KE)/(8.6*KE))-1;
  if(pa<0)g.floor(x,z,0,'clay');else F.forEach(([a,b,t,l,r0],i)=>{const s=Math.sin(t),k=Math.cos(t),p=cl((u-a)*s+(v-b)*k,0,l);if(Math.hypot(u-a-s*p,v-b-k*p)<r0*(1-.12*p/l)){const o=g.floor(x,z,0,'clay');o.doigt=i;o.bout=p/l>.6}});
  if(c.k==='floor'&&!(c.doigt>=0)&&M.some(([a,b,p,q])=>Math.hypot((u/KE-a)/p,(v/KE-b)/q)<1))c.tas=true});
 buttes(g,()=>1,{look:'clay',dessus:'clay',mini:16,rampes:2,ecart:7});
 // bout des trois doigts du milieu : une marche plus haut
 for(const i of[1,2,3]){const S=[];g.each((c,x,z)=>{if(c.doigt===i&&c.bout)S.push([x,z])});for(const[x,z]of S)g.at(x,z).l=1;const x=Math.round(tip(i,.6)[0])-1,z=Math.max(...S.filter(p=>p[0]>=x&&p[0]<x+3).map(p=>p[1]));g.rampe(x,z+2,[0,-1],3,0,1,2,'clay')}
 // bagues de jade : deux pieds qui renvoient les sorts, l'arche au-dessus ne gêne personne
 for(const[i,p]of[[2,.16],[0,.2],[4,.42]]){const[X,Z]=tip(i,p),t=F[i][2],s=[Math.cos(t),Math.sin(t)],r=F[i][4];for(const e of[-1,1]){for(const q of[.86,1.08]){const x=Math.floor(X+s[0]*e*r*q),z=Math.floor(Z+s[1]*e*r*q),c=g.at(x,z);if(c.k==='floor'){g.wall(x,z,c.l,2,'hidden',{bo:true}).sol='clay';break}}}g.thing('ring',X,0,Z,{dx:Math.sin(t),dz:-Math.cos(t),size:r})}
 for(const[u,v]of[[-3.7,1.2],[-3,.4],[1.6,-1.6],[2.6,-1],[-.6,2.7],[-3,-6],[5.4,1.6],[.2,.6],[-1.6,-2.6],[.8,-7],[-6.6,.6],[6.8,.2]]){const[X,Z]=at(u*K,v*K);g.pose(Math.floor(X),Math.floor(Z),1,1,1,'jar',{d:true})}
 for(const[i,p]of[[1,.3],[3,.42],[4,.8]]){const[X,Z]=tip(i,p);g.pose(Math.floor(X),Math.floor(Z),1,1,1,'jar',{d:true})}
 // les doigts tombent un par un, puis le poignet et le haut de la paume
 g.each((c,x,z,X,Z)=>{if(c.k==='.')return;const v=O-Z,hors=Math.hypot(X/(9.3*KE),(v+.8*KE)/(8.6*KE))>=1;if(hors){let b=9,k=0;F.forEach(([a,q,t,l],i)=>{const s=Math.sin(t),n=Math.cos(t),p=cl((X-a)*s+(v-q)*n,0,l),d=Math.hypot(X-a-s*p,v-q-n*p);if(d<b){b=d;k=i}});c.zone=k}else c.zone=v>4.2?5:v<-7.4?6:X<-6.2?7:X>6.2?8:9});
 finir(g,{id:'main',nom:'La main du colosse',vue:'hand',yaw:0,annonce:3.5,ordre:[0,3,1,2,4,6,5,7,8]})};

MAPS.ruche=()=>{const g=new Grille(),a=4.5,H=[[0,0],[-1,0],[-1,1],[0,-1],[0,1],[1,-1],[1,0],[2,-1],[2,-2],[-2,1],[-2,2],[1,-2],[-1,2]].map(([q,r])=>[q*1.732*a,(2*r+q)*a]),hd=(x,z)=>Math.max(Math.abs(z),Math.abs(x)*.866+Math.abs(z)*.5);
 g.each((c,x,z,X,Z)=>{let b=99,i=0;H.forEach(([u,v],k)=>{const e=hd(X-u,Z-v);if(e<b){b=e;i=k}});if(b>a+.6)return;const o=g.floor(x,z,0,'comb');o.ch=i;if(b>a-.75)Object.assign(g.wall(x,z,0,b>a?(n3(X*.35,5,Z*.35)>.5?2:1):n3(X*.22,2,Z*.22)>.62?1:2,'wax',{d:true}),{ch:i})});
 const porte=(i,j,r=1.75)=>{const X=(H[i][0]+H[j][0])/2,Z=(H[i][1]+H[j][1])/2;g.each((c,x,z,u,v)=>{if(c.k!=='.'&&Math.hypot(u-X,v-Z)<r){const k=c.ch;g.floor(x,z,0,'comb').ch=k}})};
 // les portes des planches, plus celles qui relient tout à pied sans rien casser
 for(const[i,j]of[[0,1],[0,6],[3,5],[2,4],[7,8],[9,10],[2,12],[11,3],[0,3],[0,2],[5,7],[1,9],[4,6],[8,11],[10,12],[6,7]])porte(i,j);
 // le miel : un trou, on s'y noie
 for(const[i,r]of[[0,1.9],[7,2.1],[12,1.9]]){g.each((c,x,z,X,Z)=>{if(Math.hypot(X-H[i][0],Z-H[i][1])<r)g.set(x,z,{k:'.'})});g.thing('honey',H[i][0],-.35,H[i][1],{size:r+.9,zone:-2,});g.decor.at(-1).ch=i}
 for(const[i,u,v]of[[0,2.5,-1.7],[6,-2,-1.4],[2,-1.6,-1.8],[8,1.6,1.4],[10,-1.6,-1.6],[12,2.6,.6],[5,1.8,-1.6],[4,1.9,1.2],[9,1.4,1.6],[11,-1.6,1.2]]){const x=Math.round(H[i][0]+u)-1,z=Math.round(H[i][1]+v)-1;if(!g.pose(x,z,2,2,1.5,'cocoon',{bo:true}))g.notes.push('cocon sauté '+i)}
 for(const[i,u,v]of[[1,-1,1],[1,1,-1.6],[2,1,0],[3,-1.4,.6],[4,-1.6,.4],[5,0,0],[6,.6,1],[8,-1,0],[9,-1,-1],[10,1,.6],[11,.4,1]])g.pose(Math.floor(H[i][0]+u),Math.floor(H[i][1]+v),2,1,1,'crate',{d:true});
 for(const S of g.morceaux(c=>c.k==='floor'))if(S.length<4)for(const[x,z]of S){const k=g.at(x,z).ch;g.wall(x,z,0,1,'wax',{d:true}).ch=k}
 // les chambres du bord se détachent
 const Zn={8:0,10:1,11:2,12:3,9:4,7:5,5:6,4:7,3:8,6:9,1:9,2:9,0:9};g.each(c=>{if(c.k!=='.')c.zone=Zn[c.ch]??9});for(const t of g.decor)t.zone=Zn[t.ch];
 finir(g,{id:'ruche',nom:'La ruche',vue:'hive',yaw:-30,ordre:[0,1,2,3,4,5,6,7,8]})};

MAPS.epave=()=>{const g=new Grille(),B=3,lar=X=>X<-23.5||X>26.5?0:X<0?9.2*Math.pow(1-Math.pow(-X/27,4),.5):9.2*(1-Math.pow(X/26.5,2.3)),pl=X=>X<-15?2:X>15?1:0,tro=(X,Z)=>(X>-11&&X<-2&&Math.abs(Z)<3.6)||(X>4&&X<11&&Math.abs(Z)<2.8);
 g.each((c,x,z,X,Z)=>{const w=lar(X),e=w-Math.abs(Z);if(e<0||w<.8)return;const y=pl(X)+B;
  if(e<1||X<-22.5||(X>22&&e<1.3)){const bas=(((x%6)+6)%6)<2&&Math.abs(X)<14;if(bas)g.floor(x,z,y,'hull').fixe=true;else g.wall(x,z,y,1,'hull');return}
  if(!pl(X)&&tro(X,Z))g.floor(x,z,0,'hold');else g.floor(x,z,y,'deck')});
 for(const z of[4,-7])g.rampe(-12,z,[-1,0],3,B,2,4,'deck');g.rampe(13,-2,[1,0],4,B,1,2,'deck');
 g.rampe(-8,-4,[1,0],2,0,3,6,'deck');g.rampe(9,1,[-1,0],2,0,3,6,'deck');
 // le bord du pont cède : on tombe dans la cale, qui s'agrandit
 g.each((c,x,z)=>{if(c.k==='floor'&&c.l===B&&c.look==='deck'&&!c.fixe&&N4.some(([a,b])=>(o=>o.k==='floor'&&o.l===0)(g.at(x+a,z+b))))c.cede=true});g.each((c,x,z)=>{if(c.cede)g.wall(x,z,0,B,'deck',{d:true}).creuse=true});
 for(const[x,z]of[[-13,0],[2,0]])g.pose(x,z,1,1,3,'mast');
 for(const[x,z]of[[-10,-7],[3,6],[12,4],[-2,-7],[-19,4],[18,-2],[-6,6]])if(!g.pose(x,z,1,1,1.3,'capstan',{bo:true}))g.notes.push('cabestan sauté '+x);
 for(const[x,z,k]of[[-8,-2,1],[-5,2,2],[7,-2,1],[-13,-3,1],[-13,2,1],[1,-5,1],[1,4,2],[12,-5,1],[-1,6,2],[-19,0,2],[18,1,1],[5,-6,2],[6,5,1],[-20,-5,1],[14,4,1]])g.pose(x,z,k,1,1,'crate',{d:true});
 g.thing('sail',8.6,B+.9,-9.4,{size:1});g.thing('bowsprit',26,B+1.6,0,{dx:1,dz:0,size:1});
 // la coque casse par les deux bouts
 g.each((c,x,z,X)=>{if(c.k!=='.')c.zone=X<-15?0:X>15?1:X<-9?2:X>11?3:X<-2?4:5});for(const t of g.decor){t.zone=t.kind==='sail'?5:1;t.libre=false}
 finir(g,{id:'epave',nom:"L'épave",vue:'wreck',yaw:-24,annonce:3.5,depart:c=>c.l>=3,ordre:[0,1,2,3,4]})};

MAPS.carriere=()=>{const g=new Grille(),R0=5,WR=5.2,RX=17.4,fr=(X,Z)=>((Math.atan2(Z,X)/6.28318)%1+1)%1,lev=(X,Z)=>{const r=Math.hypot(X,Z),f=fr(X,Z),k=Math.floor((r-R0)/WR-f)+1;return k<=0?0:3*(k-1)+1+(f>=.25?1:0)+(f>=.5?1:0)},p=(r,f)=>[r*Math.cos(f*6.28318),r*Math.sin(f*6.28318)];
 g.each((c,x,z,X,Z)=>{if(Math.hypot(X,Z)<RX+(n3(X*.2,1,Z*.2)-.5)*1.6&&lev(X,Z)<7)g.floor(x,z,lev(X,Z),'slate')});
 for(let k=0;k<3;k++)[0,.25,.5].forEach((f,i)=>{const r=R0+WR*(k+f)+WR/2-.1;if(r>RX-1)return;const[X,Z]=p(r,f),l=3*k+i,q=Math.round(i===1?Z:X);if(i===0)g.rampe(q-2,-2,[0,1],3,l,1,2,'slate');else if(i===1)g.rampe(1,q-2,[-1,0],3,l,1,2,'slate');else g.rampe(-Math.round(r)-1,1,[0,-1],3,l,1,2,'slate')});
 // corniches : le bord de chaque tour, au-dessus du tour d'en bas
 g.each((c,x,z,X,Z)=>{if(c.k!=='floor'||c.fixe)return;let b=-1;for(const[a,e]of N4){const o=g.at(x+a,z+e);if(o.k==='floor'&&!o.cede&&o.l<=c.l-2&&o.l>b)b=o.l}if(b>=0)c.cede=c.l-b});
 g.each((c,x,z)=>{if(c.cede)g.wall(x,z,c.l-c.cede,c.cede,'slate',{d:true}).creuse=true});
 for(const[r,f,w]of[[7.2,.12,1],[8.4,.38,2],[10,.62,1],[12.4,.1,2],[13.2,.36,1],[15,.64,2],[11.4,.86,1],[14,.9,2],[2,.3,2],[3,.75,1],[8,.8,1]]){const[X,Z]=p(r,f);g.pose(Math.floor(X),Math.floor(Z),w,1,1,'crate',{d:true})}
 for(const[r,f]of[[4.1,.45],[6.8,.9],[11.2,.3],[13.2,.7],[9.9,.05],[15.6,.2],[15.8,.5],[1.5,.95]]){const[X,Z]=p(r,f);g.pose(Math.floor(X),Math.floor(Z),1,1,1.6,'crystal',{bo:true})}
 // les tours du haut s'effondrent d'abord
 g.each((c,x,z,X,Z)=>{if(c.k==='.')return;const r=Math.hypot(X,Z),f=fr(X,Z);c.zone=r>13?(f<.25?0:f<.5?1:f<.75?2:3):r>8.4?(f<.25?4:f<.5?5:f<.75?6:7):8});
 finir(g,{id:'carriere',nom:'La carrière',vue:'quarry',yaw:-45,ordre:[2,1,0,3,6,5,4,7]})};

for(const k in MAPS)if(!voulu.length||voulu.includes(k))MAPS[k]();
