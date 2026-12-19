# bash shots-v3.sh <dossier absolu> "<maps>" "<vues>" : PNG, à convertir en JPG. Vues : avant proche apres sorts blocs
O=$1;M=${2:-barrage dragon rue main ruche epave carriere};N=${3:-avant proche apres sorts}
one(){ a=();for v in $N;do a+=("$O/$1-$v.png" "page=monde&d=$1&m=$v");done;node capture.mjs "${a[@]}";}
i=0;for d in $M;do one $d & i=$((i+1));[ $((i%4)) = 0 ]&&wait;done;wait
