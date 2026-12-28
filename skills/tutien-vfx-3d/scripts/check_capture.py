#!/usr/bin/env python3
"""Inspect a native numbered frame directory; no upload, no alteration of input."""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageChops

def inspect(directory, expected=None):
    files = sorted(p for p in Path(directory).iterdir() if p.suffix.lower() in {".png", ".jpg", ".jpeg", ".webp"})
    if not files:
        raise ValueError("no frame images")
    if expected is not None and len(files) != expected:
        raise ValueError(f"expected {expected}, found {len(files)}")
    size = None
    rows = []
    previous = None
    for f in files:
        with Image.open(f) as im:
            img = im.convert("RGB")
        if size is None:
            size = img.size
        if img.size != size:
            raise ValueError(f"{f.name} changed resolution ({img.size} != {size})")
        row = {"frame": f.name, "width": size[0], "height": size[1]}
        if previous is not None:
            diff = ImageChops.difference(previous, img)
            channels = diff.split()
            maximum = ImageChops.lighter(ImageChops.lighter(channels[0], channels[1]), channels[2])
            histogram = maximum.histogram()
            row["exact_duplicate"] = histogram[0] == size[0]*size[1]
            row["pixels_changed_gt8_pct"] = round(100*sum(histogram[9:])/(size[0]*size[1]),5)
        rows.append(row)
        previous = img
    return {"count": len(rows), "decoded_size": list(size), "exact_repeat_pairs": sum(x.get("exact_duplicate", False) for x in rows),
            "note": "Static decoded RGB pixel statistics only. Not FPS, Unity runtime, physical opacity or visual acceptance.",
            "samples": rows}

if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("frames", type=Path)
    p.add_argument("--expected", type=int)
    p.add_argument("--json-out", type=Path)
    args = p.parse_args()
    result = inspect(args.frames, args.expected)
    if args.json_out:
        with args.json_out.open("x", encoding="utf-8") as out:
            json.dump(result, out, indent=2)
            out.write("\n")
    print(json.dumps(result, indent=2))
