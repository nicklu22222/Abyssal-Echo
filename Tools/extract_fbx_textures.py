import struct
import sys
from pathlib import Path


def read_property(data, pos):
    t = data[pos:pos + 1].decode("ascii")
    pos += 1
    if t == "Y":
        return struct.unpack_from("<h", data, pos)[0], pos + 2
    if t == "C":
        return data[pos] != 0, pos + 1
    if t == "I":
        return struct.unpack_from("<i", data, pos)[0], pos + 4
    if t == "F":
        return struct.unpack_from("<f", data, pos)[0], pos + 4
    if t == "D":
        return struct.unpack_from("<d", data, pos)[0], pos + 8
    if t == "L":
        return struct.unpack_from("<q", data, pos)[0], pos + 8
    if t in "fdlib":
        length, encoding, comp_len = struct.unpack_from("<III", data, pos)
        pos += 12
        raw = data[pos:pos + comp_len]
        if encoding == 1:
            import zlib
            raw = zlib.decompress(raw)
        return raw, pos + comp_len
    if t in "SR":
        length = struct.unpack_from("<I", data, pos)[0]
        pos += 4
        if length == 0xFFFFFFFF:
            return None, pos
        return data[pos:pos + length], pos + length
    raise ValueError(f"未知属性类型 {t!r} @ {pos}")


def parse_node(data, pos, version):
    big = version >= 7500
    fmt = "<QQQ" if big else "<III"
    end_offset, num_props, props_len = struct.unpack_from(fmt, data, pos)
    if end_offset == 0:
        return None, pos + (25 if big else 13)
    pos += 24 if big else 12
    name_len = data[pos]
    pos += 1
    name = data[pos:pos + name_len].decode("utf8", "replace")
    pos += name_len
    props_end = pos + props_len
    props = []
    while pos < props_end:
        value, pos = read_property(data, pos)
        props.append(value)
    children = []
    while pos < end_offset:
        child, pos = parse_node(data, pos, version)
        if child is None:
            break
        children.append(child)
    return (name, props, children), end_offset


def parse_fbx(path):
    data = path.read_bytes()
    if not data.startswith(b"Kaydara FBX Binary\x20\x20\x00\x1a\x00"):
        raise ValueError(f"{path.name} 不是二进制 FBX")
    version = struct.unpack_from("<I", data, 23)[0]
    nodes = []
    pos = 27
    while pos < len(data) - 13:
        node, pos = parse_node(data, pos, version)
        if node is None:
            break
        nodes.append(node)
    return nodes


def find_videos(nodes, out):
    for name, props, children in nodes:
        if name == "Video":
            out.append((props, children))
        else:
            find_videos(children, out)


def child_value(children, key):
    for name, props, _ in children:
        if name == key and props:
            return props[0]
    return None


def process(fbx_path):
    nodes = parse_fbx(fbx_path)
    videos = []
    find_videos(nodes, videos)
    out_dir = fbx_path.parent / f"{fbx_path.stem}_raw"
    out_dir.mkdir(exist_ok=True)
    saved = 0
    for i, (props, children) in enumerate(videos):
        content = child_value(children, "Content")
        if not content:
            continue
        rel = child_value(children, "RelativeFilename") or child_value(children, "Filename") or f"texture_{i:02d}"
        stem = Path(rel.decode("utf8", "replace") if isinstance(rel, bytes) else str(rel)).stem
        if content[:4] == b"\x89PNG":
            suffix = ".png"
        elif content[:2] == b"\xff\xd8":
            suffix = ".jpg"
        else:
            suffix = ".bin"
        out_file = out_dir / f"{stem}{suffix}"
        out_file.write_bytes(content)
        saved += 1
        print(f"  {out_file.name}: {len(content) // 1024}KB")
    print(f"[{fbx_path.name}] 提取 {saved} 张贴图 -> {out_dir}")


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    if not args:
        print(__doc__)
        return
    for arg in args:
        process(Path(arg))


if __name__ == "__main__":
    main()
