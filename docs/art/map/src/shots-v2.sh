# bash shots-v2.sh <dossier absolu> [dragon barrage rue main] : 4 vues par map (avant, après, blocs, gris)
O=$1;shift;M=${@:-dragon barrage rue main}
for d in $M;do (node capture.mjs $O/$d-avant.png "page=monde&d=$d" $O/$d-apres.png "page=monde&d=$d&m=apres" $O/$d-blocs.png "page=monde&d=$d&m=blocs" $O/$d-gris.png "page=monde&d=$d&g=1")& done;wait
