// D. La coupe : ce qui est visé est tranché comme le logo. Haut couleur os, bas couleur du joueur, même pente que la coupe du logo.
// Les plaques penchent comme les lettres du logo. Aucune forme d'arme : elle marche avec les 7.
const PENTE=.0585,IT=.2,P_=a=>`polygon(${a.map(([x,y])=>`${+x.toFixed(1)}px ${+y.toFixed(1)}px`).join(',')})`;
// plaque penchée de w x h : [entière, haut, bas]. c = hauteur de la coupe (0 à 1), g = demi-écart
function moities(w,h,c=.5,g=3){const it=Math.min(IT,26/h),yl=h*c+w*PENTE/2,yr=h*c-w*PENTE/2,s=h*it,xL=y=>(h-y)*it,xR=y=>w-y*it;
 return[P_([[s,0],[w,0],[w-s,h],[0,h]]),P_([[s,0],[w,0],[xR(yr-g),yr-g],[xL(yl-g),yl-g]]),P_([[xL(yl+g),yl+g],[xR(yr+g),yr+g],[w-s,h],[0,h]])]}
const zones=(w,h,c)=>{const[a,b,q]=moities(w,h,c);return`<span class="z0" style="clip-path:${a}"></span><span class="zh" style="clip-path:${b}"></span><span class="zb" style="clip-path:${q}"></span>`};
// texte tranché : deux copies, coupées par la même pente
function coupeT(t,x,y,f,p=0,c=.56,cls=''){const w=t.length*f*.86,h=f*1.05,yl=h*c+w*PENTE/2,yr=h*c-w*PENTE/2,g=f*.03;
 return`<div class="ct ${cls}" style="${px(x,y)}font-size:${f}px;--c:${PL[p].c}"><span class="th" style="clip-path:${P_([[-40,-40],[w+80,-40],[w+80,yr-g-(80*PENTE)],[-40,yl-g+40*PENTE]])}">${t}</span><span class="tb" aria-hidden="true" style="clip-path:${P_([[-40,yl+g+40*PENTE],[w+80,yr+g-80*PENTE],[w+80,h+40],[-40,h+40]])}">${t}</span></div>`}
// silhouette du héros, tranchée : haut os, bas couleur
function silh(n,x,y,h,p,o={}){const r=SR[n],w=h*r,c=o.c??.52,yl=h*c+w*PENTE/2,yr=h*c-w*PENTE/2,g=o.g??5,m=`mask-image:url(img/s-${n}.webp);-webkit-mask-image:url(img/s-${n}.webp)`,st=px(x-PIED[n]*w,y-h,w,h);
 if(o.plat)return`<div class="si" style="${st}${m};background:${o.plat}"></div>`;
 return`<div class="si sh" style="${st}${m};clip-path:${P_([[-9,-9],[w+9,-9],[w+9,yr-g],[-9,yl-g]])}"></div><div class="si sb" style="${st}${m};--c:${PL[p].c};clip-path:${P_([[-9,yl+g],[w+9,yr+g],[w+9,h+9],[-9,h+9]])}"></div>`}
const SR={rouge:.5083,bleu:.6633,jaune:.4878,vert:.4982,gagne:.2931,perd:.5039};
// bande de la coupe à travers l'écran, autour de y (milieu), couleur col
const champ=(y,col,haut=0)=>{const a=y+960*PENTE,b=y-960*PENTE;return`<div class="plein" style="background:${col};clip-path:${haut?P_([[0,0],[1920,0],[1920,b],[0,a]]):P_([[0,a],[1920,b],[1920,1080],[0,1080]])}"></div>`};
const fil=(y,col,e=12)=>{const a=y+960*PENTE,b=y-960*PENTE;return`<div class="plein" style="background:${col};clip-path:${P_([[0,a-e],[1920,b-e],[1920,b],[0,a]])}"></div>`};
// ligne de menu : au repos, le texte seul ; visée, le texte lui-même est tranché comme le logo
function ligneD(o,label,x,y,w,h=84,v,c=.52){const yl=h*c+w*PENTE/2,yr=h*c-w*PENTE/2,g=2,in_=`<b>${label}</b>${val(v)}`;
 return F(o,`<span class="lw l0">${in_}</span><span class="lw l1" style="clip-path:${P_([[-60,-30],[w+60,-30],[w+60,yr-g-60*PENTE],[-60,yl-g+60*PENTE]])}">${in_}</span><span class="lw l2" aria-hidden="true" style="clip-path:${P_([[-60,yl+g+60*PENTE],[w+60,yr+g-60*PENTE],[w+60,h+30],[-60,h+30]])}">${in_}</span>`,px(x,y,w,h),'li')}

const ED={
titre(){const L=['Jouer','Options','Quitter'],A=['go1','go6',''],s=S.sel.titre||0;
 if(S.intro)return img('titre','','plein')+'<div class="plein bas"></div>'+`<div class="appuie">Appuie sur ${key('croix')} pour te battre</div>`;
 return img('titre','object-position:50% 20%','plein')+champ(470,'#16122A')+fil(470,'var(--lg)',14)+L.map((l,i)=>ligneD({i,on:i===s,a:A[i]},l,[300,700,1130][i],820,[330,400,390][i],100)).join('')+aide([['croix','Valider']],96,1000)},

lobby(){const J=S.lobby,TY=['Manette PS5','Manette Xbox','Manette PS5','Libre'],et=i=>J[i]===2?'Prêt':J[i]===1?'Pas prêt':'Rejoins la partie',n=J.filter(x=>x).length,q=J.filter(x=>x===2).length;
 const col=i=>{const x=i*480,on=J[i]>0,ok=J[i]===2,sk=96,poly=P_([[x+sk+6,0],[x+480+sk-6,0],[x+480-6,1080],[x+6,1080]]),c=PL[i].c;
  return`<div class="plein col ${on?'':'vide'}" style="clip-path:${poly};background:${ok?'#221B36':on?'#1B1528E6':'#16122ACC'}"></div>`+(ok?`<div class="plein" style="clip-path:${poly};background:${c};clip-path:${P_([[x+sk*.25+6,800+12],[x+480+sk*.25-6,800-16],[x+480-6,1080],[x+6,1080]])}"></div>`:'')
  +(on?silh(PL[i].h,x+250,790,[560,480,480,500][i],i,ok?{}:{plat:'#F4EFE633'}):'')
  +`<div class="sl ${on?'':'vide'} ${ok?'ok':''}" style="${px(x+40,836,420,200)};--c:${c}"><b>${mark(i)}${PL[i].n}</b><small>${on?TY[i]:'Libre'}</small><em>${ok?'':key('croix',i===1?'xb':PAD)}${et(i)}</em></div>`};
 return img('titre','','plein')+[0,1,2,3].map(col).join('')+champ(110,'#16122A',1)+T('Qui se bat ?',96,40,'h1')+T(q===4?'Tout le monde est prêt.':`${q} ${q>1?'prêts':'prêt'} sur ${n}`,1080,68,'h3')+`<div class="aide" style="right:80px;top:58px"><span>${key('start')}Continuer</span><span>${key('rond')}Partir</span></div>`},

partie(){const m=MAPS[S.reg[0]],s=S.sel.partie??4,rows=REG.map((r,i)=>[r[0],r[1][S.reg[i]]]),W=[540,220,310,350,300];let x=80;
 return img('m-'+m[0],'object-position:50% 40%','plein mp')+champ(700,'#16122A')+fil(700,'var(--lg)',10)+coupeT('La partie',90,50,96,0,.56,'tt fond')+`<div class="lg cn" style="${px(90,500,900)}">${T(m[1],0,0,'h2')}${T(m[2],0,0,'p')}</div>`
 +[...rows,['Lancer']].map((r,i)=>{const w=W[i],q=F({i,on:i===s,...(i<4?{v:i}:{a:'go3'})},`${zones(w,170,.42)}${i<4?`<small>${r[0]}</small><b>${r[1]}</b><u class="up">▲</u><u class="dn">▼</u>`:`<b class="ln">Lancer</b>`}`,px(x,800,w,170),'co');x+=w+18;return q}).join('')+aide([['croix','Valider'],['rond','Retour']],96,1006)},

combat(){return hudCombat('D')},

pause(){const L=['Reprendre','Options','Quitter vers le titre'],s=S.sel.pause??1,z=S.zone;
 return img('jeu','transform:translate(-30px,-24px)','plein')+champ(180,'#16122AF2')+fil(180,'var(--lg)',10)+coupeT('Pause',96,230,96,0,.56,'tt')+T('Demandée par Rouge',100,340,'h3')
 +L.map((l,i)=>ligneD({i,on:!z&&i===s,ok:z&&i===1,a:['go5','opt','go0'][i]},l,100,450+i*112,[420,400,600][i],88)).join('')
 +OPT.map((r,i)=>ligneD({i:i+3,on:z&&i===S.sel.opt,v:'o'+i},r[0],820,450+i*96,900,80,r[1][S.opt[i]])).join('')+aide([['croix','Valider'],['rond','Retour']],96,1006)},

podium(){const L=['Rejouer','Changer de carte','Revenir au titre'],A=['go3','go2','go0'],W=[300,560,520],s=S.sel.podium||0,R=[[1,3],[2,2],[3,1]];let x=96;
 return img('titre','','plein')+champ(560,'#16122A')+fil(560,PL[0].c,14)+silh('gagne',1600,1080,1000,0,{c:.5})+coupeT('Rouge',96,250,250,0)+T('est le meilleur.',110,520,'h1')
 +`<div class="rl">${[[0,5],...R].map(([p,n],i)=>`<span style="--c:${PL[p].c}">${mark(p)}${PL[p].n}<b>${n}</b></span>`).join('')}</div>`+`<div class="lg" style="${px(110,740,900)}">${T('Vert dit que c’est la manette.',0,0,'p')}</div>`
 +L.map((l,i)=>{const r=ligneD({i,on:i===s,a:A[i]},l,x,870,W[i]-30,90);x+=W[i];return r}).join('')},

planche(){const sec=(t,x,y,h)=>`<section style="${px(x,y)}"><h3>${t}</h3>${h}</section>`,by=(i,on,ok,t)=>`<div style="position:relative;height:104px;width:440px">${ligneD({i,on,ok},t,0,8,380,80)}</div>`;
 return `<div class="pl">`+sec('',72,40,`<div class="h1">Archivo</div><div class="p" style="margin-top:12px">Black 900 large penchée pour les titres, SemiBold 600 pour lire</div>`)
 +sec('Tailles sur une télé 1080p',72,236,`<div class="h1" style="line-height:1">Titre 96</div><div class="h2" style="margin-top:10px">Sous-titre 52</div><div style="font-size:44px;margin-top:12px;font-weight:800">Bouton 44</div><div style="font-size:24px;margin-top:12px">Le plus petit texte : 24, jamais moins</div>`)
 +sec('Couleurs de l’interface',72,592,`<div class="sw">${['#16122A','#1B1528','#F4EFE6','#9C92B5','var(--lg)'].map(c=>`<i style="background:${c};box-shadow:0 0 0 2px #ffffff30"></i>`).join('')}</div><div class="p" style="margin-top:10px;font-size:24px">La dernière suit l’élément du logo.</div>`)
 +sec('Joueurs : couleur, nom et numéro',72,800,`<div class="sw" style="gap:22px;font-size:30px">${PL.map((p,i)=>`<div style="text-align:center"><div class="ca on" style="position:relative;width:110px;height:64px;--c:${p.c}">${zones(110,64,.5)}</div><div style="margin-top:12px">${mark(i)}${p.n}</div></div>`).join('')}</div>`)
 +sec('Boutons',700,236,by(0,0,0,'Au repos')+by(1,1,0,'Visé')+by(2,0,1,'Ouvert'))+sec('Touches PlayStation, Xbox, clavier',700,592,['ps','xb','kb'].map(t=>`<div class="ks">${['croix','rond','carre','tri',...(t==='kb'?[]:['l1','r1','l2','r2'])].map(k=>key(k,t)).join('')}</div>`).join(''))
 +sec('Comment ça bouge',700,848,`<div class="demo" style="position:relative;height:110px;width:560px">${ligneD({i:3},'Jouer',0,14,380,84)}</div><div id="demo-t" style="font-size:26px">Ouverture</div>`)
 +sec('Les 8 premiers sorts',1232,236,`<div class="ics">${Object.entries(SORTS).map(([k,[n,e]])=>`<div style="${elv(e)}"><div>${ico(k,80)}</div>${n}</div>`).join('')}</div>`)
 +sec('La même carte, visée ou non',1232,612,`<div style="position:relative;height:420px;margin-top:4px">${carteD({p:0,i:0},{ic:'ricochet',n:'Ricochet',g:'À poser',t:'L’action rebondit une fois de plus.',e:'rien',r:1},0,0,284,364)}${carteD({p:0,i:1,on:1},{ic:'bdf',n:'Boule de feu',g:'Sort',t:'Une boule qui part droit et brûle.',e:'feu',r:0},316,0,284,364)}</div>`)+'</div>'}
};
function carteD(o,c,x,y,w,h){const vis=c.im?`<div class="vi arm a${c.w}">${img(c.im)}</div>`:`<div class="vi">${ico(c.ic,104)}</div>`,
 tx=`<div class="tx"><b>${c.n}</b>${c.g?`<small><span class="pp">${[0,1,2].map(i=>`<i class="${i<=c.r?'x':''}"></i>`).join('')}</span>${c.g}</small>`:''}<p>${c.t}</p></div>`;
 return F(o,zones(w,h,c.im?.56:.47)+vis+tx,px(x,y,w,h)+elv(c.e),'ca')}
function poseD(p,Q){const c=CARTES[p][Q.i],at=[[262,84,328,84],[600,84,328,84],[262,178,328,84],[600,178,328,84],[262,284,216,150],[487,284,216,150],[712,284,216,150]];
 const g=`<div class="ga1" style="${px(30,84,214,350)}${elv(c[4])}">${zones(214,350,.47)}<div class="vi">${ico(c[0],104)}</div><div class="tx"><b>${c[1]}</b><p>Va dans une place libre.</p></div></div>`;
 return g+PORT.map((b,i)=>{const[x,y,w,h]=at[i],pl=b[3]>=b[4],v=b[4]===0,big=i>3,o={p,i,on:i===Q.s,non:pl};
  const pip=v?'<small>pas de sort</small>':`<small>${pl?'plein ':''}<span class="pp">${Array.from({length:b[4]},(_,k)=>`<i class="${k<b[3]?'x':k===b[3]&&i===Q.s?'new':''}"></i>`).join('')}</span></small>`;
  return F(o,zones(w,h,.56).replace('class="zb"','class="zb g0"')+key(b[0],p===1?'xb':PAD)+ico(b[1],big?58:48)+`<b>${b[2]}</b>`+pip,px(x,y,w,h)+elv(b[5]),'po '+(big?'big':'')+(v?' vd':''))}).join('')}
function quartsD(k){return img('titre','filter:blur(10px)','plein')+`<div class="plein" style="background:#16122AE0"></div>`+[0,1,2,3].map(p=>{const x=(p%2)*960,y=p>1?540:0;
 return`<div class="plein" style="background:#1F1932;clip-path:${P_([[x+8,y+8+(p%2?-8:8)],[x+952,y+8+(p%2?-24:-8)],[x+952,y+532+(p%2?-24:-8)],[x+8,y+532+(p%2?-8:8)]].map(([a,b])=>[a,b+(p>1?6:0)]))}"></div><section class="q" data-q="${p}" style="${px(x,y,960,540)};--c:${PL[p].c}">${quart('D',k,p)}</section>`}).join('')}

// combat, commun aux deux directions : la barre au-dessus du perso et 4 crans de sorts, rien d'autre.
// L'icône d'un sort n'apparaît que si on l'appuie alors qu'il recharge (« pas encore », avec les secondes).
function hudCombat(d){const Z=1920/1746,P=[[571,589,.42],[869,431,.86],[1131,397,.63],[1348,502,1]].map(([x,y,v])=>[Math.round((x-87)*Z),Math.round((y-98)*Z),v]);
 const bar=(p,x,y,v)=>{const w=150,h=24,c=PL[p].c;if(d==='A')return`<div class="hp" style="${px(x-w/2,y-12,w,h)}">${lame(w,h,{f:'#2B2A3A',g:'#232232',t:.55})}<span style="clip-path:inset(0 ${(1-v)*100}% 0 0)">${lame(w,h,{f:c,g:c})}</span></div>`;
  const[a]=moities(w,20,.5);return`<div class="hp hd" style="${px(x-w/2,y-10,w,20)}"><span style="clip-path:${a};background:#1B1528"></span><span style="clip-path:${a};background:${c};width:${v*100}%"></span></div>`};
 const crans=(p,x,y)=>`<div class="crans" style="${px(x-75,y-30,150,10)};--c:${PL[p].c}">${[0,1,2,3].map(j=>`<i data-cd="${p}-${j}" style="--k:${S.cd[p][j]}"><s></s></i>`).join('')}</div><div class="pop" data-pop="${p}" style="${px(x-60,y-120,120,80)}"></div>`;
 const tps=d==='A'?`<div class="chrono" style="left:860px;top:0">${svg(200,64,`<path d="M0 0H200L180 52Q100 66 20 52Z" fill="#17152A"/>`)}<b>0:42</b></div>`:`<div class="chrono cd" style="left:860px;top:14px"><span style="clip-path:${moities(200,56,.5)[0]}"></span><b>0:42</b></div>`;
 return img('jeu','','plein')+P.map(([x,y,v],p)=>bar(p,x,y,v)+crans(p,x,y)).join('')+tps}
