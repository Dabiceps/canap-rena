// Formes propres à chaque direction, dessinées en SVG. Aucune image externe.
const INK='#1B1528',BONE='#F4EFE6',ST=['#E6EDF4','#BFCCDA','#8FA1B6'];
const px=(x,y,w,h)=>`left:${x}px;top:${y}px;${w?`width:${w}px;`:''}${h?`height:${h}px;`:''}`;
const svg=(w,h,s,c='')=>`<svg class="${c}" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}" aria-hidden="true">${s}</svg>`;
const ico=(n,s=64,c='')=>IC[n]?`<svg class="ico ${c}" width="${s}" height="${s}" viewBox="-3 -5 70 72" aria-hidden="true">${IC[n]}</svg>`:'';
const elv=e=>EL[e].map((c,i)=>`--e${i}:${c}`).join(';');
const mark=p=>`<i class="mk" style="--c:${PL[p].c}">${p+1}</i>`;

// touches : PlayStation, Xbox, clavier
const KEY={ps:{croix:'<path d="M9 9L23 23M23 9L9 23"/>',rond:'<circle cx="16" cy="16" r="8.5"/>',carre:'<path d="M8.5 8.5H23.5V23.5H8.5Z"/>',tri:'<path d="M16 7L25 23H7Z"/>',l1:'L1',r1:'R1',l2:'L2',r2:'R2',start:'<path d="M9 11H23M9 16H23M9 21H23"/>'},xb:{croix:'A',rond:'B',carre:'X',tri:'Y',l1:'LB',r1:'RB',l2:'LT',r2:'RT',start:'<path d="M9 11H23M9 16H23M9 21H23"/>'},kb:{croix:'Entrée',rond:'Échap',carre:'Clic',tri:'R',l1:'C. droit',r1:'A',l2:'E',r2:'R',start:'Tab'}};
let PAD='ps';
const key=(k,t=PAD)=>{const v=KEY[t][k],g=v[0]==='<';return`<i class="key ${t} ${/^[lr]\d/.test(k)?'ga':''} ${g?'':'tt'}" data-k="${k}">${g?`<svg viewBox="0 0 32 32" aria-hidden="true">${v}</svg>`:v}</i>`};

// A. la lame : silhouette de la vraie épée légère (dos droit, encoche au tiers, pointe coupée)
function lame(w,h,o={}){const n=w*.3,t=Math.min(h*(o.t||1.5),w*.4),y=3,b=h-3,out=`M0 ${y}H${n}L${n+10} ${y+9}L${n+34} ${y}H${w-t}L${w-3} ${h*.74}Q${w-t*.45} ${b} ${w-t*1.1} ${b}H0Z`;
 return svg(w,h,`<path d="${out}" fill="${o.f||ST[0]}"/><path d="M0 ${h*.72}H${w-t*.72}L${w-3} ${h*.74}Q${w-t*.45} ${b} ${w-t*1.1} ${b}H0Z" fill="${o.g||ST[1]}"/><path d="${out}" fill="none" stroke="${INK}" stroke-width="5" stroke-linejoin="miter"/>`,'lm')}
function garde(h,p,man=1){const H=h+36,c=PL[p].c,m=H/2,x=man?92:4,W=x+44;let s='';
 if(man){s+=`<circle cx="15" cy="${m}" r="10" fill="none" stroke="${INK}" stroke-width="12"/><circle cx="15" cy="${m}" r="10" fill="none" stroke="${ST[2]}" stroke-width="6"/><path d="M25 ${m-10}H96V${m+10}H25Z" fill="#4C2B31" stroke="${INK}" stroke-width="5"/>`;for(let i=0;i<4;i++)s+=`<path d="M${33+i*16} ${m+9}L${41+i*16} ${m-9}" stroke="${c}" stroke-width="6"/>`}
 s+=`<path d="M${x} 6H${x+30}L${x+41} 17V${H-22}L${x+28} ${H-3}H${x+12}L${x+16} ${H-18}H${x}Z" fill="${ST[1]}" stroke="${INK}" stroke-width="5"/><path d="M${x+9} 19H${x+30}V${H-29}H${x+9}Z" fill="${c}" stroke="${INK}" stroke-width="4"/>`;
 return svg(W,H,s,'gd')}
// lame debout : la carte. La garde du joueur passe dessous quand il la vise
function debout(w,h,on){const k=58,f=on?ST[0]:'#2B2A3A',g=on?ST[1]:'#232232',out=`M3 ${k}L${w*.62} 3L${w-3} ${k*.8}V${h*.5}L${w-12} ${h*.5+9}L${w-3} ${h*.5+30}V${h}H3Z`;return svg(w,h,`<path d="${out}" fill="${f}"/><path d="M3 ${k}L${w*.62} 3L${w*.56} ${k*.62}L17 ${k+8}V${h}H3Z" fill="${g}"/><path d="${out}" fill="none" stroke="${INK}" stroke-width="5"/>`,on?'pa on1':'pa off1')}
function gardeH(w,p){const c=PL[p].c;return svg(w,44,`<path d="M4 6H${w-4}V22L${w-18} 32H${w-34}L${w-28} 40H${w-54}L${w-62} 32H16L4 22Z" fill="${ST[1]}" stroke="${INK}" stroke-width="5"/><path d="M22 12H${w-24}V25H22Z" fill="${c}" stroke="${INK}" stroke-width="4"/>`,'gh')}

// B. l'anneau au sol, vu de la caméra du jeu. Autant de coupures dans le blanc que le numéro du joueur
function anneau(w,o={}){const k=o.k||.42,h=w*k,sw=o.sw||Math.max(5,w*.022),p=o.p??0,c=o.c||PL[p].c,x=w/2,y=h/2,rx=w/2-sw*1.6,ry=h/2-sw*1.6,n=p+1,g=o.g===0?0:3.2,e=(r,q,a)=>`<ellipse cx="${x}" cy="${y}" rx="${r}" ry="${q}" ${a}/>`,dash=g?`pathLength="100" stroke-dasharray="${100/n-g} ${g}" stroke-dashoffset="${-25-g/2}"`:'';
 return o.vide?svg(w,h,e(rx,ry,`fill="rgba(16,13,28,.34)" stroke="${BONE}" stroke-opacity=".6" stroke-width="${Math.max(3,sw*.45)}"`),'an vide')
 :svg(w,h,e(rx,ry,`fill="${c}" fill-opacity="${o.fo??.5}" stroke="${INK}" stroke-width="${sw*2.6}"`)+e(rx-sw*1.5,ry-sw*1.5*(k<1?.8:1),`fill="none" stroke="${c}" stroke-width="${sw*2.2}"`)+e(rx,ry,`fill="none" stroke="#fff" stroke-width="${sw*1.3}" ${dash}`),'an pln')}
const arc=(s,pct,c,sw=7)=>svg(s,s,`<circle cx="${s/2}" cy="${s/2}" r="${s/2-sw}" fill="none" stroke="rgba(16,13,28,.72)" stroke-width="${sw*1.7}"/><circle cx="${s/2}" cy="${s/2}" r="${s/2-sw}" fill="none" stroke="${c}" stroke-width="${sw}" pathLength="100" stroke-dasharray="${pct} 100" transform="rotate(-90 ${s/2} ${s/2})"/>`,'arc');

// C. la magie peinte : formes pointues, 4 tons nets, 12 images par seconde. t en images
const ps=(i,s)=>{const x=Math.sin(i*127.1+s*311.7)*43758.5453;return x-Math.floor(x)};
function langues(w,h,el,s,t,k,plus){const n=Math.max(3,Math.round(w/(el==='glace'?44:el==='foudre'?40:52))),d=w/n;let q=`M0 ${h}`;
 for(let i=0;i<n;i++){const r=ps(i,s),f=el==='glace'?.92+.08*Math.sin(t*.35+i):.62+.38*Math.sin(t*(.55+.35*r)+i*2.1),e=.55+.45*Math.sin(Math.PI*(i+.5)/n),H=h*(.35+.65*r)*f*e*k,x0=i*d,x1=x0+d,top=h-H;
  if(el==='glace'){const a=x0+d*(.3+.4*r)+(r-.5)*16;q+=`L${x0+d*.12} ${h-H*.42}L${a} ${top}L${x1-d*.1} ${h-H*.3}`}
  else if(el==='foudre'){const j=ps(i+Math.floor(t/2),s+3)*d*.5;q+=`L${x0+d*.2} ${h-H*.3}L${x0+d*.1+j} ${h-H*.45}L${x0+d*.45+j} ${top}L${x0+d*.42+j*.6} ${h-H*.5}L${x0+d*.8} ${h-H*.36}`}
  else if(el==='pure'){const a=x1+d*.35;q+=`C${x0+d*.1} ${h-H*.7} ${x0+d*.6} ${top-4} ${a} ${top+H*.12}C${x1-d*.1} ${top+H*.2} ${x1-d*.25} ${h-H*.35} ${x1} ${h-H*.16}`}
  else{const l=(.35+.3*Math.sin(t*.4+i))*d,a=x0+d*.45+l*.6;q+=`C${x0-d*.12} ${h-H*.45} ${x0+d*.42} ${h-H*.55} ${a} ${top}C${a+d*.05} ${h-H*.5} ${x1+d*.12} ${h-H*.42} ${x1} ${h-H*.12}`}}
 return q+`L${w} ${h}${plus?`V${h+plus}H0`:''}Z`}
function feuSVG(w,h,el,s,t){const E=EL[el];return`<path d="${langues(w,h,el,s,t,1,0)}" fill="${E[3]}" stroke="${INK}" stroke-width="7" stroke-linejoin="round" paint-order="stroke"/><path d="${langues(w,h,el,s+.7,t+1,.72,0)}" fill="${E[2]}"/><path d="${langues(w,h,el,s+1.9,t+2,.44,0)}" fill="${E[1]}"/><path d="${langues(w,h,el,s+2.6,t+3,.2,0)}" fill="${E[0]}"/>`}
const fx=(w,h,el='menu',s=1,st='')=>`<svg class="fx" style="${st}" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}" data-w="${w}" data-h="${h}" data-el="${el}" data-s="${s}" aria-hidden="true"></svg>`;
// plaque d'encre coupée à la main
const plaque=(w,h,c=INK,st='#0E0A18')=>svg(w,h,`<path d="M4 9L${w*.44} 4L${w-5} 7L${w-9} ${h*.55}L${w-4} ${h-8}L${w*.38} ${h-3}L9 ${h-6}L5 ${h*.4}Z" fill="${c}" stroke="${st}" stroke-width="3" stroke-linejoin="round"/>`,'pq');
