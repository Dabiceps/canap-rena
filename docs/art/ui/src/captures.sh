#!/bin/bash
# bash captures.sh <dossier> [A B C] : les 9 écrans de chaque direction en 1920 x 1080
cd "$(dirname "$0")/..";o=$1;shift;for d in ${@:-A B C};do a=();for e in 0 1 2 3 4 5 6 7 8;do a+=("index.html?nu=1&d=$d&e=$e" "$o/$d$((e+1)).png" 1920 1080);done;node ../identite/src/capture.mjs "${a[@]}" & done;wait
