#!/bin/bash
# unity.sh <dossier> <EditMode|PlayMode|Heros> [filtre] : Unity en batch, son coupé, derrière le verrou partagé.
# « Heros » lance le menu CanapRena/Build hero character. HERO_BOARD, HERO_VIDEO, KIT_CAPTURE... passent par l'environnement.
D=$1; M=$2; F=$3; mkdir -p "$D"; V="C:/Users/alexa/AppData/Local/Temp/respell-unity.lock"
until mkdir "$V" 2>/dev/null; do sleep 3; done
trap 'rmdir "$V"' EXIT
U="/c/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe"; P="$(pwd -W)/game"; date +%T
if [ "$M" = Heros ]; then
  "$U" -batchmode -mute -quit -projectPath "$P" -executeMethod CanapRena.EditorTools.ProjectSetupHero.Create -logFile "$D/heros.log"; r=$?
  grep -E "error CS|\[Hero\]|Exception" "$D/heros.log" | sort -u | head -40; date +%T; echo "sortie $r"; exit $r
fi
"$U" -batchmode -mute -projectPath "$P" -runTests -testPlatform $M ${F:+-testFilter "$F"} -testResults "$D/$M.xml" -logFile "$D/$M.log"; r=$?
grep -E "error CS|\[Hero|\[Weapon|\[KitVideo|\[Perf" "$D/$M.log" | sort -u | head -80
grep -o '<test-run [^>]*' "$D/$M.xml" | grep -oE ' (total|passed|failed|skipped)="[0-9]+"' | tr '\n' ' '
python - "$D/$M.xml" <<'P'
import sys, xml.etree.ElementTree as E
for c in E.parse(sys.argv[1]).iter('test-case'):
    if c.get('result') == 'Failed': print('\nROUGE', c.get('name'), (c.findtext('failure/message') or '')[:600])
P
date +%T; echo "sortie $r"; exit $r
