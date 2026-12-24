#!/bin/bash
# planche7.sh <dossier> <sortie> <camera> <colonnes> <taille> <clip>... : une ligne par clip, une colonne par image
D=$1; O=$2; C=$3; N=$4; Z=$5; shift 5; A=(); k=0; T=$(mktemp -d)
for n in "$@"; do i=0; for f in $(ls "$D/${n}_$C"[0-9][0-9][0-9].png | head -$N); do cp "$f" "$T/$(printf %04d $((k*N+i))).png"; i=$((i+1)); done; while [ $i -lt $N ]; do ffmpeg -y -loglevel error -f lavfi -i color=black:s=300x300 -frames:v 1 "$T/$(printf %04d $((k*N+i))).png"; i=$((i+1)); done; k=$((k+1)); done
ffmpeg -y -loglevel error -framerate 1 -i "$T/%04d.png" -vf "scale=$Z:-1,tile=${N}x$k" -frames:v 1 -q:v 3 "$O"; rm -r "$T"
