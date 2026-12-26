#!/bin/bash
# Fast look at an enemy's detailed version, before baking: front, three-quarter and back in Logs/preview_<Name>.jpg. BODY=1 shows all of it, otherwise the head.
# The preview can show a second copy of a held item. That is only in the preview.
cd "$(dirname "$0")/.."; R=$(pwd -W 2>/dev/null || pwd); mkdir -p Logs; B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}"
"$B" -b --factory-startup --disable-autoexec -P Tools/preview.py -- $R/Logs $R/ArtSource $R/ArtSource/downloads/human_base_meshes_bundle.blend "$@" 2>&1 | grep -E "tris|Error|line [0-9]" | grep -v HIP
for w in "$@"; do uv run -q --with pillow python -I Tools/sheet.py Logs/preview_$w.jpg 3 Logs/hp_${w}0.png Logs/hp_${w}1.png Logs/hp_${w}2.png; done
