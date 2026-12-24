#!/bin/bash
# planches.sh <images> <sortie> [map de la vidéo, rue par défaut] : planches et vidéo muette des effets de combat, à partir des images de CombatFxTests (FX_VIDEO=<images>).
# Demande ffmpeg. Images 1920x1080, 60 par seconde de jeu ; chaque planche se lit de gauche à droite.
set -e
I=$1; O=$2; T=$(mktemp -d); trap 'rm -rf "$T"' EXIT; mkdir -p "$O"

# strip <map/scène> <1re image> <pas> <sortie.png> : 6 images, cadre 640x440 au centre (la chute sort de ce cadre : cadre large)
strip() {
  local c=640:440:640:300; [[ $1 = *chute* ]] && c=1280:880:320:200
  ffmpeg -v error -y -start_number "$2" -i "$I/$1/%03d.jpg" -vf "select='not(mod(n,$3))',crop=$c,scale=480:-2:flags=lanczos,tile=6x1" -frames:v 1 -update 1 "$4"
}
# board <sortie> <map> scène:1re:pas ... : une ligne par scène
board() {
  local out=$1 m=$2 n=0 a=(); shift 2
  for x in "$@"; do
    IFS=: read -r s f p <<< "$x"; [ -d "$I/$m/$s" ] || continue
    strip "$m/$s" "$f" "$p" "$T/$n.png"; a+=(-i "$T/$n.png"); n=$((n + 1))
  done
  [ $n -gt 0 ] || return 0
  if [ $n = 1 ]; then ffmpeg -v error -y "${a[@]}" -q:v 3 "$O/$out-$m.jpg"; else ffmpeg -v error -y "${a[@]}" -filter_complex "vstack=$n" -q:v 3 "$O/$out-$m.jpg"; fi
}

for m in $(ls "$I"); do
  board coups $m 01-epee-legere:6:3 02-epee-lourde:20:4 03-dague:4:3 04-lance:12:3 08-coup-profondeur:6:3
  board tirs $m 05-arc:0:4 06-arbalete:6:4 07-disque:14:6
  board mort $m 09-mort:4:3 09-mort:24:8 10-mort-lourde:18:4
  board parade-dash-chute $m 11-parade:2:3 12-dash:1:5 13-pas:4:6 14-chute:6:4
  board melee $m 15-melee-a-quatre/0:3:4 15-melee-a-quatre/1:3:4 15-melee-a-quatre/2:3:4 15-melee-a-quatre/3:3:4
  board flashs-reduits $m 16-flashs-reduits:20:4
done

# Vidéo : toutes les scènes à la suite, à demi-vitesse, sans piste son
: > "$T/list.txt"; n=0
for m in ${3:-rue}; do
  for s in $(cd "$I/$m" && find . -name '000.jpg' | sort); do
    d=$(dirname "$s"); c=1280:720:320:150; [[ $d = *chute* ]] && c=1920:1080:0:0
    ffmpeg -v error -y -framerate 30 -i "$I/$m/$d/%03d.jpg" -vf "crop=$c,scale=1280:720,format=yuv420p" -an -c:v libx264 -crf 24 -preset fast "$T/v$n.mp4"
    echo "file 'v$n.mp4'" >> "$T/list.txt"; n=$((n + 1))
  done
done
(cd "$T" && ffmpeg -v error -y -f concat -safe 0 -i list.txt -c copy -an all.mp4) && cp "$T/all.mp4" "$O/effets-de-combat.mp4"
