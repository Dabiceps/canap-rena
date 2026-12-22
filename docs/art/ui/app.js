// Moteur de la page : état, clavier, manettes, transitions, choix.
const $=i=>document.getElementById(i),SC=['titre','lobby','partie','arme','cartes','combat','pause','podium','planche'];
const neuf=()=>({arme:[{i:0,st:'choix'},{i:1,st:'fait'},{i:2,st:'choix'},{i:0,st:'choix'}],cartes:[{i:1,st:'pose',s:2},{i:0,st:'choix'},{i:2,st:'fait'},{i:2,st:'choix'}],lobby:F_?[2,2,2,1]:[2,2,1,0]});
const S={d:'D',e:0,intro:1,el:CALME,sel:{titre:0,partie:4,pause:1,podium:0,opt:1},zone:0,reg:REG.map(r=>r[2]),opt:OPT.map(o=>o[2]),...neuf(),cd:[[0,.45,0,.8],[0,0,.6,0],[.3,0,0,0],[0,.7,0,.2]]};
const st=$('st'),calme=matchMedia('(prefers-reduced-motion:reduce)').matches;let lent=1,occupe=0;
const vars=()=>{const E=EL[S.el];st.style.setProperty('--m1',E[1]);st.style.setProperty('--m2',E[2]);st.style.setProperty('--m3',E[3]);st.style.setProperty('--sl',lent);st.style.setProperty('--lg',{glace:'#86E6FF',feu:'#FF8A1F',foudre:'#B45CFF'}[S.el])};
const html=()=>(S.d==='D'&&ED[SC[S.e]]||E[SC[S.e]])(S.d);
let ly;
// le logo : une seule toile au-dessus des écrans. tl = temps de l'animation, pose_ = 0 en grand, 1 à sa place au menu
let tl=calme?2.4:0,pose_=0,fige=0,vu_=1,av=0;const toile=document.createElement('canvas');toile.width=1920;toile.height=1080;toile.className='toile';toile.setAttribute('role','img');toile.setAttribute('aria-label','Respell');st.append(toile);const cx=toile.getContext('2d');
function anime(now){const dt=Math.min(.05,(now-av)/1000)/lent;av=now;requestAnimationFrame(anime);const la=S.e===0;vu_=Math.max(0,Math.min(1,vu_+(la?1:-1)*dt/.14));toile.style.opacity=vu_;if(!vu_&&!la)return;
 if(!calme&&!fige)tl+=dt;if(la)pose_=S.intro?0:calme?1:Math.min(1,pose_+dt/.42);const e=ANIM.el(tl);if(la&&e!==S.el){S.el=e;vars();peindre(1)}
 const k=1-(1-pose_)**3,a=LOGO.grand,b=LOGO[S.d],m=q=>a[q]+(b[q]-a[q])*k;cx.setTransform(1,0,0,1,0,0);cx.clearRect(0,0,1920,1080);ANIM.mot(cx,tl,{x:m('x'),y:m('y'),w:m('w'),calme})}
requestAnimationFrame(anime);
function rendre(tr=0){S.el=S.e?CALME:ANIM.el(tl);vars();st.dataset.e=SC[S.e];const n=document.createElement('div');n.className='ly';n.dataset.d=S.d;n.innerHTML=html();
 const old=ly;ly=n;st.append(n);peindre(1);if(old){if(tr&&!calme)passe(old,n,tr);else old.remove()}onglets()}
// transitions : la lame coupe l'écran, l'anneau s'ouvre, la magie ronge
function passe(old,n,tr){n.classList.add('entre');const d=S.d,t0=performance.now(),D={A:230,D:420,C:460}[d]*lent,c=document.createElement('div');c.className='coup';st.append(c);occupe=1;let last=-1;
 const f=now=>{let k=Math.max(0,Math.min(1,(now-t0)/D));if(d==='A'){k=1-(1-k)**3;const x=-700+k*3300;n.style.clipPath=`polygon(0 0,${x+300}px 0,${x-300}px 1080px,0 1080px)`;c.innerHTML=svg(1920,1080,`<path d="M${x+340} -20L${x+300} -20L${x-300} 1100L${x-286} 1100Z" fill="#EEF3F8" stroke="${INK}" stroke-width="5"/>`)}
  else if(d==='D'){if(!c._b){const b=old.cloneNode(true);old.after(b);c._b=b;old.style.zIndex=3;b.style.zIndex=3;c.style.zIndex=4}const y0=540+960*PENTE,y1=540-960*PENTE,s_=Math.min(1,k/.3),m=Math.max(0,(k-.22)/.78),e=m*m*(3-2*m),b=c._b;
   old.style.clipPath=`polygon(0 0,1920px 0,1920px ${y1}px,0 ${y0}px)`;b.style.clipPath=`polygon(0 ${y0}px,1920px ${y1}px,1920px 1080px,0 1080px)`;old.style.transform=`translate(${-e*240}px,${-e*640}px)`;b.style.transform=`translate(${e*240}px,${e*640}px)`;
   const x=-80+s_*2080;c.innerHTML=svg(1920,1080,`<path d="M-80 ${y0+80*PENTE}L${x} ${y0-(x+80)*PENTE*1.0}" stroke="#fff" stroke-width="${12*(1-m)+1}" stroke-linecap="round"/>`);if(k>=1)b.remove()}
  else{const i=Math.floor(k*6);if(i!==last){last=i;const y=1180-(i/5)*1500;const el=S.el,q=langues(1920,300,el,4,i,1,0),M=EL[el];const p2=langues(1920,300,el,4,i,1,1600).replace(/(-?[\d.]+) (-?[\d.]+)/g,(m,a,b)=>`${a} ${+b+y}`).replace(/V(-?[\d.]+)/g,(m,b)=>'V'+(+b+y));n.style.clipPath=`path("${p2}")`;c.innerHTML=svg(1920,1080,`<g transform="translate(0 ${y-46})"><path d="${q}" fill="${M[2]}" stroke="${INK}" stroke-width="8"/></g><g transform="translate(0 ${y-14})"><path d="${q}" fill="${M[1]}"/></g>`);c.style.clipPath='none';n.style.zIndex=2;c.style.zIndex=1}}
  if(k<1)requestAnimationFrame(f);else{old.remove();c.remove();n.style.clipPath='';n.style.zIndex='';occupe=0;setTimeout(()=>n.classList.remove('entre'),600*lent)}};f(t0)}
function centre(el){if(!el)return[960,540];const r=el.getBoundingClientRect(),s=st.getBoundingClientRect(),k=1920/s.width;return[(r.left+r.width/2-s.left)*k,(r.top+r.height/2-s.top)*k]}
function aller(e,el){S.intro=0;S.e=(e+SC.length)%SC.length;S.zone=0;if(S.e===1)S.lobby=F_?[2,2,2,1]:[2,2,1,0];rendre(centre(el))}
function quartier(p){const q=ly.querySelector(`[data-q="${p}"]`),k=SC[S.e];q.innerHTML=quart(S.d,k,p);q.classList.add('entre');q.dataset.d=S.d;setTimeout(()=>q.classList.remove('entre'),500*lent);peindre(1);if(S[k].every(x=>x.st==='fait')){setTimeout(()=>{if(SC[S.e]===k&&S[k].every(x=>x.st==='fait')){S[k]=neuf()[k];aller(S.e+1)}},900)}}
const items=p=>[...ly.querySelectorAll(`.f[data-p="${p}"]`)];
function vise(p,i){for(const f of items(p))f.classList.toggle('on',+f.dataset.i===i);if(S.d==='B'&&SC[S.e]==='titre')items(p).forEach((f,j)=>{f.classList.remove('pos0','pos1','pos2');f.classList.add('pos'+((j-i+3)%3))});peindre(1)}
function change(v,s){const o=v[0]==='o',k=o?+v.slice(1):+v,T_=o?OPT[k]:REG[k],A=o?S.opt:S.reg,n=T_[1].length;A[k]=o&&k===0?Math.max(0,Math.min(n-1,A[k]+s)):(A[k]+s+n)%n;
 if(!o&&k===0){const old=ly.querySelectorAll('.mp,.lg');rendre();return}const f=ly.querySelector(`[data-v="${v}"]`),Q=f.querySelectorAll('q');(Q.length?Q:[f.querySelector('b')]).forEach(q=>q.textContent=T_[1][A[k]])}
function bouge(p,x,y){if(occupe||S.intro)return;const e=SC[S.e];
 if(e==='arme'||e==='cartes'){const Q=S[e][p];if(Q.st==='fait')return;if(Q.st==='choix'){if(!x)return;Q.i=(Q.i+x+3)%3;vise(p,Q.i)}
  else{const L=items(p).filter(f=>!f.classList.contains('non')),c=L.find(f=>+f.dataset.i===Q.s)||L[0],a=c.getBoundingClientRect(),X=a.left+a.width/2,Y=a.top+a.height/2;let b=null,m=1e9;for(const f of L){if(f===c)continue;const r=f.getBoundingClientRect(),dx=r.left+r.width/2-X,dy=r.top+r.height/2-Y,u=dx*x+dy*y,v=Math.abs(dx*y)+Math.abs(dy*x);if(u>4&&u+v*2<m){m=u+v*2;b=f}}if(b){Q.s=+b.dataset.i;vise(p,Q.s);pips(p)}}return}
 if(p)return;
 if(e==='pause'){if(S.zone){if(y){S.sel.opt=(S.sel.opt+y+5)%5;vise(0,S.sel.opt+3)}else change('o'+S.sel.opt,x)}else if(y){S.sel.pause=(S.sel.pause+y+3)%3;vise(0,S.sel.pause)}else if(x>0){S.sel.pause=1;S.zone=1;rendre()}return}
 if(!(e in S.sel))return;const n={titre:3,partie:5,podium:3}[e],hz=(e==='partie'&&S.d==='D')||e==='podium'||(e==='titre'&&S.d==='D');
 const nav=hz?x||(e==='partie'?0:y):y,vl=e==='partie'?(hz?-y:x):0;if(nav){S.sel[e]=(S.sel[e]+nav+n)%n;vise(0,S.sel[e])}else if(vl&&S.sel.partie<4)change(String(S.sel.partie),vl)}
function pips(p){quartierSansAnim(p)}function quartierSansAnim(p){const Q=S.cartes[p];ly.querySelectorAll(`[data-q="${p}"] .po`).forEach(f=>{const i=+f.dataset.i,b=PORT[i];f.querySelectorAll('.pp i').forEach((x,k)=>x.className=k<b[3]?'x':k===b[3]&&i===Q.s?'new':'')})}
function hit(el,fn){if(!el)return fn();el.classList.add('hit');setTimeout(()=>{el.classList.remove('hit');fn(el)},calme?0:{A:140,D:180}[S.d]*lent)}
function menu(){if(!occupe){S.intro=0;rendre(centre(null))}}
function ok(p,forme){if(occupe)return;if(S.intro)return menu();const e=SC[S.e];
 if(e==='lobby'){let q=p;if(forme==='clavier'){q=S.lobby.findIndex(x=>x<2);if(q<0)return aller(2)}S.lobby[q]=S.lobby[q]===2?1:S.lobby[q]+1;return rendre()}
 if(e==='arme'||e==='cartes'){const Q=S[e][p],f=items(p).find(f=>f.classList.contains('on'));if(Q.st==='fait')return;
  return hit(f,()=>{if(e==='arme')Q.st='fait';else if(Q.st==='choix'){const g=CARTES[p][Q.i][2];if(g==='À poser'){Q.st='pose';Q.s=2}else{Q.st='fait';Q.s=null}}else Q.st='fait';quartier(p)})}
 if(e==='combat')return lance(p,S.tour=((S.tour??-1)+1)%4);if(e==='planche')return aller(0);if(p)return;
 const f=ly.querySelector('.f.on');if(!f)return;const a=f.dataset.a;if(!a){if(f.dataset.v!=null)change(f.dataset.v,1);else hit(f,()=>{});return}
 hit(f,()=>{if(a==='opt'){S.zone=1;rendre()}else{if(a==='go3'){const n=neuf();S.arme=n.arme;S.cartes=n.cartes}if(a==='go6')S.sel.pause=1;aller(+a.slice(2),f)}})}
function retour(p){if(occupe)return;const e=SC[S.e];if(e==='cartes'&&S.cartes[p].st!=='choix'){S.cartes[p]={i:S.cartes[p].i,st:'choix'};return quartier(p)}if(e==='arme'&&S.arme[p].st==='fait'){S.arme[p].st='choix';return quartier(p)}
 if(p)return;if(e==='pause'){if(S.zone){S.zone=0;return rendre()}return aller(5)}if(S.e)aller({lobby:0,partie:1,arme:2,cartes:3,combat:4,podium:5,planche:0}[e])}
// à l'étape « Sur quoi ? », le bouton de l'action choisit l'action
function direct(p,k){const Q=S.cartes[p];if(SC[S.e]!=='cartes'||Q.st!=='pose')return 0;const i=PORT.findIndex(b=>b[0]===k);if(i<0)return 0;if(PORT[i][3]>=PORT[i][4])return 1;Q.s=i;vise(p,i);ok(p);return 1}
function lance(p,j){if(S.cd[p][j]<=0){S.cd[p][j]=1;majcd()}else pas(p,j)}
// appui refusé : l'icône du sort et ses secondes, 0,6 s au-dessus du perso
function pas(p,j){const q=ly.querySelector(`[data-pop="${p}"]`);if(!q)return;const n=MAINS[p][j];q.innerHTML=`<span style="${elv(SORTS[n][1])}">${ico(n,52)}<b>${Math.ceil(S.cd[p][j]*DUR[j])}</b></span>`;q.classList.remove('vu');void q.offsetWidth;q.classList.add('vu');clearTimeout(q._t);q._t=setTimeout(()=>q.classList.remove('vu'),600*lent)}
const DUR=[2.2,.9,5,8];
function majcd(){ly.querySelectorAll('[data-cd]').forEach(x=>{const[p,j]=x.dataset.cd.split('-'),k=S.cd[p][j];x.style.setProperty('--k',k);x.classList.toggle('off',k>0);const q=x.querySelector('q');if(q){const s=Math.ceil(k*DUR[j]);if(q.textContent!=s)q.textContent=s||''}})}
// magie peinte : 12 images par seconde
let im=0;function peindre(force){const vis=ly.querySelectorAll('.on>.fx,.ly>.fx,.ga1>.fx');const L=force?vis:vis;L.forEach(x=>{const e=x.dataset.el==='menu'?S.el:x.dataset.el;x.innerHTML=feuSVG(+x.dataset.w,+x.dataset.h,e,+x.dataset.s,calme?3:im)});if(S.d==='C')ly.querySelectorAll(':scope>.fx').forEach(x=>x.innerHTML=feuSVG(+x.dataset.w,+x.dataset.h,S.el,+x.dataset.s,calme?3:im))}
let demo=0;setInterval(()=>{if(calme||document.hidden)return;im++;if(S.d==='C')peindre();if(SC[S.e]==='combat'){S.cd.forEach((c,p)=>c.forEach((k,j)=>{c[j]=Math.max(0,k-1/12/DUR[j]);if(!k&&p&&Math.random()<.02)c[j]=1}));if(im%36===0){const p=1+im/36%3,j=S.cd[p].findIndex(k=>k>0);if(j>=0)pas(p,j)}majcd()}
 if(SC[S.e]==='planche'&&im%4===0){const f=ly.querySelector('.demo .f'),t=$('demo-t');if(!f)return;const k=demo++%12;if(k===0){f.classList.remove('on','hit');f.parentNode.classList.remove('entre');void f.offsetWidth;f.parentNode.classList.add('entre');f.parentNode.dataset.d=S.d;t.textContent='1. Ouverture'}if(k===4){f.classList.add('on');t.textContent='2. Sélection'}if(k===8){f.classList.add('hit');t.textContent='3. Validation'}}},83);
// clavier
addEventListener('keydown',e=>{if(/TEXTAREA|INPUT/.test(e.target.tagName))return;if(e.target.closest?.('.page')&&/^(Enter| )$/.test(e.key))return;const k=e.key.toLowerCase(),A={arrowleft:[-1,0],arrowright:[1,0],arrowup:[0,-1],arrowdown:[0,1]}[k];if(e.ctrlKey||e.metaKey||e.altKey)return;let u=1;
 if(A)bouge(0,...A);else if(k==='enter')ok(0,'clavier');else if(k==='escape'||k==='backspace')retour(0);else if('12'.includes(k)&&k)direction('DA'[k-1]);else if(k==='pagedown'||k==='n')aller(S.e+1);else if(k==='pageup'||k==='p')aller(S.e-1);else u=0;if(u)e.preventDefault()});
// manettes : la manette 1 joue Rouge, la 2 Bleu, etc.
const G={};const BT=['croix','rond','carre','tri','l1','r1','l2','r2','sel','start','','','haut','bas','gauche','droite'];
function manettes(now){let gp=[];try{gp=[...navigator.getGamepads()].filter(Boolean)}catch(e){}
 gp.slice(0,4).forEach((g,p)=>{const o=G[g.index]??={};const xb=/xbox|xinput|045e/i.test(g.id);if(!o.vu){o.vu=1;$('mn').textContent=`Manette ${p+1} branchée : ${PL[p].n}`;if(!p&&!S.padfixe){PAD=xb?'xb':'ps';rendre()}}
  const b=n=>g.buttons[n]?.pressed||(g.buttons[n]?.value>.5),bas=n=>{const v=b(n),r=v&&!o['b'+n];o['b'+n]=v;return r},dir=(k,v)=>{if(!v){o[k]=0;return 0}if(!o[k]){o[k]=now+340;return 1}if(now>o[k]){o[k]=now+120;return 1}return 0};
  const x=g.axes[0]||0,y=g.axes[1]||0,h=Math.abs(x)>Math.abs(y);if(dir('g',b(14)||h&&x<-.55))bouge(p,-1,0);if(dir('d',b(15)||h&&x>.55))bouge(p,1,0);if(dir('h',b(12)||!h&&y<-.55))bouge(p,0,-1);if(dir('b',b(13)||!h&&y>.55))bouge(p,0,1);
  const r=g.axes[2]||0;if(dir('rg',r<-.7))aller(S.e-1);if(dir('rd',r>.7))aller(S.e+1);
  for(let n=0;n<10;n++)if(bas(n)){const k=BT[n];if(k==='sel'){direction(S.d==='D'?'A':'D');continue}if(k==='start'){aller(S.e+1);continue}if(direct(p,k))continue;if(S.e===5&&/^[lr]/.test(k)){lance(p,['l2','l1','r2','r1'].indexOf(k));continue}if(k==='croix')ok(p);if(k==='rond'||(k==='tri'&&S.e===4))retour(p)}});requestAnimationFrame(manettes)}requestAnimationFrame(manettes);
// souris, pour ceux qui n'ont pas de manette sous la main
st.addEventListener('click',e=>{if(S.intro)return menu();const f=e.target.closest('.f'),s=e.target.closest('.sl');if(s&&SC[S.e]==='lobby'){const i=[...ly.querySelectorAll('.sl')].indexOf(s);return ok(i)}if(!f||f.classList.contains('non')||SC[S.e]==='planche')return;const p=+f.dataset.p,i=+f.dataset.i,k=SC[S.e];if(k==='arme'||k==='cartes'){const Q=S[k][p];if(Q.st==='fait')return;if(Q.st==='pose')Q.s=i;else Q.i=i}else if(k==='pause'){const z=i>2;if(z)S.sel.opt=i-3;else S.sel.pause=i;if(z!==!!S.zone){S.zone=+z;return rendre()}}else S.sel[k]=i;vise(p,i);if(k==='pause'&&S.zone||f.dataset.v!=null)change(f.dataset.v,1);else ok(p)});
// barre de la page
function direction(d){if(occupe)return;S.d=d;rendre(centre(null))}
function onglets(){document.querySelectorAll('[data-dir]').forEach(b=>b.setAttribute('aria-pressed',b.dataset.dir===S.d));document.querySelectorAll('[data-ecr]').forEach(b=>b.setAttribute('aria-pressed',+b.dataset.ecr===S.e));document.querySelectorAll('[data-pad]').forEach(b=>b.setAttribute('aria-pressed',b.dataset.pad===PAD))}
$('dirs').innerHTML=Object.entries(DIR).map(([k,v],i)=>`<button data-dir="${k}">${i+1}. ${v.n}</button>`).join('');$('ecrs').innerHTML=ECR.map((n,i)=>`<button data-ecr="${i}">${n}</button>`).join('');
document.addEventListener('click',e=>{const b=e.target.closest('.page button');if(!b)return;const D=b.dataset;if(D.dir)direction(D.dir);if(D.ecr)aller(+D.ecr);if(D.pad){PAD=D.pad;S.padfixe=1;rendre()}if(b.id==='dal'){const v=st.classList.toggle('dal');b.setAttribute('aria-pressed',v)}if(b.id==='len'){lent=lent===1?5:1;b.setAttribute('aria-pressed',lent>1);vars()}if(b.id==='ple'){$('cadre').requestFullscreen?.().catch(()=>{})}if(b.id==='rej')rendre(centre(null));if(b.id==='log'){tl=0;pose_=0;S.e=0;S.intro=1;rendre()}if(D.v)choisir(b.closest('[data-id]').dataset.id,D.v);if(b.closest('.outils'))b.blur()});
const taille=()=>{const c=$('cadre'),w=c.clientWidth,h=c.clientHeight,k=Math.min(w/1920,h/1080);st.style.transform=`translate(${(w-1920*k)/2}px,${(h-1080*k)/2}px) scale(${k})`};new ResizeObserver(taille).observe($('cadre'));
// choix, gardés en ligne (base de la page) et sur l'appareil
const esc=s=>String(s??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));let ch={},db=null;const touche=new Set(),file={};try{ch=JSON.parse(localStorage.getItem('ui-respell')||'{}')}catch(e){}
$('choix').innerHTML=Object.entries(DIR).map(([k,v])=>`<article data-id="${k}"><h2>${v.n}</h2><p>${v.p}</p><p>${AVIS[k]}</p><div class="act"><button data-v="oui">Je prends</button><button data-v="presque">Presque</button><button data-v="non">Non</button></div><label for="n-${k}">Ta note</label><textarea id="n-${k}" rows="2" placeholder="Ce que tu gardes, ce que tu changes"></textarea></article>`).join('');
const montre=()=>document.querySelectorAll('#choix [data-id]').forEach(a=>{const c=ch[a.dataset.id]||{};a.querySelectorAll('[data-v]').forEach(b=>b.setAttribute('aria-pressed',b.dataset.v===c.c));const t=a.querySelector('textarea');if(document.activeElement!==t)t.value=c.note||''});
const dit=s=>$('etat').textContent=s;
function garder(id){touche.add(id);try{localStorage.setItem('ui-respell',JSON.stringify(ch))}catch(e){}if(!db){dit('Gardé sur cet appareil. Dis-moi aussi ton choix dans la conversation.');return}file[id]=(file[id]||Promise.resolve()).then(()=>db.doc('choix/'+id).set({ref:id,choix:ch[id].c||'',note:ch[id].note||'',at:Date.now()})).then(()=>dit('Enregistré.')).catch(()=>dit('Pas enregistré en ligne. Dis-le-moi dans la conversation.'))}
function choisir(id,v){const c=ch[id]??={};c.c=c.c===v?'':v;montre();garder(id)}
let tm={};$('choix').addEventListener('input',e=>{const id=e.target.closest('[data-id]').dataset.id;(ch[id]??={}).note=e.target.value;clearTimeout(tm[id]);tm[id]=setTimeout(()=>garder(id),600)});
(async()=>{try{db=window.claude&&await window.claude.use('db')}catch(e){}if(!db)return;try{const q=await db.collection('choix').get();for(const d of q.docs){const v=d.data();if(v?.ref in DIR&&!touche.has(v.ref))ch[v.ref]={c:v.choix||'',note:v.note||''}}montre();touche.forEach(garder)}catch(e){}})();
{const q=new URLSearchParams(location.search);if(q.get('d'))S.d=q.get('d');if(q.get('e'))S.e=+q.get('e');if(q.get('nu'))document.body.classList.add('nu');if(S.e||q.get('nu')&&!q.get('intro')){S.intro=0;pose_=1;tl=2.4;if(S.e)vu_=0}if(q.get('t')){tl=+q.get('t');fige=1}const m=location.hash.match(/^#([ABC])-?(\d)?$/);if(m){S.d=m[1];if(m[2]&&(S.e=+m[2]-1)){S.intro=0;pose_=1;tl=2.4}}}
montre();rendre();taille();
