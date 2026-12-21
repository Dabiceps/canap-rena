// Animation du logo Respell. dessine(ctx, t) ne dépend que de t (secondes) : même image à chaque fois.
// Repères : ARRIVE .26, COUPE .80, arrêt sur image .10 s, puis les moitiés s'écartent et le bas s'allume. Un nouvel élément toutes les 3 s.
const EL={glace:{b:'#86E6FF',c:'#FFFFFF',m:'#78D2F4',f:'#3A8FDB'},feu:{b:'#FF8A1F',c:'#FFF1B8',m:'#FFB72E',f:'#CF2F1C'},foudre:{b:'#B45CFF',c:'#FFFFFF',m:'#E3C4FF',f:'#5A2BD0'}};
const ORDRE=['glace','feu','foudre'],ENCRE='#F4EFE6',ARRIVE=.26,COUPE=.80,GEL=.10,PAS=3,FIN=9.9;
const P2={haut:new Path2D(LOGO.haut),bas:new Path2D(LOGO.bas),mot:new Path2D(LOGO.mot)},[TX,TY]=LOGO.t,NX=-TY,NY=TX; // n va vers le bas
const cl=(x,a=0,b=1)=>Math.min(b,Math.max(a,x)),sm=x=>{x=cl(x);return x*x*(3-2*x)},out=x=>1-(1-cl(x))**3,mix=(a,b,k)=>a+(b-a)*k;
const ressort=x=>x<=0?0:1-Math.exp(-7*x)*Math.cos(15*x); // dépasse puis se cale
const alea=n=>{const s=Math.sin(n*127.1+11.7)*43758.5453;return s-Math.floor(s)};
const surLigne=(s,o)=>[LOGO.p0[0]+TX*s+NX*o,LOGO.p0[1]+TY*s+NY*o];
function lame(c,a,b,e,col){ // croissant fin le long de la coupe, de a à b
  if(b-a<4||e<=0)return;c.beginPath();const N=30;
  for(let i=0;i<=N;i++){const u=i/N,p=surLigne(mix(a,b,u),-e*Math.sin(Math.PI*u**1.7)*.62);i?c.lineTo(...p):c.moveTo(...p)}
  for(let i=N;i>=0;i--){const u=i/N;c.lineTo(...surLigne(mix(a,b,u),e*Math.sin(Math.PI*u**1.7)*.38))}
  c.closePath();c.fillStyle=col;c.fill()}
function forme(c,el,x,y,r,rot){ // formes nettes, sans texture
  const E=EL[el];c.save();c.translate(x,y);
  if(el==='glace'){c.rotate(rot);const L=r*1.5,l=r*.36;c.fillStyle=E.f;c.beginPath();c.moveTo(-L*.7,0);c.lineTo(0,-l);c.lineTo(L,0);c.lineTo(0,l);c.fill();c.fillStyle=E.c;c.beginPath();c.moveTo(-L*.7,0);c.lineTo(0,-l);c.lineTo(L,0);c.fill()}
  c.restore()}
function gerbe(c,el,t,g,force){ // ce qui sort de la coupe ; formes tenues à 15 images par seconde, comme un dessin animé
  if(el==='feu')return flammes(c,t,g,force);if(el==='foudre')return eclair(c,t,g,force);
  for(let i=0,N=20;i<N;i++){const s=(i+alea(i+g))/N*LOGO.w,vie=.55*(.7+.6*alea(i*3+g)),a0=t-.13*s/LOGO.w;if(a0<0||a0>vie)continue;
    const u=Math.floor(a0*15)/15/vie,v=force*(.45+.75*alea(i*7+g)),cote=i%2?1:-1,q=out(u);let [x,y]=surLigne(s+q*(18+30*alea(i*5+g)),cote*(2+q*58*v));y+=u*u*20;
    const r=(8+12*alea(i*11+g)**2)*force*(u<.12?.6+u*3.3:1-((u-.12)/.88)**2);if(r>.4)forme(c,el,x,y,r,Math.atan2(cote*46*v,48))}}
function flammes(c,t,g,force){ // un seul rideau de langues pointues, couchées par la vitesse de la lame
  const E=EL.feu,a=Math.floor(t*15)/15;for(const [col,h,l,d] of [[E.f,1,1,0],[E.b,.74,.86,1],[E.m,.48,.7,2],[E.c,.22,.5,3]]){c.fillStyle=col;
    for(let i=0,N=18;i<N;i++){const s=(i+.5+.5*(alea(i+g)-.5))/N*LOGO.w,q=a-.20*s/LOGO.w,vie=.50+.22*alea(i*3+g);if(q<0||q>vie)continue;const u=q/vie,mo=u<.22?out(u/.22):1-sm((u-.22)/.78);
      const H=(34+44*alea(i*7+g))*force*mo*h*(.9+.2*alea(i+a*77)),W=(27+12*alea(i*5+g))*l*(.55+.45*mo),ln=-H*(.55+.25*Math.sin(a*19+i*2.1)),P=(x,o)=>surLigne(s+x+u*16,-o+2.2);
      c.beginPath();c.moveTo(...P(-W,0));c.bezierCurveTo(...P(-W*.95+ln*.1,H*.42),...P(ln*.55-W*.1,H*.5),...P(ln,H));c.bezierCurveTo(...P(ln*.35+W*.35,H*.72),...P(W*.75+ln*.05,H*.45),...P(W,0));c.closePath();c.fill()}}
}
function eclair(c,t,g,force){ // un éclair qui suit la coupe, redessiné 15 fois par seconde, avec des branches
  const vie=.46;if(t>vie)return;const im=Math.floor(t*15),E=EL.foudre,fin=sm(t/.10)*(LOGO.w+50),ep=force*(1-sm((t-.12)/.34));if(ep<=.05)return;
  const trait=(pts,w,col)=>{c.fillStyle=col;c.beginPath();const n=pts.length-1,L=[],R=[];pts.forEach((p,i)=>{const e=w*(i===0||i===n?.05:.55+.45*alea(i*3+im+g))*(1-.5*i/n);L.push(surLigne(p[0]-e*.35,p[1]-e));R.unshift(surLigne(p[0]+e*.35,p[1]+e))});[...L,...R].forEach((p,i)=>i?c.lineTo(...p):c.moveTo(...p));c.fill()};
  const zig=(s0,o0,s1,o1,n,amp,k)=>Array.from({length:n+1},(_,i)=>[mix(s0,s1,i/n)+(i%n?(alea(i*5+k)-.5)*(s1-s0)/n*.7:0),mix(o0,o1,i/n)+(i%n?(i%2?1:-1)*amp*(.4+.6*alea(i*9+k)):0)]);
  const T=[[zig(-40,0,fin,0,15,15*force,im*17+g),1]];for(let i=0;i<7;i++){const s=(i+.3+.5*alea(i+im*3+g))/7*LOGO.w,z=i%2?1:-1;if(s<fin&&alea(i*7+im+g)>.25)T.push([zig(s,0,s+34+34*alea(i+im),z*(38+34*alea(i*3+im))*force,4,9,i*31+im*7+g),.62])}
  for(const [w,col] of [[5.4,E.f],[3.7,E.b],[1.7,E.c]])for(const [p,k] of T)trait(p,w*k*ep,col)}
function dessine(c,t,fond,L=1920,H=1080){
  const calme=dessine.calme;c.setTransform(1,0,0,1,0,0);c.fillStyle='#23272f';c.fillRect(0,0,L,H);
  // horloge du choc : gel pendant GEL
  const tc=t-COUPE,ap=tc<GEL?0:tc-GEL,k=t<COUPE?-1:Math.floor((t-COUPE-GEL)/PAS),tk=ap-Math.max(0,k)*PAS,el=ORDRE[((Math.max(0,k)%3)+3)%3],av=k>0?EL[ORDRE[(k-1)%3]].b:ENCRE;
  const f0=k>0?.45:1,sec=(tc>=0?20*f0*Math.exp(-9*tk)*(tc<GEL?.35:1):0)+(t>ARRIVE?7*Math.exp(-16*(t-ARRIVE)):0),sx=Math.sin(t*95)*sec,sy=Math.cos(t*81)*sec*.6;
  c.save();c.translate(sx*.6,sy*.6);if(fond){const z=1.05+.012*Math.sin(t*Math.PI*2/(PAS*3));c.translate(L/2,430);c.scale(z,z);c.drawImage(fond,-L/2,-530,1920,1080)}c.restore();
  const G=c.createLinearGradient(0,H,0,0);G.addColorStop(.34,'#23272f');G.addColorStop(.48,'#23272fd9');G.addColorStop(.72,'#23272f00');c.fillStyle=G;c.fillRect(0,0,L,H);
  // le mot
  const S=1560/(LOGO.box[2]-LOGO.box[0]),e=out(t/ARRIVE);c.save();c.translate(L/2+sx-(1-e)*1750,H-210+sy);c.scale(S,S);c.translate(-(LOGO.box[0]+LOGO.box[2])/2,0);
  const pen=t<ARRIVE?.42*(1-e):-.10*Math.exp(-11*(t-ARRIVE))*Math.cos(22*(t-ARRIVE));c.transform(1,0,-pen,1,0,0);
  if(t<ARRIVE+.09)for(let i=3;i>0;i--){const d=(1-out((t-.02*i)/ARRIVE))*180+0;c.save();c.translate(-Math.min(60,d*.5+i*3)*i*.45*(1-sm((t-ARRIVE+.05)/.14)),0);c.globalAlpha=.34/i;c.fillStyle=ENCRE;c.fill(P2.mot);c.restore()} // images laissées par l'arrivée
  if(t<COUPE+.03){const tr=t>COUPE-.22?Math.sin(t*140)*.5*sm((t-COUPE+.22)/.2):0;c.translate(tr,0);c.fillStyle=ENCRE;c.fill(P2.mot)}
  else{const o=tc<GEL?0:k>0?1+.55*f0*Math.exp(-6*tk)*Math.sin(Math.min(tk*14,Math.PI*3)):ressort(ap*1.15)+1.9*Math.exp(-9*ap)*sm(ap/.03),r=.5*Math.sin((t-COUPE)*1.6)*sm((ap-.8)/1),dx=4.5*o,dn=2.2*o+(k===0?3.4*Math.exp(-8*ap)*sm(ap/.03):k>0?1.6*Math.exp(-9*tk)*sm(tk/.03):0)+(o?r*.35:0);
    c.save();c.translate(TX*dx-NX*dn,TY*dx-NY*dn);c.fillStyle=ENCRE;c.fill(P2.haut);c.restore();
    c.save();c.translate(-TX*dx+NX*dn,-TY*dx+NY*dn);c.fillStyle=av;c.fill(P2.bas);
    const h=tc<GEL?-1:mix(-60,LOGO.w+90,out(tk/.42));if(h>-1){c.clip(P2.bas);const [hx]=surLigne(h,0),bande=(a,b,col)=>{c.fillStyle=col;c.beginPath();c.moveTo(-200,-200);c.moveTo(a+40,-220);c.lineTo(b+40,-220);c.lineTo(b-40,60);c.lineTo(a-40,60);c.fill()};bande(-300,hx,EL[el].b);if(tk<.42){bande(hx-26,hx-9,EL[el].m);bande(hx-9,hx+7,EL[el].c)}}
    c.restore()}
  if(tc>=0){const q=tc<GEL&&k<=0?tc:k>0?tk:tc,b=mix(-70,LOGO.w+95,sm(q/.075)),a=mix(-70,LOGO.w+95,sm((q-.10)/.15)),ep=(k>0?11:24)*(1-sm((q-.07)/.19));lame(c,a,b,ep*1.5,EL[el].f);lame(c,a+3,b-2,ep*1.12,EL[el].b);lame(c,a+8,b-5,ep*.66,'#FFFFFF');
    if(tc>=GEL&&!calme)gerbe(c,el,tk,Math.max(0,k)*31,k>0?.8:1.15)}
  c.restore();
  // invite
  const a=sm((t-1.75)/.35);if(a>0){c.globalAlpha=a*(.82+.18*Math.cos((t-1.75)*2.6));c.fillStyle=ENCRE;c.font='42px Dela';c.textAlign='center';c.fillText('Appuie sur A pour te battre',L/2,H-76+(1-a)*14);c.globalAlpha=1}
}
