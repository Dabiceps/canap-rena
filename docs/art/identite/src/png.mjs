// node png.mjs : logos/*.svg -> png/ (fond transparent), icônes sur tuile, écrans titre dans planches/ (à passer ensuite en jpg : ffmpeg -i x.png -q:v 3 x.jpg)
import {readFileSync,mkdirSync} from 'node:fs';import {spawnSync} from 'node:child_process';
mkdirSync('../png',{recursive:true});mkdirSync('../planches',{recursive:true});const A=[],B={sursaut:'#2b2352',ardoise:'#1b1a38','pousse-toi':'#10333f'};
// tour 2 : node png.mjs 2 ; sans argument : tour 1
const T2={'mages-fauches':'#1b1a38','sort-de-la':'#10333f','mage-beef':'#2b2352',canaprena:'#23301f'},two=process.argv[2]==='2';
// tour 6 (Respell) : node png.mjs 6
const T6={'respell-lame':'#3d3a78','respell-echo':'#141230','respell-coupe':'#23272f'};
// tour 5 : node png.mjs 5
const T5={respell:'#141230','one-more-spell':'#3d3a78','wand-more-time':'#0f2b26'};
const six=process.argv[2]==='6',T=six?T6:T5;if(six||process.argv[2]==='5'){for(const n of Object.keys(T)){for(const v of['couleur-sombre','couleur-clair','noir','blanc']){const f=`${n}-${v}`,b=readFileSync(`../logos/${f}.svg`,'utf8').match(/viewBox="([^"]+)"/)[1].split(' ');A.push(`tuile.html?f=${f}`,`../png/${f}.t.png`,2000,Math.round(2000*b[3]/b[2]))}
 A.push(`tuile.html?f=${n}-icone-couleur-sombre&b=${encodeURIComponent(T[n])}`,`../png/${n}-icone.png`,512,512);for(const e of six?['titre']:['titre','moment'])A.push(`ecran5.html?n=${n}&e=${e}`,`../planches/${n}-${e}.png`,1920,1080)}}
else if(two)for(const n of Object.keys(T2)){for(const v of['couleur-sombre','couleur-clair','noir','blanc']){const f=`${n}-${v}`,b=readFileSync(`../logos/${f}.svg`,'utf8').match(/viewBox="([^"]+)"/)[1].split(' ');A.push(`tuile.html?f=${f}`,`../png/${f}.t.png`,2000,Math.round(2000*b[3]/b[2]))}
 A.push(`tuile.html?f=${n}-icone-couleur-sombre&b=${encodeURIComponent(T2[n])}`,`../png/${n}-icone.png`,512,512,`ecran.html?n=${n}`,`../planches/${n}-ecran.png`,1920,1080)}
else for(const n of Object.keys(B))for(const k of[1,2]){
 for(const v of['couleur-sombre','couleur-clair','noir','blanc']){const f=`${n}-${k}-${v}`,b=readFileSync(`../logos/${f}.svg`,'utf8').match(/viewBox="([^"]+)"/)[1].split(' ');A.push(`tuile.html?f=${f}`,`../png/${f}.t.png`,2000,Math.round(2000*b[3]/b[2]))}
 A.push(`tuile.html?f=${n}-${k}-icone-couleur-sombre&b=${encodeURIComponent(B[n])}`,`../png/${n}-${k}-icone.png`,512,512);
 A.push(`ecran.html?n=${n}&k=${k}`,`../planches/${n}-${k}-ecran.png`,1920,1080)}
process.exit(spawnSync('node',['capture.mjs',...A.map(String)],{stdio:'inherit'}).status);
