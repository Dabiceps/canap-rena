#!/bin/bash
# bash tout.sh : refait toutes les boucles et planches dans ../planches
cd "$(dirname "$0")";o="$(cd ../planches && pwd -W)"
for d in A B C;do node -e '
const[o,d]=process.argv.slice(1),X=["proj","expl","trail","sword","dash"],J=[];
for(const x of X)J.push({o:`${o}/${d}-${x}.mp4`,q:`m=clip&d=${d}&x=${x}&w=720&h=460`},{o:`${o}/${d}-${x}.jpg`,q:`m=clip&d=${d}&x=${x}&w=640&h=420`,t:[.14,.36,.54,.74]});
for(const x of["proj","expl"])J.push({o:`${o}/${d}-elements-${x}.mp4`,q:`m=el&d=${d}&x=${x}&w=1120&h=640`});
J.push({o:`${o}/${d}-combat.mp4`,q:`m=combat&d=${d}&w=1280&h=720`},{o:`${o}/${d}-combat.jpg`,q:`m=combat&d=${d}&w=1600&h=900`,t:[.4]},{o:`${o}/${d}-combat-ombre.jpg`,q:`m=combat&d=${d}&o=1&w=1600&h=900`,t:[.4]},{o:`${o}/${d}-combat-gris.jpg`,q:`m=combat&d=${d}&w=1600&h=900`,t:[.4],g:1});
require("fs").writeFileSync(`${o}/t${d}.json`,JSON.stringify(J))' "$o" $d;node capture.mjs "$o/t$d.json" & done;wait;rm -f "$o"/t?.json
