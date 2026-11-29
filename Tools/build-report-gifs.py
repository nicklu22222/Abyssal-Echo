"""Encode genuine window-capture frames; never synthesize gameplay.

Usage: python Tools/build-report-gifs.py .audit/media-manifest.json
Raw captures are kept outside the report media directory. The vision
sequence is an accelerated sequence of sampled mouse orientations, not a
real-time performance measurement. The other clips retain capture timing.
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageStat

root = Path(__file__).resolve().parents[1]
manifest = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8-sig"))
out = root / "Documentation" / "Media"
out.mkdir(parents=True, exist_ok=True)

settings = {
    "water": ("Water_Gameplay.gif", (600, 270, 1120, 730), 24, None),
    "vision": ("Vision_Gameplay.gif", (280, 220, 1140, 740), 24, 250),
    "particles": ("LeakSpray_Gameplay.gif", (800, 350, 1130, 660), 24, None),
}
proof = Image.new("RGB", (960, 660), "#111111")
draw = ImageDraw.Draw(proof)

for row, (key, (name, crop, count, fixed_ms)) in enumerate(settings.items()):
    records = manifest[key][:count]
    if len(records) < 2:
        raise ValueError(f"Insufficient actual captures: {key}")
    frames = [Image.open(r["path"]).convert("RGB").crop(crop) for r in records]
    # One shared palette prevents per-frame colour flicker.
    samples = Image.new("RGB", (128 * len(frames), 128))
    for n, frame in enumerate(frames):
        samples.paste(frame.resize((128, 128)), (128 * n, 0))
    palette = samples.quantize(colors=192)
    encoded = [frame.quantize(palette=palette, dither=Image.Dither.FLOYDSTEINBERG) for frame in frames]
    intervals = [max(20, round((b["t"] - a["t"]) / 10) * 10)
                 for a, b in zip(records, records[1:])]
    intervals.append(intervals[-1])
    if fixed_ms is not None:
        intervals = [fixed_ms] * len(frames)
    target = out / name
    encoded[0].save(target, save_all=True, append_images=encoded[1:],
                    duration=intervals, loop=0, disposal=2, optimize=False)
    with Image.open(target) as result:
        if result.n_frames < 2:
            raise ValueError(f"Not animated: {name}")
        duration = 0
        for n in range(result.n_frames):
            result.seek(n)
            duration += result.info.get("duration", 0)
        print(f"{name}: {result.n_frames} frames, {duration} ms, {target.stat().st_size} bytes")
    delta = ImageStat.Stat(ImageChops.difference(frames[0], frames[-1])).mean
    print(f"  Mean RGB change in actual cropped gameplay: {delta}")
    for col, index in enumerate((0, len(frames)//2, len(frames)-1)):
        sample = frames[index].copy()
        sample.thumbnail((310, 190))
        proof.paste(sample, (col * 320, row * 220 + 22))
    draw.text((4, row * 220 + 4), name + " | first / middle / last", fill="white")

proof.save(root / ".audit" / "gif-proof.png")
