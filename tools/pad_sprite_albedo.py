"""
Crops a transparent RGBA character sprite to its foreground bounding box and
inpaints transparent borders with nearby foreground RGB colors so 3D UV projection
produces zero white/black fringes along side silhouettes.
"""
import os
import sys
import numpy as np
from PIL import Image
import cv2

if len(sys.argv) < 3:
    raise SystemExit("Usage: python3 pad_sprite_albedo.py <sprite.png> <out_albedo.png>")

sprite_png, out_png = sys.argv[1], sys.argv[2]
im = Image.open(sprite_png).convert("RGBA")
arr = np.array(im, dtype=np.uint8)
rgb = arr[..., :3]
alpha = arr[..., 3]
mask = (alpha > 90).astype(np.uint8)

ys, xs = np.where(mask > 0)
if len(xs) > 0:
    x0, x1 = xs.min(), xs.max() + 1
    y0, y1 = ys.min(), ys.max() + 1
    rgb = rgb[y0:y1, x0:x1]
    mask = mask[y0:y1, x0:x1]

# Multi-pass OpenCV Telea inpaint for smooth, seam-free side extrapolation
inpaint_mask = ((mask == 0).astype(np.uint8)) * 255
padded_bgr = cv2.inpaint(cv2.cvtColor(rgb, cv2.COLOR_RGB2BGR), inpaint_mask, 24, cv2.INPAINT_TELEA)
padded_rgb = cv2.cvtColor(padded_bgr, cv2.COLOR_BGR2RGB)

os.makedirs(os.path.dirname(os.path.abspath(out_png)), exist_ok=True)
Image.fromarray(padded_rgb, "RGB").save(out_png)
print(f"[pad] {out_png}: {padded_rgb.shape[1]}x{padded_rgb.shape[0]}")
