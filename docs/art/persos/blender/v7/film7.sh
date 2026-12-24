#!/bin/bash
# film7.sh <dossier d'images> <sortie.mp4> <clip>... : vue du jeu a cote du profil ; la suite deux fois a vitesse reelle, puis une fois cinq fois plus lente. Muet.
D=$1; O=$2; shift 2; T=$(mktemp -d); k=0; S=()
for n in "$@"; do for f in $(ls $D/${n}_j[0-9]*.png | sed '$d'); do S+=("$f"); done; done
add() { ffmpeg -y -loglevel error -i "$1" -i "${1/_j/_c}" -filter_complex hstack "$T/p$k.png"; }
for f in "${S[@]}"; do add "$f" & [ $((k%12)) = 11 ] && wait; k=$((k+1)); done; wait; i=0; N=$k; m() { cp "$T/p$1.png" "$T/v$(printf %05d $i).png"; i=$((i+1)); }
for r in 1 2; do for ((j=0;j<N;j++)); do m $j; done; for ((q=0;q<18;q++)); do m $((N-1)); done; done; for ((j=0;j<N;j++)); do for q in 1 2 3 4 5; do m $j; done; done
ffmpeg -y -loglevel error -framerate 60 -i "$T/v%05d.png" -vf "scale=960:-2" -pix_fmt yuv420p -crf 20 -an "$O"; rm -r $T
