#!/bin/bash
# bash tout.sh : refait toutes les boucles et planches v2 dans ../planches2
cd "$(dirname "$0")";o="$(cd ../planches2 && pwd -W)"
for e in fire ice shock air;do node -e '
const[o,e]=process.argv.slice(1),J=[];
for(const x of["expl","proj","trail","sword","dash"]){const s=x==="expl"?"w=1280&h=680":"w=800&h=500";J.push({o:`${o}/${e}-${x}.mp4`,q:`m=clip&e=${e}&x=${x}&${s}`},{o:`${o}/${e}-${x}.jpg`,q:`m=clip&e=${e}&x=${x}&w=640&h=400`,t:[.16,.34,.52,.74]})}
const c={fire:["combat.mp4","w=1280&h=720"],ice:["combat.jpg","w=1600&h=900"],shock:["combat-ombre.jpg","w=1600&h=900&o=1"],air:["combat-gris.jpg","w=1600&h=900"]}[e];
J.push({o:`${o}/${c[0]}`,q:`m=combat&${c[1]}`,...(e==="fire"?{}:{t:[.37]}),g:e==="air"?1:0});
require("fs").writeFileSync(`${o}/t${e}.json`,JSON.stringify(J))' "$o" $e;node capture.mjs "$o/t$e.json" & done;wait;rm -f "$o"/t*.json
