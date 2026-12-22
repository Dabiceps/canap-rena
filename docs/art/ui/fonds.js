// Trois remplaçants de l'image de map à droite des menus de La lame (A). ?f=fil | ratelier | sol
// Rien d'autre ne change : La lame, le logo, Alegreya Sans, la nuit #17152A, les textes.
const F_=new URLSearchParams(location.search).get('f');
const NUIT2='#2A2647',GRIS='#3A3558';
const st_=`<style>
#st .fz{position:absolute}
#st .fz.nm{font-weight:900;line-height:1}
#st .fz.pt{font-size:32px;font-weight:800}
#st .fz.pe{font-size:26px;font-weight:700;color:#93A4B8}
#st .fz.si{background:var(--c);-webkit-mask:var(--m) center bottom/contain no-repeat;mask:var(--m) center bottom/contain no-repeat}
</style>`;
const fz=(s,x,y,c='',st='')=>`<div class="fz ${c}" style="${px(x,y)}${st}">${s}</div>`;
const lobbyJ=()=>S.lobby,etat=j=>j===2?'Prêt':j===1?'Pas prêt':'Libre';

// ---------- 1. Le fil : aucune image. Une ligne à la pente de la coupe du logo traverse l'écran,
// et à droite, en très grand, ce que tu es en train de régler.
const filY=(y0,x)=>y0+PENTE*(960-x);
const filF=y0=>svg(1920,1080,`<line x1="0" y1="${filY(y0,0)}" x2="1920" y2="${filY(y0,1920)}" stroke="${BONE}" stroke-width="3"/>`,'plein');
const FIL={
 titre(d){const s=S.sel.titre||0,L=['Jouer','Options','Quitter'],A=['go1','go6',''];
  return st_+filF(560)+L.map((l,i)=>ligne(d,{i,on:i===s,a:A[i]},l,196,660+i*116,[540,500,460][i],92)).join('')+aide([['croix','Valider']],96,1000)},
 lobby(d){const J=lobbyJ(),q=J.filter(x=>x===2).length,n=J.filter(x=>x).length;
  const row=i=>{const y=470+i*128,on=J[i]>0,c=on?PL[i].c:GRIS;
   return fz(`${i+1}`,196,y+14,'nm',`font-size:64px;color:${c}`)+fz(PL[i].n,280,y,'nm',`font-size:104px;color:${on?PL[i].c:'transparent'};-webkit-text-stroke:${on?0:3}px ${GRIS}`)
    +fz(on?(J[i]===2?'Prêt':'Pas prêt'):`${key('croix')} Rejoins la partie`,860,y+30,'nm',`font-size:52px;color:${J[i]===2?BONE:'#93A4B8'}`)+(on?fz(['Manette PS5','Manette Xbox','Manette PS5','Manette Xbox'][i],1180,y+44,'pe'):'')};
  return st_+filF(410)+T('Qui se bat ?',96,250,'h1')+T(q===4?'Tout le monde est prêt.':`${q} ${q>1?'prêts':'prêt'} sur ${n}`,98,360,'h3')+[0,1,2,3].map(row).join('')+`<div class="aide" style="right:80px;top:72px"><span>${key('start')}Continuer</span><span>${key('rond')}Partir</span></div>`},
 partie(d){const s=S.sel.partie??4,rows=REG.map((r,i)=>[r[0],r[1][S.reg[i]]]),m=MAPS[S.reg[0]];
  const gros=s===4?[m[1],`${rows[3][0]} : ${rows[3][1]} · Bots : ${rows[1][1]}`]:[rows[s][1],rows[s][0]];
  return st_+filF(300)+T('La partie',96,150,'h1')+rows.map((r,i)=>ligne(d,{i,on:i===s,v:i},r[0],150,380+i*104,[700,690,670,650][i],80,r[1])).join('')+ligne(d,{i:4,on:s===4,a:'go3'},'Lancer',150,820,420,92)
   +fz(gros[0],1000,430,'nm',`font-size:136px;width:840px;color:${BONE}`)+fz(gros[1],1004,760,'pt','color:#93A4B8')+aide([['croix','Valider'],['rond','Retour']])}};

// ---------- 2. Le râtelier : quatre lames pendues, une par manette. Vide, branchée, prête.
function vlame(x,y,len,p,et){const w=56,c=et?PL[p].c:GRIS,acier=et===2?ST[0]:et===1?'#6F7F95':'none',bord=et?INK:GRIS,pt=w*1.1;
 const g=`<path d="M${w/2-10} 0H${w/2+10}V58H${w/2-10}Z" fill="${et?INK:'none'}" stroke="${bord}" stroke-width="4"/>
 <path d="M${w/2-12} 14H${w/2+12}M${w/2-12} 30H${w/2+12}M${w/2-12} 46H${w/2+12}" stroke="${c}" stroke-width="5"/>
 <path d="M-26 58H${w+26}V84L${w+12} 96H-12L-26 84Z" fill="${et?c:'none'}" stroke="${bord}" stroke-width="5"/>
 <path d="M0 96H${w}V${len-pt}L${w/2} ${len}L0 ${len-pt}Z" fill="${acier}" stroke="${bord}" stroke-width="5"/>
 ${et?`<path d="M${w/2} 96V${len-6}L0 ${len-pt}V96Z" fill="${et===2?ST[1]:'#5A687C'}"/><path d="M8 110V${len-pt-10}" stroke="#fff" stroke-width="4" opacity="${et===2?.8:0}"/>`:''}`;
 return `<svg class="fx" style="left:${x-w/2-30}px;top:${y}px;overflow:visible" width="${w+60}" height="${len+10}" viewBox="-30 0 ${w+60} ${len+10}" aria-hidden="true">${g}</svg>`}
const rail=(x1,x2,y)=>svg(1920,1080,`<path d="M${x1} ${y}H${x2}" stroke="${GRIS}" stroke-width="6" stroke-linecap="round"/>${[x1,x2].map(x=>`<circle cx="${x}" cy="${y}" r="10" fill="${GRIS}"/>`).join('')}`,'plein');
const RAT={
 titre(d){const s=S.sel.titre||0,L=['Jouer','Options','Quitter'],A=['go1','go6',''],M=[1,1,0,0];
  return st_+rail(1160,1780,150)+[0,1,2,3].map(i=>vlame(1220+i*170,150,640,i,M[i])).join('')
   +fz('2 manettes branchées',1166,880,'pe')
   +L.map((l,i)=>ligne(d,{i,on:i===s,a:A[i]},l,196,452+i*122,[540,500,460][i],92)).join('')+aide([['croix','Valider']],96,1000)},
 lobby(d){const J=lobbyJ(),q=J.filter(x=>x===2).length,n=J.filter(x=>x).length;
  const col=i=>{const x=420+i*360,on=J[i]>0;return vlame(x,250,on?470:300,i,J[i])+fz(`${mark(i)} ${PL[i].n}`,x-130,on?770:600,'nm',`font-size:56px;width:260px;text-align:center;color:${on?BONE:'#93A4B8'}`)
   +fz(on?etat(J[i]):`${key('croix')} Rejoins`,x-130,on?842:672,'pt',`width:260px;text-align:center;color:${J[i]===2?BONE:'#93A4B8'}`)};
  return st_+rail(260,1660,250)+T('Qui se bat ?',96,64,'h1')+T(q===4?'Tout le monde est prêt.':`${q} ${q>1?'prêts':'prêt'} sur ${n}`,98,168,'h3')+[0,1,2,3].map(col).join('')+`<div class="aide" style="right:80px;top:72px"><span>${key('start')}Continuer</span><span>${key('rond')}Partir</span></div>`},
 partie(d){const s=S.sel.partie??4,rows=REG.map((r,i)=>[r[0],r[1][S.reg[i]]]),J=lobbyJ();
  return st_+rail(1220,1760,120)+[0,1,2,3].map(i=>vlame(1280+i*150,120,J[i]?520:300,i,J[i])).join('')
   +T('La partie',96,64,'h1')+rows.map((r,i)=>ligne(d,{i,on:i===s,v:i},r[0],150,226+i*104,[700,690,670,650][i],80,r[1])).join('')+ligne(d,{i:4,on:s===4,a:'go3'},'Lancer',150,680,420,92)+aide([['croix','Valider'],['rond','Retour']])}};

// ---------- 3. Le sol : le sol vide de l'arène en traits fins, les anneaux des joueurs posés dessus.
function sol(cx,cy,r,id){const tw=160,th=80;let l='';for(let k=-14;k<=14;k++){l+=`M${cx+k*tw/2-1400} ${cy+k*th/2+700}L${cx+k*tw/2+1400} ${cy+k*th/2-700}M${cx+k*tw/2-1400} ${cy-k*th/2-700}L${cx+k*tw/2+1400} ${cy-k*th/2+700}`}
 return svg(1920,1080,`<defs><radialGradient id="g${id}" cx="${cx}" cy="${cy}" r="${r}" gradientUnits="userSpaceOnUse" gradientTransform="translate(${cx} ${cy}) scale(1 .5) translate(${-cx} ${-cy})"><stop offset=".55" stop-color="#fff"/><stop offset="1" stop-color="#000"/></radialGradient><mask id="m${id}"><rect width="1920" height="1080" fill="url(#g${id})"/></mask></defs><path d="${l}" stroke="${NUIT2}" stroke-width="2" mask="url(#m${id})" fill="none"/>`,'plein')}
const anneauF=(x,y,rx,p,on)=>svg(1920,1080,`<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${rx/2}" fill="${on?PL[p].c:'none'}" fill-opacity=".18" stroke="${on?PL[p].c:GRIS}" stroke-width="${on?8:5}" ${on?'':'stroke-dasharray="18 14"'}/>`,'plein');
const perso=(n,x,y,h,c)=>fz('',x,y-h,'si',`width:${h*SR[n]}px;height:${h}px;transform:translateX(-50%);--c:${c};--m:url(img/s-${n}.webp)`);
const SOL={
 titre(d){const s=S.sel.titre||0,L=['Jouer','Options','Quitter'],A=['go1','go6',''],P=[[1340,560],[1640,710],[1340,860],[1040,710]];
  return st_+sol(1340,710,760,'t')+P.map(([x,y],i)=>anneauF(x,y,92,i,0)).join('')
   +L.map((l,i)=>ligne(d,{i,on:i===s,a:A[i]},l,196,452+i*122,[540,500,460][i],92)).join('')+aide([['croix','Valider']],96,1000)},
 lobby(d){const J=lobbyJ(),q=J.filter(x=>x===2).length,n=J.filter(x=>x).length,X=[390,770,1150,1530];
  const pl=i=>{const x=X[i],y=720,on=J[i]>0;return anneauF(x,y,130,i,on)+(on?perso(PL[i].h,x,y+10,280,J[i]===2?PL[i].c:'#4A4666'):'')
   +fz(`${mark(i)} ${PL[i].n}`,x-160,y+92,'nm',`font-size:52px;width:320px;text-align:center;color:${on?BONE:'#93A4B8'}`)
   +fz(on?etat(J[i]):`${key('croix')} Rejoins`,x-160,y+158,'pt',`width:320px;text-align:center;color:${J[i]===2?BONE:'#93A4B8'}`)};
  return st_+sol(960,720,1100,'l')+T('Qui se bat ?',96,64,'h1')+T(q===4?'Tout le monde est prêt.':`${q} ${q>1?'prêts':'prêt'} sur ${n}`,98,168,'h3')+[0,1,2,3].map(pl).join('')+`<div class="aide" style="right:80px;top:72px"><span>${key('start')}Continuer</span><span>${key('rond')}Partir</span></div>`},
 partie(d){const s=S.sel.partie??4,rows=REG.map((r,i)=>[r[0],r[1][S.reg[i]]]),J=lobbyJ(),P=[[1400,520],[1660,650],[1400,780],[1140,650]];
  return st_+sol(1400,650,700,'p')+P.map(([x,y],i)=>anneauF(x,y,84,i,J[i])+(J[i]?perso(PL[i].h,x,y+6,170,PL[i].c):'')).join('')
   +T('La partie',96,64,'h1')+rows.map((r,i)=>ligne(d,{i,on:i===s,v:i},r[0],150,226+i*104,[700,690,670,650][i],80,r[1])).join('')+ligne(d,{i:4,on:s===4,a:'go3'},'Lancer',150,680,420,92)+aide([['croix','Valider'],['rond','Retour']])}};

if(F_){const V={fil:FIL,ratelier:RAT,sol:SOL}[F_];if(V)Object.assign(E,V);if(F_==='fil')Object.assign(LOGO.A,{x:560,y:470,w:820})}
