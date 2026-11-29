import sys
from pathlib import Path

from PIL import Image


def main():
    opts = {}
    args = []
    argv = sys.argv[1:]
    i = 0
    while i < len(argv):
        a = argv[i]
        if a.startswith("--"):
            if "=" in a:
                k, v = a[2:].split("=", 1)
                opts["--" + k] = v
            else:
                opts[a] = argv[i + 1]
                i += 1
        else:
            args.append(a)
        i += 1
    max_size = int(opts.get("--size", 1024))
    quality = int(opts.get("--quality", 88))
    gamma = float(opts.get("--gamma", 1.0))
    lut = None
    if gamma != 1.0:
        lut = [min(255, int((i / 255.0) ** (1.0 / gamma) * 255 + 0.5)) for i in range(256)] * 3
    if not args:
        print(__doc__)
        return
    files = []
    for a in args:
        p = Path(a)
        if p.is_dir():
            files += sorted(p.glob("*.png")) + sorted(p.glob("*.tga"))
        else:
            files.append(p)
    if not files:
        print("没有找到 PNG/TGA 文件")
        return
    for f in files:
        img = Image.open(f)
        if lut is not None:
            img = img.point(lut)
        img.thumbnail((max_size, max_size), Image.LANCZOS)
        if img.mode != "RGB":
            img = img.convert("RGB")
        out = f.with_suffix(".jpg")
        img.save(out, "JPEG", quality=quality)
        print(f"  {f.name}: {f.stat().st_size // 1024}KB -> {out.stat().st_size // 1024}KB ({img.width}x{img.height})")
    print(f"完成 {len(files)} 张, 输出在原位置")


if __name__ == "__main__":
    main()
