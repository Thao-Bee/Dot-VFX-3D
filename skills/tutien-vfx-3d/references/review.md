# Matched review protocol

Choose one take (e.g. TienQuyen_A01 seed31415, side, 60t/s). Save real clean frames, optional isolations (motion-only / core-only / dust-only / gameplay warning), and a plan or approved concept. Never replace a previous take. Frame filenames sorted lexicographically must be zero-padded and from one uninterrupted sequence. Keep camera fixed for motion review (separate moving-angle shot for depth). Record resolution, FPS, simulation ticks, color space and lens; screen overlay artifacts are not assets.

Registration: choose a landmark shared by art and film (ground contact or feet), measure a second shared length. Use only translation and **one uniform scale**; do not stretch, rotate or track during take. If perspective is different, fix camera first. A successful overlay doesn't prove other angles. Mark an independent landmark not used for registration. Compare shape groups, emptiness, color separation, timings; preserve raw frame.
Open `scripts/review.html` locally in browser. Select the concept, numbered frames, enter art and film anchor x/y and measurable lengths (original pixels), and apply. Side by side, 50% overlay, wipe or motion only. Playback defaults paused; review as both 1x and slow and step ±1. Max 240 frames per session to stay within browser memory; split long captures. Local input stays local; do not share captures to GitHub unless the owner approves. Any mismatch, state a concrete single correction and replay exact original bracket.

Optional deterministic file inspection:
```
python skills/tutien-vfx-3d/scripts/check_capture.py path/to/frames --expected 60 --json-out review-01.json
```
Requires Pillow. Frame directory is read only. A new JSON output only if requested, refuses existing output. It gives exact-decoded duplicate pairs, non-trivial RGB pixel-change %, dimensions and count; not physical opacity, HDR, FPS, real-time smoothness, silhouette quality, or color correctness. Inspect real pixels/actual game frames before making the acceptance judgment. No photosensitive full-screen strobe by default.

Record:
- Source design + prior revision + take ID / Unity / URP / camera / seed / tick window.
- matched frame at prepare, contact -1/0/+1, recovery, final visible and final empty.
- 1 correction, actual before/after with matching camera, any rejected frame.
- static/engine compile/visual/perf/build statuses distinct; GPU identity and frame-time p50/p95/p99 when measured. NOT RUN is acceptable evidence status, not a pass.
