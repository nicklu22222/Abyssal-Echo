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
    if len(args) < 3:
        print(__doc__)
        return
    metallic = Image.open(args[0]).convert("L")
    roughness = Image.open(args[1]).convert("L")
    if metallic.size != roughness.size:
        roughness = roughness.resize(metallic.size, Image.LANCZOS)
    smoothness = roughness.point(lambda i: 255 - i)
    img = Image.merge("RGBA", (metallic, Image.new("L", metallic.size, 0), Image.new("L", metallic.size, 0), smoothness))
    img.thumbnail((max_size, max_size), Image.LANCZOS)
    out = Path(args[2])
    img.save(out)
    print(f"{out.name}: {out.stat().st_size // 1024}KB ({img.width}x{img.height})")


if __name__ == "__main__":
    main()
