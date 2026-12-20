// v4 : matières et visage peint. Ombres colorées (pas grises), une réponse à la lumière par type de surface.
import {T,V,mix,sst,blade,sheet,Char} from './kit.js';
export const TY={flat:0,skin:1,hair:2,cloth:3,metal:4,leather:5,silk:6},INK='#241a33',BONE='#f4e9d8';
const ramp=(w)=>{const n=256,d=new Uint8Array(n*4);for(let i=0;i<n;i++){const v=255*sst(.53-w,.53+w,i/(n-1));d.set([v,v,v,255],i*4)}const t=new T.DataTexture(d,n,1);t.minFilter=t.magFilter=T.LinearFilter;t.needsUpdate=true;return t};
const NOISE='float h3(vec3 p){return fract(sin(dot(p,vec3(12.99,78.23,37.7)))*43758.5);}float n3(vec3 p){vec3 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(mix(h3(i),h3(i+vec3(1,0,0)),f.x),mix(h3(i+vec3(0,1,0)),h3(i+vec3(1,1,0)),f.x),f.y),mix(mix(h3(i+vec3(0,0,1)),h3(i+vec3(1,0,1)),f.x),mix(h3(i+vec3(0,1,1)),h3(i+vec3(1,1,1)),f.x),f.y),f.z);}\n';
// st : L trait net, M sang d'étoile (passage doux, peau qui rayonne), N pinceau (bord d'ombre brossé)
export function mat(st,tex,tc=BONE){const m=new T.MeshToonMaterial({vertexColors:true,gradientMap:ramp(st==='M'?.07:.018),side:T.DoubleSide});
 m.onBeforeCompile=s=>{s.uniforms.fm={value:tex||null};s.uniforms.tc={value:new T.Color(tc)};
  s.vertexShader='attribute vec3 sc;attribute vec4 fx;attribute vec3 fu;varying vec3 vS,wP,vF;varying vec4 vX;\n'+s.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n vS=sc;vX=fx;vF=fu;wP=position;');
  s.fragmentShader='varying vec3 vS,wP,vF;varying vec4 vX;uniform sampler2D fm;uniform vec3 tc;'+NOISE+
  s.fragmentShader.replace('#include <color_fragment>','#include <color_fragment>\n vec3 bs=diffuseColor.rgb;diffuseColor.rgb=vec3(1.);vec3 tS=vS;if(vX.x>5.5&&vX.y>0.){float e=smoothstep(.0150,.0156,vX.y);bs=mix(tc,bs,e);tS=mix(tc*vec3(.5,.4,.56),tS,e);}')
  .replace('#include <normal_fragment_maps>','#include <normal_fragment_maps>\n'+(st==='N'?'{float q=n3(wP*vec3(34.,11.,34.))-.5,r=n3(wP*vec3(90.,30.,90.)+7.)-.5;normal=normalize(normal+vec3(q,r,-q)*(vX.x<1.5?.12:vX.x>5.5?.2:.36));}':''))
  .replace('#include <opaque_fragment>',`
   float lit=smoothstep(.3,.7,reflectedLight.directDiffuse.r*PI/3.5);vec3 N=normal,E=normalize(vViewPosition),Ld=directionalLights[0].direction,Hv=normalize(Ld+E);float ty=floor(vX.x+.5),nv=max(0.,dot(N,E));
   vec3 sh=tS*mix(.86,1.04,smoothstep(-.7,.5,N.y));vec3 c=mix(sh,bs,lit);
   if(ty==1.){float b=lit*(1.-lit)*4.;c=mix(c,bs*vec3(1.02,.62,.5),b*.6);c+=bs*.10*lit*smoothstep(.5,1.,dot(N,Hv));c=mix(c,bs*vec3(1.1,.72,.66),.35*pow(1.-nv,3.));}
   if(ty==2.){float a=abs(vX.z),w=.055*(1.-a*.55),d=abs(vX.y-.33-.1*a-.03*sin(vX.z*9.));float g=smoothstep(w,w*.55,d)*smoothstep(.1,.5,dot(N,Ld)*.5+.5)*step(.35,nv);c=mix(c,min(vec3(1.),bs*1.9+vec3(.10,.09,.13)),g*.9);c*=mix(.8,1.05,smoothstep(0.,.35,vX.y));}
   if(ty==3.||ty==6.){float f=n3(wP*vec3(7.,2.5,7.));c*=.96+.07*f;if(ty==6.)c=mix(c,min(vec3(1.),bs*1.22+.05),smoothstep(.9,.91,dot(N,Hv))*lit*.8);}
   if(ty==4.){float k=N.y*.6+N.x*.35;c=mix(sh*.8,bs,smoothstep(-.25,-.15,k));c=mix(c,vec3(1.),smoothstep(.36,.42,k)*(1.-smoothstep(.62,.68,k)));c=mix(c,bs*.82,smoothstep(.1,.12,k)*(1.-smoothstep(.2,.22,k)));}
   if(ty==5.){c=mix(c,min(vec3(1.),bs*1.6+.05),smoothstep(.93,.94,dot(N,Hv))*lit);}
   float rm=smoothstep(.62,.72,1.-nv)*smoothstep(-.1,.5,N.y*.5+N.x*.8);c+=rm*(ty==1.?vec3(.22,.13,.12):vec3(.17,.15,.24))*(.35+bs);
   ${st==='M'?'c+=bs*pow(1.-nv,2.2)*(ty==1.?.55:.2);':''}
   c=mix(c,bs*1.18+.04,vX.w);
   ${tex?'if(vF.z>.02){vec3 q=texture2D(fm,vF.xy*.5+.5).rgb;c*=mix(vec3(1.),q/max(bs,vec3(.01)),smoothstep(.02,.22,vF.z));}':''}
   outgoingLight=c;
   #include <opaque_fragment>`)};m.customProgramCacheKey=()=>st+!!tex;return m}
export class Hero extends Char{
 constructor(p,st,tc){super(p);this.st=st;this.m=mat(st,null,tc&&this.col(tc))}
 // o.ty type de surface ; o.em(x,y,z,i) lumière propre ; G.userData.ls = [t le long, s en travers] des mèches
 geo(G,c,o={}){const keep=this.m;if(o.mat2)this.m=o.mat2;const ty=TY[o.ty||'cloth'],r=super.geo(G,c,o);this.m=keep;
  const C=G.attributes.color,n=C.count,S=new Float32Array(n*3),X=new Float32Array(n*4),H={},t=new T.Color(),h={},ls=G.userData.ls,p=G.attributes.position;
  for(let i=0;i<n;i++){const a=C.getX(i),b=C.getY(i),d=C.getZ(i),k=(a*200|0)+','+(b*200|0)+','+(d*200|0);let q=H[k];
   if(!q){t.setRGB(a,b,d);t.getHSL(h);if(ty===1&&(h.h<.14||h.h>.9)){const e=mix(h.h>.5?h.h-1:h.h,-.02,.45);t.setHSL((e+1)%1,Math.min(.8,h.s*1.0+.02),h.l*.71)}
    else{let g=.72-h.h;if(g>.5)g-=1;if(g<-.5)g+=1;t.setHSL((h.h+Math.sign(g)*Math.min(Math.abs(g),.03)+1)%1,Math.min(.82,h.s*.92+.05),h.l*(h.l>.6?.56:.46)+.012)}q=H[k]=[t.r,t.g,t.b]}
   S.set(q,i*3);X.set([ty,o.dist?Math.max(1e-4,o.dist(p.getX(i),p.getY(i),p.getZ(i))):ls?ls[i*2]:0,ls?ls[i*2+1]:0,o.dist?0:o.em?o.em(p.getX(i),p.getY(i),p.getZ(i),i):0],i*4)}
  G.setAttribute('sc',new T.BufferAttribute(S,3));G.setAttribute('fx',new T.BufferAttribute(X,4));if(!G.attributes.fu)G.setAttribute('fu',new T.BufferAttribute(new Float32Array(n*3),3));if(o.noRec)r.receiveShadow=false;return r}}
// mèche en lame : section en lentille avec une arête, pointe effilée
export function lockGeo(p,c,W,o={}){const cv=new T.CatmullRomCurve3(p),n=o.n||26,m=12,P=[],ix=[],ls=[],tw=o.tw||0;
 for(let i=0;i<=n;i++){const t=i/n,q=cv.getPoint(t),d=cv.getTangent(t),u=q.clone().sub(c);u.addScaledVector(d,-u.dot(d)).normalize();const s=d.clone().cross(u).normalize();
  if(tw){const a=tw*t,b=u.clone();u.multiplyScalar(Math.cos(a)).addScaledVector(s,Math.sin(a));s.multiplyScalar(Math.cos(a)).addScaledVector(b,-Math.sin(a))}
  const w=W*(t<.38?mix(o.r0??.2,1,Math.pow(Math.sin(Math.min(1,t/.38)*1.571),.7)):Math.pow(Math.max(0,1-(t-.38)/.62),o.pw||.8))+.0006,h=w*(o.th||.42);
  for(let j=0;j<m;j++){const a=j/m*6.283,x=Math.cos(a),y=Math.sin(a);P.push(...q.clone().addScaledVector(s,x*w).addScaledVector(u,(y>0?Math.pow(y,1.5):y*.55)*h).toArray());ls.push(t,x)}}
 for(let i=0;i<n;i++)for(let j=0;j<m;j++){const a=i*m+j,b=i*m+(j+1)%m;ix.push(a,b,a+m,b,b+m,a+m)}
 const G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(P,3));G.setIndex(ix);G.computeVertexNormals();G.userData.ls=ls;return G}
export const band=(C,p,d,r,t,c)=>C.geo(new T.TorusGeometry(r,t,8,32),c,{ty:'metal',mat:new T.Matrix4().makeRotationFromQuaternion(new T.Quaternion().setFromUnitVectors(V(0,0,1),d.clone().normalize())).setPosition(p)});
export function cloth(C,f,nu,nv,c,o={}){const W=nu+1,N=W*(nv+1),e=o.edge||.035,k=o.eu||1,s=o.sides||'blr';let i=0;C.geo(sheet(f,nu,nv,.012),c,{ty:o.ty||'cloth',dist:o.dist,mat2:o.mat2,paint:o.dist?null:()=>{const j=i++%N,u=(j%W)/nu,v=Math.floor(j/W)/nv;const pc=o.pat&&o.pat(u,v);if(pc)return[pc];return[s.includes('b')&&v>1-e||s.includes('l')&&u<e*k||s.includes('r')&&u>1-e*k?o.trimc||BONE:c]}})}
// visage peint : repère en rayons de tête, y vers le haut
export function faceTex(o,P){const N=2048,cv=document.createElement('canvas');cv.width=cv.height=N;const g=cv.getContext('2d');g.setTransform(N/2,0,0,-N/2,N/2,N/2);g.lineCap='round';g.lineJoin='round';
 const pc=new T.Color(P),css=(k,l)=>'#'+pc.clone().lerp(new T.Color(k),l).getHexString(),f=o.f,st=o.st,dk=o.lash||INK;
 const path=(p,cl=1)=>{g.beginPath();g.moveTo(...p[0]);for(let i=1;i<p.length;i++)p[i].length===2?g.lineTo(...p[i]):g.quadraticCurveTo(...p[i]);if(cl)g.closePath()},oval=(x,y,a,b)=>{g.beginPath();g.ellipse(x,y,a,b,0,0,7);g.fill()};
 const shc='#'+new T.Color(o.skin).multiply(new T.Color(st==='M'?'#9a86d8':'#e08a78')).getHexString();
 // ombre de la frange, rose des joues
 g.fillStyle=o.skin;g.fillRect(-1,-1,2,2); g.fillStyle=shc;g.globalAlpha=.8;path([[-.9,.95],[-.9,.2],[-.72,.34],[-.6,.16],[-.4,.3],[-.2,.2],[0,.33],[.22,.2],[.42,.3],[.62,.14],[.74,.32],[.9,.2],[.9,.95]]);g.fill();g.globalAlpha=1;
 for(const s of[1,-1]){const r=g.createRadialGradient(s*.47,-.33,0,s*.47,-.33,.22),a=f?.34:.2;r.addColorStop(0,`rgba(232,84,74,${st==='M'?a*.5:a})`);r.addColorStop(1,'rgba(232,84,74,0)');g.fillStyle=r;g.fillRect(s*.47-.25,-.6,.5,.5)}
 const ey=-.1,h=(f?.18:.128)*(st==='N'?.7:1),cx=.365;
 for(const s of[1,-1]){g.save();g.scale(s,1);
  path([[.15,ey-.05],[.19,ey+h*.95,.38,ey+h],[.56,ey+h*.98,.63,ey+h*.34],[.57,ey-h*.62,.44,ey-h*.84],[.24,ey-h*.92,.15,ey-.05]]);g.fillStyle='#fffaf6';g.fill();g.save();g.clip();
  const iy=ey,rx=(f?.12:.1)*(st==='N'?.8:1),ry=h*(st==='N'?1.12:1.04),G=g.createLinearGradient(0,iy+ry,0,iy-ry);
  if(st==='M'){G.addColorStop(0,css('#1a0f3a',.35));G.addColorStop(.45,P);G.addColorStop(1,css('#ffffff',.85))}else{G.addColorStop(0,css('#150b22',.78));G.addColorStop(.5,css('#150b22',.18));G.addColorStop(1,css('#fff2c8',.6))}
  g.fillStyle=G;oval(cx,iy,rx,ry);g.strokeStyle=css('#120920',.8);g.lineWidth=.02;g.stroke();
  if(st==='M'){g.fillStyle='#ffffff';g.beginPath();for(let i=0;i<8;i++){const a=i/8*6.283,r=i%2?.018:.075;g.lineTo(cx+Math.cos(a)*r*.75,iy+Math.sin(a)*r*1.25)}g.fill()}
  else{g.fillStyle=css('#100818',.9);oval(cx,iy+.01,rx*.42,ry*.46);g.fillStyle=css('#fff7dc',.75);g.globalAlpha=.75;oval(cx,iy-ry*.62,rx*.55,ry*.2);g.globalAlpha=1}
  g.fillStyle='rgba(40,20,60,.42)';path([[.1,ey+.3],[.1,ey+h*.45],[.4,ey+h*.9,.7,ey+h*.2],[.7,ey+.3]]);g.fill();
  g.save();g.scale(s,1);g.fillStyle='#fff';oval(s*cx-.045,iy+ry*.42,.034,.046);oval(s*cx+.05,iy-ry*.4,.015,.02);g.restore();g.restore();
  // cils : trait épais effilé, pointe dehors
  const lw=f?.058:.046;g.fillStyle=dk;path([[.125,ey-.075],[.17,ey+h*1.08+lw*.2,.38,ey+h+lw],[.56,ey+h*1.02+lw,.665,ey+h*.42+(f?.07:.02)],[.66,ey+h*.28,.615,ey+h*.2],[.54,ey+h*.86,.38,ey+h*.9],[.2,ey+h*.82,.125,ey-.075]]);g.fill();
  if(f){path([[.6,ey+h*.42],[.69,ey+h*.5,.735,ey+h*.98],[.66,ey+h*.75,.56,ey+h*.72]]);g.fill()}
  g.strokeStyle=dk;g.lineWidth=.016;path([[.6,ey-h*.35],[.55,ey-h*.72,.42,ey-h*.88]],0);g.stroke();
  g.strokeStyle=shc;g.lineWidth=.018;path([[.2,ey+h+.04],[.36,ey+h+.12,.57,ey+h+.05]],0);g.stroke();
  const b=o.brow??0,by=ey+h+(f?.17:.125),bw=f?.034:.062;g.fillStyle=o.browC||dk;path([[.13,by-.035+b],[.13,by+bw*.8+b],[.38,by+.1+bw,.66,by+.035-b*.4],[.4,by+.075,.13,by-.035+b]]);g.fill();g.restore()}
 // N : plans d'ombre taillés sur la pommette et l'arête du nez
 if(st==='N'){g.fillStyle=shc;g.globalAlpha=.75;for(const s of[1,-1]){path([[s*.74,-.2],[s*.56,-.34],[s*.36,-.6],[s*.46,-.72],[s*.8,-.6]]);g.fill()}path([[.05,.06],[.085,-.1],[.055,-.22],[.11,-.39],[.03,-.43],[.02,-.2]]);g.fill();g.globalAlpha=1}
 // nez, bouche
 g.fillStyle=shc;path([[0,-.36],[.075,-.43],[-.005,-.455],[-.035,-.43]]);g.fill();
 if(!f){g.strokeStyle=shc;g.lineWidth=.018;path([[.06,-.12],[.045,-.26,.062,-.36]],0);g.stroke()}
 const my=f?-.6:-.615,mw=f?.095:.13,sm=o.smirk||.015;g.strokeStyle=st==='M'?css('#1c0d30',.8):'#7c2c35';g.lineWidth=.02;path([[-mw,my+sm*.2],[-.02,my-.028,mw*1.1,my+sm]],0);g.stroke();g.lineWidth=.03;path([[mw,my+sm*.9],[mw*1.12,my+sm*1.3]],0);g.stroke();
 g.fillStyle=f&&st!=='M'?'#e2766c':shc;g.globalAlpha=.7;path([[-mw*.6,my-.035],[0,my-.09,mw*.6,my-.03],[0,my-.045,-mw*.6,my-.035]]);g.fill();g.globalAlpha=1;
 // marques de magie
 if(st==='M'){g.fillStyle=css('#ffffff',.55);for(const s of[1,-1])for(const[x,y,r]of[[.34,-.4,.02],[.44,-.45,.03],[.55,-.42,.018],[.4,-.52,.014],[.5,-.54,.011]])oval(s*x,y,r,r*1.25);path([[0,.5],[.04,.36],[0,.24],[-.04,.36]]);g.fill()}
 if(st==='N'){g.fillStyle=P;path([[.44,-.24],[.51,-.24],[.47,-.52],[.43,-.44]]);g.fill()}
 const t=new T.CanvasTexture(cv);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;return t}
