// node src/anim-logo.mjs : reprend l'animation validée du logo (docs/art/identite/src) sans son fond ni son invite, écrit ../logo-anim.js
import {readFile,writeFile} from 'node:fs/promises';
const I=new URL('../../identite/src/',import.meta.url),lit=f=>readFile(new URL(f,I),'utf8').then(s=>s.replace(/\r/g,'')).then(s=>s.replace(/\r/g,''));
const L=await lit('logo.js');let a=await lit('anim.js');
const i=a.indexOf('function dessine('),tete=a.slice(0,i),corps=a.slice(i);
const h=corps.indexOf('// horloge du choc'),f=corps.indexOf('c.save();c.translate(sx*.6'),m=corps.indexOf('// le mot'),fin=corps.indexOf('// invite');
let mot=corps.slice(h,f)+corps.slice(m,fin);
for(const [x,y] of [['S=1560/','S=o.w/'],['c.translate(L/2+sx-(1-e)*1750,H-210+sy)','c.translate(o.x+sx*o.w/1560-(1-e)*1750,o.y+sy*o.w/1560)']]){if(!mot.includes(x))throw Error('anim.js a changé : '+x);mot=mot.replace(x,y)}
await writeFile(new URL('../logo-anim.js',import.meta.url),`// Écrit par src/anim-logo.mjs, ne pas modifier à la main. ANIM.mot(ctx, t, {x milieu, y pied, w largeur, calme}) ; ANIM.el(t) = élément du moment.
const ANIM=(()=>{
${L.trim()}
${tete.trim()}
function mot(c,t,o){const calme=o.calme;
  ${mot.trim()}
}
return{mot,el:t=>ORDRE[Math.max(0,Math.floor((t-COUPE-GEL)/PAS))%3]}})();
`);
