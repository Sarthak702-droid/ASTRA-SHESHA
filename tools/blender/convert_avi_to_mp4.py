"""
Converts Godot's raw --write-movie AVI (video + PCM audio) into a crisp,
compact, universally playable H.264/AAC MP4 using Blender 5.2.6's built-in FFmpeg.

Usage:
  blender --background --python tools/blender/convert_avi_to_mp4.py -- <in.avi> <out.mp4>
"""
import os
import sys
import bpy

argv = sys.argv
if "--" in argv:
    argv = argv[argv.index("--") + 1:]
if len(argv) < 2:
    raise SystemExit("Usage: -- <in.avi> <out.mp4>")

in_avi = os.path.abspath(argv[0])
out_mp4 = os.path.abspath(argv[1])
os.makedirs(os.path.dirname(out_mp4), exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
if not scene.sequence_editor:
    scene.sequence_editor_create()
seq = scene.sequence_editor

# Load video and audio strips cleanly
strips = seq.strips if hasattr(seq, "strips") else seq.sequences
movie = strips.new_movie(name="GameplayVideo", filepath=in_avi, channel=2, frame_start=1)
try:
    audio = strips.new_sound(name="GameplayAudio", filepath=in_avi, channel=1, frame_start=1)
    has_audio = True
except Exception as exc:
    print(f"[warn] No audio track loaded ({exc}); encoding video only")
    has_audio = False

scene.render.fps = 30
scene.render.fps_base = 1.0
scene.render.resolution_x = movie.elements[0].orig_width if getattr(movie, "elements", None) and movie.elements[0].orig_width > 0 else 1280
scene.render.resolution_y = movie.elements[0].orig_height if getattr(movie, "elements", None) and movie.elements[0].orig_height > 0 else 720
# Ensure even dimensions for H.264 yuv420p
scene.render.resolution_x -= scene.render.resolution_x % 2
scene.render.resolution_y -= scene.render.resolution_y % 2
scene.render.resolution_percentage = 100

scene.frame_start = 1
scene.frame_end = int(getattr(movie, 'content_duration', getattr(movie, 'frame_final_duration', 1843)))

if hasattr(scene.render.image_settings, "media_type"):
    scene.render.image_settings.media_type = "VIDEO"
else:
    scene.render.image_settings.file_format = "FFMPEG"
scene.render.ffmpeg.format = "MPEG4"
scene.render.ffmpeg.codec = "H264"
scene.render.ffmpeg.constant_rate_factor = "MEDIUM"
scene.render.ffmpeg.ffmpeg_preset = "GOOD"
scene.render.ffmpeg.gopsize = 30
if has_audio:
    scene.render.ffmpeg.audio_codec = "AAC"
    scene.render.ffmpeg.audio_bitrate = 160
else:
    scene.render.ffmpeg.audio_codec = "NONE"

scene.render.filepath = out_mp4
print(f"[encode] {in_avi} -> {out_mp4} ({scene.render.resolution_x}x{scene.render.resolution_y}, {scene.frame_end} frames, audio={has_audio})")
bpy.ops.render.render(animation=True)
print(f"[ok] Saved {out_mp4} ({os.path.getsize(out_mp4)} bytes)")
