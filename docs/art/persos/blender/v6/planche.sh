#!/bin/bash
# planche.sh <dossier des images> <sortie.jpg> <préfixe j|c> <colonnes> : une ligne par arme, à partir des images de HeroBoardTests.
# colonnes : par ex. "a-repos b-course0 b-course2 c-coup1 c-coup3 d-coup-course1 d-coup-course3"
D=$1; O=$2; P=$3; shift 3; L=(); N=0
for a in ${ARMES:-0-light 1-heavy 2-dagger 3-spear 4-bow 5-crossbow 6-disc}; do for c in $*; do L+=("$D/$P-$a-$c.png"); done; N=$((N+1)); done
T=$(mktemp -d); i=0; for f in "${L[@]}"; do cp "$f" "$T/$(printf %04d $i).png"; i=$((i+1)); done
C=$(echo $* | wc -w); ffmpeg -y -loglevel error -framerate 1 -i "$T/%04d.png" -vf "crop=${COUPE:-300:300},scale=${TAILLE:-260}:-1,tile=${C}x$N:padding=3" -frames:v 1 -q:v 3 "$O"; rm -r "$T"
