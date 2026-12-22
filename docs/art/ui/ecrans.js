// Les 9 écrans. Chaque fonction rend du HTML en 1920 x 1080. d = 'A' | 'B' | 'C'
const img=(f,st='',c='')=>`<img src="img/${f}.webp" alt="" class="${c}" style="${st}">`;
// héros posé sur ses pieds : x = milieu des pieds, y = sol
const PIED={rouge:.69,bleu:.7,jaune:.58,vert:.4,gagne:.58,perd:.72},heros=(n,x,y,h)=>img('h-'+n,`left:${x}px;top:${y-h}px;height:${h}px;transform:translateX(${-PIED[n]*100}%)`,'heros');
const T=(s,x,y,c='',st='')=>`<div class="t ${c}" style="${px(x,y)}${st}">${s}</div>`;
const aide=(a,x=96,y=1000,st='')=>`<div class="aide" style="${px(x,y)}${st}">${a.map(([k,t])=>`<span>${k?key(k):''}${t}</span>`).join('')}</div>`;
// place du logo animé au menu : milieu, pied des lettres, largeur ; à l'ouverture il est en grand (mêmes mesures que l'animation validée)
const LOGO={A:{x:496,y:212,w:775},D:{x:960,y:690,w:1100},grand:{x:960,y:870,w:1560}};
const F=(o,inner,st='',c='')=>`<button class="f ${c} ${o.on?'on':''} ${o.ok?'ok':''} ${o.non?'non':''}" tabindex="-1" data-p="${o.p||0}" data-i="${o.i}" ${o.a?`data-a="${o.a}"`:''} ${o.v!=null?`data-v="${o.v}"`:''} style="--i:${o.i};--c:${PL[o.p||0].c};${st}" ${o.non?'aria-disabled="true"':''}>${inner}</button>`;
const val=v=>v==null?'':`<span class="v"><u>‹</u><q>${v}</q><u>›</u></span>`;

// ligne de menu
function ligne(d,o,label,x,y,w,h=84,v){const p=o.p||0;
 return F(o,`<span class="bl">${lame(w,h)}</span><span class="gg">${garde(h,p)}</span><b>${label}</b>${val(v)}`,px(x,y,w,h),'li')}

// grand tranchant de la lame, sépare l'image du fond nuit
const tranchant=(pts,edge)=>svg(1920,1080,`<path d="${pts}" fill="#17152A"/><path d="${edge}" fill="${ST[0]}" stroke="${INK}" stroke-width="5"/>`,'plein tr');
const FA=()=>tranchant('M0 0H980C900 380 790 760 560 1080H0Z','M980 -10C900 380 790 760 552 1090L586 1090C830 770 934 390 996 -10Z');
const voile=(o=.55)=>`<div class="plein voile" style="opacity:${o}"></div>`;
const encre=(y,s=3)=>svg(1920,1080,`<path transform="translate(0 ${y-70}) scale(3.2 1)" d="${langues(600,82,'feu',s,s,1,1080)}" fill="${INK}"/>`,'plein');

const E={
titre(d){const L=['Jouer','Options','Quitter'],A=['go1','go6',''],s=S.sel.titre||0;if(S.intro)return img('titre','','plein')+'<div class="plein bas"></div>'+`<div class="appuie">Appuie sur ${key('croix')} pour te battre</div>`;const it=(i,...a)=>ligne(d,{i,on:i===s,a:A[i]},L[i],...a),pied=aide([['croix','Valider']],96,1000);
 return img('titre','object-position:70% 50%','plein')+FA()+L.map((_,i)=>it(i,196,452+i*122,[540,500,460][i],92)).join('')+pied},

lobby(d){const J=S.lobby,TY=['Manette PS5','Manette Xbox','Manette PS5','Libre'],et=i=>J[i]===2?'Prêt':J[i]===1?'Pas prêt':'Rejoins la partie',n=J.filter(x=>x).length,q=J.filter(x=>x===2).length;
 const tit=T('Qui se bat ?',96,64,'h1')+T(q===4?'Tout le monde est prêt.':`${q} ${q>1?'prêts':'prêt'} sur ${n}`,98,168,'h3');
 const slot=i=>{const x=72+i*456,on=J[i]>0,ok=J[i]===2,he=on?heros(PL[i].h,x+(d==='B'?205:215),d==='B'?800:856,[600,515,515,545][i]):'';
  const txt=`<b>${mark(i)}${PL[i].n}</b><small>${on?TY[i]:'Libre'}</small><em>${ok?'':key('croix',i===1?'xb':PAD)}${et(i)}</em>`,o={i,p:i,ok,on:on&&!ok};
  return he+`<div class="sl ${on?'':'vide'} ${ok?'ok':''}" style="${px(x,836,408,196)};--c:${PL[i].c}">${debout2(408,196,ok)}<div class="gs">${on?gardeH(428,i):''}</div>${txt}</div>`};
 return img('titre','','plein')+voile(d==='B'?.45:.3)+(d==='A'?tranchant('M0 0H1920V96C1300 240 700 262 0 236Z','M0 226C700 254 1300 234 1920 84V100C1300 252 700 272 0 244Z'):d==='C'?encre(930,8):'')+tit+[0,1,2,3].map(slot).join('')+`<div class="aide" style="right:80px;top:72px">${`<span>${key('start')}Continuer</span><span>${key('rond')}Partir</span>`}</div>`},

partie(d){const m=MAPS[S.reg[0]],s=S.sel.partie??4,rows=REG.map((r,i)=>[r[0],r[1][S.reg[i]]]),carte=`<div class="cn">${T(m[1],0,0,'h2')}${T(m[2],0,0,'p')}</div>`;
 return img('m-'+m[0],'left:560px;width:1500px;height:1080px;object-fit:cover','mp')+FA()+T('La partie',96,64,'h1')+rows.map((r,i)=>ligne(d,{i,on:i===s,v:i},r[0],150,226+i*104,[700,690,670,650][i],80,r[1])).join('')+ligne(d,{i:4,on:s===4,a:'go3'},'Lancer',150,680,420,92)+`<div class="lg" style="${px(1080,856,790)}">${carte}</div>`+aide([['croix','Valider'],['rond','Retour']])},

arme(d){return quarts(d,'arme')},cartes(d){return quarts(d,'cartes')},

combat(d){return hudCombat(d)},

pause(d){const L=['Reprendre','Options','Quitter vers le titre'],s=S.sel.pause??1,z=S.zone,li=(x,y,g,w)=>L.map((l,i)=>ligne(d,{i,on:!z&&i===s,ok:z&&i===1,a:['go5','opt','go0'][i]},l,x,y+i*g,w[i],80)).join(''),op=(x,y,g,w)=>OPT.map((r,i)=>ligne(d,{i:i+3,on:z&&i===S.sel.opt,v:'o'+i},r[0],x,y+i*g,w,76,r[1][S.opt[i]])).join('');
 const base=img('jeu','','plein')+voile(d==='B'?.8:.4),ai=aide([['croix','Valider'],['rond','Retour']]);
 return base+tranchant('M0 0H1700C1660 380 1560 760 1390 1080H0Z','M1700 -10C1660 380 1560 760 1382 1090L1412 1090C1600 770 1692 390 1716 -10Z')+T('Pause',96,64,'h1')+T('Demandée par Rouge',98,172,'h3')+li(150,300,112,[430,400,540])+op(800,300,108,800)+ai},

podium(d){const L=['Rejouer','Changer de carte','Revenir au titre'],A=['go3','go2','go0'],W=d==='B'?[400,560,560]:[330,470,460],s=S.sel.podium||0,R=[[0,5],[1,3],[2,2],[3,1]],btn=(x,y)=>{let q=x;return L.map((l,i)=>{const r=ligne(d,{i,on:i===s,a:A[i]},l,q,y,W[i]-(d==='A'?120:20),80);q+=W[i];return r}).join('')};
 const phr=T('Vert dit que c’est la manette.',0,0,'p');
 return img('titre','','plein')+img('h-gagne','left:1330px;top:20px;height:1240px','heros')+tranchant('M0 0H1240C1200 380 1130 760 1000 1080H0Z','M1240 -10C1200 380 1130 760 992 1090L1024 1090C1170 770 1240 390 1256 -10Z')+T('Rouge est le meilleur.',96,64,'h1')+R.map(([p,n],i)=>`<div class="rg" style="${px(196,212+i*98,320+n*92,80)};--c:${PL[p].c};--i:${i}"><span class="bl">${lame(320+n*92,80,i?{f:ST[1],g:ST[2]}:{})}</span><span class="gg">${garde(80,p)}</span><b>${PL[p].n}</b><em>${n}</em></div>`).join('')+`<div class="lg" style="${px(98,612,900)}">${phr}</div>`+L.map((l,i)=>ligne(d,{i,on:i===s,a:A[i]},l,196,712+i*108,[400,560,520][i],84)).join('')},

planche(d){const P={A:['Alegreya Sans','Black 900 pour les titres, ExtraBold 800 pour le reste',['#17152A','#EEF3F8','#CBD6E2','#93A4B8','#1B1528','#F4EFE6']],B:['Gabarito','ExtraBold 800 pour les titres, SemiBold 600 pour le reste',['#100D1C','#FFFFFF','#D5CEE4']],C:['Dela Gothic One et M PLUS 1','Dela pour les titres, M PLUS 1 ExtraBold pour lire',['#1B1528','#F4EFE6',...EL[CALME].slice(1,4)]]}[d];
 const sec=(t,x,y,h)=>`<section style="${px(x,y)}"><h3>${t}</h3>${h}</section>`,by=(i,on,ok,t,y)=>`<div style="position:relative;height:104px;width:420px">${ligne(d,{i,on,ok},t,d==='A'?96:0,8,d==='A'?330:400,78)}</div>`;
 return `<div class="pl" style="${d==='C'?'background:#2A2338':d==='B'?'background:#23203A':''}">`+sec('',72,40,`<div class="h1">${P[0]}</div><div class="p" style="margin-top:12px">${P[1]}</div>`)
 +sec('Tailles sur une télé 1080p',72,236,`<div class="h1" style="line-height:1">Titre ${d==='A'?104:d==='B'?96:92}</div><div class="h2" style="text-align:left;margin-top:10px">Sous-titre ${d==='A'?56:d==='B'?54:44}</div><div style="font-size:38px;margin-top:12px">Bouton ${d==='A'?46:d==='B'?44:38}</div><div style="font-size:24px;margin-top:12px">Le plus petit texte : 24, jamais moins</div>`)
 +sec('Couleurs de l’interface',72,592,`<div class="sw">${P[2].map(c=>`<i style="background:${c};box-shadow:0 0 0 2px #ffffff30"></i>`).join('')}</div>`)+sec('Joueurs : couleur, nom et numéro',72,740,`<div class="sw" style="gap:${d==='A'?34:8}px;font-size:${d==='A'?32:30}px">${PL.map((p,i)=>`<div style="text-align:center">${d==='B'?anneau(130,{p:i,k:.6}):d==='A'?garde(56,i,0):`<div style="width:86px;height:56px;background:${p.c};border:5px solid #1B1528"></div>`}<div style="margin-top:8px">${mark(i)}${p.n}</div></div>`).join('')}</div>`)
 +sec('Boutons',700,236,by(0,0,0,'Au repos')+by(1,1,0,'Visé')+(d==='C'?'':by(2,0,1,'Ouvert')))+sec('Touches PlayStation, Xbox, clavier',700,d==='C'?500:592,['ps','xb','kb'].map(t=>`<div class="ks">${['croix','rond','carre','tri',...(t==='kb'?[]:['l1','r1','l2','r2'])].map(k=>key(k,t)).join('')}</div>`).join(''))
 +sec('Comment ça bouge',700,d==='C'?760:848,`<div class="demo" style="position:relative;height:110px;width:560px">${ligne(d,{i:3},'Jouer',d==='A'?96:0,14,d==='A'?340:420,84)}</div><div id="demo-t" style="font-size:26px">Ouverture</div>`)
 +sec('Les 8 premiers sorts',1232,236,`<div class="ics">${Object.entries(SORTS).map(([k,[n,e]])=>`<div style="${elv(e)}"><div>${d==='A'?`<span style="position:relative;--a:#1B1528;--b:#5C6A80;--k0:#8E9EB3">${svg(96,92,`<path d="M3 26L58 3L93 19V89H3Z" fill="${ST[0]}" stroke="${INK}" stroke-width="5"/>`)}<span style="position:absolute;left:16px;top:18px">${ico(k,64)}</span></span>`:d==='B'?`<span style="width:92px;height:92px;border-radius:50%;background:${EL[e][3]};border:5px solid #fff;display:flex;align-items:center;justify-content:center">${ico(k,58)}</span>`:ico(k,92)}</div>${n}</div>`).join('')}</div>`)
 +sec('La même carte, visée ou non',1232,612,`<div style="position:relative;height:420px;margin-top:${d==='C'?46:4}px">${carte(d,{p:0,i:0},{ic:'ricochet',n:'Ricochet',g:'À poser',t:'L’action rebondit une fois de plus.',e:'rien',r:1},0,0,284,364)}${carte(d,{p:0,i:1,on:1},{ic:'bdf',n:'Boule de feu',g:'Sort',t:'Une boule qui part droit et brûle.',e:'feu',r:0},316,0,284,364)}</div>`)+'</div>'}
};
const debout2=(w,h,on)=>svg(w,h,`<path d="M3 30L${w*.6} 3L${w-3} 22V${h}H3Z" fill="${on?ST[0]:'#17152A'}" stroke="${INK}" stroke-width="5"/>`,'pa1');

// ---- choix à 4 : chaque joueur a son quart d'écran
function quarts(d,k){if(d==='D')return quartsD(k);const bg=img('titre',d==='B'?'filter:blur(8px)':'','plein')+voile({A:.6,B:.72,C:.8}[d]);return bg+(d==='A'?croixA():'')+[0,1,2,3].map(p=>`<section class="q" data-q="${p}" style="${px((p%2)*960,p>1?540:0,960,540)};--c:${PL[p].c}">${quart(d,k,p)}</section>`).join('')+(d==='B'?'<div class="cx"></div><div class="cx cy"></div>':'')}
const croixA=()=>svg(1920,1080,`<path d="M0 0H946L952 530L946 526H0ZM974 0H1920V526H974L968 530ZM0 554H946L952 550L946 1080H0ZM974 554H1920V1080H974L968 550Z" fill="#17152A"/><path d="M954 0H966L963 1080H957ZM0 535L1920 537V543L0 545Z" fill="${ST[0]}"/>`,'plein');
function quart(d,k,p){const Q=S[k][p],W=284,H=364,done=Q.st==='fait',N=k==='arme'?'Choisis ton arme':Q.st==='pose'?'Sur quoi ?':'Choisis une carte';
 const tete=`<header>${mark(p)}<b>${PL[p].n}</b><span>${done?'C’est choisi':N}</span>${done?'':`<time>${[8,8,8,8][p]-(k==='cartes'?3:2)}</time>`}</header>`;
 const pied=(a)=>`<div class="aide">${a.map(([b,t])=>`<span>${key(b,p===1?'xb':PAD)}${t}</span>`).join('')}</div>`;
 if(Q.st==='pose')return tete+pose(d,p,Q)+pied([['tri','Reprendre la carte']]);
 const C=k==='arme'?CHOIXA[p].map(w=>({im:`w${w}-${p}`,w,n:ARM[w][0],t:ARM[w][1],e:'rien'})):CARTES[p].map((c,i)=>({ic:c[0],n:c[1],g:c[2],t:c[3],e:c[4],r:i}));
 return tete+C.map((c,i)=>carte(d,{p,i,on:i===Q.i&&!done,ok:done&&i===Q.i,non:done&&i!==Q.i},c,36+i*302,88,W,H)).join('')+(done?`<div class="aide"><span>${k==='cartes'&&Q.s!=null?`${CARTES[p][Q.i][1]} sur ${(PORT[Q.s]||[])[2]}. `:''}On attend les autres.</span></div>`:pied(k==='arme'?[['croix','Prendre']]:[['croix','Prendre'],['tri','Relancer (1)']]))}
function carte(d,o,c,x,y,w,h){if(d==='D')return carteD(o,c,x,y,w,h);const vis=c.im?`<div class="vi arm a${c.w}">${img(c.im)}</div>`:`<div class="vi">${ico(c.ic,d==='B'?70:104)}</div>`,
 tx=`<div class="tx"><b>${c.n}</b>${c.g?`<small><span class="pp">${[0,1,2].map(i=>`<i class="${i<=c.r?'x':''}"></i>`).join('')}</span>${c.g}</small>`:''}<p>${c.t}</p></div>`,st=px(x,y,w,h)+elv(c.e);
 return F(o,debout(w,h,0)+debout(w,h,1)+`<span class="gb">${gardeH(w+24,o.p)}</span>`+vis+tx,st,'ca')}
function pose(d,p,Q){if(d==='D')return poseD(p,Q);const c=CARTES[p][Q.i],at=[[262,84,328,84],[600,84,328,84],[262,178,328,84],[600,178,328,84],[262,284,216,150],[487,284,216,150],[712,284,216,150]],e=c[4];
 const g=`<div class="ga1" style="${px(30,84,214,350)}${elv(e)}">${d==='A'?debout(214,350,1)+`<span class="gb">${gardeH(234,p)}</span>`:d==='B'?`<span class="dq"></span><span class="r1">${anneau(168,{p,k:1,sw:5.5,fo:0})}</span>`:fx(190,70,'menu',7,'left:12px;top:-56px')+plaque(214,350,'var(--m3)')}<div class="vi">${ico(c[0],d==='B'?70:104)}</div><div class="tx"><b>${c[1]}</b><p>Va dans une place libre.</p></div></div>`;
 return g+PORT.map((b,i)=>{const[x,y,w,h]=at[i],pl=b[3]>=b[4],v=b[4]===0,big=i>3,o={p,i,on:i===Q.s,non:pl};
  const pip=v?'<small>pas de sort</small>':`<small>${pl?'plein ':''}<span class="pp">${Array.from({length:b[4]},(_,k)=>`<i class="${k<b[3]?'x':k===b[3]&&i===Q.s?'new':''}"></i>`).join('')}</span></small>`;
  const fond=d==='A'?(big?svg(w,h,`<path d="M3 26L${w*.6} 3L${w-3} 18V${h-3}H3Z" fill="#2B2A3A" stroke="${INK}" stroke-width="4"/>`,'pa off1')+svg(w,h,`<path d="M3 26L${w*.6} 3L${w-3} 18V${h-3}H3Z" fill="${ST[0]}" stroke="${INK}" stroke-width="4"/><path d="M3 ${h-20}H${w-3}V${h-3}H3Z" fill="${PL[p].c}" stroke="${INK}" stroke-width="4"/>`,'pa on1'):`<span class="off1 pa">${lame(w,h,{f:'#2B2A3A',g:'#232232',t:.55})}</span><span class="bl">${lame(w,h,{t:.55})}</span><span class="gm">${garde(h-26,p,0)}</span>`):d==='B'?(big?`<span class="r1" style="left:33px;top:34px">${anneau(150,{p,k:.5})}</span>`:`<span class="r1" style="left:62px;top:9px">${anneau(110,{p,k:.56})}</span>`):`<span class="pz">${plaque(w,h)}</span>${fx(w-20,56,b[5]==='rien'?'menu':b[5],i+2,'left:10px;top:-46px')}<span class="pz pon">${plaque(w,h,b[5]==='rien'?'var(--m3)':EL[b[5]][3])}</span>`;
  return F(o,fond+key(b[0],p===1?'xb':PAD)+ico(b[1],big?58:48)+`<b>${b[2]}</b>`+pip,px(x,y,w,h)+elv(b[5]),'po '+(big?'big':'')+(v?' vd':''))}).join('')}
