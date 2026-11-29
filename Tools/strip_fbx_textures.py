import struct
import sys
from pathlib import Path

NULL_RECORD = b"\x00" * 13
MAGIC = b"Kaydara FBX Binary\x20\x20\x00\x1a\x00"


def read_prop_raw(data, pos):
    tag = data[pos:pos + 1]
    t = tag.decode("ascii")
    pos += 1
    if t in "YCIIFDL":
        size = {"Y": 2, "C": 1, "I": 4, "F": 4, "D": 8, "L": 8}[t]
        return data[pos - 1:pos + size], pos + size
    if t in "fdlib":
        _, _, comp_len = struct.unpack_from("<III", data, pos)
        end = pos + 12 + comp_len
        return data[pos - 1:end], end
    if t in "SR":
        length = struct.unpack_from("<I", data, pos)[0]
        end = pos + 4 + (0 if length == 0xFFFFFFFF else length)
        return data[pos - 1:end], end
    raise ValueError(f"未知属性类型 {t!r} @ {pos}")


def read_node_raw(data, pos, version):
    big = version >= 7500
    fmt = "<QQQ" if big else "<III"
    end_offset, num_props, props_len = struct.unpack_from(fmt, data, pos)
    if end_offset == 0:
        return None, pos + (25 if big else 13)
    pos += 24 if big else 12
    name_len = data[pos]
    pos += 1
    name = data[pos:pos + name_len].decode("utf8")
    pos += name_len
    props = []
    props_end = pos + props_len
    while pos < props_end:
        raw, pos = read_prop_raw(data, pos)
        props.append(raw)
    children = []
    has_terminator = False
    while pos < end_offset:
        child, pos = read_node_raw(data, pos, version)
        if child is None:
            has_terminator = True
            break
        children.append(child)
    return (name, props, children, has_terminator), end_offset


def parse(data):
    version = struct.unpack_from("<I", data, 23)[0]
    nodes = []
    pos = 27
    while pos < len(data) - 13:
        node, pos = read_node_raw(data, pos, version)
        if node is None:
            break
        nodes.append(node)
    return nodes, data[pos:], version


def blank_content(node):
    name, props, children, has_term = node
    if name == "Content" and props and props[0][:1] == b"R":
        length = struct.unpack_from("<I", props[0], 1)[0]
        if length > 0:
            props = [b"R" + struct.pack("<I", 0)]
    return name, props, [blank_content(c) for c in children], has_term


def ser_node(buf, node):
    name, props, children, has_term = node
    props_bytes = b"".join(props)
    name_b = name.encode("utf8")
    start = len(buf)
    buf += b"\x00" * 12
    buf += bytes([len(name_b)]) + name_b
    buf += props_bytes
    for child in children:
        ser_node(buf, child)
    if has_term:
        buf += NULL_RECORD
    end = len(buf)
    struct.pack_into("<III", buf, start, end, len(props), len(props_bytes))


def serialize(nodes, footer):
    buf = bytearray(MAGIC + struct.pack("<I", 7400))
    for node in nodes:
        ser_node(buf, node)
    buf += NULL_RECORD
    buf += footer
    return bytes(buf)


def main():
    src = Path(sys.argv[1])
    dst = Path(sys.argv[2])
    data = src.read_bytes()
    if not data.startswith(MAGIC):
        raise ValueError("不是二进制 FBX")
    nodes, footer, version = parse(data)
    if version >= 7500:
        raise ValueError("暂只支持 FBX 7400")
    nodes = [blank_content(n) for n in nodes]
    out = serialize(nodes, footer)
    dst.write_bytes(out)
    print(f"{src.name} {len(data) // 1024}KB -> {dst.name} {len(out) // 1024}KB")


if __name__ == "__main__":
    main()
