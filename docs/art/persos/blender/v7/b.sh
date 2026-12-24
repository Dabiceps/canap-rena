#!/bin/bash
# b.sh <script v7> <options...> : Blender en arriere-plan, sortie resumee
cd "$(dirname "$0")/.."; S=$1; shift
"/c/Program Files (x86)/Steam/steamapps/common/Blender/blender.exe" -b --factory-startup heros-jeu.blend -P v7/$S -- "$@" 2>&1 | grep -vE "^Read|Saved|Time:|^\s*$|render  |blend  |^Fra" | cut -c1-${LARGE:-420}
