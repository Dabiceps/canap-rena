#!/bin/bash
# bash shots-v2.sh <dossier absolu> : planches de la v2 (base homme / femme, tenues, reliques, recolors)
o=$1;node capture.mjs $o/groupe.png "m=groupe&d=D" $o/jeu.png "m=iso&d=D" $o/silhouettes.png "m=sil&d=D&h=560" $o/recolors.png "m=groupe&d=E" $o/tenues-homme.png "m=groupe&d=F&c=1" $o/tenues-femme.png "m=groupe&d=G&c=3"
