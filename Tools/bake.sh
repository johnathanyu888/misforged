#!/bin/bash
# Bakes models into Assets. Run at most two at once on this PC (2 cores, 9.8 GB).
#   Tools/bake.sh Knight Wizard     enemies by name
#   Tools/bake.sh gauntlet | dragon | props
cd "$(dirname "$0")/.."; R=$(pwd -W 2>/dev/null || pwd); D=$R/ArtSource/downloads; O=$R/Assets/Art/Models; B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}"; run() { "$B" -b --factory-startup --disable-autoexec -P "$@" 2>&1 | grep -E " tris|Error:|line [0-9]" | grep -v HIP; }
case "$1" in
  gauntlet|dragon|props) MF_SCANS=$D/plants_and_rocks run ArtSource/$1.py -- $O ;;
  *) run ArtSource/characters.py -- $D/human_base_meshes_bundle.blend $O "$@" ;;
esac
