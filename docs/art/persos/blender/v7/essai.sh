#!/bin/bash
# essai.sh <script> <etiquette> <colonnes> <groupe de clips,...> <groupe>... : un Blender par groupe, en parallele, puis les planches j et c
cd "$(dirname "$0")/.."; W=$(cygpath -m $TEMP)/v7; S=$1; E=$2; N=$3; shift 3; rm -rf "$W/$E"; mkdir -p "$W/$E"; i=0
for g in "$@"; do v7/b.sh $S apercu=$W/$E coups=$g cam=${CAM:-j,c} > $W/$E/log$i.txt & i=$((i+1)); done; wait
L=$(echo "$@" | tr ', ' '\n\n' | grep .); for c in $(echo ${CAM:-j,c} | tr , ' '); do v7/planche7.sh $W/$E $W/$E-$c.jpg $c $N ${Z:-240} $L; done
cat $W/$E/log*.txt | grep -E "pire|pointe|Error|error|line|tete" | cut -c1-${LARGE:-330}
