#!/bin/bash
# bash shots.sh <dossier absolu> [A B C] : 4 planches par direction
o=$1;shift;cd "$(dirname "$0")";a=();for d in ${@:-A B C};do a+=($o/$d-jeu.png "m=jeu&d=$d" $o/$d-chute.png "m=chute&d=$d" $o/$d-matieres.png "m=matieres&d=$d" $o/$d-gris.png "m=matieres&d=$d&g=1");done;node capture.mjs "${a[@]}"
