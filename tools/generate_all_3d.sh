#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
RAW_DIR="$ROOT/assets/models/characters/raw"
OUT_DIR="$ROOT/assets/models/characters"
mkdir -p "$RAW_DIR" "$OUT_DIR"

export HF_SPACE="tencent/Hunyuan3D-2"
export HF_ENDPOINT="/shape_generation"
export PATH="$HOME/.local/bin:$PATH"

CHARS=(
  "maitreyi:assets/sprites_raw/maitreyi.jpg:assets/sprites/maitreyi.png:2.15"
  "king_kalinga:assets/sprites_raw/king_kalinga.jpg:assets/sprites/king_kalinga.png:2.45"
  "queen_vasuki:assets/sprites_raw/queen_vasuki.jpg:assets/sprites/queen_vasuki.png:2.35"
  "senapati_rudra:assets/sprites_raw/senapati_rudra.jpg:assets/sprites/senapati_rudra.png:2.55"
  "kala_varta:assets/sprites_raw/kala_varta.jpg:assets/sprites/kala_varta.png:2.35"
  "bleeding_outcast:assets/sprites/bleeding_outcast.png:assets/sprites/bleeding_outcast.png:2.45"
  "acharya_dirghatamas:assets/sprites/acharya_dirghatamas.png:assets/sprites/acharya_dirghatamas.png:2.40"
)

for entry in "${CHARS[@]}"; do
  IFS=":" read -r name in_img spr_png height <<< "$entry"
  raw_glb="$RAW_DIR/${name}_raw.glb"
  albedo_png="$RAW_DIR/${name}_albedo.png"
  out_glb="$OUT_DIR/${name}_hq.glb"
  if [[ ! -s "$raw_glb" ]]; then
    echo "=== [3D] Generating sculpt for $name from $in_img ==="
    if [[ "$in_img" == *.png ]]; then HF_REMBG=0; else HF_REMBG=1; fi
    HF_REMBG="$HF_REMBG" node "$ROOT/tools/hf_image_to_3d.mjs" "$ROOT/$in_img" "$raw_glb" || {
      echo "[warn] Failed $name sculpt; continuing"
      continue
    }
  else
    echo "=== [3D] Cached raw sculpt exists for $name ==="
  fi
  echo "=== [Pad] Padding albedo for $name ==="
  python3 "$ROOT/tools/pad_sprite_albedo.py" "$ROOT/$spr_png" "$albedo_png"
  echo "=== [Blender] Normalizing & texturing $name ==="
  blender --background --python "$ROOT/tools/blender/project_texture_and_normalize.py" -- \
    "$raw_glb" "$albedo_png" "$out_glb" "$height" 22000 || echo "[warn] Failed blender step for $name"
done
echo "=== DONE: All available 3D characters processed ==="
